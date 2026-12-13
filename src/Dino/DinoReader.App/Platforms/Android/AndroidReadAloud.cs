using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace DinoReader;

/// <summary>
/// Slice 477: the Android side of <see cref="ReadAloudHost"/>. Every card goes to the one <see cref="ReadAloudLifecycle"/> (<see cref="ReadAloudService.State"/>), which says what to do: start <see cref="ReadAloudService"/> as a foreground
/// service (the app is in front at that moment: a read starts from a tap or the auto-start), or execute a step on the running one. On Android 13+ the notification permission is asked once, the first time a read starts; a "no" only hides the notification, the service still keeps the read alive.
/// </summary>
internal sealed class AndroidReadAloud : IReadAloudPlatform
{
	private const string AskedKey = "dino.readaloud.notification.asked";
	private const int PermissionRequestCode = 4771;

	public static void Install() => ReadAloudHost.Platform = new AndroidReadAloud();

	public void Show(ReadAloudCard card, string title, string? coverFile, long generation, bool immediate)
	{
		ReadAloudService.NoteCommand(); // even a repeat no-op proves the page is alive: the wake lock renews only while commands keep coming
		ReadAloudLifecycle state = ReadAloudService.State;
		ReadAloudStep step = state.Request(generation, card, title, immediate, System.Environment.TickCount64);
		switch (step)
		{
			case ReadAloudStep.StartService:
				StartService(title);
				break;
			case ReadAloudStep.StopAfterGrace:
				StopAfterGrace(state.Version);
				break;
			case ReadAloudStep.None:
				break;
			default:
				if (!ExecuteOnService(step) && step == ReadAloudStep.ShowPlaying)
				{
					Show(card, title, coverFile, generation, immediate); // the holder was reset: this Playing starts the service now, not at the next one
				}

				break;
		}
	}

	/// <summary>Slice 598 item 11: the details changed (the switch flipped, the page turned): the running service redraws the card it shows; none running means nothing shows.</summary>
	public void Refresh() => ReadAloudService.Current?.Redisplay();

	/// <returns>False when the holder thought a service ran but none does (the holder is reset then).</returns>
	private static bool ExecuteOnService(ReadAloudStep step)
	{
		if (step == ReadAloudStep.None)
		{
			return true;
		}

		if (ReadAloudService.Current is { } running)
		{
			running.Execute(step);
			return true;
		}

		ReadAloudService.State.Stopped();
		return false;
	}

	// An Off the page saw while live waits, so an idle between two reads (followed by Playing a tick later) never stops the service and restarts it from the background.
	private static void StopAfterGrace(long version)
	{
		var handler = new Handler(Looper.MainLooper!);
		handler.PostDelayed(() => ExecuteOnService(ReadAloudService.State.GraceElapsed(version)), (long)ReadAloudRules.OffGrace.TotalMilliseconds);
		// the in-flight case (the service not yet foreground) is scheduled by the service itself when ForegroundEntered answers StopAfterGrace
	}

	private static void StartService(string title)
	{
		AskNotificationPermissionOnce();
		try
		{
			Context context = global::Android.App.Application.Context;
			var intent = new Intent(context, typeof(ReadAloudService)).PutExtra(ReadAloudService.TitleExtra, title);
			context.StartForegroundService(intent);
		}
		catch (Exception ex)
		{
			// no-fallback: the system refused the foreground start (the app was not in front); logged, the read carries on in the process as before this slice
			ReadAloudService.State.StartRefused();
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
