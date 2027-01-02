using System.Diagnostics;
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;
using DinoReader.Resources.Strings;

namespace DinoReader;

// Slice 552: the reading page's layout shapes, header, transport and chip placement, moved out of ReadingPage.xaml.cs.
public partial class ReadingPage
{
	// The four shapes of the reading screen (Slice 98, Slice 174, mock Batch 37 frames 91-93): upright, picture only held sideways (the controls under the
	// right half), picture + text held sideways (picture 40% left with the controls floating over its bottom, text 60% on the right at full height, the
	// back button and view switch floating over the picture's corner) and text held sideways (a slim top row, the card, the controls below).
	protected override void OnSizeAllocated(double width, double height)
	{
		base.OnSizeAllocated(width, height);
		ApplyReadingSize(width, height);
	}

	// The layout for the page's size; also asked when the preview's rail goes (the reading screen then takes the page's whole width).
	private void ApplyReadingSize(double width, double height)
	{
		width = ReadingWidthOf(width);
		(width, height) = WindowShapeSeam.Effective(DesktopTips.IsWindows, width, height); // Slice 235 part C: the Windows window picks its shape through the seam, phones and tablets pass through
		_layoutSize = new Size(width, height);
		ApplyOpenBook();
		UpdateHeaderLayout(width, height);
		FitOverlayTransport();
	}

	// Slice 648 F1: beside the Windows preview's rail the reading screen is the page less the rail; every layout rule asks that width (the page's own Width is the frame's).
	private double ReadingWidthOf(double pageWidth) => !PreviewRailShown ? pageWidth : Math.Max(0, pageWidth - CornerLayout.WindowsCornerRail);

	// The free preview's picture and words stand side by side on Windows from a content column of 600 (W8), only where the picture-and-words layout is the sideways one; otherwise, the phone's preview.
	private bool _splitApplied; // the split preview was last applied on or off (a resize across 600 re-applies the transport layout)

	private bool PreviewSplit => PreviewSplitAt(_layoutSize.Width, _layoutSize.Height);

	// Slice 648 F3 (D6, D7): the free preview on an unfolded fold-out phone's two panes (the open book): picture left, header, words panel and controls right, the end choices replacing the right pane.
	private bool PreviewDuo => _preview is not null && _book is not null && !OnFrontCoverPage && StoreLayout.PreviewIsTwoPane(_layoutSize.Width, _layoutSize.Height, FoldState.Screen); // Slice 814: the front cover is one picture across both panes

	private static readonly Thickness DuoHeaderPadding = new(StoreLayout.DuoPreviewPadX, 0, StoreLayout.DuoPreviewPadX, 4); // Slice 698 C4: the title and the chip on a 64 high row, sides 22

	private bool PreviewSplitAt(double contentWidth, double contentHeight) =>
		PreviewRailShown && ReadingLayoutRules.PreviewSplitFor(contentWidth, contentHeight, windows: true, PictureTextBook.IsPictureTextBook(_shownPages));

	private ReadingLayout LayoutFor(double width, double height) => LayoutFor(width, height, Surface.Mode);

	private ReadingLayout LayoutFor(double width, double height, ReadingMode mode)
	{
		(width, height) = WindowShapeSeam.Effective(DesktopTips.IsWindows, width, height); // the same size the page was allocated, whichever caller asks
		if (_book is not null)
		{
			return ReadingLayout.Upright; // Slice 403: an open book's right page is the upright phone layout; the left page is the picture
		}

		// Slice 648 F2: only the free preview on a tablet; a normal book's reading page keeps ReadingLayoutRules.For.
		// The Windows split preview always shows picture and words together, whatever the saved mode (the saved mode itself stays as it is).
		return _preview is not null
			? ReadingLayoutRules.ForPreview(width, height, PreviewSplitAt(width, height) ? ReadingMode.PictureAndText : mode, PictureTextBook.IsPictureTextBook(_shownPages), PreviewTabletWords(width, height))
			: ReadingLayoutRules.For(width, height, mode, PictureTextBook.IsPictureTextBook(_shownPages));
	}

	private bool PreviewTabletWords(double width, double height) =>
		_preview is not null && ReadingLayoutRules.PreviewTabletWords(width, height, DesktopTips.IsWindows, FoldState.Screen);

	private void UpdateHeaderLayout(double width, double height)
	{
		(width, height) = WindowShapeSeam.Effective(DesktopTips.IsWindows, width, height);
		ReadingLayout kind = LayoutFor(width, height);
		bool rail = kind is not (ReadingLayout.Upright or ReadingLayout.Stacked) && LandscapeLayout.ReadingControls(height) == ControlsPlacement.Rail;
		DeviceSize size = LandscapeLayout.SizeOf(width, height); // the surface margins depend on the size class too (a window resized across 600 dp)
		bool split = PreviewSplit;
		if (kind != _layoutKind || rail != _railApplied || size != _sizeApplied || split != _splitApplied)
		{
			_layoutKind = kind;
			_railApplied = rail;
			_sizeApplied = size;
			_splitApplied = split;
			Root.SizeChanged -= OnRootSizeChanged;
			Root.SizeChanged += OnRootSizeChanged;
			Header.SizeChanged -= OnRootSizeChanged; // Slice 810: the chip or the language control changing size works the card's room out again (it never depends on the card, so no loop)
			Header.SizeChanged += OnRootSizeChanged;
			ApplyHeaderLayout();
			ApplyTransportLayout();
			RenderChrome();
		}
	}

	private void OnRootSizeChanged(object? sender, EventArgs e) => FitOverlayTransport();

	private bool Stacked => _layoutKind == ReadingLayout.Stacked;

	// Held sideways: the three landscape shapes (Slice 234 added Stacked, a tablet held upright, which is neither upright-phone nor sideways).
	private bool Sideways => _layoutKind is not (ReadingLayout.Upright or ReadingLayout.Stacked);

	// Slice 232 (mock Batch 44): the back button, view switch and flag are a chip over the picture (or in the card's corner), in every sideways view; Slice 234: and in the stacked view (frames 134, 135).
	private bool FloatingHeader => (Sideways || Stacked || BookCover) && !PreviewSplit; // the Windows split preview has the board's single header row, not a chip over the picture

	private bool BookCover => _book is not null && OnFrontCoverPage; // Slice 814: an open book's front cover, the chip in its card's corner

	// Under 480 dp tall (a phone held sideways) the controls stand in a rail at the right; taller (a tablet) they are a row under the text.
	private bool ControlsInRail => _railApplied;

	// Where the controls and the page card go: the surface takes the whole page (less the rail), with the chip floating over its corner.
	private void ApplyTransportLayout()
	{
		bool rail = _railApplied;
		Surface.SetPreviewWords(PreviewTabletWords(_layoutSize.Width, _layoutSize.Height));
		Surface.SetPreviewSplit(PreviewSplit);
		Surface.SetControls(Sideways,rail ? ControlsPlacement.Rail : ControlsPlacement.Row, Stacked);
		Root.ColumnDefinitions = rail ? [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)] : [];
		Grid.SetColumnSpan(Header, 1);
		Grid.SetColumnSpan(SurfaceHost, 1);
		Grid.SetRow(SurfaceHost, FloatingHeader ? 0 : 1);
		Grid.SetRowSpan(SurfaceHost, !FloatingHeader ? 1 : 2); // sideways or stacked: over the floating header's row too, but above the status line and the dots (rows 2 and 3)
		Grid.SetRow(Transport, rail ? 0 : 4);
		Grid.SetRowSpan(Transport, rail ? 5 : 1);
		Grid.SetColumn(Transport, rail ? 1 : 0);
		Transport.Compact = rail;
		Transport.Rail = rail;
		SurfaceHost.Margin = SurfaceHostMargin();
		(double size, double topInset) = TextStyleOf(_layoutKind, Surface.Mode);
		Surface.SetTextStyle(size, topInset);
		Transport.Wide = Stacked;
		_bookArranged = null;
		ArrangeOpenBook();
		FitOverlayTransport();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Landscape] reading controls={(rail ? "rail" : FloatingHeader ? "row" : "upright")} layout={_layoutKind}");
#endif
	}

	private Thickness SurfaceHostMargin()
	{
		if (PreviewSplit)
		{
			return new Thickness(StoreLayout.PreviewSplitSide, SurfaceMargin.Top, StoreLayout.PreviewSplitSide, SurfaceMargin.Bottom);
		}

		if (PreviewDuo && !OnBackCoverPage)
		{
			return default; // Slice 648 F3 (DuoPreview): the picture fills the whole left pane, edge to edge
		}

		if (BookCover)
		{
			return SurfaceMargin; // Slice 814: the same card edges as the book's other pages
		}

		ReadingLayoutRules.SurfaceInsets inset = Stacked ? ReadingLayoutRules.StackedSurface : SideInsets();
		return !FloatingHeader ? SurfaceMargin : new Thickness(inset.Left, inset.Top, inset.Right, inset.Bottom);
	}

	// Text only on the open book is the surface's two-page spread, drawn in the words' own type (Andika 24) with no top inset (the header sits above both pages).
	private (double Size, double TopInset) TextStyleOf(ReadingLayout kind, ReadingMode mode)
	{
		if (_book is not null && FoldLayout.ViewOf(mode) == OpenBookView.WordsAcross)
		{
			return (FoldLayout.OpenBookWordsSize, 0);
		}

		(double size, double topInset) = TextStyleFor(kind, mode);
		if (kind == ReadingLayout.TextRow && PreviewControlShown())
		{
			topInset = Math.Max(topInset, PreviewSwitchInset + PreviewControlHeightFallback + ReadingLayoutRules.CardRoomGap); // Slice 810: the text-only preview's switch keeps the first line clear too
		}

		return PreviewTabletWords(_layoutSize.Width, _layoutSize.Height) ? (ReadingLayoutRules.PreviewWordsSize, topInset) : (size, topInset); // Slice 648 F2: the preview's text mode is 24 px too
	}

	// The text size and the room above the first line for a layout in a mode: text held sideways 26 (mock 93), text stacked 36 (mock 135, room for the chip), else the phone's size.
	private static (double Size, double TopInset) TextStyleFor(ReadingLayout kind, ReadingMode mode) => kind switch
	{
		ReadingLayout.TextRow => (SidewaysTextSize, SidewaysTextTopInset),
		ReadingLayout.Stacked when mode == ReadingMode.Text => (ReadingLayoutRules.StackedTextSizeFor(mode), ReadingLayoutRules.StackedTextOnlyTopInset),
		_ => (ReadingMetrics.FontSize, 0),
	};

	// Held sideways on a tablet the row sits under the text card, not under the picture; the rail keeps the screen's right inset.
	private void FitOverlayTransport()
	{
		double cardLeft = Sideways ? HeldTextCardLeft() : 0;
		ApplySideTitle(cardLeft);
		PlaceWanderPill(cardLeft);
		if (ControlsInRail)
		{
			Transport.Margin = RailMargin;
			return;
		}

		bool underText = Sideways && _layoutKind == ReadingLayout.PictureOverlay && !PreviewSplit; // the split preview's controls stand centred under both the picture and the words (WinPreview)
		Thickness margin = underText ? new Thickness(SideInsets().Left + cardLeft, 0, 0, 0) : default;
		if (Transport.Margin != margin)
		{
			Transport.Margin = margin;
		}
	}

	// Slice 794: with the text card beside the picture the "Reading page N" pill sits over the picture (ReadingLayoutRules.PagePillFor), else at the top centre. The picture's pane is at the left in every language (PictureTextPages never mirrors its columns).
	private void PlaceWanderPill(double cardLeft)
	{
		Size surface = Surface.LaidOutFor;
		double pictureWidth = _layoutKind != ReadingLayout.PictureOverlay ? 0
			: PreviewSplit ? (HeldPicture() is null ? 0 : StoreLayout.PreviewPictureWidth(surface.Width))
			: cardLeft - LandscapeLayout.SidewaysGap;
		double aspect = pictureWidth > 0 && !PreviewSplit ? _heldAspect.Aspect : 0; // HeldTextCardLeft has just read the held picture; the split preview's picture fills its pane
		ReadingLayoutRules.PagePillPlace place = ReadingLayoutRules.PagePillFor(surface.Width, surface.Height, pictureWidth, aspect);
		var margin = new Thickness(0, place.Top, place.Right, place.Bottom);
		if (WanderPill.Margin == margin)
		{
			return;
		}

		WanderPill.VerticalOptions = place.OverPicture ? LayoutOptions.End : LayoutOptions.Start;
		WanderPill.Margin = margin;
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Landscape] reading page pill={(place.OverPicture ? "picture" : "top")} right={place.Right:0} bottom={place.Bottom:0}");
#endif
	}

	// The size of the last layout pass (the one UpdateHeaderLayout used), so the insets never read a Width/Height that moved on since.
	private Size _layoutSize;

	private ReadingLayoutRules.SurfaceInsets SideInsets() =>
		ReadingLayoutRules.SidewaysSurface(_layoutSize.Width, _layoutSize.Height, ControlsInRail ? ControlsPlacement.Rail : ControlsPlacement.Row);

	// Mock frame 127: on a tablet (controls a row) the book title stands above the text card, in the column beside the picture; PictureTextPages lowers the card by the same title block.
	private void ApplySideTitle(double cardLeft)
	{
		ControlsPlacement controls = ControlsInRail ? ControlsPlacement.Rail : ControlsPlacement.Row;
		bool drawsCard = Surface.FirstSentenceOnPage(Surface.CurrentPage) >= 0;
		bool hasTitle = !string.IsNullOrWhiteSpace(SideTitle.Text);
		bool show = ReadingLayoutRules.ShowsTabletTitle(_layoutKind, controls, cardLeft > 0, drawsCard, hasTitle);
		SideTitle.TextColor = _theme.Ink;
		SideTitle.Margin = new Thickness(cardLeft, 0, 0, 0);
		if (SideTitle.IsVisible != show)
		{
			SideTitle.IsVisible = show;
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Landscape] reading tablet title={(show ? "shown" : "hidden")}");
#endif
		}

		ApplyHeading();
		double lowering = CardTopFor(show);
		Surface.SetCardTop(lowering + ButtonRoom(cardLeft, lowering)); // the one value: it and the title's visibility come from the same `show`
	}

	// Slice 810: the room the chip and the preview's language control need above the first line, outside the scrolled words (the card's margin), from the one Core rule.
	private double ButtonRoom(double cardLeft, double lowering)
	{
		if (!Sideways || !FloatingHeader || Surface.LaidOutFor.Height <= 0)
		{
			return 0;
		}

		if (_layoutKind == ReadingLayout.TextRow)
		{
			return 0; // the text-only view takes no card margin (TextPages); its room is the top inset from TextStyleOf
		}

		double chipLeft = Header.Margin.Left - SurfaceHost.Margin.Left;
		double chipRight = Header.Width <= 0 ? 0 : chipLeft + Header.Width;
		double chipBottom = Header.Margin.Top - SurfaceHost.Margin.Top + Math.Max(BackChipSize, HeaderControls.Height);
		View? shown = PreviewControlView();
		bool control = shown is not null;
		double controlHeight = shown is { Height: > 0 } ? shown.Height : PreviewControlHeightFallback;
		double alreadyClear = lowering;
		var input = new ReadingLayoutRules.CardRoomInput(chipRight, chipBottom, cardLeft, control, controlHeight, PreviewSwitchInset, alreadyClear, Surface.LaidOutFor.Height);
		double room = ReadingLayoutRules.CardRoomFor(input);
#if DEBUG
		if (Math.Abs(room - _lastButtonRoom) > 0.5)
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Landscape] reading card room chipRight={chipRight:0} cardLeft={cardLeft:0} controlBottom={(control ? PreviewSwitchInset + controlHeight : 0):0} room={room:0}");
		}

		_lastButtonRoom = room;
#endif
		return room;
	}

	// The language control standing on the single-column preview's surface (the drawn two-way switch or the flag button), else null; the two-pane preview's switch is in the header row and covers nothing.
	private View? PreviewControlView()
	{
		if (_preview is null || PreviewSplit || PreviewDuo)
		{
			return null;
		}

		return _previewTwoWay is { IsVisible: true } ? _previewTwoWay : _languageOnPicture && _languageButton.IsVisible ? _languageButton : null;
	}

	private bool PreviewControlShown() => PreviewControlView() is not null;

	private const double PreviewControlHeightFallback = 44; // the two-way switch (36 + padding 4 + 4) and the flag button, before they have a size
#if DEBUG
	private double _lastButtonRoom;
#endif

	// The title is one line with a tail ellipsis whose height follows the font (system font scale); the card is lowered by that same measured line.
	private double CardTopFor(bool titleShown)
	{
		double measured = titleShown ? SideTitle.Measure(Math.Max(1, SurfaceHost.Width - SideTitle.Margin.Left), double.PositiveInfinity).Height : 0;
		return ReadingLayoutRules.CardTop(titleShown, ReadingLayoutRules.TitleLine(measured));
	}

	// The text card's left edge on the page held, worked out here (outside any measure pass) by the same LandscapeLayout function the page's own columns use,
	// from the held page's own picture and the surface's size.
	private double HeldTextCardLeft()
	{
		int page = Surface.CurrentPage;
		if (PreviewSplit)
		{
			return 0; // the split preview draws its own 3 to 2 panes, not the picture's width
		}

		if (_story is not { } story || page < 0 || page >= _shownPages.Count || Surface.LaidOutFor.Width <= 0 || Surface.LaidOutFor.Height <= 0)
		{
			return 0;
		}

		StoryPage held = _shownPages[page];
		double? aspect = HeldPicture() is { } image ? AspectOf(image) : null;
		bool pictureOnly = PictureTextPages.IsPictureOnly(Surface.DrawnMode == ReadingMode.PictureAndText, story.TextInPictures, held);
		return LandscapeLayout.TextCardLeft(Surface.LaidOutFor.Width, Surface.LaidOutFor.Height, aspect, pictureOnly);
	}

	// The held page's picture file, or null when the page (or its file) has none.
	private string? HeldPicture()
	{
		int page = Surface.CurrentPage;
		return _story is { } story && page >= 0 && page < _shownPages.Count && _shownPages[page].ImageFile is { } file ? _library.TryResolveFile(story.Id, file) : null;
	}

	// One file read per picture: resize, rotation and swipes ask again for the same held page, so the last answer is kept by path.
	private (string Path, double Aspect) _heldAspect;

	private double AspectOf(string image)
	{
		if (_heldAspect.Path == image)
		{
			return _heldAspect.Aspect;
		}

		double aspect = PageImageSize.Read(image) is { Height: > 0 } size ? size.Width / size.Height : 0;
		_heldAspect = (image, aspect);
		return aspect;
	}

	private void ApplyHeaderLayout()
	{
		bool floating = FloatingHeader;
		bool duo = PreviewDuo; // Slice 648 F3 (DuoPreview): the same single header row on the right pane, padding 12 14 4 8
		bool split = PreviewSplit || duo;
		bool compact = split; // the board's preview header: back arrow 44, the title 18 px filling the row, the pill at the right (padding 12/24/4/8)
		bool noTitle = FloatingHeader;
		Header.Padding = PreviewSplit ? PreviewHeaderPadding : duo ? DuoHeaderPadding : DefaultHeaderPadding;
		HeaderControls.IsVisible = !split;
		PlaceDuoClose(duo);
		PlacePreviewTrailing(split);
		PlacePreviewLanguage(split);

		Grid.SetRow(TitleLabel, compact ? 0 : 2);
		Grid.SetColumn(TitleLabel, compact ? 1 : 0);
		Grid.SetColumnSpan(TitleLabel, compact ? 1 : 3);
		TitleLabel.IsVisible = !noTitle;
		TitleLabel.FontSize = split ? PreviewHeaderTitleSize : compact ? CompactTitleSize : FullTitleSize;
		ApplyPreviewTitleFont();
		TitleLabel.MaxLines = compact ? 1 : -1;
		TitleLabel.LineBreakMode = compact ? LineBreakMode.TailTruncation : LineBreakMode.WordWrap;
		TitleLabel.VerticalOptions = compact ? LayoutOptions.Center : LayoutOptions.Fill;
		// The title shares row 0 when compact (and is gone when floating), so the second row and the gap before it must not take any height.
		bool lineShown = PlaylistMode is not null; // Slice 598: the playlist line takes row 1 over the title and stays in the picture-only view (mock Between)
		Header.RowDefinitions[1].Height = lineShown || DuoSwitchRow ? GridLength.Auto : new GridLength(0);
		Header.RowDefinitions[2].Height = compact || noTitle ? new GridLength(0) : GridLength.Auto;
		Header.RowSpacing = compact || noTitle ? 0 : FullHeaderRowSpacing;
		PlaylistLine.IsVisible = lineShown;
		Header.HorizontalOptions = floating ? LayoutOptions.Start : LayoutOptions.Fill;
		Header.VerticalOptions = floating ? LayoutOptions.Start : LayoutOptions.Fill;
		Header.Margin = HeaderMargin();
		ApplyHeading();
		ApplyBackChip();
	}

	// Slice 698 C4 (boards duo_Preview_*): the close button is a 44 round white button on the picture at (12, 12) in the left pane, not the header's first column; leaving the two panes puts it back first in the header.
	private void PlaceDuoClose(bool duo)
	{
		if (duo)
		{
			Root.MoveInto(BackButton);
			Grid.SetRow(BackButton, 0);
			Grid.SetRowSpan(BackButton, Math.Max(1, Root.RowDefinitions.Count));
			Grid.SetColumn(BackButton, 0);
			Grid.SetColumnSpan(BackButton, 1);
			BackButton.HorizontalOptions = LayoutOptions.Start;
			BackButton.VerticalOptions = LayoutOptions.Start;
			BackButton.Margin = new Thickness(StoreLayout.DuoPreviewCloseInset, StoreLayout.DuoPreviewCloseInset, 0, 0);
			BackButton.ZIndex = 60;
		}
		else if (BackButton.Parent == Root)
		{
			Header.MoveInto(BackButton, 0);
			Grid.SetRow(BackButton, 0);
			Grid.SetRowSpan(BackButton, 1);
			Grid.SetColumn(BackButton, 0);
			BackButton.HorizontalOptions = LayoutOptions.Fill;
			BackButton.VerticalOptions = LayoutOptions.Fill;
			BackButton.Margin = default;
			BackButton.ZIndex = 0;
		}
	}

	private const double PreviewTrailingSpacing = 8; // the same gap as HeaderControls

	private HorizontalStackLayout? _previewTrailing;

	// Slice 648 F1/F3 + 693 B3: the split and two-pane previews hide the other header controls but keep the story-language button, left of the "Free preview" chip at the right of the single header row. Leaving split puts both back (button first in HeaderControls, chip in column 1).
	private void PlacePreviewTrailing(bool split)
	{
		if (_previewChip is null)
		{
			return;
		}

		if (!split)
		{
			RestorePreviewTrailing();
			return;
		}

		_previewTrailing ??= new HorizontalStackLayout { Spacing = PreviewTrailingSpacing, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.End };
		if (_previewTrailing.Parent is null)
		{
			Grid.SetColumn(_previewTrailing, 2);
			Header.Children.Add(_previewTrailing);
		}

		_previewTrailing.MoveInto(_languageButton, 0);
		_previewTrailing.MoveInto(_previewChip, 1);
		_previewChip.HorizontalOptions = LayoutOptions.End;
	}

	private PreviewLanguageSwitch? _previewTwoWay;
	private bool _languageOnPicture; // the preview's flag button sits on the picture (three or more languages)
	private const double PreviewSwitchInset = 10;

	// Slice 698 B4 (boards 6 and 7): on the single-column preview the language choice sits on the picture, top-right (10, 10): the two-way switch with two languages, the flag button and its list with three or more. The split and two-pane
	// previews keep the flag button in the header row (Duo's drawn switch is part C). With one language there is nothing to place.
	private void PlacePreviewLanguage(bool split)
	{
		if (_preview is null)
		{
			return;
		}

		bool duo = PreviewDuo; // Slice 698 C4: the two-pane preview draws its switch under the title in the right pane; with three or more languages the flag button stays in the header row
		PreviewSwitchKind kind = split && !duo ? PreviewSwitchKind.None : LanguagePick.PreviewSwitchOf(_readable.Count);
		ShowPreviewTwoWay(kind == PreviewSwitchKind.TwoWay, duo);
		_languageOnPicture = kind == PreviewSwitchKind.Menu && !split;
		// Off the picture the margin is reset wherever the button is: leaving an open book's front cover, PlacePreviewTrailing has already taken it from the picture.
		if (_languageOnPicture)
		{
			SurfaceHost.MoveInto(_languageButton);
			_languageButton.VerticalOptions = LayoutOptions.Start;
			_languageButton.HorizontalOptions = LayoutOptions.End;
			_languageButton.Margin = new Thickness(0, PreviewSwitchInset, PreviewSwitchInset, 0);
		}
		else
		{
			if (_languageButton.Parent == SurfaceHost)
			{
				HeaderControls.MoveInto(_languageButton, 0);
			}

			_languageButton.Margin = new Thickness(0);
			_languageButton.VerticalOptions = LayoutOptions.Center;
		}

		_languageButton.IsVisible = _readable.Count >= LanguagePick.MinimumChoices && kind != PreviewSwitchKind.TwoWay;
		ApplyLanguageChrome();
	}

	private void ShowPreviewTwoWay(bool show, bool duo)
	{
		if (_previewTwoWay is { } old && old.Duo != duo)
		{
			(old.Parent as Layout)?.Children.Remove(old); // a fold or unfold: the switch is drawn again in the other shape
			_previewTwoWay = null;
		}

		if (show && _previewTwoWay is null)
		{
			_previewTwoWay = new PreviewLanguageSwitch(_readable, OnPreviewSwitchPickedAsync, duo);
			if (duo)
			{
				Grid.SetRow(_previewTwoWay, 1);
				Grid.SetColumn(_previewTwoWay, 1);
				Grid.SetColumnSpan(_previewTwoWay, 2);
				_previewTwoWay.Margin = new Thickness(0, 0, 0, 8);
				Header.Children.Add(_previewTwoWay);
			}
			else
			{
				_previewTwoWay.Margin = new Thickness(0, PreviewSwitchInset, PreviewSwitchInset, 0);
				_previewTwoWay.ZIndex = 3;
				SurfaceHost.Children.Add(_previewTwoWay);
			}
		}

		if (_previewTwoWay is not null)
		{
			_previewTwoWay.IsVisible = show;
			_previewTwoWay.Select(_session.ReadingLanguage);
		}

		DuoSwitchRow = show && duo;
	}

	/// <summary>True while the two-pane preview's drawn switch takes the header's second row (under the title).</summary>
	private bool DuoSwitchRow { get; set; }

	private void RestorePreviewTrailing()
	{
		if (_previewTrailing?.Parent is null || _previewChip is null)
		{
			return;
		}

		HeaderControls.MoveInto(_languageButton, 0);
		Grid.SetColumn(_previewChip, 1);
		_previewChip.HorizontalOptions = LayoutOptions.Start;
		Header.MoveInto(_previewChip);
		Header.Children.Remove(_previewTrailing);
	}

	// Slice 698 B4 (boards 6, 7; 648 F3 on two panes): the free preview's header title is 18 in the face of its own script, Vazirmatn ExtraBold for Farsi, Fredoka SemiBold for English (the XAML's Bold attribute draws Fredoka as the regular weight and only thickens
	// Vazirmatn on Android, so the weight is in the font file: DinoFonts.ApplyBold, Slice 750 S). A shelf book keeps the XAML's family and Bold.
	private void ApplyPreviewTitleFont()
	{
		if (_preview is null)
		{
			return;
		}

		TitleLabel.FontSize = PreviewHeaderTitleSize;
		TitleLabel.FontFamily = DinoFonts.ForText(TitleLabel.Text, DinoFonts.Ui);
		DinoFonts.ApplyBold(TitleLabel);
	}

	// The chip's place: stacked, 12 dp in from the top left of the picture panel or the text card (frames 134, 135); text held sideways, the card's corner; sideways with a picture, the picture's corner.
	private Thickness HeaderMargin()
	{
		if (PreviewSplit)
		{
			return default;
		}

		if (Stacked)
		{
			ReadingLayoutRules.SurfaceInsets chip = ReadingLayoutRules.StackedChip;
			return new Thickness(chip.Left, chip.Top, 0, 0);
		}

		if (BookCover)
		{
			const double inset = ReadingLayoutRules.StackedChipInset; // Slice 814: the chip this far in from the cover card's top start corner, the header's own padding counted
			return new Thickness(SurfaceMargin.Left + inset - DefaultHeaderPadding.Left, SurfaceMargin.Top + inset - DefaultHeaderPadding.Top, 0, 0);
		}

		return _layoutKind == ReadingLayout.TextRow ? CardHeaderMargin : Sideways ? new Thickness(SideInsets().Left, ReadingLayoutRules.SidewaysTop, 0, 0) : default;
	}

	// The level-1 heading sits on whichever title label is visible (the header's, else the tablet's), so a screen reader hears which book this is. The Header grid carries no description or heading: on iOS that would make it one element hiding Back and the view switch (Slice 441).
	private void ApplyHeading()
	{
		HeadingLabel chosen = ReadingLayoutRules.HeadingLabelFor(TitleLabel.IsVisible, SideTitle.IsVisible);
		SemanticProperties.SetHeadingLevel(TitleLabel, chosen == HeadingLabel.Title ? SemanticHeadingLevel.Level1 : SemanticHeadingLevel.None);
		SemanticProperties.SetHeadingLevel(SideTitle, chosen == HeadingLabel.Side ? SemanticHeadingLevel.Level1 : SemanticHeadingLevel.None);
		if (_headingLabel == chosen)
		{
			return;
		}

		_headingLabel = chosen;
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reading] header heading={chosen.ToString().ToLowerInvariant()}");
#endif
	}

	// Floating over the picture or in the card's corner the back button is a 44 px white circle (mock 92), and the view switch sits on the same chip, so both read on any picture.
	private void ApplyBackChip()
	{
		Modes.OnPicture = FloatingHeader;
		BackButton.BackgroundColor = PreviewDuo ? Colors.White.WithAlpha(0.94f) : FloatingHeader ? _theme.TextCard.WithAlpha(ChipAlpha) : Colors.Transparent;
		BackButton.StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = BackChipSize / 2 };
		BackButton.Shadow = FloatingHeader ? new Shadow { Brush = Brush.Black, Opacity = 0.18f, Radius = 6, Offset = new Point(0, 2) } : null!;
		ApplyLanguageChrome();
	}
}
