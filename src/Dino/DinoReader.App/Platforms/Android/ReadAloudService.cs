using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics.Drawables;
using Android.Media;
using Android.Media.Session;
using Android.OS;
using DinoReader.Resources.Strings;

namespace DinoReader;

/// <summary>
/// Slice 477: the media foreground service that keeps a book reading with the phone locked on battery. While a read plays the process is a foreground service of type mediaPlayback with a MediaSession, so Android
/// does not doze or freeze it between clips (page turns ride on audio-end callbacks and a silent beat's timer). The notification and the lock-screen controls show the book's title with Pause or Play; both drive
/// <see cref="ReadAloudHost"/> (the reading page). The paused card leaves the foreground but keeps the notification so Play still works; Off (the read ended or the book was left) removes everything and stops the service.
/// It never throws into the read: a service that cannot go foreground only means the old behaviour (the read carries on in the process).
/// </summary>
[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeMediaPlayback)]
public sealed class ReadAloudService : Service
{
	internal const string ChannelId = "read_aloud";
	internal const int NotificationId = 4770;
	internal const string PauseAction = "uk.sirous.dinoreader.readaloud.PAUSE";
	internal const string PlayAction = "uk.sirous.dinoreader.readaloud.PLAY";
	internal const string CardExtra = "card";
	internal const string TitleExtra = "title";

	private MediaSession? _session;

	/// <summary>The running service, so a card change reaches it without another start (a start from the background can be refused); null when none runs.</summary>
	internal static ReadAloudService? Current { get; private set; }

	/// <summary>The latest card asked while a start is in flight (StartForegroundService is asynchronous, so <see cref="Current"/> is still null); the start reads it, never the intent's stale extras.</summary>
	internal static (ReadAloudCard Card, string Title) Pending { get; set; } = (ReadAloudCard.Off, string.Empty);

	/// <summary>True from the StartForegroundService call until the service's start command has run, or until the start is older than <see cref="ReadAloudRules.StartInFlightLimit"/> (a service killed before its start command must not block every later start).</summary>
	internal static bool StartInFlight => _startedAt != 0 && !ReadAloudRules.StartIsStale(TimeSpan.FromMilliseconds(System.Environment.TickCount64 - _startedAt));

	private static long _startedAt;

	internal static void MarkStartInFlight() => _startedAt = Math.Max(1, System.Environment.TickCount64);

	internal static void ClearStartInFlight() => _startedAt = 0;

	private string _title = string.Empty;
	private bool _shownCard;

	public override IBinder? OnBind(Intent? intent) => null;

	public override void OnCreate()
	{
		base.OnCreate();
		Current = this;
		EnsureChannel(this);
	}

	public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
	{
		Current = this; // a start delivered to an instance whose OnCreate already ran (a quick Off then start) must still be reachable
		string? action = intent?.Action;
		if ((action == PauseAction || action == PlayAction) && !ReadAloudRules.ControlActionApplies(_shownCard))
		{
			Release(); // a fresh service (process recreated, stale notification): no page drives it, so no blank ongoing notification
		}
		else if (action == PauseAction)
		{
			ReadAloudHost.RaisePauseOnMain();
		}
		else if (action == PlayAction)
		{
			ResumeForeground(); // inside the notification action's callback, where the system still allows a foreground start (Android 12+); posting to the main thread first may lose that
			ReadAloudHost.RaisePlayOnMain();
		}
		else
		{
			StartFromPending(intent);
		}

		return StartCommandResult.NotSticky;
	}

	/// <summary>The start command of <c>StartForegroundService</c>: it must reach the foreground at once (the system gives 5 seconds), then shows the latest card asked meanwhile (Paused or Off when the read already ended).</summary>
	private void StartFromPending(Intent? intent)
	{
		(ReadAloudCard card, string title) = Pending;
		try
		{
			if (string.IsNullOrEmpty(title))
			{
				title = intent?.GetStringExtra(TitleExtra) ?? string.Empty;
			}

			if (!GoForegroundFirst(title))
			{
				return;
			}

			Apply(ReadAloudCard.Playing, title);
			if (card != ReadAloudCard.Playing)
			{
				Apply(card, title); // the latest card asked while the start was in flight wins: an Off then stops the service
			}
		}
		finally
		{
			ClearStartInFlight();
		}
	}

	/// <summary>The first thing a fresh start does: a minimal notification and StartForeground, before any MediaSession work that could throw (the system kills the app if a StartForegroundService is not answered within 5 seconds). False when even that was refused; the service has then stopped itself.</summary>
	private bool GoForegroundFirst(string title)
	{
		try
		{
			Notification minimal = new Notification.Builder(this, ChannelId).SetSmallIcon(global::Android.Resource.Drawable.IcMediaPlay)!.SetContentTitle(title)!.Build()!;
			StartForegroundNow(minimal);
			return true;
		}
		catch (Exception ex)
		{
			// no-fallback: the system refused the foreground start; logged, the read carries on in the process as before this slice
			Trace($"refused {ex.GetType().Name}");
			Release();
			return false;
		}
	}

	private void StartForegroundNow(Notification notification)
	{
		if (OperatingSystem.IsAndroidVersionAtLeast(29))
		{
			StartForeground(NotificationId, notification, ForegroundService.TypeMediaPlayback); // the type must be named from Android 10; the manifest declares it for every version
		}
		else
		{
			StartForeground(NotificationId, notification);
		}
	}

	/// <summary>Play from the lock screen, a notification or a media button: the service left the foreground while paused, so it re-enters it here, in the same callback.</summary>
	internal void ResumeForeground() => Apply(ReadAloudCard.Playing, _title);

	/// <summary>Shows the card: Playing goes foreground with the session active, Paused leaves the foreground and keeps the notification, Off removes it and stops the service.</summary>
	internal void Apply(ReadAloudCard card, string title)
	{
		_title = title;
		_shownCard = card != ReadAloudCard.Off;
		try
		{
			if (card == ReadAloudCard.Off)
			{
				Release();
				return;
			}

			EnsureSession();
			Notification notification = BuildNotification(card, title);
			if (ReadAloudRules.HoldsForeground(card))
			{
				StartForegroundNow(notification);
			}
			else
			{
				StopForeground(StopForegroundFlags.Detach);
				((NotificationManager)GetSystemService(NotificationService)!).Notify(NotificationId, notification);
			}

			Trace(card == ReadAloudCard.Playing ? "foreground" : "paused-card");
		}
		catch (Exception ex)
		{
			// no-fallback: the media service is refused (the app was in the background, or the system rejected the notification); logged, the read carries on in the process as before this slice
			Trace($"refused {ex.GetType().Name}");
			Release(); // the page does not retry this card; the next state change (Pause, Play) sends a new one
		}
	}

	private void EnsureSession()
	{
		if (_session is not null)
		{
			return;
		}

		_session = new MediaSession(this, "DinoReadAloud");
		_session.SetCallback(new RemoteCallback());
		_session.Active = true;
	}

	private Notification BuildNotification(ReadAloudCard card, string title)
	{
		UpdateSession(card, title);
		bool playing = card == ReadAloudCard.Playing;
		string verb = playing ? AppResources.Reading_Pause : AppResources.Reading_Play;
		var intent = new Intent(this, typeof(ReadAloudService)).SetAction(playing ? PauseAction : PlayAction);
		PendingIntent? control = PendingIntent.GetService(this, playing ? 1 : 2, intent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
		var icon = Icon.CreateWithResource(this, playing ? global::Android.Resource.Drawable.IcMediaPause : global::Android.Resource.Drawable.IcMediaPlay);
		var action = new Notification.Action.Builder(icon!, verb, control!).Build()!;
		var builder = new Notification.Builder(this, ChannelId)
			.SetSmallIcon(global::Android.Resource.Drawable.IcMediaPlay)!
			.SetContentTitle(title)!
			.SetOngoing(playing)!
			.SetOnlyAlertOnce(true)!
			.SetVisibility(NotificationVisibility.Public)!
			.AddAction(action)!
			.SetStyle(new Notification.MediaStyle().SetMediaSession(_session!.SessionToken)!.SetShowActionsInCompactView(0))!;
		if (PackageManager?.GetLaunchIntentForPackage(PackageName!) is { } launch)
		{
			builder.SetContentIntent(PendingIntent.GetActivity(this, 0, launch, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent));
		}

		return builder.Build()!;
	}

	private void UpdateSession(ReadAloudCard card, string title)
	{
		var metadata = new MediaMetadata.Builder().PutString(MediaMetadata.MetadataKeyTitle, title)!.Build()!;
		MediaSession session = _session!;
		session.SetMetadata(metadata);
		PlaybackStateCode code = card == ReadAloudCard.Playing ? PlaybackStateCode.Playing : PlaybackStateCode.Paused;
		var state = new PlaybackState.Builder()
			.SetActions(PlaybackState.ActionPlay | PlaybackState.ActionPause | PlaybackState.ActionPlayPause)!
			.SetState(code, PlaybackState.PlaybackPositionUnknown, 1f)!
			.Build()!;
		session.SetPlaybackState(state);
	}

	private void Release()
	{
		StopForeground(StopForegroundFlags.Remove);
		((NotificationManager)GetSystemService(NotificationService)!).Cancel(NotificationId);
		_session?.Release();
		_session = null;
		if (ReferenceEquals(Current, this))
		{
			Current = null; // a start right after an Off must make a new service, not reach this dying one
		}

		StopSelf();
		Trace("off");
	}

	public override void OnDestroy()
	{
		_session?.Release();
		_session = null;
		if (ReferenceEquals(Current, this))
		{
			Current = null; // never clears a newer instance
			ClearStartInFlight();
		}

		base.OnDestroy();
	}

	internal static void EnsureChannel(Context context)
	{
		var manager = (NotificationManager)context.GetSystemService(NotificationService)!;
		if (manager.GetNotificationChannel(ChannelId) is null)
		{
			manager.CreateNotificationChannel(new NotificationChannel(ChannelId, AppResources.App_Name, NotificationImportance.Low));
		}
	}

	private static void Trace(string what)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[ReadAloud] service {what}"); // Slice 477: a device check reads which path ran (foreground, paused card, off, refused)
#endif
	}

	private sealed class RemoteCallback : MediaSession.Callback
	{
		public override void OnPlay()
		{
			Current?.ResumeForeground();
			ReadAloudHost.RaisePlayOnMain();
		}

		public override void OnPause() => ReadAloudHost.RaisePauseOnMain();
	}
}
