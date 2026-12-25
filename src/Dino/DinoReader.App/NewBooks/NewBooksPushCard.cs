using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>
/// Slice 470 item P5: the "New book notifications" card of the grown-up settings, the same white card as <see cref="UsageCountsCard"/>: a title, a helper line and one switch.
/// It starts from the saved choice, is then corrected from what the phone really allows, and while the phone blocks notifications the switch is off
/// with a note and a button that opens the phone's settings (Slice 629). Not built where there is no push (Windows, or a build with no Firebase file).
/// </summary>
public static class NewBooksPushCard
{
	private const double CardRadius = 18;
	private const double CardMinHeight = 64;
	private const double CardPadding = 14;
	private const double TitleSize = 15;
	private const double HelperSize = 12.5;
	private const double SpinnerSize = 20;

	public static Border Build(ExternalActivityGuard external)
	{
		var toggle = new ToggleSwitch { IsOn = NewBooksPushController.Prefs.Choice == PushChoice.Yes, AccessibleName = AppResources.NewBooksPush_SwitchTitle, VerticalOptions = LayoutOptions.Center, AutomationId = "NotifySwitch" };
		var spinner = new ActivityIndicator { IsRunning = false, IsVisible = false, WidthRequest = SpinnerSize, HeightRequest = SpinnerSize, VerticalOptions = LayoutOptions.Center, Color = DinoTokens.Get(DinoTokens.Body) };
		View blocked = BlockedNote(external);
		bool settingFromCode = false;
		void SetFromCode(bool value) => settingFromCode = value;
		toggle.Toggled += (_, _) =>
		{
			if (!settingFromCode)
			{
				UiUsage.Setting(UiSettings.NewBooksNotification, UiSettings.OnOff(toggle.IsOn)); // Slice 724 part D: what the grown-up chose, not what the phone allowed
			}

			if (!settingFromCode)
			{
				_ = BackgroundWork.Run(FallbackArea.Store, () => ApplyBusyAsync(toggle, spinner, blocked, SetFromCode), FallbackReason.StoreFailed);
			}
		};
		Border card = Frame(toggle, spinner, blocked);
		void Correct() => _ = BackgroundWork.Run(FallbackArea.Store, () => CorrectAsync(toggle, blocked, SetFromCode), FallbackReason.StoreFailed);
		FollowResume(card, Correct); // back from the phone's settings the card reads what the phone allows now
		Correct();
		return card;
	}

	private static void FollowResume(VisualElement card, Action resumed)
	{
		Window? window = null;
		void OnResumed(object? sender, EventArgs e) => resumed();
		card.Loaded += (_, _) =>
		{
			window = card.Window;
			if (window is not null)
			{
				window.Resumed -= OnResumed;
				window.Resumed += OnResumed;
			}
		};
		card.Unloaded += (_, _) =>
		{
			if (window is not null)
			{
				window.Resumed -= OnResumed;
			}
		};
	}

	private static async Task CorrectAsync(ToggleSwitch toggle, View blocked, Action<bool> setFromCode)
	{
		PushSwitchState state = await NewBooksPushController.ReadSwitchAsync();
		await MainThread.InvokeOnMainThreadAsync(() => Show(toggle, blocked, state, setFromCode));
	}

	// Review 1 #9: the phone's permission pop-up and the subscribe call can pass 500 ms: the switch is disabled and a spinner shows beside it until the call is done.
	private static async Task ApplyBusyAsync(ToggleSwitch toggle, ActivityIndicator spinner, View blocked, Action<bool> setFromCode)
	{
		await MainThread.InvokeOnMainThreadAsync(() => SetBusy(toggle, spinner, true));
		try
		{
			await ApplyAsync(toggle, blocked, setFromCode);
		}
		finally
		{
			await MainThread.InvokeOnMainThreadAsync(() => SetBusy(toggle, spinner, false));
		}
	}

	private static void SetBusy(ToggleSwitch toggle, ActivityIndicator spinner, bool busy)
	{
		toggle.IsEnabled = !busy;
		spinner.IsVisible = busy;
		spinner.IsRunning = busy;
	}

	private static async Task ApplyAsync(ToggleSwitch toggle, View blocked, Action<bool> setFromCode)
	{
		PushSwitchState state = PushSwitchState.Off;
		if (toggle.IsOn)
		{
			state = await NewBooksPushController.TurnOnAsync();
		}
		else
		{
			await NewBooksPushController.TurnOffAsync();
		}

		await MainThread.InvokeOnMainThreadAsync(() => Show(toggle, blocked, state, setFromCode));
	}

	// A phone that blocks notifications leaves the switch off with the note under it (Slice 629 decision 10); the saved yes stays.
	private static void Show(ToggleSwitch toggle, View blocked, PushSwitchState state, Action<bool> setFromCode)
	{
		setFromCode(true);
		toggle.IsOn = state == PushSwitchState.On;
		setFromCode(false);
		blocked.IsVisible = state == PushSwitchState.BlockedByPhone;
	}

	private static View BlockedNote(ExternalActivityGuard external)
	{
		var open = new Button
		{
			AutomationId = "NotifySwitchOpenSettings", Text = AppResources.NewBooksPush_OpenSettings, FontSize = TitleSize, FontAttributes = FontAttributes.Bold,
			TextColor = DinoTokens.Get(DinoTokens.Brand), BackgroundColor = Colors.Transparent, BorderWidth = 0, Padding = new Thickness(0), HorizontalOptions = LayoutOptions.Start,
		};
		open.Clicked += (_, _) => _ = BackgroundWork.Run(FallbackArea.Store, () => NewBooksPushSettings.OpenAsync(external), FallbackReason.StoreFailed); // no-tap-count: a kids' app sends no usage count about push
		return new VerticalStackLayout
		{
			AutomationId = "NotifySwitchBlocked",
			IsVisible = false,
			Spacing = 4,
			Children =
			{
				new Label { Text = AppResources.NewBooksPush_DeniedBody, FontSize = HelperSize, TextColor = DinoTokens.Get(DinoTokens.Body) },
				open,
			},
		};
	}

	private static Border Frame(ToggleSwitch toggle, ActivityIndicator spinner, View blocked)
	{
		var text = new VerticalStackLayout
		{
			Spacing = 2,
			VerticalOptions = LayoutOptions.Center,
			Children =
			{
				new Label { Text = AppResources.NewBooksPush_SwitchTitle, FontSize = TitleSize, FontAttributes = FontAttributes.Bold },
				new Label { Text = AppResources.NewBooksPush_SwitchSub, FontSize = HelperSize, TextColor = DinoTokens.Get(DinoTokens.Body) },
			},
		};
		var row = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 12 };
		row.Add(text, 0);
		row.Add(spinner, 1);
		row.Add(toggle, 2);
		return new Border
		{
			BackgroundColor = Colors.White,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = CardRadius },
			MinimumHeightRequest = CardMinHeight,
			Padding = CardPadding,
			Content = new VerticalStackLayout { Spacing = 8, Children = { row, blocked } },
		};
	}
}
