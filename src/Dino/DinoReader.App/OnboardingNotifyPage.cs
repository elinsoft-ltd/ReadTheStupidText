using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Application.Usage;
using Sirous.Reading.Mobile.Shared.Waiting;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace DinoReader;

/// <summary>
/// Slice 629 (mocks <c>NotifyAsk</c> and <c>NotifyAskUnlock</c>): the page that asks the grown-up whether Dino may say when a new book is in, with an example of the notification. As the last onboarding step it
/// carries the step bar (13a); on an install that never answered it covers the shelf at the first unlock and has none (13b). "Yes, tell me" saves the yes and asks the phone; a phone that blocks notifications
/// shows the way to its settings instead. <c>answered</c> gets true for yes, false for "Not now" and null when 13b is closed by Back with nothing decided.
/// </summary>
internal sealed class OnboardingNotifyPage : ContentPage
{
	private const string AppName = "Dino"; // the product's name, the same in every language
	private const string AppIcon = "dino_icon.png";
	private const string Ink = "#2b2540";
	private const string Soft = "#5a5470";
	private const string CircleFill = "#ECE7FF";
	private const string CardShadow = "#1f2b2540";
	private const string BellPath = "M15 40V27.5a15 15 0 0 1 30 0V40l5 5H10z M25 50a5 5 0 0 0 10 0"; // the mock's 24-unit bell, drawn at 60
	private const double BellSize = 60;
	private const double BellStroke = 5;
	private const double CircleSize = 120;
	private const double ColumnWidth = 440;
	private const double YesTextSize = 18;

	private readonly Func<bool?, Task> _answered;
	private readonly bool _onboarding;
	private readonly UsageCounter _usage;
	private readonly ExternalActivityGuard _external;
	private bool _saidYes; // a yes was tapped: it is saved (or being saved), so closing the page now is an answer
	private readonly BusyGuard _busy = new();
	private readonly WaitOverlay _waitOverlay = DinoWait.OverPage();
	private readonly WaitController _wait;
	private readonly Label _cardLine = Text(14, Ink, bold: false, AppResources.Format(AppResources.NewBooksPush_AskCard, AppResources.NewBooksPush_AskSampleTitle), centred: false);
	private readonly Image _cover = new() { Aspect = Aspect.AspectFill };
	private readonly VerticalStackLayout _centre = new() { Spacing = 18, Padding = new Thickness(28, 0), VerticalOptions = LayoutOptions.Center };
	private readonly VerticalStackLayout _foot = new() { Spacing = 10, Padding = new Thickness(24, 0, 24, 30) };

	public OnboardingNotifyPage(StoreClient store, ExternalActivityGuard external, UsageCounter usage, bool onboarding, Func<bool?, Task> answered)
	{
		_usage = usage;
		_external = external;
		_onboarding = onboarding;
		_answered = answered;
		_wait = new WaitController(_waitOverlay, counted: false); // only a Yes waits here: a wait count would tell it from "Not now"
		NavigationPage.SetHasNavigationBar(this, false);
		SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container);
		BackgroundColor = DinoTokens.Get(DinoTokens.Cream);
		FlowDirection = UiFlow.Screen;
		AutomationId = "NotifyAskPage";
		ShowQuestion();
		Content = Frame(onboarding);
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

	private Grid Frame(bool onboarding)
	{
		var page = new Grid
		{
			MaximumWidthRequest = ColumnWidth,
			RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)],
			RowSpacing = 12,
		};
		if (onboarding)
		{
			page.Add(new OnboardingStepBar(OnboardingStep.Notifications) { Margin = new Thickness(20, 6, 20, 0) }, 0, 0);
		}

		page.Add(new ScrollView { Content = new Grid { Children = { _centre } } }, 0, 1);
		page.Add(_foot, 0, 2);
		var root = new Grid { Children = { page, _waitOverlay } };
		return root;
	}

	private void ShowQuestion()
	{
		_centre.Children.Clear();
		_centre.Children.Add(Bell());
		_centre.Children.Add(Text(26, Ink, bold: true, AppResources.NewBooksPush_OfferTitle));
		_centre.Children.Add(Text(16, Soft, bold: false, AppResources.NewBooksPush_OfferBody));
		_centre.Children.Add(new VerticalStackLayout { Spacing = 6, Children = { ExampleCard(), Text(12, Soft, bold: false, AppResources.NewBooksPush_AskExample) } });
		var yes = new CoralButton { AutomationId = "NotifyAskYes", Text = AppResources.NewBooksPush_OfferYes, TextSize = YesTextSize };
		yes.Clicked += (_, _) => Run(YesAsync); // no-tap-count: the answer is counted once (notify_ask) in YesAsync, not per tap; the onboarding step is counted by its route
		Button notNow = TextButton("NotifyAskNotNow", AppResources.NewBooksPush_OfferNo);
		notNow.Clicked += (_, _) => Run(NotNowAsync); // no-tap-count: as above
		Foot(yes, notNow);
	}

	// Decision 11: the yes is saved and the phone would not ask (or said no): the same words as the Settings card, with the way to the phone's settings.
	private void ShowBlocked()
	{
		_centre.Children.Clear();
		_centre.Children.Add(Bell());
		Label title = Text(26, Ink, bold: true, AppResources.NewBooksPush_DeniedTitle);
		title.AutomationId = "NotifyAskBlocked";
		_centre.Children.Add(title);
		_centre.Children.Add(Text(16, Soft, bold: false, AppResources.NewBooksPush_DeniedBody));
		var open = new CoralButton { AutomationId = "NotifyAskOpenSettings", Text = AppResources.NewBooksPush_OpenSettings };
		open.Clicked += (_, _) => _ = BackgroundWork.Run(FallbackArea.Store, () => NewBooksPushSettings.OpenAsync(_external), FallbackReason.StoreFailed); // no-tap-count: as above
		Button ok = TextButton("NotifyAskOk", AppResources.Common_Ok);
		ok.Clicked += (_, _) => Run(() => DoneBlockedAsync()); // no-tap-count: as above
		Foot(open, ok);
	}

	private void Foot(View first, View second)
	{
		_foot.Children.Clear();
		_foot.Children.Add(first);
		_foot.Children.Add(second);
	}

	private void Run(Func<Task> work) =>
		_ = BackgroundWork.Run(FallbackArea.Store, () => _busy.RunAsync(work), FallbackReason.StoreFailed);

	private async Task YesAsync()
	{
		_saidYes = true;
		PushSwitchState state = PushSwitchState.Off;
		await _wait.RunAsync(WaitStage.Saving, AppResources.NewBooksPush_Waiting, canCancel: false, async _ =>
		{
			// The phone's own permission dialog must not let the grown-up lock close under it.
			await LockHolds.WhileAsync("notify-permission", async () => state = await NewBooksPushController.TurnOnAsync());
			return true;
		});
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
		_ = BackgroundWork.Run(FallbackArea.Store, NewBooksPushController.TurnOffAsync, FallbackReason.StoreFailed);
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
		var words = new VerticalStackLayout
		{
			Spacing = 1,
			VerticalOptions = LayoutOptions.Center,
			Children =
			{
				CardHeader(),
				_cardLine,
			},
		};
		var row = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 12 };
		row.Add(Rounded(new Image { Source = AppIcon, Aspect = Aspect.AspectFill }, 40, 40, 10), 0);
		row.Add(words, 1);
		row.Add(Rounded(_cover, 36, 48, 6), 2);
		return new Border
		{
			BackgroundColor = Colors.White,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 20 },
			Padding = new Thickness(14, 12),
			Shadow = new Shadow { Brush = new SolidColorBrush(Color.FromArgb(CardShadow)), Offset = new Point(0, 6), Radius = 18, Opacity = 1 },
			Content = row,
		};
	}

	// The app's name at the start of the line and "now" at its far end, as in the mock.
	private static Grid CardHeader()
	{
		var header = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 6 };
		Label name = Text(13, Ink, bold: true, AppName, centred: false);
		name.HorizontalOptions = LayoutOptions.Start; // the name is left to right in every language: without this it would not follow a right-to-left page
		header.Add(name, 0);
		header.Add(Text(13, Soft, bold: false, AppResources.NewBooksPush_AskNow, centred: false), 1);
		return header;
	}

	private static Border Rounded(View content, double width, double height, double corner) => new()
	{
		WidthRequest = width,
		HeightRequest = height,
		StrokeThickness = 0,
		StrokeShape = new RoundRectangle { CornerRadius = corner },
		BackgroundColor = DinoTokens.Get(DinoTokens.BrandTint),
		VerticalOptions = LayoutOptions.Center,
		Content = content,
	};

	// A bell on a pale circle, with the app's icon over its lower right corner.
	private static Grid Bell()
	{
		var bell = new Path
		{
			Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(BellPath)!,
			Stroke = new SolidColorBrush(DinoTokens.Get(DinoTokens.Brand)),
			StrokeThickness = BellStroke,
			StrokeLineCap = PenLineCap.Round,
			StrokeLineJoin = PenLineJoin.Round,
			WidthRequest = BellSize,
			HeightRequest = BellSize,
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
		};
		var circle = new Border
		{
			WidthRequest = CircleSize,
			HeightRequest = CircleSize,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = CircleSize / 2 },
			BackgroundColor = Color.FromArgb(CircleFill),
			Content = bell,
		};
		var icon = new Border
		{
			WidthRequest = 52,
			HeightRequest = 52,
			StrokeThickness = 3,
			Stroke = new SolidColorBrush(DinoTokens.Get(DinoTokens.Cream)),
			StrokeShape = new RoundRectangle { CornerRadius = 14 },
			HorizontalOptions = LayoutOptions.End,
			VerticalOptions = LayoutOptions.End,
			Margin = new Thickness(0, 0, -8, -4),
			Content = new Image { Source = AppIcon, Aspect = Aspect.AspectFill },
		};
		return new Grid { WidthRequest = CircleSize, HeightRequest = CircleSize, HorizontalOptions = LayoutOptions.Center, Children = { circle, icon } };
	}

	private static Label Text(double size, string colour, bool bold, string text, bool centred = true) => new()
	{
		Text = text,
		FontSize = size,
		FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
		FontFamily = DinoFonts.Ui,
		TextColor = Color.FromArgb(colour),
		HorizontalTextAlignment = centred ? TextAlignment.Center : TextAlignment.Start,
		FlowDirection = UiFlow.ForText(text),
	};

	private static Button TextButton(string automationId, string text) => new()
	{
		AutomationId = automationId,
		Text = text,
		FontSize = 17,
		FontAttributes = FontAttributes.Bold,
		FontFamily = DinoFonts.Ui,
		TextColor = DinoTokens.Get(DinoTokens.Brand),
		BackgroundColor = Colors.Transparent,
		BorderWidth = 0,
		HeightRequest = 52,
		Padding = new Thickness(0),
	};

	private static void Log(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[NotifyAsk] {line}");
#endif
	}
}
