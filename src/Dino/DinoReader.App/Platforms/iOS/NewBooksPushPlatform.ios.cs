using Foundation;
using UIKit;
using UserNotifications;
using Firebase.CloudMessaging;

namespace DinoReader;

// Slice 470 P4: Firebase Cloud Messaging over Apple's push service (APNs), topics only. GoogleService-Info.plist is added to the bundle by the csproj only when the file exists, so a build without it still runs; Available() is
// then false (no offer, no switch). Firebase's own app-delegate swizzling is off (Info.plist FirebaseAppDelegateProxyEnabled), so AppDelegate hands the APNs token over (SetApnsToken) and this file sets the notification-centre
// delegate: a tap carries the release time to NewBooksPushRouter, a notification that arrives while the app is open is not shown. The aps-environment entitlement is in Platforms/iOS/Entitlements*.plist.
internal static partial class NewBooksPushPlatform
{
	private const string ConfigResource = "GoogleService-Info";
	private static bool _installed;
	private static readonly PushCenterDelegate CenterDelegate = new();

	public static partial void Install()
	{
		if (_installed || !HasConfig())
		{
			return;
		}

		_installed = true;
		Firebase.Core.App.Configure();
		UNUserNotificationCenter.Current.Delegate = CenterDelegate;
	}

	public static partial bool Available() => HasConfig();

	private static bool HasConfig() => NSBundle.MainBundle.PathForResource(ConfigResource, "plist") is not null;

	public static partial async Task<bool> PhoneAllowsAsync()
	{
		UNNotificationSettings settings = await UNUserNotificationCenter.Current.GetNotificationSettingsAsync();
		return settings.AuthorizationStatus == UNAuthorizationStatus.Authorized;
	}

	public static partial async Task<bool> RequestPermissionAsync()
	{
		(bool granted, _) = await UNUserNotificationCenter.Current.RequestAuthorizationAsync(UNAuthorizationOptions.Alert | UNAuthorizationOptions.Sound);
		return granted;
	}

	// Review 1 #1, #2: Info.plist switches Firebase's auto-init off, so no token exists until a yes. After a yes (and at every start with a yes) auto-init goes on and the app registers for remote notifications again:
	// Apple may rotate the push token (restore, update, reinstall), and with swizzling off only this call makes AppDelegate receive the new one.
	public static partial async Task EnableAsync()
	{
		Messaging.SharedInstance.AutoInitEnabled = true;
		await MainThread.InvokeOnMainThreadAsync(UIApplication.SharedApplication.RegisterForRemoteNotifications); // asks APNs for the device token; AppDelegate passes it to Firebase
	}

	public static partial void Disable() => Messaging.SharedInstance.AutoInitEnabled = false;

	// Review 1 #4: the completion handlers are awaited (with a timeout), so the caller changes its saved topic only after Firebase confirmed; an error or timeout throws and is retried at the next start.
	public static partial Task SubscribeAsync(string topic) =>
		ConfirmAsync(done => Messaging.SharedInstance.Subscribe(topic, error => done(error))); // wrapped: compiles whether the binding's completion takes NSError or NSError?

	public static partial Task UnsubscribeAsync(string topic) =>
		ConfirmAsync(done => Messaging.SharedInstance.Unsubscribe(topic, error => done(error)));

	public static partial async Task DeleteTokenAsync()
	{
		await ConfirmAsync(done => Messaging.SharedInstance.DeleteData(error => done(error)));
		await MainThread.InvokeOnMainThreadAsync(UIApplication.SharedApplication.UnregisterForRemoteNotifications);
	}

	private static Task ConfirmAsync(Action<Action<NSError?>> start)
	{
		var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); // review 2 #7: continuations (Preferences writes) never run on Firebase's callback thread
		start(error =>
		{
			if (error is null)
			{
				finished.TrySetResult();
				return;
			}

			finished.TrySetException(new InvalidOperationException($"Firebase Messaging error {error.Code}"));
		});
		return finished.Task.WaitAsync(CallTimeout);
	}

	/// <summary>AppDelegate: Apple gave this phone its push token.</summary>
	internal static void SetApnsToken(NSData deviceToken)
	{
		if (HasConfig())
		{
			Messaging.SharedInstance.ApnsToken = deviceToken;
		}
	}

	private sealed class PushCenterDelegate : UNUserNotificationCenterDelegate
	{
		// A tap, cold or warm: the data carries the release time of the books the message announced.
		public override void DidReceiveNotificationResponse(UNUserNotificationCenter center, UNNotificationResponse response, Action completionHandler)
		{
			NSDictionary info = response.Notification.Request.Content.UserInfo;
			NewBooksPushRouter.Receive(key => info.ObjectForKey(new NSString(key))?.ToString());
			completionHandler();
		}

		// The app is open: the notification is not shown (the takeover shows on a cold start, a tap shows it from the tray).
		public override void WillPresentNotification(UNUserNotificationCenter center, UNNotification notification, Action<UNNotificationPresentationOptions> completionHandler) =>
			completionHandler(UNNotificationPresentationOptions.None);
	}
}
