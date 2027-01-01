using Foundation;
using Sirous.Reading.Mobile.Shared;

namespace DinoReader;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

	// Marks the pack folder as excluded from backups before any download (as the RTST app does); Dino downloads no voice pack since Slice 278, the shared call is harmless.
	public override bool FinishedLaunching(UIKit.UIApplication application, NSDictionary? launchOptions)
	{
		IosPackStorage.ExcludePacksFromBackup();
		IosSystemTheme.Install(); // Slice 646 item 7: the phone's own light/dark style, which MAUI's window override hides
		IosNowPlaying.Install(); // Slice 477: the lock screen's Now Playing card and Play/Pause for a read
		NewBooksPushPlatform.Install(); // Slice 470 P4: Firebase and the notification-centre delegate must be set before launch ends, so a tap that started the app is delivered
		TrialReminderPlatform.Install(); // Slice 777 part B: wraps the delegate the push install set (or none), so the reminder's tap is delivered with or without Firebase
		_ = StoreKit2Bridge.Load(); // Slice 390: the Transaction.updates listener runs from launch, so an Ask to Buy approval or renewal arriving before the first refresh is not finished unseen (the first refresh reads Apple's list anyway)
		return base.FinishedLaunching(application, launchOptions);
	}

	// Slice 470 P4: Firebase's own swizzling is off (Info.plist), so Apple's push token is handed over here. Same [Export] reason as below: there is no base method to override.
	[Export("application:didRegisterForRemoteNotificationsWithDeviceToken:")]
	public void RegisteredForRemoteNotifications(UIKit.UIApplication application, NSData deviceToken) =>
		NewBooksPushPlatform.SetApnsToken(deviceToken);

	// Slice 183: the system relaunched the app for a finished background pack download; the downloader calls the handler when its events are done.
	// MauiUIApplicationDelegate derives from UIResponder and only implements IUIApplicationDelegate, so there is no base method to
	// override: the [Export] on this one is what registers the selector (an override fails to compile: CS0115).
	[Export("application:handleEventsForBackgroundURLSession:completionHandler:")]
	public void HandleEventsForBackgroundUrl(UIKit.UIApplication application, string sessionIdentifier, Action completionHandler) =>
		IosBackgroundDownloader.HandleEventsForBackgroundUrl(completionHandler);
}
