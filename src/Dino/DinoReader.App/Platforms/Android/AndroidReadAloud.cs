using Android.App;
using Android.Content;
using Android.Content.PM;

namespace DinoReader;

/// <summary>
/// Slice 477: the Android side of <see cref="ReadAloudHost"/>. A playing card starts <see cref="ReadAloudService"/> as a foreground service (the app is in front at that moment: a read starts from a tap or the auto-start);
/// every later card reaches the running service directly. On Android 13+ the notification permission is asked once, the first time a read starts; a "no" only hides the notification, the service still keeps the read alive.
/// </summary>
internal sealed class AndroidReadAloud : IReadAloudPlatform
{
	private const string AskedKey = "dino.readaloud.notification.asked";
	private const int PermissionRequestCode = 4771;

	public static void Install() => ReadAloudHost.Platform = new AndroidReadAloud();

	public void Show(ReadAloudCard card, string title, string? coverFile)
	{
		if (ReadAloudService.Current is { } running)
		{
			running.Apply(card, title);
			return;
		}

		if (ReadAloudService.StartInFlight)
		{
			ReadAloudService.Pending = (card, title); // the service is starting: it shows the latest card when it comes up (a quick Off must not be lost)
			return;
		}

		if (card != ReadAloudCard.Playing)
		{
			return; // nothing runs: a paused or off card has nothing to update
		}

		AskNotificationPermissionOnce();
		try
		{
			Context context = global::Android.App.Application.Context;
			ReadAloudService.Pending = (card, title);
			var intent = new Intent(context, typeof(ReadAloudService)).PutExtra(ReadAloudService.CardExtra, (int)card).PutExtra(ReadAloudService.TitleExtra, title);
			ReadAloudService.MarkStartInFlight();
			context.StartForegroundService(intent);
		}
		catch (Exception ex)
		{
			// no-fallback: the system refused the foreground start (the app was not in front); logged, the read carries on in the process as before this slice
			ReadAloudService.ClearStartInFlight();
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[ReadAloud] service start refused {ex.GetType().Name}");
#else
			System.Diagnostics.Trace.TraceError($"ReadAloudService start refused: {ex.GetType().Name}");
#endif
		}
	}

	// Android 13 and later: the notification is runtime-permissioned. Asked once per install, never again (a "no" is final; the foreground service works without it).
	private static void AskNotificationPermissionOnce()
	{
		if (!OperatingSystem.IsAndroidVersionAtLeast(33) || Preferences.Default.Get(AskedKey, false))
		{
			return;
		}

		Activity? activity = Platform.CurrentActivity;
		if (activity is null || activity.CheckSelfPermission(global::Android.Manifest.Permission.PostNotifications) == Permission.Granted)
		{
			return;
		}

		Preferences.Default.Set(AskedKey, true);
		activity.RequestPermissions([global::Android.Manifest.Permission.PostNotifications], PermissionRequestCode);
	}
}
