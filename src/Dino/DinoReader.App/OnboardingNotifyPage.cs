using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Application.Usage;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace DinoReader;

/// <summary>
/// Slice 629 (Slice 701, boards <c>i8_O6</c>, <c>px_O6</c>, <c>pad_O6</c> and <c>duo_O6</c>): the page that asks the grown-up whether Dino may say when there are new books, with an example of the weekly alert. As the last onboarding step
/// it carries the step bar; on an install that never answered it covers the shelf at the first unlock and has none. "Yes, tell me" saves the yes and asks the phone; a phone that blocks notifications
/// shows the way to its settings instead. <c>answered</c> gets true for yes, false for "Not now" and null when the first-unlock page is closed by Back with nothing decided.
/// </summary>
internal sealed class OnboardingNotifyPage : ContentPage
{
	private const string AppIcon = "dino_icon.png";
	private const string CardShadow = "#1f2b2540";
	private const double BellGrid = 24; // the units the mock's bell is drawn on
	private const double BellStroke = 2;
	private const double MinCircle = 72; // a smaller bell says nothing: it goes, and the card keeps the panel
	private const double PanelCorner = 28;
	private const double PanelEdge = 12; // kept free above and below the panel's content when the panel has no height to spare
	private const double CardCorner = 18;
	private const double CoverCorner = 6;
	private const double HeadingGap = 20;
	private const double HeadingPairedGap = 12; // the shell adds its own space under it
	private const double BodyGap = 20;
	private const double FootGap = 6;
	private const double MainTextSize = 18;
	private const double MainTextSide = 20;
	private const double MainEdge = 4;
	private const double TextButtonHeight = 52;
	private const int FitPasses = 3; // a scaled system font does not shrink quite in step with its size

	private readonly Func<bool?, Task> _answered;
	private readonly bool _onboarding;
	private readonly UsageCounter _usage;
	private readonly ExternalActivityGuard _external;
	private bool _saidYes; // a yes was tapped: it is saved (or being saved), so closing the page now is an answer
	private readonly BusyGuard _busy = new();
	private readonly Label _cardLine = CardText(DinoTokens.Ink, bold: false, AppResources.Format(AppResources.NewBooksPush_AskCard, AppResources.NewBooksPush_AskSampleTitle));
	private readonly Label _cardApp = CardText(DinoTokens.Ink, bold: true, AppResources.NewBooksPush_AskApp);
	private readonly Label _cardNow = CardText(DinoTokens.Body, bold: false, AppResources.NewBooksPush_AskNow);
	private readonly Image _cover = new() { Aspect = Aspect.AspectFill };
	private readonly Border _coverFrame;
	private readonly Border _icon = Rounded(new Image { Source = AppIcon, Aspect = Aspect.AspectFill });
	private readonly Grid _cardRow = new() { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)] };
	private readonly Border _card;
	private readonly Path _bell = new()
	{
		Stroke = new SolidColorBrush(DinoTokens.Get(DinoTokens.Brand)),
		StrokeLineCap = PenLineCap.Round,
		StrokeLineJoin = PenLineJoin.Round,
		HorizontalOptions = LayoutOptions.Center,
		VerticalOptions = LayoutOptions.Center,
	};
	private readonly Border _circle = new() { StrokeThickness = 0, BackgroundColor = Colors.White, HorizontalOptions = LayoutOptions.Center };
	private readonly Border _panel = new() { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = PanelCorner }, BackgroundColor = DinoTokens.Get(DinoTokens.BrandTint) };
	private readonly Label _note = new() { LineHeight = 1.4, TextColor = DinoTokens.Get(DinoTokens.Body), HorizontalTextAlignment = TextAlignment.Center };
	private readonly OnboardingExplainer _explainer = new(
		AppResources.OnboardingWide_NotifyLead,
		new OnboardingRow(OnboardingExplainer.PagesIcon, AppResources.OnboardingWide_NotifyWhenTitle, AppResources.OnboardingWide_NotifyWhenBody),
		new OnboardingRow(OnboardingExplainer.SettingsIcon, AppResources.OnboardingWide_NotifyChoiceTitle, AppResources.OnboardingWide_NotifyChoiceBody)); // a paired page's words, in place of the paragraph (board duo_O6)
	private readonly Grid _head = new(); // the heading of the question, or of the blocked state
	private readonly ScrollView _scroll = new();
	private readonly VerticalStackLayout _foot = new() { Spacing = FootGap };
	private readonly OnboardingShell _shell;
	private CoralButton? _main;
	private Button? _second;
	private Size _windowSize;
	private OnboardingShape? _shape;
	private readonly FirstFrameWatch _firstFrame = new("notify");

	public OnboardingNotifyPage(StoreClient store, ExternalActivityGuard external, UsageCounter usage, bool onboarding, Func<bool?, Task> answered)
	{
		_usage = usage;
		_external = external;
		_onboarding = onboarding;
		_answered = answered;
		_coverFrame = Rounded(_cover);
		_cardLine.LineHeight = 1.35;
		_card = ExampleCard();
		_shell = BuildShell(onboarding);
		NavigationPage.SetHasNavigationBar(this, false);
		SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container);
		BackgroundColor = DinoTokens.Get(DinoTokens.Cream);
		FlowDirection = UiFlow.Screen;
		AutomationId = "NotifyAskPage";
		ShowQuestion();
		Content = _shell;
		_ = BackgroundWork.Run(FallbackArea.Store, () => ShowNewestBookAsync(store), FallbackReason.StoreUnreachable);
		Log($"shown onboarding={onboarding}");
	}

	protected override bool OnBackButtonPressed()
	{
		if (_onboarding)
		{
			return true; // Slice 701: no setup page goes back; "Not now" is the way past
		}

		bool? answer = _saidYes ? true : null;
		Log(_saidYes ? "closed by back after yes" : "closed by back, not decided");
		_ = BackgroundWork.Run(FallbackArea.Store, () => _answered(answer), FallbackReason.StoreFailed);
		return true;
	}

	// The heading on top, the panel and the paragraph under it (scrolling when the text is too large for the page), the two buttons pinned; two panes put the heading on the left. An open foldable has the panel alone on its left page
	// and the heading, the timing as rows and the buttons on the right one.
	private OnboardingShell BuildShell(bool onboarding)
	{
		_circle.Content = _bell;
		_panel.Content = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { _circle, _card } };
		_scroll.Content = new VerticalStackLayout { Spacing = BodyGap, Children = { _panel, _note } };
		foreach (View part in new View[] { _scroll, _note, _card })
		{
			part.SizeChanged += (_, _) => Dispatcher.Dispatch(FitPanel); // after the layout pass that gave the part its size
		}

		_foot.SizeChanged += (_, _) => Dispatcher.Dispatch(FitFoot);
		return new OnboardingShell(_head, _scroll, _foot, stepBar: onboarding ? new OnboardingStepBar(OnboardingStep.Notifications) : null) { RightIsPicture = true, Middle = _explainer };
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		FoldState.Changed -= OnFoldChanged; // -= first: a second OnAppearing never leaves a duplicate
		FoldState.Changed += OnFoldChanged;
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		FoldState.Changed -= OnFoldChanged;
	}

	// A fold state that arrives after the window size lays the page out again.
	private void OnFoldChanged() => Dispatcher.Dispatch(() =>
	{
		_windowSize = default;
		LayOut(Width, Height);
	});

	// Slice 750 P2: the shell is placed once, from the display's size, as soon as the page has a handler and before its first draw; the real size from OnSizeAllocated still wins.
	protected override void OnHandlerChanged()
	{
		base.OnHandlerChanged();
		FirstFrameWatch.PlaceFirst(this, _shape is not null, LayOut);
	}

	protected override void OnSizeAllocated(double width, double height)
	{
		base.OnSizeAllocated(width, height);
		_firstFrame.Seen(width, height, _shape is not null);
		LayOut(width, height);
	}

	private void LayOut(double width, double height)
	{
		(width, height) = WindowShapeSeam.Effective(DesktopTips.IsWindows, width, height);
		if (width <= 0 || height <= 0 || (width == _windowSize.Width && height == _windowSize.Height))
		{
			return;
		}

		_windowSize = new Size(width, height);
		OnboardingShape shape = OnboardingLayout.LanguagesShape(width, height, DesktopTips.IsWindows, FoldState.Screen, FoldState.Gutter);
		_shell.PlaceLanguages(shape, fits: false); // the panel takes the free height, so the column always fills the page
		if (shape != _shape)
		{
			_shape = shape;
			Place(shape);
		}
	}

	private void Place(OnboardingShape shape)
	{
		Sizes sizes = Sizes.Of(shape);
		SizeHeading();
		_explainer.Place(OnboardingLayout.PairedSizesOf(shape));
		_note.IsVisible = !shape.Paired;
		_panel.StrokeShape = new RoundRectangle { CornerRadius = shape.Paired ? 0 : PanelCorner }; // it fills the whole pane there
		_panel.Padding = new Thickness(sizes.PanelSide, PanelEdge);
		_card.Padding = sizes.CardPadding;
		_cardRow.ColumnSpacing = sizes.CardGap;
		SizeRounded(_icon, sizes.Icon, sizes.Icon, sizes.IconCorner);
		SizeRounded(_coverFrame, sizes.Cover.Width, sizes.Cover.Height, CoverCorner);
		_cardApp.FontSize = _cardNow.FontSize = sizes.Header;
		_cardLine.FontSize = sizes.Line;
		_note.FontSize = sizes.Note;
		FitPanel();
		FitFoot();
		Log($"layout shape={LanguageButtonGrid.NameOf(shape)}");
	}

	private void SizeHeading()
	{
		if (_shape is { } shape && _head.Children.FirstOrDefault() is Label heading)
		{
			heading.FontSize = OnboardingLayout.LanguagesHeading(shape);
			heading.Margin = new Thickness(0, 0, 0, shape.Paired ? HeadingPairedGap : HeadingGap);
		}
	}

	// The panel fills what the paragraph leaves of the page and gives way first: the bell shrinks, then goes, before anything has to scroll.
	private void FitPanel()
	{
		if (_shape is not { } shape || _scroll.Height <= 0 || (!shape.Paired && _note.Height <= 0))
		{
			return;
		}

		Sizes sizes = Sizes.Of(shape);
		double free = shape.Paired ? _scroll.Height : Math.Max(0, _scroll.Height - _note.Height - BodyGap);
		double room = free - (2 * PanelEdge) - (_card.IsVisible ? _card.Height + sizes.PanelGap : 0);
		double circle = room < MinCircle ? 0 : Math.Min(sizes.Circle, Math.Floor(room));
		SizeBell(circle);
		_card.Margin = new Thickness(0, circle > 0 ? sizes.PanelGap : 0, 0, 0);
		_panel.IsVisible = shape.Paired || circle > 0 || _card.IsVisible; // Slice 750 P1: with no room for the bell and no example card (the blocked state with large text, a short window) an empty tinted panel would only take the room the text needs
		_panel.MinimumHeightRequest = _panel.IsVisible ? free : 0;
	}

	// The coral button's words stay on one line and whole: a little smaller when they are too wide (long languages, large system text), and the button as much taller as the text button under it grew.
	private void FitFoot()
	{
		if (_shape is not { } shape || _main is not { Handler: not null } main || _foot.Width <= 0)
		{
			return;
		}

		double size = MainTextSize;
		main.TextSize = size;
		for (int pass = 0; pass < FitPasses; pass++)
		{
			double fitted = OnboardingLayout.FittedNameSize(size, main.Measure(double.PositiveInfinity, double.PositiveInfinity).Width, _foot.Width - (2 * MainTextSide));
			if (fitted >= size)
			{
				break;
			}

			main.TextSize = size = fitted;
		}

		double grown = Math.Max(0, (_second?.Height ?? 0) - TextButtonHeight);
		main.SetSize(double.NaN, OnboardingLayout.ContinueSize(shape).Height + grown);
		((IView)main).InvalidateMeasure(); // the unbounded measure above must not be what the layout keeps
	}

	private void ShowQuestion()
	{
		Say(LanguageButtonGrid.Heading(AppResources.NewBooksPush_OfferTitle), AppResources.NewBooksPush_OfferBody);
		var yes = new CoralButton { AutomationId = "NotifyAskYes", Text = AppResources.NewBooksPush_OfferYes, EdgeDepth = MainEdge };
		yes.Clicked += (_, _) => Run(YesAsync); // no-tap-count: the answer is counted once (notify_ask) in YesAsync, not per tap; the onboarding step is counted by its route
		Button notNow = TextButton("NotifyAskNotNow", AppResources.NewBooksPush_OfferNo);
		notNow.Clicked += (_, _) => Run(NotNowAsync); // no-tap-count: as above
		Foot(yes, notNow);
	}

	// Decision 11: the yes is saved and the phone would not ask (or said no): the same words as the Settings card, with the way to the phone's settings.
	private void ShowBlocked()
	{
		_card.IsVisible = false; // no alert will come: only the bell stays in the panel
		_explainer.Say(AppResources.NewBooksPush_DeniedBody, rows: false);
		Label title = LanguageButtonGrid.Heading(AppResources.NewBooksPush_DeniedTitle);
		title.AutomationId = "NotifyAskBlocked";
		Say(title, AppResources.NewBooksPush_DeniedBody);
		var open = new CoralButton { AutomationId = "NotifyAskOpenSettings", Text = AppResources.NewBooksPush_OpenSettings, EdgeDepth = MainEdge };
		open.Clicked += (_, _) => _ = BackgroundWork.Run(FallbackArea.Store, () => NewBooksPushSettings.OpenAsync(_external), FallbackReason.StoreFailed); // no-tap-count: as above
		Button ok = TextButton("NotifyAskOk", AppResources.Common_Ok);
		ok.Clicked += (_, _) => Run(() => DoneBlockedAsync()); // no-tap-count: as above
		Foot(open, ok);
		Dispatcher.Dispatch(FitPanel);
		Dispatcher.Dispatch(FitFoot);
	}

	private void Say(Label heading, string note)
	{
		heading.Margin = new Thickness(0, 0, 0, HeadingGap);
		_head.Children.Clear();
		_head.Children.Add(heading);
		SizeHeading();
		_note.Text = note;
		_note.FontFamily = DinoFonts.ForText(note, DinoFonts.Ui);
		_note.FlowDirection = UiFlow.ForText(note);
	}

	private void Foot(CoralButton main, Button second)
	{
		main.TextSize = MainTextSize;
		(_main, _second) = (main, second);
		_foot.Children.Clear();
		_foot.Children.Add(main);
		_foot.Children.Add(second);
	}

	private void Run(Func<Task> work) =>
		_ = BackgroundWork.Run(FallbackArea.Store, () => _busy.RunAsync(work), FallbackReason.StoreFailed);

	private async Task YesAsync()
	{
		_saidYes = true;
		PushSwitchState state = PushSwitchState.Off;
		// The phone's own permission dialog must not let the grown-up lock close under it. Slice 709: that dialog is all that is waited for; the topic is joined behind the scenes, so no wait shows here.
		await VisitGuard.WhileAsync("notify-permission", async () => state = await NewBooksPushController.TurnOnAsync()); // the phone's permission question does not lock
		Log($"yes state={state}");
		CountAnswer(UsageDetail.NotifyYesAnswer(state)); // the one place a yes is counted: DoneBlockedAsync (back from the phone's settings) does not count again
		if (state == PushSwitchState.BlockedByPhone)
		{
			ShowBlocked();
			return;
		}

		await _answered(true);
	}

	private async Task NotNowAsync()
	{
		// The no is saved before this call returns. Leaving the topic and deleting the token can take many seconds and is retried at every start, so the page does not wait.
		NewBooksPushController.TurnOff();
		Log("not now");
		CountAnswer(UsageDetail.NotifyNotNow);
		await _answered(false);
	}

	// Slice 692: one count per answer (Yes or Not now), through UsageCounter (production only). A page closed by the lock or the background never gets here.
	private void CountAnswer(string answer) =>
		_usage.RecordGeneral(DinoReader.Core.UsageEventName.NotifyAsk, LanguageChoice.Current(), UsageDetail.NotifyAsk(_onboarding, answer));

	private async Task DoneBlockedAsync()
	{
		await NewBooksPushController.ReadSwitchAsync(); // back from the phone's settings with them on: the topic is joined now
		Log("blocked ok");
		await _answered(true);
	}

	// The example names the newest book in the Store, title and cover together; with no Store it keeps the sample title over the tinted placeholder.
	private async Task ShowNewestBookAsync(StoreClient store)
	{
		StoreListing listing = await store.ListAsync(CancellationToken.None);
		if (listing.Status != StoreLoadStatus.Ok)
		{
			Log("example sample");
			return;
		}

		IReadOnlyList<StoreItem> items = listing.Items;
#if DEBUG
		items = DinoReader.Testing.NewBooksTestCatalogue.Apply(items);
#endif
		StoreItem? newest = items.OrderByDescending(item => item.AddedAt).FirstOrDefault();
		if (newest is null || await store.CoverPathAsync(newest, CancellationToken.None) is not { } path)
		{
			Log("example sample");
			return;
		}

		await MainThread.InvokeOnMainThreadAsync(() =>
		{
			_cover.Source = ImageSource.FromFile(path);
			_cardLine.Text = AppResources.Format(AppResources.NewBooksPush_AskCard, ShippedTitles.ShownInStore(newest, LanguageChoice.Current()));
		});
		Log($"example book {newest.Id}");
	}

	private Border ExampleCard()
	{
		var words = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { CardHeader(), _cardLine } };
		_cardRow.Add(_icon, 0);
		_cardRow.Add(words, 1);
		_cardRow.Add(_coverFrame, 2);
		return new Border
		{
			BackgroundColor = Colors.White,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = CardCorner },
			Shadow = new Shadow { Brush = new SolidColorBrush(Color.FromArgb(CardShadow)), Offset = new Point(0, 6), Radius = 18, Opacity = 1 },
			Content = _cardRow,
		};
	}

	// The app's name at the start of the line and "now" at its far end, as in the mock.
	private Grid CardHeader()
	{
		var header = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 6 };
		_cardApp.HorizontalOptions = LayoutOptions.Start; // the name can be left to right on a right-to-left page: without this it would not follow the page
		header.Add(_cardApp, 0);
		header.Add(_cardNow, 1);
		return header;
	}

	private static Border Rounded(View content) => new()
	{
		StrokeThickness = 0,
		BackgroundColor = DinoTokens.Get(DinoTokens.BrandTint),
		VerticalOptions = LayoutOptions.Center,
		Content = content,
	};

	private static void SizeRounded(Border frame, double width, double height, double corner)
	{
		frame.WidthRequest = width;
		frame.HeightRequest = height;
		frame.StrokeShape = new RoundRectangle { CornerRadius = corner };
	}

	// The bell is half as wide as its circle. Its outline is written at the size it is drawn: a scaled view blurs on iOS.
	private void SizeBell(double circle)
	{
		_circle.IsVisible = circle > 0;
		if (circle <= 0 || circle == _circle.WidthRequest)
		{
			return;
		}

		SizeRounded(_circle, circle, circle, circle / 2);
		double size = circle / 2;
		_bell.Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(BellPath(size / BellGrid))!;
		_bell.StrokeThickness = BellStroke * size / BellGrid;
		_bell.WidthRequest = size;
		_bell.HeightRequest = size;
	}

	// The mock's bell on its 24-unit grid, drawn k times as large.
	private static string BellPath(double k) => FormattableString.Invariant(
		$"M{6 * k} {16 * k}V{11 * k}a{6 * k} {6 * k} 0 0 1 {12 * k} 0V{16 * k}l{2 * k} {2 * k}H{4 * k}z M{10 * k} {20 * k}a{2 * k} {2 * k} 0 0 0 {4 * k} 0");

	private static Label CardText(string colour, bool bold, string text) => new()
	{
		Text = text,
		FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
		FontFamily = DinoFonts.ForText(text, DinoFonts.Ui),
		TextColor = DinoTokens.Get(colour),
		HorizontalTextAlignment = TextAlignment.Start,
		FlowDirection = UiFlow.ForText(text),
	};

	private static Button TextButton(string automationId, string text) => new()
	{
		AutomationId = automationId,
		Text = text,
		FontSize = 17,
		FontAttributes = FontAttributes.Bold,
		FontFamily = DinoFonts.ForText(text, DinoFonts.Ui),
		TextColor = DinoTokens.Get(DinoTokens.Brand),
		BackgroundColor = Colors.Transparent,
		BorderWidth = 0,
		MinimumHeightRequest = TextButtonHeight, // a minimum: the button grows with the phone's text size
		Padding = new Thickness(0),
	};

	/// <summary>The drawn sizes of the panel, the example card and the paragraph (boards i8_O6, px_O6, pad_O6 and duo_O6).</summary>
	private sealed record Sizes(double Circle, double PanelGap, double PanelSide, Thickness CardPadding, double CardGap, double Icon, double IconCorner, double Header, double Line, Size Cover, double Note)
	{
		private static readonly Sizes Compact = new(Circle: 120, PanelGap: 28, PanelSide: 20, new Thickness(14, 12), CardGap: 12, Icon: 40, IconCorner: 10, Header: 13, Line: 14, new Size(34, 46), Note: 15);
		private static readonly Sizes Phone = Compact with { Circle = 150, PanelGap = 32, PanelSide = 24 };
		private static readonly Sizes Tablet = new(Circle: 200, PanelGap: 36, PanelSide: 56, new Thickness(18, 16), CardGap: 14, Icon: 52, IconCorner: 12, Header: 15, Line: 18, new Size(44, 60), Note: 17);

		private static readonly Sizes Paired = Compact with { Circle = 130, PanelGap = 24, PanelSide = 40 };

		public static Sizes Of(OnboardingShape shape) => shape switch
		{
			{ Mode: OnboardingMode.Paired } => Paired,
			{ Mode: OnboardingMode.Centred } => Tablet,
			{ Split: false, Compact: false } => Phone,
			_ => Compact,
		};
	}

	private static void Log(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[NotifyAsk] {line}");
#endif
	}
}
