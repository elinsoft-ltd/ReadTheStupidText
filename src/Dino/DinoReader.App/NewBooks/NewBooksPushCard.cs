using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>
/// Slice 470 item P5: the "New book alerts" card of the grown-up settings, the same white card as <see cref="UsageCountsCard"/>: a title, a helper line and one switch.
/// It starts from the saved choice, is then corrected from what the phone really allows, and a switch turned on while the phone blocks notifications
/// goes back off with an explanation (never a dead switch). Not built where there is no push (Windows, or a build with no Firebase file).
/// </summary>
public static class NewBooksPushCard
{
	private const double CardRadius = 18;
	private const double CardMinHeight = 64;
	private const double CardPadding = 14;
	private const double TitleSize = 15;
	private const double HelperSize = 12.5;
	private const double SpinnerSize = 20;

	public static Border Build(Func<string, string, string, Task> alert)
	{
		var toggle = new ToggleSwitch { IsOn = NewBooksPushController.Prefs.Choice == PushChoice.Yes, AccessibleName = AppResources.NewBooksPush_SwitchTitle, VerticalOptions = LayoutOptions.Center };
		var spinner = new ActivityIndicator { IsRunning = false, IsVisible = false, WidthRequest = SpinnerSize, HeightRequest = SpinnerSize, VerticalOptions = LayoutOptions.Center, Color = DinoTokens.Get(DinoTokens.Body) };
		bool settingFromCode = false;
		toggle.Toggled += (_, _) => // no-tap-count: the alert choice stays on the device and is never counted (a kids' app sends no usage count about push)
		{
			if (!settingFromCode)
			{
				_ = BackgroundWork.Run(FallbackArea.Store, () => ApplyBusyAsync(toggle, spinner, alert, value => settingFromCode = value), FallbackReason.StoreFailed);
			}
		};
		_ = BackgroundWork.Run(FallbackArea.Store, () => CorrectAsync(toggle, value => settingFromCode = value), FallbackReason.StoreFailed);
		return Frame(toggle, spinner);
	}

	private static async Task CorrectAsync(ToggleSwitch toggle, Action<bool> setFromCode)
	{
		PushSwitchState state = await NewBooksPushController.ReadSwitchAsync();
		await MainThread.InvokeOnMainThreadAsync(() => SetQuietly(toggle, state == PushSwitchState.On, setFromCode));
	}

	// Review 1 #9: the phone's permission pop-up and the subscribe call can pass 500 ms: the switch is disabled and a spinner shows beside it until the call is done.
	private static async Task ApplyBusyAsync(ToggleSwitch toggle, ActivityIndicator spinner, Func<string, string, string, Task> alert, Action<bool> setFromCode)
	{
		await MainThread.InvokeOnMainThreadAsync(() => SetBusy(toggle, spinner, true));
		try
		{
			await ApplyAsync(toggle, alert, setFromCode);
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

	private static async Task ApplyAsync(ToggleSwitch toggle, Func<string, string, string, Task> alert, Action<bool> setFromCode)
	{
		if (!toggle.IsOn)
		{
			await NewBooksPushController.TurnOffAsync();
			return;
		}

		PushSwitchState state = await NewBooksPushController.TurnOnAsync();
		if (state != PushSwitchState.BlockedByPhone)
		{
			return;
		}

		await MainThread.InvokeOnMainThreadAsync(async () =>
		{
			SetQuietly(toggle, false, setFromCode);
			await alert(AppResources.NewBooksPush_DeniedTitle, AppResources.NewBooksPush_DeniedBody, AppResources.Common_Ok);
		});
	}

	private static void SetQuietly(ToggleSwitch toggle, bool on, Action<bool> setFromCode)
	{
		setFromCode(true);
		toggle.IsOn = on;
		setFromCode(false);
	}

	private static Border Frame(ToggleSwitch toggle, ActivityIndicator spinner)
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
			Content = row,
		};
	}
}
