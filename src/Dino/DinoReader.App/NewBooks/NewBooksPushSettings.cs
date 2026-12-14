using DinoReader.Core;
#if ANDROID
using Android.Content;
using Android.Provider;
#elif IOS
using Foundation;
using UIKit;
#endif

namespace DinoReader;

/// <summary>Slice 629: opens the phone's own notification settings for this app, for a grown-up whose phone blocks notifications (the ask page and the Settings card).</summary>
internal static class NewBooksPushSettings
{
	// The phone's settings are a screen the app opens itself, so the grown-up pages stay (ExternalActivityGuard). Opening returns at once, so the guard is held until the app is active again.
	public static Task OpenAsync(ExternalActivityGuard external) =>
		external.IsActive ? Task.CompletedTask : external.RunAsync(OpenAndWaitForReturnAsync);

	private static async Task<bool> OpenAndWaitForReturnAsync()
	{
		if (Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault() is not { } window)
		{
			return await LaunchAsync();
		}

		var returned = new TaskCompletionSource();
		void OnActivated(object? sender, EventArgs e) => returned.TrySetResult();
		window.Activated += OnActivated;
		try
		{
			if (!await LaunchAsync())
			{
				return false;
			}

			// Settings beside the app (split screen) may never take the app away, so the wait is bounded.
			await Task.WhenAny(returned.Task, Task.Delay(AwayTracker.ExternalActivityCap));
			return true;
		}
		finally
		{
			window.Activated -= OnActivated;
		}
	}

	// False when the phone opened nothing.
	private static Task<bool> LaunchAsync()
	{
#if ANDROID
		Context context = Android.App.Application.Context;
		var intent = new Intent(Settings.ActionAppNotificationSettings);
		intent.PutExtra(Settings.ExtraAppPackage, context.PackageName);
		intent.AddFlags(ActivityFlags.NewTask);
		context.StartActivity(intent);
		return Task.FromResult(true);
#elif IOS
		// The notification page itself exists from iOS 16; iOS 15 opens the app's settings page, which holds Notifications.
		NSString address = OperatingSystem.IsIOSVersionAtLeast(16) ? UIApplication.OpenNotificationSettingsUrl : UIApplication.OpenSettingsUrlString;
		return UIApplication.SharedApplication.OpenUrlAsync(new NSUrl(address.ToString()), new UIApplicationOpenUrlOptions());
#else
		return Task.FromResult(false);
#endif
	}
}
