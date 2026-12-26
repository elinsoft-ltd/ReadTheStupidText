using Android.App;
using Android.Content;
using Android.Gms.Extensions;
using Android.OS;
using DinoReader.Resources.Strings;
using Firebase;
using Firebase.Installations;
using Firebase.Messaging;

namespace DinoReader;

// Slice 470 P3: Firebase Cloud Messaging over topics. google-services.json is added by the csproj only when the file exists, so a build without it still compiles and runs; the app then has no default FirebaseApp
// and Available() is false (no offer, no switch). FCM shows the notification itself while the app is in the background (its "notification" message, channel from the manifest's default_notification_channel_id) and the tap
// starts MainActivity with the message's data as intent extras. A message that arrives while the app is open is not shown (nothing receives it: no FirebaseMessagingService is declared).
internal static partial class NewBooksPushPlatform
{
	public static partial void Install()
	{
		if (!Available() || !OperatingSystem.IsAndroidVersionAtLeast(26))
		{
			return;
		}

		var channel = new NotificationChannel(ChannelId, AppResources.NewBooksPush_ChannelName, NotificationImportance.Default);
		((NotificationManager)global::Android.App.Application.Context.GetSystemService(Context.NotificationService)!).CreateNotificationChannel(channel);
	}

	public static partial bool Available() => FirebaseApp.GetApps(global::Android.App.Application.Context).Count > 0;

	public static partial async Task<bool> PhoneAllowsAsync() =>
		await Permissions.CheckStatusAsync<Permissions.PostNotifications>() == PermissionStatus.Granted;

	public static partial async Task<bool> RequestPermissionAsync() =>
		await Permissions.RequestAsync<Permissions.PostNotifications>() == PermissionStatus.Granted;

	// Review 1 #1: the manifest switches FCM's auto-init off, so no token exists until a yes; this turns it on for a phone that said yes (and Disable turns it off again after a no).
	public static partial Task EnableAsync()
	{
		FirebaseMessaging.Instance.AutoInitEnabled = true;
		return Task.CompletedTask;
	}

	public static partial void Disable() => FirebaseMessaging.Instance.AutoInitEnabled = false;

	// Review 1 #4: each call is awaited (with a timeout) so the caller changes its saved topic only after the service accepted the request; a failure or timeout throws and is retried at the next start.
	public static partial Task SubscribeAsync(string topic) =>
		FirebaseMessaging.Instance.SubscribeToTopic(topic).AsAsync().WaitAsync(CallTimeout);

	public static partial Task UnsubscribeAsync(string topic) =>
		FirebaseMessaging.Instance.UnsubscribeFromTopic(topic).AsAsync().WaitAsync(CallTimeout);

	// FirebaseMessaging.DeleteToken is deprecated; deleting the installation drops its token and id at Google.
	public static partial Task DeleteTokenAsync() =>
		FirebaseInstallations.Instance.Delete().AsAsync().WaitAsync(CallTimeout);

	// Slice 744: a no on an older version never registered an Android phone (Delete calls Google only for an installation already registered), so there is no leftover here.
	public static partial Task DeleteLeftoverInstallationAsync() => Task.CompletedTask;
}
