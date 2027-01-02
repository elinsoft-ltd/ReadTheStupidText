#if ANDROID
using PlatformTextMeasurer = DinoReader.AndroidTextMeasurer;
#elif IOS
using PlatformTextMeasurer = DinoReader.IosTextMeasurer;
#elif WINDOWS
using PlatformTextMeasurer = DinoReader.WindowsTextMeasurer;
#endif
using System.Diagnostics;
using DinoReader.Core;
using Microsoft.Maui.Controls.Shapes;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

/// <summary>The story's pages with their pictures and recognised lines, and how a picture's file name becomes a path
/// (Slice 64). Picture mode draws the real pages from it; null for a story without pictures.</summary>
public sealed record ScanSource(IReadOnlyList<StoryPage> Pages, Func<string?, string?> ResolveImage, bool TextInPictures);

/// <summary>What the surface shows: the story text, its sentences and the font its language is set in.</summary>
public sealed record ReadingContent(string Text, IReadOnlyList<SentenceSpan> Sentences, string Font, bool RightToLeft,
	ScanSource? Scans = null, BackCoverView? Back = null, FrontCoverView? Front = null);

/// <summary>
/// The page card of the reading screen: one page at a time in picture or text mode, the spoken
/// sentence marked, a swipe to turn pages and a tap on a sentence to read from there. It lays the
/// story out once the card has a size and again when the size or mode changes (a size change always
/// waits until the card has stopped resizing); the layout is pure geometry, so it is computed on a
/// worker thread, one layout at a time and the newest request wins, while the page already shown stays
/// on screen. A layout that fails keeps what was shown (or says so on an empty card) and is tried
/// again on the next size or mode change. A theme change only re-colours.
/// </summary>
public sealed class ReadingSurface : Border
{
	private static readonly TimeSpan ResizeSettle = TimeSpan.FromMilliseconds(150);

	private readonly AbsoluteLayout _boxes = new() { InputTransparent = true };
	private readonly PagePictureSwap _pageSwap = new(); // Slice 755 9b: one for the surface's life, so a relayout knows the page on screen
	private readonly AbsoluteLayout _text = new() { InputTransparent = true };
	private readonly PageLayers _layers;
	private ReadingContent? _content;
	private ReadingMode _mode = ReadingMode.Text;
	private ReadingTheme? _theme;
	private IPageRenderer? _renderer;
	private int _page;
	private bool _onBackCover;
	private bool _onFrontCover; // Slice 814: also before the first layout is adopted, so the book opens on its cover
	private int _sentence = -1;
	private int _lastSentence = -1; // the end of a soft-highlighted recorded page (Slice 111); -1 when one sentence is marked
	private Size _laidOutFor;

	// The size the pages are laid out for (the card PictureTextPages.Compose gets): what the controls row must be placed from, so the row and the picture column agree.
	public Size LaidOutFor => _laidOutFor;
	private int _anchor = -1;
	private int _anchorPosition = -1;
	private int _position = -1;
	private bool _composing;
	private bool _dirty;
	private IDispatcherTimer? _resizeTimer;
	private readonly Dictionary<(string Font, double Size), PlatformTextMeasurer> _measurers = [];
	private double _textFontSize = ReadingMetrics.FontSize;
	private double _textTopInset;
	private ControlsPlacement _controls = ControlsPlacement.Row;
	private bool _sideways;
	private bool _stacked;
	private bool _previewWords;
	private bool _previewSplit;
	private bool _previewCover;
	private FoldLayout.SpreadColumns? _spread;
	private double _cardTop; // dp the text card is lowered under the tablet title (ReadingPage decides it, with the title's visibility)
	private readonly Label _error = new()
	{
		Text = ReadingText.LayoutFailed,
		IsVisible = false,
		HorizontalTextAlignment = TextAlignment.Center,
		VerticalOptions = LayoutOptions.Center,
		Margin = new Thickness(24),
		InputTransparent = true,
	};

	public ReadingSurface()
	{
		_layers = new PageLayers(_boxes, _text);
		Content = new Grid { Children = { _boxes, _text, _error } };
		StrokeThickness = 0;
		SizeChanged += (_, _) => OnSizeChanged();
		GestureRecognizers.Add(BuildTap());
		GestureRecognizers.Add(BuildSwipe(SwipeDirection.Left));
		GestureRecognizers.Add(BuildSwipe(SwipeDirection.Right));
	}

	public int PageCount => _renderer?.PageCount ?? 0;

	/// <summary>The page shown: 0 for the story's first, <see cref="FrontCoverPages.FrontPage"/> for the front cover.</summary>
	public int CurrentPage => _page;

	private static int FirstPageOf(IPageRenderer? renderer) => renderer is FrontCoverPages ? FrontCoverPages.FrontPage : 0;

	/// <summary>The child turned the page by hand (swipe); the argument is the page now shown.</summary>
	public event EventHandler<int>? PageSwiped;

	/// <summary>The child tapped a sentence; the argument is its index.</summary>
	public event EventHandler<int>? SentenceTapped;

	/// <summary>Raised after the pages were laid out again (a new size or mode): the page count may have changed.
	/// The page shown is the one holding the sentence the old page began with.</summary>
	public event EventHandler? LaidOut;

	public ReadingMode Mode => _mode;

	/// <summary>The mode the pages are drawn in: the saved <see cref="Mode"/>, except in the Windows split preview, which always draws picture and words together (the saved mode is kept as it is).</summary>
	public ReadingMode DrawnMode => _previewSplit ? ReadingMode.PictureAndText : _mode;

	/// <summary>Text mode held sideways (mock Batch 37 frame 93): a larger type and room above the first line for the back button and view switch floating in the card's corner.
	/// Changing either lays the pages out again.</summary>
	public void SetTextStyle(double fontSize, double topInset)
	{
		if (fontSize == _textFontSize && topInset == _textTopInset)
		{
			return;
		}

		_textFontSize = fontSize;
		_textTopInset = topInset;
		if (_mode == ReadingMode.Text)
		{
			// Waits for the resize to settle: a rotation changes the size too, and both end in one layout pass.
			_laidOutFor = default;
			RestartResizeTimer();
		}
	}

	/// <summary>Whether the window is held sideways and where ReadingPage puts the controls (both decided from the window size, Slice 232): the picture + text pages size their layout and type
	/// from them, so type, layout and controls never disagree. Changing either lays the pages out again.</summary>
	public void SetControls(bool sideways, ControlsPlacement controls, bool stacked = false)
	{
		if (controls == _controls && sideways == _sideways && stacked == _stacked)
		{
			return;
		}

		_controls = controls;
		_sideways = sideways;
		_stacked = stacked; // Slice 234: a tablet held upright draws the picture panel above the text card
		_laidOutFor = default;
		RestartResizeTimer();
	}

	/// <summary>Slice 648 F2: the free preview on a tablet draws its words 24 px in the phone's box (ReadingLayoutRules.PreviewTabletWords); a change lays the pages out again.</summary>
	public void SetPreviewWords(bool on)
	{
		if (on == _previewWords)
		{
			return;
		}

		_previewWords = on;
		_laidOutFor = default;
		RestartResizeTimer();
	}

	/// <summary>Slice 648 F1 (WinPreview): the free preview on Windows draws the picture (3 parts) and the words panel (2 parts) side by side with 24 px words; a change lays the pages out again.</summary>
	public void SetPreviewSplit(bool on)
	{
		if (on == _previewSplit)
		{
			return;
		}

		_previewSplit = on;
		_laidOutFor = default;
		RestartResizeTimer();
	}

	/// <summary>Slice 648 F3 (board DuoPreview): the free preview on two panes draws the picture over the whole left pane, edge to edge, cropped to fill (object-fit cover, 38 % down); a change lays the pages out again. The reading screen of an open book keeps its fitted picture.</summary>
	public void SetPreviewCover(bool on)
	{
		if (on == _previewCover)
		{
			return;
		}

		_previewCover = on;
		_laidOutFor = default;
		RestartResizeTimer();
	}

	/// <summary>How far the text card is lowered under the tablet title (0 when the title is hidden): the one value ReadingPage computes per layout pass; a change lays the pages out again.</summary>
	public void SetCardTop(double cardTop)
	{
		if (Math.Abs(cardTop - _cardTop) < 0.5)
		{
			return;
		}

		_cardTop = cardTop;
		_laidOutFor = default;
		RestartResizeTimer();
	}

	/// <summary>Text only on a foldable's open book (Slice 403 item 2): the text columns of the two-page spread the surface draws, or null for the surface's own single page. Changing it lays the pages out again.</summary>
	public void SetSpread(FoldLayout.SpreadColumns? columns)
	{
		if (columns == _spread)
		{
			return;
		}

		_spread = columns;
		if (_mode == ReadingMode.Text)
		{
			_laidOutFor = default;
			RestartResizeTimer();
		}
	}

	/// <summary>Changes the mode and the text style together, so the pages are laid out once with the new style (not once per change).</summary>
	public void SetMode(ReadingMode mode, double fontSize, double topInset)
	{
		_textFontSize = fontSize;
		_textTopInset = topInset;
		if (mode == _mode)
		{
			return;
		}

		SetMode(mode);
	}

	public void Show(ReadingContent content, ReadingMode mode, ReadingTheme theme, bool onFrontCover = false)
	{
		_onFrontCover = onFrontCover && content.Front is not null;
		_page = _onFrontCover ? FrontCoverPages.FrontPage : Math.Max(0, _page);
		_content = content;
		_mode = mode;
		_theme = theme;
		_error.TextColor = theme.Ink;
		_renderer = null;
		_pageSwap.Forget(); // a new book never keeps a page of the book before
		_onBackCover = false;
		_anchor = -1;
		_anchorPosition = -1;
		_position = -1;
		_sentence = -1; // Slice 542 review 1: a new book never anchors a fold on the last book's sentence
		_lastSentence = -1;
		_laidOutFor = default;
		_ = RelayoutAsync();
	}

	// The page of the old mode stays up until the new layout is adopted.
	public void SetMode(ReadingMode mode)
	{
		if (mode == _mode)
		{
			return;
		}

		_mode = mode;
		_pageSwap.ModeChanged(); // Slice 822: the first page drawn for the new mode keeps the old page until its picture is there
		_laidOutFor = default;
		_ = RelayoutAsync();
	}

	/// <summary>Re-colours the page shown; the layout is kept.</summary>
	public void SetTheme(ReadingTheme theme)
	{
		_theme = theme;
		_error.TextColor = theme.Ink;
		if (_renderer is null)
		{
			return;
		}

		_renderer.SetTheme(theme);
		ShowPage(_page);
	}

	/// <summary>Marks the sentence being spoken; <paramref name="position"/> is the story index being spoken inside
	/// it. It does not turn the page: see <see cref="ShowPage"/>.</summary>
	public void Mark(int sentence, int position = -1)
	{
		_sentence = sentence;
		_lastSentence = -1;
		_position = position;
		_renderer?.Mark(_layers, _page, sentence);
	}

	/// <summary>Marks sentences <paramref name="first"/> to <paramref name="last"/> with the soft page highlight: a page read from a parent's
	/// recording (Slice 111). <paramref name="first"/> is the sentence the reading is at, so the page still follows it.</summary>
	public void MarkPage(int first, int last, int position = -1)
	{
		_sentence = first;
		_lastSentence = last;
		_position = position;
		ApplyMark();
	}

	private void ApplyMark()
	{
		if (_lastSentence >= 0)
		{
			_renderer?.MarkPage(_layers, _page, _sentence, _lastSentence);
			return;
		}

		_renderer?.Mark(_layers, _page, _sentence);
	}

	public int FirstSentenceOnPage(int page) => _renderer?.FirstSentenceOf(page) ?? -1;

	/// <summary>The page holding the sentence (the one holding <paramref name="position"/> when the sentence runs
	/// over several), or -1 while no layout has been adopted yet.</summary>
	public int PageOfSentence(int sentence, int position = -1) => _renderer?.PageOf(sentence, position) ?? -1;

	public void ShowPage(int page)
	{
		if (_renderer is null || _renderer.PageCount == 0)
		{
			_onFrontCover = page < 0 && _content?.Front is not null; // the layout that is still coming opens there, or no longer does
			_page = _onFrontCover ? FrontCoverPages.FrontPage : Math.Max(0, _page);
			return;
		}

		_page = Math.Clamp(page, FirstPageOf(_renderer), _renderer.PageCount - 1);
		_onFrontCover = _page < 0;
		_onBackCover = _page == BackPageOf(_renderer);
		if (((_renderer as FrontCoverPages)?.Inner ?? _renderer) is SpreadPages spread && !_onBackCover && !_onFrontCover)
		{
			int shown = spread.ShownTextPageOf(_page, _sentence, _position); // Slice 542 item 5: a fold keeps the page being read, not always the spread's left page
			_anchor = spread.FirstSentenceOfTextPage(shown);
			_anchorPosition = spread.FirstPositionOfTextPage(shown);
		}
		else
		{
			_anchor = _renderer.FirstSentenceOf(_page);
			_anchorPosition = _renderer.FirstPositionOf(_page);
		}

		BackgroundColor = _renderer.CardColour(_page);
		_renderer.DrawPage(_layers, _page);
		ApplyMark();
	}

	// The first layout (and a retry after a failed one) runs at once; any other size change, a
	// compose in flight included, waits for the resizing to settle.
	private void OnSizeChanged()
	{
		if (_content is null || _theme is null || Width <= 0 || Height <= 0)
		{
			return;
		}

		if (_renderer is null && !_composing)
		{
			_ = RelayoutAsync();
			return;
		}

		if (new Size(Width, Height) != _laidOutFor)
		{
			RestartResizeTimer();
		}
	}

	private void RestartResizeTimer()
	{
		if (_resizeTimer is null)
		{
			_resizeTimer = Dispatcher.CreateTimer();
			_resizeTimer.Interval = ResizeSettle;
			_resizeTimer.IsRepeating = false;
			_resizeTimer.Tick += (_, _) => _ = RelayoutAsync();
		}

		_resizeTimer.Stop();
		_resizeTimer.Start();
	}

	// One layout runs at a time. A request that arrives while one is composing marks it stale; the
	// stale result is dropped and the loop lays out again for the newest size, mode and theme.
	private async Task RelayoutAsync()
	{
		_dirty = true;
		if (_composing)
		{
			return;
		}

		_composing = true;
		try
		{
			while (_dirty)
			{
				_dirty = false;
				await LayoutOnceAsync();
			}
		}
		finally
		{
			_composing = false;
		}
	}

	// The page held afterwards is the one holding the text the old page began with (so a wanderer
	// stays where they were), else the marked one. A failure keeps the previous renderer.
	private async Task LayoutOnceAsync()
	{
		if (_content is null || _theme is null || Width <= 0 || Height <= 0)
		{
			return;
		}

		var card = new Size(Width, Height);
		if (_renderer is not null && card == _laidOutFor)
		{
			return;
		}

		IPageRenderer renderer = CreateRenderer(_content, _theme);
		if (_content.Back is { } backCover && renderer is not SpreadPages) // a spread draws its own back cover
		{
			renderer = new BackCoverPages(renderer, backCover, _content.Font, _content.RightToLeft); // Slice 237: one silent page after the last, in every mode
		}

		if (_content.Front is { } frontCover)
		{
			renderer = new FrontCoverPages(renderer, frontCover); // Slice 814: one page before the first, over a spread too (one cover in the middle)
		}

		bool composed = await TryComposeAsync(renderer, card);
		if (_dirty)
		{
			return;
		}

		if (composed)
		{
			Adopt(renderer, card);
		}
		else
		{
			_error.IsVisible = _renderer is null;
		}
	}

	private static async Task<bool> TryComposeAsync(IPageRenderer renderer, Size card)
	{
		try
		{
			await Task.Run(() => renderer.Compose(card));
			return true;
		}
		catch (Exception ex)
		{
			DinoFallbacks.Report(FallbackArea.Ui, FallbackReason.LayoutFailed); // Slice 275 part 3: the page keeps its previous look, or shows the error text when there is none
			LogLayoutFailure(ex);
			return false;
		}
	}

	private static void LogLayoutFailure(Exception ex) =>
		DinoLog.Error(IPlatformApplication.Current?.Services, "Dino Reader could not lay the story out", ex);

	private void Adopt(IPageRenderer renderer, Size card)
	{
		renderer.SetTheme(_theme!);
		_renderer = renderer;
		// A renderer that takes touches on the boxes layer (PictureTextPages, ScanPages) must not leave it that way for the next one.
		_boxes.InputTransparent = true;
		_boxes.CascadeInputTransparent = true;
		_laidOutFor = card;
		_error.IsVisible = false;
		StrokeShape = new RoundRectangle { CornerRadius = renderer.CornerRadius };
		int held = _anchor >= 0 ? renderer.PageOf(_anchor, _anchorPosition) : renderer.PageOf(_sentence, _position);
		if (_onBackCover && BackPageOf(renderer) is var backPage and >= 0)
		{
			held = backPage; // a child looking at the back cover stays on it through a rotation or a new mode
		}

		ShowPage(_onFrontCover ? FrontCoverPages.FrontPage : Math.Max(0, held)); // Slice 814: a child looking at the front cover stays on it too
		_pageSwap.ModeChangeDrawn(); // Slice 822: a mode change holds for this first draw only
		LaidOut?.Invoke(this, EventArgs.Empty);
	}

	// The index of the back cover page of a renderer that has one, else -1.
	private static int BackPageOf(IPageRenderer? renderer) => renderer switch
	{
		FrontCoverPages front => BackPageOf(front.Inner),
		BackCoverPages back => back.BackPage,
		SpreadPages spread => spread.BackPage,
		_ => -1,
	};

	private IPageRenderer CreateRenderer(ReadingContent content, ReadingTheme theme)
	{
		if (DrawnMode == ReadingMode.Text && _spread is { } columns)
		{
			PlatformTextMeasurer column = MeasurerFor(content.Font, _textFontSize);
			return new SpreadPages(() => new TextPages(content.Text, content.Sentences, column, content.Font, theme, content.RightToLeft, _textFontSize, _textTopInset),
				content.Back, content.Font, content.RightToLeft, theme, columns);
		}

		if (DrawnMode == ReadingMode.Text)
		{
			return new TextPages(content.Text, content.Sentences, MeasurerFor(content.Font, _textFontSize), content.Font, theme, content.RightToLeft, _textFontSize, _textTopInset);
		}

		PlatformTextMeasurer measurer = MeasurerFor(content.Font, ReadingMetrics.FontSize);

		if (content.Scans is { } book && PictureTextBook.IsPictureTextBook(book.Pages))
		{
			return new PictureTextPages(content.Text, book.Pages, content.Sentences, book.ResolveImage, content.Font, theme,
				content.RightToLeft, sentence => SentenceTapped?.Invoke(this, sentence), e => OnSwiped(this, e), DrawnMode == ReadingMode.PictureAndText, book.TextInPictures, _sideways, _controls, _cardTop, _pageSwap, _stacked, _previewWords, _previewSplit, _previewCover);
		}

		return content.Scans is { } scans
			? new ScanPages(content.Text, scans.Pages, content.Sentences, scans.ResolveImage, measurer, content.Font, theme,
				e => OnTapped(this, e), e => OnSwiped(this, e), _pageSwap)
			: new PicturePages(content.Text, content.Sentences, measurer, content.Font, theme);
	}

	// One measurer per font and size, kept while the surface lives and let go with it (a page still on screen keeps using the one it was laid out with).
	private PlatformTextMeasurer MeasurerFor(string font, double size)
	{
		if (!_measurers.TryGetValue((font, size), out PlatformTextMeasurer? measurer))
		{
			measurer = new PlatformTextMeasurer(font, size);
			_measurers[(font, size)] = measurer;
		}

		return measurer;
	}

	protected override void OnHandlerChanging(HandlerChangingEventArgs args)
	{
		base.OnHandlerChanging(args);
		if (args.NewHandler is null)
		{
			foreach (PlatformTextMeasurer measurer in _measurers.Values)
			{
				measurer.Dispose();
			}

			_measurers.Clear();
		}
	}

	private TapGestureRecognizer BuildTap()
	{
		var tap = new TapGestureRecognizer();
		tap.Tapped += OnTapped; // no-tap-count: a hit on a sentence raises SentenceTapped, which ReadingPage counts
		return tap;
	}

	private SwipeGestureRecognizer BuildSwipe(SwipeDirection direction)
	{
		var swipe = new SwipeGestureRecognizer { Direction = direction };
		swipe.Swiped += OnSwiped;
		return swipe;
	}

	private void OnTapped(object? sender, TappedEventArgs e)
	{
		Point? point = e.GetPosition(this);
		if (_renderer is null || point is not { } p)
		{
			return;
		}

		int sentence = _renderer.SentenceAt(_page, p);
		if (sentence >= 0)
		{
			SentenceTapped?.Invoke(this, sentence);
		}
	}

	// Swipe left turns to the next page for every book: the page layout never mirrors (Slice 96).
	private void OnSwiped(object? sender, SwipedEventArgs e) => Swipe(e.Direction == SwipeDirection.Left);

	/// <summary>A swipe by hand: <paramref name="toNext"/> for left. The words beside the surface on the open book forward their swipes here, so a zoomed page pans instead of turning there too.</summary>
	internal void Swipe(bool toNext)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Fold] surface swipe next={toNext} page={_page + 1} of={PageCount} zoomed={_renderer?.IsZoomed == true} backCover={_onBackCover}");
#endif
		// A cover is never zoomed: the inner renderer's zoom state must not turn a swipe off it into a pan.
		if (_renderer?.IsZoomed == true && !_onBackCover && !_onFrontCover)
		{
			return;
		}

		// One page per swipe (Slice 750 E3): two recognisers answering one swipe turn once, and a swipe by two fingers turns nothing.
		if (!_turnGuard.Allow(Environment.TickCount64, SecondFingerDown(), TouchNumber()))
		{
			return;
		}

		if (!TurnPage(toNext))
		{
			_turnGuard.Forget(); // a swipe at the first or last page turned nothing, so it must not hold back the next one
		}
	}

	private readonly SwipeTurnGuard _turnGuard = new();

	private static long TouchNumber() =>
#if ANDROID
		AndroidCardScroll.TouchNumber;
#else
		0; // no number: the guard's time window decides
#endif

	private static bool SecondFingerDown() =>
#if ANDROID
		AndroidCardScroll.SecondFinger;
#else
		false; // iOS: the swipe recognisers ask for exactly one finger; Windows has a mouse
#endif

	/// <summary>The page turn a swipe makes (and the Debug turn-page hook, Slice 433): one page forward or back, then <see cref="PageSwiped"/>. False at the first or last page, or before a layout is adopted.</summary>
	internal bool TurnPage(bool toNext)
	{
		int target = Math.Clamp(_page + (toNext ? 1 : -1), FirstPageOf(_renderer), Math.Max(0, PageCount - 1));
		if (_renderer is null || target == _page)
		{
			return false;
		}

#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reading] surface page turned from={_page + 1} to={target + 1}"); // Slice 750 E1: a flow proves one swipe turned exactly one page
#endif
		ShowPage(target);
		PageSwiped?.Invoke(this, _page);
		return true;
	}
}

/// <summary>
/// The words of the open book's right page (Slice 403 item 2, mocks DI5, FI5, UI5), beside the picture: the page's sentences in Andika 24, centred in their page, the spoken one highlighted. The picture and
/// the controls are the page's own; this view only draws words. Text only is not drawn here: the reading surface draws that spread itself (<see cref="SpreadPages"/>).
/// The spans are built once per page (each with its tap) and a highlight change only recolours them, so a touch on a sentence is not cancelled when the next one starts.
/// </summary>
public sealed class OpenBookWords : Grid
{
	private static readonly bool NeedsDescription = DeviceInfo.Platform == DevicePlatform.WinUI;
	private readonly Label _label = NewLabel();
	private readonly ScrollView _scroll;
	private readonly List<Span> _spans = [];
	private ReadingContent? _content;
	private ReadingTheme? _theme;
	private (int First, int Last)? _range;
	private int _marked = -1;
	private int _lastMarked = -1;

	public OpenBookWords()
	{
		// Third pass (wave 2026-11-27): the words stay at the drawn 24 and a long page or a large font scale scrolls. The swipes sit on this container, not on the ScrollView: a recognizer on the ScrollView never fired on the Fold8 AVD (device run 2026-11-27, check 4 #1).
		_scroll = new ScrollView { Orientation = ScrollOrientation.Vertical, Padding = new Thickness(FoldLayout.OpenBookPageInset, 0), Content = _label };
		_label.HandlerChanged += (_, _) => FitLinePitch(); // a new native view starts with MAUI's spacing: the panel's is put on again (a known pitch at once)
		_panel = new Border { StrokeThickness = 0, BackgroundColor = Colors.Transparent, Content = _scroll };
		BackgroundColor = Colors.Transparent;
		GestureRecognizers.Add(BuildSwipe(SwipeDirection.Left));
		GestureRecognizers.Add(BuildSwipe(SwipeDirection.Right));
		Children.Add(_panel);
		// Slice 750 E3: the ScrollView eats a sideways swipe on the words, so the container's recognisers never hear it; the caption card's own way (Android touch watch, iOS pan) turns the page from the words.
		// Left is always next, as on the picture; the surface turns one page per swipe whichever of the two answers.
		CardScrolls.Platform.WatchSwipe(_panel, _scroll, turn => Swiped?.Invoke(this, turn == CaptionTurn.Next));
	}

	private readonly Border _panel;
	private bool _previewPanel;
	private double _wordSize = FoldLayout.OpenBookWordsSize;

	/// <summary>
	/// Slice 698 C4 (boards duo_Preview_fa and duo_Preview_en): in the free preview on two panes the words stand with no card behind them, at 22 with line height 1.9 (right-to-left text, right aligned) or 1.55, scrolling with the sentence being read.
	/// Off, they are the open book's own centred words at 24.
	/// </summary>
	public void SetPreviewPanel(bool on)
	{
		if (on == _previewPanel)
		{
			return;
		}

		_previewPanel = on;
		_pitchGeneration++; // a read chain started before this change exits
		_wordSize = on ? StoreLayout.DuoPreviewWords : FoldLayout.OpenBookWordsSize;
		_panel.StrokeShape = new RoundRectangle { CornerRadius = 0 };
		_panel.Padding = default;
		_panel.Margin = on ? new Thickness(StoreLayout.DuoPreviewPadX, 0) : default; // the right screen's 22 sides, as the title and the switch
		_panel.BackgroundColor = Colors.Transparent; // C4: the words have no card behind them
		_scroll.Padding = on ? default : new Thickness(FoldLayout.OpenBookPageInset, 0);
		_label.FontSize = _wordSize;
		_label.LineHeight = on ? DuoShopRules.PreviewLineHeight(_rightToLeft) : FoldLayout.OpenBookLineSpacing;
		RestoreNativeSpacing(); // off: the open book's own spacing, set natively too
		_label.HorizontalTextAlignment = on ? TextAlignment.Start : TextAlignment.Center;
		_label.MinimumHeightRequest = LabelMinimumHeight(Height); // the panel's padding changed with no size change, so the label's floor is worked out again here
		Rebuild(keepScroll: true); // a fold or unfold in the middle of a long page keeps the place; the marked sentence is scrolled back into view by ApplyMarks
	}

	/// <summary>A tap on a sentence of the words (review 2 #1): the same event the surface raises, so the page starts the read there.</summary>
	public event EventHandler<int>? SentenceTapped;

	/// <summary>A swipe on the words: true for left (the next page), false for right. The surface turns the page, as its own swipe does.</summary>
	public event EventHandler<bool>? Swiped;

	private SwipeGestureRecognizer BuildSwipe(SwipeDirection direction)
	{
		var swipe = new SwipeGestureRecognizer { Direction = direction };
		swipe.Swiped += (_, e) => Swiped?.Invoke(this, e.Direction == SwipeDirection.Left); // Swipe left turns to the next page for every book (Slice 96)
		return swipe;
	}

	private static Label NewLabel() => new() { VerticalTextAlignment = TextAlignment.Center, HorizontalTextAlignment = TextAlignment.Center, LineHeight = FoldLayout.OpenBookLineSpacing, FontSize = FoldLayout.OpenBookWordsSize };

	public void SetContent(ReadingContent content, ReadingTheme theme)
	{
		_content = content;
		_theme = theme;
		Rebuild();
	}

	public void SetTheme(ReadingTheme theme)
	{
		_theme = theme;
		_label.TextColor = theme.Ink; // review 2 #9: recolour only; a rebuild would drop the tap recognizers and scroll to the top
		ApplyMarks(); // colours every span
	}

	/// <summary>The page's sentence range (null for none) and the sentence marked (-1 for none; <paramref name="lastMarked"/> ends a recorded page's soft highlight). A new page rebuilds the spans; a new mark only recolours them.</summary>
	public void SetPage((int First, int Last)? range, int marked, int lastMarked)
	{
		bool newPage = range != _range;
		if (!newPage && marked == _marked && lastMarked == _lastMarked)
		{
			return;
		}

		_range = range;
		_marked = marked;
		_lastMarked = lastMarked;
		if (newPage)
		{
			Rebuild();
			return;
		}

		ApplyMarks();
	}

	/// <summary>The words as one string, for the Debug hook log.</summary>
	public string PlainText => _label.FormattedText?.ToString() ?? string.Empty;

	private void Rebuild(bool keepScroll = false)
	{
		_spans.Clear();
		if (!keepScroll)
		{
			Sirous.Reading.Application.BackgroundWork.Run(FallbackArea.Ui, () => _scroll.ScrollToAsync(0, 0, false), FallbackReason.TapFailed); // a page turn (or a new content or theme) starts at the top
		}

		if (_content is not { } content || _theme is not { } theme || _range is not { } range)
		{
			_label.FormattedText = null;
			return;
		}

		_label.FontFamily = content.Font;
		_label.TextColor = theme.Ink;
		_label.FlowDirection = content.RightToLeft ? FlowDirection.RightToLeft : FlowDirection.MatchParent; // a text element only (Decision 100): the words, never the layout
		SyncDirection(content.RightToLeft);
		var text = new FormattedString();
		for (int i = range.First; i <= range.Last && i < content.Sentences.Count; i++)
		{
			Span word = BuildSpan(content, theme, i, i < range.Last);
			_spans.Add(word);
			text.Spans.Add(word);
		}

		_label.FormattedText = text;
		ApplyMarks();
		FitLinePitch();
		if (NeedsDescription)
		{
			SemanticProperties.SetDescription(_label, PlainText); // Slice 205: a FormattedText label can have an empty UI Automation name on Windows; TalkBack and VoiceOver read the text itself
		}
	}

	protected override void OnSizeAllocated(double width, double height)
	{
		base.OnSizeAllocated(width, height);
		_label.MinimumHeightRequest = LabelMinimumHeight(height);
	}

	// A short page sits centred in the row; a long one or a large font scale grows past it and scrolls.
	private double LabelMinimumHeight(double height)
	{
		return Math.Max(0, height);
	}

	// Slice 648 F3 (D6): MAUI's LineHeight multiplies the font's own line height (Andika's is about 1.6 em), so 1.55 drew lines 52 dp apart. The board's lines are 21 x 1.55 = 32.55 apart: the font's own pitch is read once per font and size from
	// the platform's layout of this label (the multiplier it is drawn at divided out), cached, and the multiplier set to reach the board's pitch. A cached pitch is applied at once; with none, the first read comes after the label has a native layout
	// (a few tries, as PictureTextPages does), and nothing is read again for that font and size, so there is no loop.
	private static readonly Dictionary<string, double> NaturalPitch = [];

	private string PitchKey => $"{_label.FontFamily}:{_wordSize}:{(_rightToLeft ? "rtl" : "ltr")}";

	private bool _rightToLeft; // the shown words' direction (set by Rebuild), which picks the preview's line height: 1.9 right-to-left, 1.55 left-to-right

	// A new direction in the preview changes the line height (Farsi 1.9, English 1.55): the multiplier is worked out again for the new font and direction.
	private void SyncDirection(bool rightToLeft)
	{
		if (rightToLeft == _rightToLeft)
		{
			return;
		}

		_rightToLeft = rightToLeft;
		if (_previewPanel)
		{
			_pitchGeneration++;
			_label.LineHeight = DuoShopRules.PreviewLineHeight(rightToLeft);
		}
	}

	private void FitLinePitch()
	{
		if (!_previewPanel)
		{
			return;
		}

		if (NaturalPitch.TryGetValue(PitchKey, out double known))
		{
			SetPitchMultiplier(known);
			return;
		}

		QueuePitchRead();
	}

	private void SetPitchMultiplier(double naturalPitch)
	{
		ApplyMultiplier(StoreLayout.DuoLineHeightFor(naturalPitch, 1, _rightToLeft));
	}

	// Proven on the Fold8 emulator (log: "words pitch=50.29 ... fits=False" after Label.LineHeight went 1.55 to 1.003): a label holding FormattedText does not redraw when only Label.LineHeight changes, and a Span.LineHeight on top of the
	// TextView's own spacing acted on it twice (41.71). So the multiplier goes on Label.LineHeight and, at once, on the native view itself (Android TextView.SetLineSpacing, iOS paragraph style LineHeightMultiple); no span carries one.
	private bool _nativeSpacing;

	private void ApplyMultiplier(double multiplier)
	{
		if (Math.Abs(_label.LineHeight - multiplier) > 0.005)
		{
			_label.LineHeight = multiplier;
		}

		_nativeSpacing = true;
		TextLineSources.Platform.SetLineSpacing(_label, multiplier);
	}

	// The open book's own spacing comes back natively when the panel goes off, and a new native view (handler change) gets the panel's one again.
	private void RestoreNativeSpacing()
	{
		if (_nativeSpacing)
		{
			_nativeSpacing = _previewPanel;
			TextLineSources.Platform.SetLineSpacing(_label, _label.LineHeight);
		}
	}

	// Review 5 #1: a read chain carries its generation (and the multiplier it wrote) in its own closure. Every SetPreviewPanel change and every new chain bumps the generation, so an older chain exits on its own and never writes NaturalPitch;
	// a new chain is never dropped because an older one is pending.
	private int _pitchGeneration;

	private void QueuePitchRead()
	{
		int generation = ++_pitchGeneration;
		string key = PitchKey;
		_label.Dispatcher.DispatchDelayed(TimeSpan.Zero, () => CalibrateNative(key, generation));
	}

	// Review 4 #1: the native view may be drawn at another multiplier than Label.LineHeight (a fold in the middle of a page), so a known one is written natively first and read only on a later try, once the label has laid out again.
	private void CalibrateNative(string key, int generation)
	{
		if (!PitchChainLive(key, generation))
		{
			return;
		}

		double calibration = _label.LineHeight;
		_nativeSpacing = true;
		TextLineSources.Platform.SetLineSpacing(_label, calibration);
		QueuePitchRetry(key, generation, calibration, 1);
	}

	private bool PitchChainLive(string key, int generation) => generation == _pitchGeneration && _previewPanel && key == PitchKey;

	private void QueuePitchRetry(string key, int generation, double calibration, int attempt)
	{
		_label.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(PitchRetryMs), () => ReadPitch(key, generation, calibration, attempt));
	}

	private void ReadPitch(string key, int generation, double calibration, int attempt)
	{
		if (!PitchChainLive(key, generation))
		{
			return;
		}

		var read = _label.Width > 0 && calibration > 0 ? TextLineSources.Platform.Read(_label) : null;
		if (read is { Count: > 1 } && LinePitch(read) > 0)
		{
			double natural = LinePitch(read) / calibration; // the pitch at a multiplier of 1, from the multiplier written natively just before
			NaturalPitch[key] = natural;
			SetPitchMultiplier(natural);
			QueuePitchCheck(key, LinePitch(read), 0);
		}
		else if (attempt < PitchRetries)
		{
			QueuePitchRetry(key, generation, calibration, attempt + 1);
		}
	}

	// The distance from one line's top to the next, not Height / Count: Android does not scale the first line's top, so the average (34.73 at a multiplier of 1.003, 50.29 at 1.55) is not the pitch the eye sees (the font's 34.7 x 1.55 = 53.8).
	private static double LinePitch(TextLines read) => (read.Top(read.Count - 1) - read.Top(0)) / (read.Count - 1);

	// The drawn pitch is read again on the label's next layout: a few short retries until it differs from the old one (or the tries run out), then the marker is written once. No correction.
	private void QueuePitchCheck(string key, double oldPitch, int attempt)
	{
		_label.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(PitchRetryMs), () =>
		{
			if (!_previewPanel || key != PitchKey)
			{
				return;
			}

			double drawn = TextLineSources.Platform.Read(_label) is { Count: > 1 } read ? LinePitch(read) : 0;
			if (attempt < PitchRetries && (drawn <= 0 || Math.Abs(drawn - oldPitch) < 0.5))
			{
				QueuePitchCheck(key, oldPitch, attempt + 1);
				return;
			}

			bool fits = Math.Abs(drawn - StoreLayout.DuoPreviewPitchOf(_rightToLeft)) <= 1;
			PitchLog($"words pitch={drawn:0.##} multiplier={_label.LineHeight:0.###} {(fits ? "fits=True" : "fits=False")}");
		});
	}

	private static void PitchLog(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Preview] {line}"); // the store-fold flow's expect-log marker (RTST-TEST tag)
#endif
		Debug.WriteLine($"Dino Reader preview {line}");
	}

	private const int PitchRetries = 8;
	private const int PitchRetryMs = 80;

	// Slice 648 F3 (board DuoPreview) and Slice 444 B8 (mock DI5): in the preview's words panel and on the open book the sentences already read are #6f6884 (the night card's own muted colour at night), the one being read and the ones to come are ink.
	private static Color InkOf(ReadingTheme theme, SentenceMark mark) =>
		mark != SentenceMark.Read ? theme.Ink : theme.IsBedtime ? theme.ReadText : Color.FromArgb(StoreLayout.DuoPreviewReadInk);

	// Only the highlight changes while the page is read: the span (and its tap) stays, so a touch in progress survives the next sentence starting.
	private void ApplyMarks()
	{
		if (_theme is not { } theme || _range is not { } range)
		{
			return;
		}

		for (int i = 0; i < _spans.Count; i++)
		{
			SentenceMark mark = SentenceMarks.Of(range.First + i, _marked, _lastMarked);
			_spans[i].BackgroundColor = mark == SentenceMark.Current ? theme.TextHighlight : Colors.Transparent;
			_spans[i].TextColor = InkOf(theme, mark);
		}

		if (_previewPanel)
		{
			KeepNativeSpacing();
			ScrollMarkIntoView(range.First);
		}
	}

	// Review 4 #3 (iOS): a changed span makes MAUI rebuild the attributed text (its mapper runs on this thread, so the rebuild is done by now), which can drop the paragraph style set natively; once the pitch is known the multiplier goes on again.
	// A platform that already has the value does nothing (Android's TextView keeps it; iOS compares the paragraph style).
	private void KeepNativeSpacing()
	{
		if (_nativeSpacing && NaturalPitch.ContainsKey(PitchKey))
		{
			TextLineSources.Platform.SetLineSpacing(_label, _label.LineHeight);
		}
	}

	// Slice 648 F3 (D6): the words panel scrolls with the sentence being read. A label has no position for a span, so the place is estimated from the characters before the marked sentence; nothing moves while it is already in view.
	private void ScrollMarkIntoView(int firstSentence)
	{
		int index = SentenceMarks.FirstMarkedFrom(firstSentence, _marked, _lastMarked) - firstSentence ?? -1;
		double viewport = _scroll.Height;
		double total = _label.Height;
		if (index < 0 || index >= _spans.Count || viewport <= 0 || total <= viewport)
		{
			return;
		}

		int before = _spans.Take(index).Sum(s => s.Text?.Length ?? 0);
		int all = Math.Max(1, _spans.Sum(s => s.Text?.Length ?? 0));
		double y = total * before / all;
		if (y >= _scroll.ScrollY && y <= _scroll.ScrollY + (viewport * 0.6))
		{
			return;
		}

		var target = Math.Max(0, y - (viewport * 0.25));
		Sirous.Reading.Application.BackgroundWork.Run(FallbackArea.Ui, () => _scroll.ScrollToAsync(0, target, true), FallbackReason.TapFailed);
	}

	private TapGestureRecognizer BuildSentenceTap(int sentence)
	{
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => SentenceTapped?.Invoke(this, sentence); // no-tap-count: ReadingPage.OnSentenceTapped counts it
		return tap;
	}

	private Span BuildSpan(ReadingContent content, ReadingTheme theme, int sentence, bool spaceAfter)
	{
		SentenceSpan span = content.Sentences[sentence];
		string piece = content.Text.Substring(span.Start, Math.Min(span.Length, content.Text.Length - span.Start));
		var word = new Span { Text = piece + (spaceAfter ? " " : string.Empty), TextColor = theme.Ink, BackgroundColor = Colors.Transparent, FontFamily = content.Font, FontSize = _wordSize };
		word.GestureRecognizers.Add(BuildSentenceTap(sentence));
		return word;
	}
}
