using System.Diagnostics;
using System.Globalization;
using DinoReader.Core;
using DinoReader.Resources.Strings;

namespace DinoReader;

/// <summary>
/// The grown-up gate: a bottom sheet, or from 600 wide a centred card (a short card under 540 high). Step 1: press and hold the lock for 1 second (a "Continue" button
/// when a screen reader or switch control is on). Step 2 (Slice 774 part B, Slice 803): an addition shown in digits, answered on a number pad or a keyboard; a wrong answer says so and
/// asks another one. <see cref="Result"/> completes true on a right answer and false on any way out.
/// </summary>
public partial class GatePage : ContentPage, IDinoKeyTarget
{
	// Slice 363, mock Missing States G1-G3: the card's sizes. Upright (G1, G2) padding 28 36 26; short (G3) padding 20 28 18.
	private const int CardUprightRows = 4;
	private const int ShortBodyRows = 4;
	private const double CardRingSize = 150;
	private const double CardShortRing = 110;
	private const double CardUprightEyebrow = 14;
	private const double CardShortEyebrow = 13;
	private const double CardEyebrowTracking = 0.6;
	private const double CardUprightTitle = 28;
	private const double CardShortTitle = 24;
	private const double CardHintLineHeight = 1.45;
	private static readonly Color BarIdle = Color.FromArgb("#e6e0d4");
	private static readonly Thickness CardUprightPadding = new(GateLayout.CardSidePadding, 28, GateLayout.CardSidePadding, 26);
	private static readonly Thickness CardShortPadding = new(GateLayout.ShortCardSidePadding, 20, GateLayout.ShortCardSidePadding, 18);
	private static readonly Color CardScrim = Color.FromRgba(43, 37, 64, 158); // rgba(43,37,64,.62)

	// Slice 774 part B (mock Question 4b): the number pad's white keys with their flat edge; OK is grey until a digit is typed.
	private const int KeyRadius = 16;
	private const string KeyIdPrefix = "GateKey"; // GateKey0 to GateKey9
	private const string DeleteKeyId = "GateKeyDelete";
	private const string OkKeyId = "GateKeyOk";
	private static readonly Color KeyEdge = Color.FromArgb("#e6e0d4");
	private const string BackspaceKey = GateKeypad.BackspaceKey;
	private const string OkKey = GateKeypad.OkKey;
	private static readonly string[] PadKeys = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "0", BackspaceKey, OkKey];
	private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(33);
	private static readonly TimeSpan ReadOutDelay = TimeSpan.FromMilliseconds(400); // after the screen reader's own words for the button that was pressed or went away

	private readonly GateCounts _counts;
	private readonly GateChallenge _challenge = new();
	private readonly HoldTracker _hold = new(HoldTracker.GateHold);
	private readonly HoldRingDrawable _ring = new();
	private readonly CardRingDrawable _cardRing = new();
	private readonly Stopwatch _clock = new();
	private readonly TaskCompletionSource<bool> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
	private readonly IDispatcherTimer _timer;
	private string _answer = string.Empty; // always in 0-9, whatever digits the pad and the field show
	private bool _closing;
	private bool _keyHolding; // Slice 235 part B: the hold was started by the Space bar, so only letting go of it ends it
	private Size _windowSize;
	private GateShape? _shape;
	private bool _questionStep;
	private bool _screenReaderOn;
	private int _cardColumns = GateLayout.PadColumns;
	private double _cardGap = GateLayout.KeyGap;

	/// <param name="screenReaderOn">A screen reader or switch control drives the device: the hold is a plain button.</param>
	/// <param name="origin">Where the gate was opened from, the detail of its counts.</param>
	public GatePage(bool screenReaderOn, GateOrigin origin)
	{
		_counts = UiUsage.GateCountsFor(origin);
		TightButtonChrome.EnsureRegistered(); // before the keys and Back are built: their native minimum height goes
		InitializeComponent();
		// A modal page does not inherit the navigation page's direction: the number pad stays left to right.
		FlowDirection = UiFlow.Screen;
		HoldRing.Drawable = _ring;
		CardRing.Drawable = _cardRing;
		_timer = Dispatcher.CreateTimer();
		_timer.Interval = TickInterval;
		_timer.Tick += OnTick;
		_clock.Start();
		CardRingHost.SizeChanged += OnCreaseMeasureChanged;
		CardBackHost.SizeChanged += OnCreaseMeasureChanged;
		CardContinue.SizeChanged += OnCreaseMeasureChanged;
		CardScroll.SizeChanged += OnScrollMeasureChanged; // Slice 830 part B batch 3: one scroll view per card and per sheet, vertical only when the content does not fit
		SheetScroll.SizeChanged += OnScrollMeasureChanged;
		_screenReaderOn = screenReaderOn;
		ShowHoldAlternative(screenReaderOn);
		CardHoldHint.LineHeight = DesktopTips.LineHeight(CardHintLineHeight);
		CardTypeHint.LineHeight = DesktopTips.LineHeight(CardHintLineHeight);
		AutomationProperties.SetIsInAccessibleTree(HoldTitle, !DesktopTips.IsWindows); // as the card's title: the ring carries the same name, and the VM's UIA lookup needs one element with it
		BuildPad(SheetPad);
		BuildPad(CardPad);
		PlacePad(SheetPad, GateLayout.PadColumns, GateLayout.KeyGap, GateLayout.KeyHeight);
		ShowQuestion();
		AddDesktopCaptions();
		DinoFonts.ApplyBoldTree(this);
	}

	// Slice 363 (mock G1, G2): the card's captions. The hold step says the Space bar works too (Windows); the question step says to type the answer, then Enter (Windows).
	// The key word is drawn as a key cap inside the one translated string, never as a second string.
	private void ShowCardStep()
	{
		CardEyebrow.Text = HeadingText.Upper(AppResources.Gallery_ForGrownUps);
		// Letter-spacing pulls joined Arabic and Farsi letters apart, so those two scripts get none.
		CardEyebrow.CharacterSpacing = UiCulture.IsRightToLeft ? 0 : CardEyebrowTracking;
		CardTitle.Text = AppResources.Gate_HoldDescription;
		// The ring already carries the hold step's name, so the title says it once only: two elements with one name are one too many for a screen reader and for the VM's UIA lookup.
		AutomationProperties.SetIsInAccessibleTree(CardTitle, false);
		if (DesktopTips.IsWindows)
		{
			CardHoldHint.ShowCaption(AppResources.Gate_HoldCaptionWindows, AppResources.Key_Space);
		}
		else
		{
			CardHoldHint.ShowPlain(AppResources.Gate_KeepHolding); // the touch hint is plain text, shown only while holding
		}

		CardHoldHint.Opacity = DesktopTips.IsWindows ? 1 : 0;
		CardTypeHint.ShowCaption(AppResources.Gate_TypeEnterWindows, AppResources.Key_Enter);
		CardScroll.Orientation = _questionStep || _wayScreen ? ScrollOrientation.Vertical : ScrollOrientation.Neither;
		CardTitle.IsVisible = !_questionStep && !_screenReaderOn; // a screen reader's hold step is the Continue button alone
		CardQuestion.IsVisible = _questionStep;
		CardMessage.IsVisible = _questionStep;
		CardRingBox.IsVisible = !_questionStep;
		CardRingHost.IsVisible = !_screenReaderOn;
		CardContinue.IsVisible = !_questionStep && _screenReaderOn;
		CardField.IsVisible = _questionStep;
		CardPad.IsVisible = _questionStep;
		CardBarTwo.Color = _questionStep ? DinoTokens.Get(DinoTokens.Brand) : BarIdle;
		if (_shape is { Card: true })
		{
			PlaceCardBody();
		}

		MeasureAgain(); // hold and sum swap here, and every door change passes here (GatePage.Ways.cs)
	}

	// Slice 235 part B (mock Batch 46 frames 158a and 158b): at a desktop window the hold step says the Space bar works too and the question step says to type the answer, then Enter.
	// The on-screen pad stays, and typed digits feed the same answer as a pad press, so a second text field would only show the answer twice.
	private void AddDesktopCaptions()
	{
		if (!DesktopTips.IsWindows)
		{
			return;
		}

		HoldStep.Children.Insert(1, new Label // under the title
		{
			Text = AppResources.Gate_HoldCaptionWindows,
			IsVisible = HoldTitle.IsVisible, // hidden with the hold instruction when a screen reader replaces the ring
			FontSize = 13,
			TextColor = DinoTokens.Get(DinoTokens.Muted),
			HorizontalTextAlignment = TextAlignment.Center,
		});
		QuestionStep.Children.Add(new Label
		{
			Text = AppResources.Gate_TypeEnterWindows,
			FontSize = 13,
			TextColor = DinoTokens.Get(DinoTokens.Muted),
			HorizontalTextAlignment = TextAlignment.Center,
		});
	}

	// Slice 363: the window size picks the bottom sheet, the card or the short card (OnboardingLayout.Gate); the card's height is capped to the window.
	// Rotating or resizing only re-places the views: the step shown, the question and the typed answer live in fields and views that a size change never touches.
	protected override void OnSizeAllocated(double width, double height)
	{
		base.OnSizeAllocated(width, height);
		(width, height) = WindowShapeSeam.Effective(DesktopTips.IsWindows, width, height); // Slice 235 part C: through the seam, like every page
		if (width <= 0 || height <= 0 || (width == _windowSize.Width && height == _windowSize.Height))
		{
			return;
		}

		_windowSize = new Size(width, height);
		ApplyShape();
		ApplyCrease();
	}

	private void OnFoldChanged() => Dispatcher.Dispatch(ApplyCrease);

	private void OnCreaseMeasureChanged(object? sender, EventArgs e) => ApplyCrease(); // a part measured after the first layout: its width was 0 when the placement last ran

	// Slice 403 item 9 (DI8, FI8, UI8; review 1 #2, #3): the card stays centred on the whole screen (Decision 4); on a foldable's inner screen no key or ring sits on the crease, on both steps.
	// FoldLayout.GatePlacementOf is the one rule (hold: ring, Back, Continue move off the crease; question: the pad gets two columns on each side, with the crease in the gap in the middle).
	// Run on every size, fold state, step and sum change and when a part is measured, so a fold that arrives after the first layout, or an unfold while the gate is up, is handled.
	private void ApplyCrease()
	{
		FoldScreen screen = _shape is { Card: true, Short: false } ? FoldState.Screen : FoldScreen.None; // the short card has no inner-screen frame and its parts are not centred
		bool shortCard = _shape is { Short: true };
		FoldLayout.GatePlacement plan = FoldLayout.GatePlacementOf(screen, _windowSize.Width, _windowSize.Height, FoldState.Gutter, _wayScreen ? LockWayViews.DiscRoom(_shape ?? default) : CardRingHost.Width, CardBackHost.Width, CardContinue.Width, GateLayout.PadColumns, shortCard ? GateLayout.ShortKeyGap : GateLayout.KeyGap);
		CardRingHost.TranslationX = plan.RingShift;
		CardBackHost.TranslationX = plan.BackShift;
		CardContinue.TranslationX = plan.ContinueShift;
		bool onBook = plan.KeyColumns != GateLayout.PadColumns;
		_cardColumns = onBook ? GateLayout.PadColumnsOnBook : GateLayout.PadColumns;
		_cardGap = plan.KeyGap;
		PlacePad(CardPad, _cardColumns, _cardGap, shortCard ? GateLayout.ShortKeyHeight : GateLayout.KeyHeight);
		CardPad.TranslationX = plan.KeyShift;
		PlaceWay(plan); // Slice 826: the other ways keep off the crease too
		FitWords();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Fold] gate book={(onBook ? "open" : "closed")} ringShift={plan.RingShift:0} keyColumns={_cardColumns}");
#endif
	}

	// The pad's keys, row by row in this many columns. The heights are smallest heights: with large text a key grows and the question step scrolls.
	private static void PlacePad(Grid pad, int columns, double gap, double keyHeight)
	{
		List<Button> keys = [.. pad.Children.OfType<Button>()];
		pad.ColumnDefinitions = [.. Enumerable.Range(0, columns).Select(_ => new ColumnDefinition(GridLength.Star))];
		pad.RowDefinitions = [.. Enumerable.Range(0, OnboardingLayout.RowsFor(keys.Count, columns)).Select(_ => new RowDefinition(GridLength.Auto))];
		pad.ColumnSpacing = gap;
		pad.RowSpacing = Math.Min(gap, GateLayout.KeyGap);
		for (int i = 0; i < keys.Count; i++)
		{
			GridCell cell = OnboardingLayout.CellOf(i, columns);
			Grid.SetRow(keys[i], cell.Row);
			Grid.SetColumn(keys[i], cell.Column);
			keys[i].MinimumHeightRequest = keyHeight;
		}
	}

	// Slice 774 B6, Slice 803: the sum, Delete and OK each stay on one line, in any language at any text size: the text gets smaller instead (GateLayout.LineSize).
	private void FitWords()
	{
		double scale = TextScale();
		GateShape shape = _shape ?? new GateShape(GateMode.Sheet);
		double full = shape.Short ? GateLayout.ShortQuestionSize : GateLayout.QuestionSize;
		double size = GateLayout.LineSize(CardQuestion.Text ?? string.Empty, full, GateLayout.QuestionRoom(shape, _windowSize.Width), scale);
		CardQuestion.FontSize = size;
		SheetQuestion.FontSize = size;
		FitKeyWords(SheetPad, GateLayout.KeyRoom(shape, _windowSize.Width, GateLayout.PadColumns, GateLayout.KeyGap), scale);
		FitKeyWords(CardPad, GateLayout.KeyRoom(shape, _windowSize.Width, _cardColumns, _cardGap), scale);
	}

	private static void FitKeyWords(Grid pad, double room, double scale)
	{
		foreach (Button key in pad.Children.OfType<Button>())
		{
			if (key.AutomationId is DeleteKeyId or OkKeyId)
			{
				FitWordKey(key, key.AutomationId == OkKeyId ? GateLayout.OkSize : GateLayout.DeleteSize, room, scale);
			}
		}
	}

	/// <summary>
	/// Slice 830 part B batch 4 (H2): a key's word (Delete, OK) is fitted from its measured width on the attached key, at the size in question and without the system's scale when it must shrink
	/// (<see cref="LabelFit.LineFit"/>), so Windows at 225% no longer cuts its last letter. Not measurable yet (not attached): the letter-share estimate (<see cref="GateLayout.LineSize"/>) stands in, and the next size change fits again.
	/// </summary>
	internal static void FitWordKey(Button key, double full, double room, double scale)
	{
		string text = key.Text ?? string.Empty;
		var fit = LabelFit.LineFit(full, text, room, (line, size, followSystem) =>
		{
			key.FontSize = size;
			key.FontAutoScalingEnabled = followSystem;
			return key.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
		});
		key.FontAutoScalingEnabled = !fit.Known || fit.FollowSystem;
		key.FontSize = fit.Known ? fit.FontSize : GateLayout.LineSize(text, full, room, scale);
	}

	// Slice 363: only the mode (sheet, card, short card) and the card's width come from the size. The size comes through WindowShapeSeam.Effective first, which can shrink the height on Windows (900 wide gives 599), so the rule sees that height.
	private void ApplyShape()
	{
		GateShape shape = OnboardingLayout.Gate(_windowSize.Width, _windowSize.Height, TextScale());
		Card.MaximumHeightRequest = GateLayout.CardMaxHeight(_windowSize.Height); // Slice 830 B, Slice 836: the card's scroll view always has a bound
		// The card's height is bounded by the window (above) and by what CardRoot (Container safe area + 24 dp padding) hands it after the notch, so a tall card scrolls in that room.
		if (shape != _shape)
		{
			_shape = shape;
			PlaceGate(shape);
		}
	}

	private void PlaceGate(GateShape shape)
	{
		CardRoot.IsVisible = shape.Card;
		Sheet.IsVisible = !shape.Card;
		if (shape.Card)
		{
			Card.WidthRequest = shape.CardWidth;
			ScrimLayer.BackgroundColor = CardScrim;
			PlaceCardBody();
		}
		else
		{
			ScrimLayer.BackgroundColor = DinoTokens.Get(DinoTokens.Scrim);
		}
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Landscape] gate mode={shape.Mode} step={(_questionStep ? "sum" : "hold")} cardWidth={shape.CardWidth}");
#endif
	}

	private void PlaceCardBody()
	{
		bool shortCard = _shape is { Short: true };
		Card.Padding = shortCard ? CardShortPadding : CardUprightPadding;
		// Slice 818: the hold step's ScrollView (Orientation Neither) measures its content with an endless width, so a wrapping text got the wrong height. The card's own inner width goes to the content on both steps.
		CardGrid.WidthRequest = Math.Max(0, (_shape?.CardWidth ?? 0) - Card.Padding.HorizontalThickness);
		CardEyebrow.FontSize = shortCard ? CardShortEyebrow : CardUprightEyebrow;
		CardTitle.FontSize = shortCard ? CardShortTitle : CardUprightTitle;
		TextAlignment align = shortCard ? TextAlignment.Start : TextAlignment.Center;
		CardEyebrow.HorizontalTextAlignment = align;
		CardTitle.HorizontalTextAlignment = align;
		CardQuestion.HorizontalTextAlignment = shortCard && UiCulture.IsRightToLeft ? TextAlignment.End : align; // the sum is left to right; on the short card it stands on the side the words around it start
		CardMessage.HorizontalTextAlignment = align;
		CardRingHost.Scale = shortCard ? CardShortRing / CardRingSize : 1;
		CardRingHost.Margin = shortCard ? new Thickness(-(CardRingSize - CardShortRing) / 2) : new Thickness(0);
		bool room = !shortCard || DesktopTips.IsWindows; // the short card has no room for a caption, except the Windows one
		CardHoldHint.IsVisible = !_questionStep && !_screenReaderOn && room;
		CardTypeHint.IsVisible = _questionStep && DesktopTips.IsWindows;
		if (shortCard)
		{
			PlaceShortBody(_questionStep);
		}
		else
		{
			PlaceUprightBody();
		}

		ApplyCrease(); // the keys' grid and the ring were just re-placed: the crease rule runs again for this step
	}

	// G1 and G2: one column, centred: heading, then the ring (or the field and the number pad), then the caption.
	private void PlaceUprightBody()
	{
		CardBody.ColumnDefinitions = [new ColumnDefinition(GridLength.Star)];
		CardBody.RowDefinitions = [.. Enumerable.Range(0, CardUprightRows).Select(_ => new RowDefinition(GridLength.Auto))];
		RequestFoot();
		Place(CardHead, 0, 0, 1, 1);
		Place(CardRingBox, 1, 0, 1, 1);
		Place(CardField, 1, 0, 1, 1);
		Place(CardPad, 2, 0, 1, 1);
		Place(CardHoldHint, 3, 0, 1, 1);
		Place(CardTypeHint, 3, 0, 1, 1);
		CardHead.VerticalOptions = LayoutOptions.Start;
		CardRingBox.HorizontalOptions = LayoutOptions.Center;
		CardField.HorizontalOptions = LayoutOptions.Center;
		CardPad.VerticalOptions = LayoutOptions.Start;
	}

	// G3: the ring left of the heading on the hold step; on the question step the question and field left and the number pad right, all inside the card.
	private void PlaceShortBody(bool question)
	{
		// Slice 830 part B batch 2: two columns. The ring or the pad on one side; the words, the other ways and "Back to my books" on the other (the foot has its own scroll bound), so Back never depends on the pad's height.
		// Decided here, when the body is placed for a step, a size or a door: the foot is moved between its two parents only when that differs, never in a layout pass of its own.
		CardBody.RowDefinitions = [.. Enumerable.Range(0, ShortBodyRows).Select(_ => new RowDefinition(GridLength.Auto))];
		CardPad.VerticalOptions = LayoutOptions.Center;
		CardHead.VerticalOptions = LayoutOptions.Start;
		RequestFoot();
		if (question)
		{
			double padWidth = (GateLayout.PadColumns * GateLayout.ShortKeyWidth) + ((GateLayout.PadColumns - 1) * GateLayout.ShortKeyGap);
			CardBody.ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(new GridLength(padWidth))];
			Place(CardHead, 0, 0, 1, 1);
			Place(CardField, 1, 0, 1, 1);
			Place(CardPad, 0, 1, 3, 1);
			Place(CardTypeHint, 3, 0, 1, 2);
			CardField.HorizontalOptions = LayoutOptions.Start;
			return;
		}

		CardBody.ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)];
		Place(CardRingBox, 0, 0, 2, 1);
		Place(CardHead, 0, 1, 1, 1);
		Place(CardHoldHint, 2, 0, 1, 2);
		CardRingBox.HorizontalOptions = LayoutOptions.Start;
		CardRingBox.VerticalOptions = LayoutOptions.Center;
	}

	// The foot (the other ways and Back) stands in the words column of the short card's body, under the heading and the field, and is bounded so it scrolls by itself; on a way screen (the body is hidden) and on the other shapes it stays in the card's grid.
	private bool FootInBody => _shape is { Short: true } && !_wayScreen;

	// Review #4: the body is placed from OnSizeAllocated, a layout pass; a view is taken out of one parent and put in the other only after the pass (Dispatcher), never inside it. Grid placement and the bound are plain properties and apply at once.
	private void RequestFoot()
	{
		if (CardFoot.Parent != (FootInBody ? CardBody : CardGrid))
		{
			Dispatcher.Dispatch(SettleFoot);
			return;
		}

		SettleFoot();
	}

	// Works from the current state, so a request that was overtaken by another step or size still ends in the right place.
	private void SettleFoot()
	{
		bool inBody = FootInBody;
		Grid target = inBody ? CardBody : CardGrid;
		if (CardFoot.Parent != target)
		{
			(CardFoot.Parent as Grid)?.Remove(CardFoot);
			target.Add(CardFoot);
		}

		if (inBody)
		{
			Place(CardFoot, _questionStep ? 2 : 1, _questionStep ? 0 : 1, 1, 1);
		}
		else
		{
			Place(CardFoot, 2, 0, 1, 1);
		}

		MeasureAgain();
	}

	private void OnScrollMeasureChanged(object? sender, EventArgs e) => Dispatcher.Dispatch(FitScrolls); // after the layout pass, never inside it

	// Slice 830 part B batch 3 (H1): one scroll view holds the whole card and one the whole sheet. The sum and a way's screen always scroll; the hold step scrolls only when its content is taller than the room,
	// so a press and hold never turns into a scroll where the step fits. Only the orientation changes here, no view is added or removed.
	private void FitScrolls()
	{
		bool always = _questionStep || _wayScreen;
		SetScroll(CardScroll, CardGrid, always, CardScrollRoom(), true);
		SetScroll(SheetScroll, SheetStack, always, SheetScroll.Height, false);
	}

	// The room the card's scroll view has: the card's tallest (the window less its margins) less the card's own padding. Read from the window, never from the scroll view, which may already be as tall as its content.
	private double CardScrollRoom() => Math.Max(0, Card.MaximumHeightRequest - Card.Padding.VerticalThickness);

	// Slice 830 part B batch 4 (H1): a scroll view with Orientation Neither is not sized to its content on Windows (the hold card took the whole cap, half empty), so while the card does not scroll its height is pinned to the
	// content's own (GateLayout.ScrollPin) and freed again when the content is taller than the room. Only properties change here, no view is added or removed, so it is safe after a layout pass.
	private static void SetScroll(ScrollView scroll, View content, bool always, double room, bool pin)
	{
		bool shown = scroll.IsVisible && scroll.Width > 0 && room > 0;
		double contentHeight = shown ? content.Measure(scroll.Width, double.PositiveInfinity).Height : 0;
		bool needed = always || (shown && GateLayout.Overflows(contentHeight, room));
		ScrollOrientation want = needed ? ScrollOrientation.Vertical : ScrollOrientation.Neither;
		if (scroll.Orientation != want)
		{
			scroll.Orientation = want;
		}

		double height = pin ? GateLayout.ScrollPin(needed, contentHeight) : -1;
		if (Math.Abs(scroll.HeightRequest - height) > 0.5)
		{
			scroll.HeightRequest = height;
		}
	}

	private static void Place(View view, int row, int column, int rowSpan, int columnSpan)
	{
		Grid.SetRow(view, row);
		Grid.SetColumn(view, column);
		Grid.SetRowSpan(view, rowSpan);
		Grid.SetColumnSpan(view, columnSpan);
	}

	public Task<bool> Result => _result.Task;

	/// <summary>The push that shows this page: a close that comes while it runs pops afterwards.</summary>
	public PushedPage Pushed { get; } = new();

	protected override void OnAppearing()
	{
		base.OnAppearing();
		FoldState.Changed -= OnFoldChanged; // -= first: a second OnAppearing never leaves a duplicate
		FoldState.Changed += OnFoldChanged;
		ApplyCrease();
		_showing = true;
		int shown = ++_showCount;
		Dispatcher.Dispatch(() => { if (_showing && shown == _showCount) { ClearStaleFocus(); } }); // after the window has given the new page its first focus
		_keyHandled = false;
		_focusMovedByUser = false;
		_focusWalked = false;
		WatchUserFocus();
		if (_questionStep)
		{
			TakeKeyboard(); // back from under another page
		}

		StartWays();
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(StaleFocusRecheckMilliseconds), () => { if (_showing && shown == _showCount) { ClearStaleFocusUnlessKeyed(); } }); // and once more: the window can hand the focus over after the first dispatch ran
	}

	private const int StaleFocusRecheckMilliseconds = 300;

	private bool _showing; // between OnAppearing and OnDisappearing: a delayed repair of the focus does nothing once the gate is gone
	private int _showCount; // one number per appearance, so a repair queued by an earlier appearance does nothing

	private bool _keyHandled; // a key reached the gate since it appeared: any focus on a button may then be the user's own choice
	private bool _focusMovedByUser; // the user pressed the mouse or touch on the gate, or moved the focus with the keyboard (Tab): the focus is theirs
	private bool _focusWalked; // the keyboard (Tab, arrows) moved the focus on the screen shown now; a press of the mouse is not that

	// The late recheck only repairs a focus the window handed over; once the user has pressed a key, clicked or tabbed the focus is theirs and is left alone.
	private void ClearStaleFocusUnlessKeyed()
	{
		if (!_keyHandled && !_focusMovedByUser && !_hold.IsHolding)
		{
			ClearStaleFocus();
		}
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		FoldState.Changed -= OnFoldChanged;
		_showing = false;
		UnwatchUserFocus();
		ReleaseKeyboard();
		ResetHold();
	}

#if WINDOWS
	private Microsoft.UI.Xaml.UIElement? _watchedPage;

	// A press anywhere on the page (even one a button handles) and a focus the user gave by keyboard or pointer cancel the late recheck. The window's own hand-over and our own Focus() are Programmatic and do not.
	private void WatchUserFocus()
	{
		Microsoft.UI.Xaml.Input.FocusManager.GettingFocus -= OnGettingFocus; // -= first: a second OnAppearing never leaves a duplicate
		Microsoft.UI.Xaml.Input.FocusManager.GettingFocus += OnGettingFocus;
		HandlerChanged -= OnHandlerChangedWatch;
		HandlerChanged += OnHandlerChangedWatch; // a page whose native side appears after OnAppearing is watched when it does
		WatchNativePointer();
	}

	private void OnHandlerChangedWatch(object? sender, EventArgs e) => WatchNativePointer();

	private void WatchNativePointer()
	{
		if (_showing && _watchedPage is null && Handler?.PlatformView is Microsoft.UI.Xaml.UIElement page)
		{
			_watchedPage = page;
			page.AddHandler(Microsoft.UI.Xaml.UIElement.PointerPressedEvent, new Microsoft.UI.Xaml.Input.PointerEventHandler(OnNativePointerPressed), true);
		}
	}

	private void UnwatchUserFocus()
	{
		Microsoft.UI.Xaml.Input.FocusManager.GettingFocus -= OnGettingFocus;
		HandlerChanged -= OnHandlerChangedWatch;
		_watchedPage?.RemoveHandler(Microsoft.UI.Xaml.UIElement.PointerPressedEvent, new Microsoft.UI.Xaml.Input.PointerEventHandler(OnNativePointerPressed));
		_watchedPage = null;
	}

	private void OnNativePointerPressed(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
	{
		_focusMovedByUser = true;
	}

	private void OnGettingFocus(object? sender, Microsoft.UI.Xaml.Input.GettingFocusEventArgs e)
	{
		if (!_showing)
		{
			UnwatchUserFocus(); // the page went away without OnDisappearing: the static event must not keep it alive
			return;
		}

		if (e.FocusState is Microsoft.UI.Xaml.FocusState.Keyboard or Microsoft.UI.Xaml.FocusState.Pointer)
		{
			_focusMovedByUser = true;
			_focusWalked |= e.FocusState == Microsoft.UI.Xaml.FocusState.Keyboard;
		}
	}
#else
	private void WatchUserFocus()
	{
		// no-fallback: only the Windows head has a keyboard focus the window can hand over
	}

	private void UnwatchUserFocus()
	{
		// no-fallback: see WatchUserFocus
	}
#endif

	protected override bool OnBackButtonPressed()
	{
		Leave();
		return true;
	}

	// The grown-up gives up: "Back to my books", the system's Back or Esc. A gate the app closes by itself (DismissAsync) counts nothing.
	private void Leave()
	{
		if (!_closing)
		{
			_counts.Left();
			_wayCounts.LeftTheLock();
			_ = CloseAsync(false);
		}
	}

	// A screen reader or switch control (ScreenReader.IsOn: TalkBack and Switch Access, VoiceOver and Switch Control, Narrator, NVDA and JAWS) cannot hold a ring: the step is one ordinary button, on every platform.
	private void ShowHoldAlternative(bool screenReaderOn)
	{
		HoldRingHost.IsVisible = !screenReaderOn;
		CardRingHost.IsVisible = !screenReaderOn;
		CardContinue.IsVisible = screenReaderOn;
		HoldHint.IsVisible = !screenReaderOn;
		ContinueButton.IsVisible = screenReaderOn;
		HoldTitle.IsVisible = !screenReaderOn;
	}

	private void OnHoldStart(object? sender, TouchEventArgs e) => StartHold();

	private void StartHold()
	{
		_tickCount = 0;
		_hold.Start(_clock.Elapsed);
		HoldHint.Opacity = 1;
		CardHoldHint.Opacity = 1;
		_timer.Start();
	}

	private void OnHoldEnd(object? sender, TouchEventArgs e)
	{
		TraceHold("gate ring EndInteraction");
		ResetHold();
	}

	// Slice 325: the VM's gate check sometimes never gets past the hold; these lines show which of start, tick, end, cancel, reset or complete came last.
	private void TraceHold(string line)
	{
#if WINDOWS
		WindowTrace.Write(line);
#endif
	}

	DinoScreen IDinoKeyTarget.Screen => DinoScreen.Gate;

	// Slice 235 part B: the Windows window's keys, and (Slice 774 part B) a tablet's keyboard. Each returns false when it does not apply right now (the question step is not showing, the screen-reader button replaced the ring),
	// so the key goes on to the focused control as it did before.
	bool IDinoKeyTarget.Handle(DinoKeyAction action, DinoKey key)
	{
		_keyHandled = true;
		switch (action)
		{
			case DinoKeyAction.GateHoldStart:
				return StartKeyHold();
			case DinoKeyAction.GateHoldEnd:
				return EndKeyHold();
			case DinoKeyAction.GateDigit:
				return DinoKeyMap.DigitOf(key) is { } digit && PressAnswerKey(digit.ToString(CultureInfo.InvariantCulture));
			case DinoKeyAction.GateErase:
				return AnswerKeyApplies(erase: true) && PressAnswerKey(BackspaceKey);
			case DinoKeyAction.GateSubmit:
				return AnswerKeyApplies(erase: false) && PressAnswerKey(OkKey);
			case DinoKeyAction.Back:
				Leave();
				return true;
			default:
				return false;
		}
	}

	// On the sum, Enter and Backspace belong to the answer, except while the focus sits on Back to my books or Continue (Tab got there): they then activate that button, so a keyboard user can always press it.
	// The window may hand the focus to one of those two when the gate opens, before anyone pressed Tab. On Windows ClearStaleFocus takes it away then; Android gives it to Back at the first key press, so there only a focus the user moved counts.
	// The passcode screen is rebuilt under a focus the window moves on by itself, so it has its own rule (GateKeypad.KeyIsForTyping).
	private bool AnswerKeyApplies(bool erase) => GateKeypad.KeyIsForTyping(erase, PasscodeShown, AnyButtonFocused(), DesktopTips.IsWindows || _focusMovedByUser, _focusWalked);

	private void ClearStaleFocus()
	{
		if (!DesktopTips.IsWindows)
		{
			return;
		}

		BackButton.Unfocus();
		ContinueButton.Unfocus();
		CardBack.Unfocus();
		CardContinue.Unfocus();
		_wayButtons.ForEach(button => button.Unfocus());
#if WINDOWS
		// Unfocus() does not reliably take the WinUI focus off a Button (Slice 325 review): when it is still there, move the focus to the step's own panel, which holds no key of its own.
		if (AnyButtonFocused())
		{
			bool card = _shape is { Card: true };
			View target = _wayScreen ? (card ? CardWay : SheetWay) : card ? (_questionStep ? CardField : CardRingHost) : (_questionStep ? SheetField : HoldRingHost);
			if (target.Handler?.PlatformView is Microsoft.UI.Xaml.UIElement element)
			{
				bool wasTabStop = element.IsTabStop;
				element.IsTabStop = true;
				element.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
				element.IsTabStop = wasTabStop; // the panel is a focus parking place only, never a Tab stop of its own
			}
		}
#endif
	}

	// True while the keyboard focus sits on Back to my books or Continue: Enter and Backspace then belong to that button.
	// The pad keys are never keyboard tab stops on Windows and Android (see KeepOffTheTabOrder), so focus can only be on these two or nowhere, and a mouse click on a pad key never leaves the answer keys dead.
	// Slice 826: the buttons of the other ways and "Forgot the passcode?" are Tab stops too.
	private bool AnyButtonFocused() => BackButton.IsFocused || ContinueButton.IsFocused || CardBack.IsFocused || CardContinue.IsFocused || AnyWayFocused();

	private bool AnyWayFocused() => _wayButtons.Exists(button => button.IsFocused);

	// Types a key on the question step the way a pad press does (digits add, backspace removes one, Enter checks); false while the hold step shows.
	private bool PressAnswerKey(string key)
	{
		if (PasscodeShown)
		{
			return PressPasscodeKey(key);
		}

		if (!_questionStep || _closing)
		{
			return false;
		}

		OnKey(key);
		return true;
	}

	// The ring is up on the hold step, in the card or the sheet; a screen reader's Continue button replaces it.
	private bool HoldRingShown() => !_questionStep && !_wayScreen && (_ways is null || _flow is not null) && (_shape is { Card: true } ? CardRingHost.IsVisible : HoldRingHost.IsVisible);

	// A key repeat on a held Space arrives as more starts: only the first one starts the ring, and none can restart it.
	private bool StartKeyHold()
	{
		if (_closing || !HoldRingShown() || AnyWayFocused())
		{
			return false;
		}

		if (!_keyHolding)
		{
			_keyHolding = true;
			StartHold();
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[Keyboard] gate hold started by the Space bar");
#endif
		}

		return true;
	}

	private bool EndKeyHold()
	{
		if (!_keyHolding)
		{
			return false;
		}

		_keyHolding = false;
		ResetHold();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[Keyboard] gate hold ended by letting go of the Space bar");
#endif
		return true;
	}

	private void OnHoldCancel(object? sender, EventArgs e)
	{
		TraceHold("gate ring CancelInteraction");
		ResetHold();
	}

	private void ResetHold()
	{
		if (_hold.IsHolding)
		{
			TraceHold($"gate hold reset while holding (timer enabled {_timer.IsRunning}, page showing {_showing})");
		}

		_keyHolding = false; // any end of the hold (let go, page covered, window deactivated) also ends a Space hold, so no later key-up is needed
		_timer.Stop();
		_hold.Cancel();
		_ring.Progress = 0;
		_cardRing.Progress = 0;
		HoldHint.Opacity = 0;
		CardHoldHint.Opacity = DesktopTips.IsWindows ? 1 : 0; // the Windows caption is always there; the touch hint only while holding
		HoldRing.Invalidate();
		CardRing.Invalidate();
	}

	private void OnTick(object? sender, EventArgs e)
	{
		TimeSpan now = _clock.Elapsed;
		_ring.Progress = _hold.Progress(now);
		_cardRing.Progress = _ring.Progress;
		HoldRing.Invalidate();
		CardRing.Invalidate();
		TraceHoldTick();
		if (_hold.IsComplete(now))
		{
			TraceHold("gate hold complete, showing the question");
			ResetHold();
			ShowQuestionStep();
		}
	}

	private int _tickCount; // ticks since the hold started, so the trace logs about one in thirty (roughly once a second)

	private void TraceHoldTick()
	{
		if (++_tickCount % TickTraceEvery == 1)
		{
			TraceHold($"gate hold tick {_tickCount}: progress {_ring.Progress:0.00}");
		}
	}

	private const int TickTraceEvery = 30;

	private void OnContinueClicked(object? sender, EventArgs e)
	{
		UiUsage.Tap(UiControls.Continue); // Slice 352
		ShowQuestionStep();
	}

	private void ShowQuestionStep()
	{
		_questionStep = true; // before anything reads it (ShowCardStep, the sheet views)
		HoldStep.IsVisible = false;
		QuestionStep.IsVisible = true;
		SheetScroll.Orientation = ScrollOrientation.Vertical;
		StepBarTwo.Color = DinoTokens.Get(DinoTokens.Brand);
		HideOtherWays();
		ShowCardStep();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Landscape] gate mode={_shape?.Mode} step=sum cardWidth={_shape?.CardWidth}");
#endif
		ClearStaleFocus(); // the hidden Continue button may still hold the focus from the hold step
		TakeKeyboard();
		ReadOut(QuestionText());
		SumStepShown();
	}

	/// <summary>Slice 638: a Debug build's hook for the question step (Testing/GatePage.GateSolve.cs); with no implementation a Release build drops the call.</summary>
	partial void SumStepShown();

	// The number pad: 1 to 9, then 0, Delete and OK. The sheet and the card each have one.
	private void BuildPad(Grid pad)
	{
		foreach (string key in PadKeys)
		{
			pad.Add(key switch
			{
				OkKey => MakeWordKey(key, OkKeyId, AppResources.Common_Ok),
				BackspaceKey => MakeWordKey(key, DeleteKeyId, AppResources.Gate_Backspace),
				_ => MakeDigitKey(key),
			});
		}
	}

	private Button MakeDigitKey(string key)
	{
		var button = new TightButton
		{
			AutomationId = KeyIdPrefix + key,
			Text = NativeDigits.Shown(key, AppResources.BackCover_Digits),
			FontSize = GateLayout.DigitSize,
			FontAttributes = FontAttributes.Bold,
			CornerRadius = KeyRadius,
			Padding = 0,
			BackgroundColor = Colors.White,
			TextColor = DinoTokens.Get(DinoTokens.Ink),
			Shadow = new Shadow { Brush = new SolidColorBrush(KeyEdge), Offset = new Point(0, 2), Radius = 0, Opacity = 1 },
		};
		return WirePadKey(button, key);
	}

	// Delete (a word on no fill) and OK (brand once a digit is typed, see ShowAnswer).
	private Button MakeWordKey(string key, string automationId, string text)
	{
		var button = new TightButton
		{
			AutomationId = automationId,
			Text = text,
			FontSize = key == OkKey ? GateLayout.OkSize : GateLayout.DeleteSize,
			FontAttributes = FontAttributes.Bold,
			CornerRadius = KeyRadius,
			Padding = 0,
			BackgroundColor = Colors.Transparent,
			TextColor = DinoTokens.Get(DinoTokens.Ink),
		};
		return WirePadKey(button, key);
	}

	private Button WirePadKey(Button button, string key)
	{
		SemanticProperties.SetDescription(button, button.Text);
		KeepOffTheTabOrder(button);
		return UiUsage.Press(button, UiControls.GateKey, () => PressPadKey(button, key)); // Slice 352: that a key was pressed, never which one
	}

	private void PressPadKey(Button button, string key)
	{
		if (DesktopTips.IsWindows)
		{
			button.Unfocus(); // a mouse click must not leave focus on the pad key
		}

		OnKey(key);
	}

	// One key, from the pad or a keyboard: OK, Delete, or a digit in 0-9 or in the language's own digits.
	private void OnKey(string key)
	{
		if (_closing)
		{
			return;
		}

		if (GateKeypad.IsSubmit(key))
		{
			Submit();
			return;
		}

		if (NativeDigits.ValueOf(key[0]) is { } digit)
		{
			key = digit.ToString(CultureInfo.InvariantCulture);
			ShowMessage(string.Empty); // the mock: the next digit takes "Not quite" away
		}

		_answer = GateKeypad.Press(_answer, key);
		ShowAnswer();
	}

	private void ShowAnswer()
	{
		string shown = NativeDigits.Shown(_answer, AppResources.BackCover_Digits);
		SheetAnswer.Text = shown;
		CardAnswer.Text = shown;
		ShowOk(SheetPad, _answer.Length > 0);
		ShowOk(CardPad, _answer.Length > 0);
	}

	// OK is off and grey until a digit is typed.
	private static void ShowOk(Grid pad, bool on)
	{
		foreach (Button ok in pad.Children.OfType<Button>().Where(key => key.AutomationId == OkKeyId))
		{
			ok.IsEnabled = on;
			ok.BackgroundColor = DinoTokens.Get(on ? DinoTokens.Brand : DinoTokens.SwitchDisabled);
			ok.TextColor = on ? Colors.White : DinoTokens.Get(DinoTokens.DisabledLabel);
		}
	}

	private void ShowMessage(string message)
	{
		SheetMessage.Text = message;
		CardMessage.Text = message;
		SheetMessage.FlowDirection = CardMessage.FlowDirection = UiFlow.ForText(message); // the full stop sits at the end of its own text
	}

	private void Submit()
	{
		if (!int.TryParse(_answer, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
		{
			return;
		}

		if (_challenge.Submit(value) == GateOutcome.Passed)
		{
			Proven(LockDoor.Sum);
			return;
		}

		_counts.WrongAnswer(LockDoor.Sum);
		_answer = string.Empty;
		ShowMessage(AppResources.Gate_NotQuite);
		ShowQuestion();
		ReadOut($"{AppResources.Gate_NotQuite} {QuestionText()}");
	}

	private string QuestionText() => AppResources.GateQuestion(_challenge.Left, _challenge.Right);

	// The sum is shown in digits, left to right in every language (GatePage.xaml); a screen reader says the whole sentence instead of the signs.
	private void ShowQuestion()
	{
		string sum = AppResources.GateSum(_challenge.Left, _challenge.Right);
		string spoken = QuestionText();
		foreach (Label question in new[] { SheetQuestion, CardQuestion })
		{
			question.Text = sum;
			SemanticProperties.SetDescription(question, spoken);
		}

		ShowAnswer();
		ShowCardStep();
		FitWords();
	}

	// Slice 774 B3: a screen reader hears the whole question when it appears and after a wrong answer, without looking for it; with none on, nothing is said.
	private void ReadOut(string words) => Dispatcher.DispatchDelayed(ReadOutDelay, () =>
	{
		if (_showing && !_closing)
		{
			SemanticScreenReader.Announce(words);
		}
	});

	/// <summary>Closes the gate as a "no": the app left the foreground, so the gate is needed again.</summary>
	public Task DismissAsync() => CloseAsync(false);

	// Pops first, then completes, so the caller's next push never runs under a still-open modal.
	// The result is set even if the pop fails, so the caller is never left waiting.
	private async Task CloseAsync(bool passed)
	{
		if (_closing)
		{
			return;
		}

		_closing = true;
		ResetHold();
		StopWays();
		try
		{
			await CloseMakingAsync();
			await Pushed.PopAsync(() => Navigation.PopModalAsync());
		}
		finally
		{
			_result.TrySetResult(passed);
		}
	}

	private void OnBackClicked(object? sender, EventArgs e)
	{
		UiUsage.Tap(UiControls.Back); // Slice 352
		Leave();
	}
}

/// <summary>The card's hold ring (mock G1): a 150 round ring, a 14 wide band of brand colour over a pale track that fills clockwise from the top; the ink disc and the lock are views on top of it.</summary>
internal sealed class CardRingDrawable : IDrawable
{
	private const float Diameter = 150;
	private const float Band = 14;
	private const float TopAngle = 90;
	private const float FullTurn = 360;

	private static readonly Color Track = Color.FromArgb("#ECE7FF");
	private static readonly Color Arc = Color.FromArgb("#5B57E8");

	/// <summary>0 to 1: how much of the hold has been done.</summary>
	public double Progress { get; set; }

	public void Draw(ICanvas canvas, RectF dirtyRect)
	{
		float cx = dirtyRect.Center.X;
		float cy = dirtyRect.Center.Y;
		float radius = (Diameter - Band) / 2;
		canvas.StrokeSize = Band;
		canvas.StrokeColor = Track;
		canvas.DrawCircle(cx, cy, radius);
		if (Progress > 0)
		{
			canvas.StrokeColor = Arc;
			canvas.StrokeLineCap = LineCap.Butt;
			float end = TopAngle - (float)(FullTurn * Math.Min(Progress, 0.9999));
			canvas.DrawArc(cx - radius, cy - radius, radius * 2, radius * 2, TopAngle, end, true, false);
		}
	}
}
