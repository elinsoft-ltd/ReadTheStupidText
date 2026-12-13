using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Media;
using Android.Media.Session;
using Android.OS;
using DinoReader.Core.Playlists;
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
	internal const string PreviousAction = "uk.sirous.dinoreader.readaloud.PREVIOUS"; // Slice 598 item 11: the playlist card's previous story
	internal const string NextAction = "uk.sirous.dinoreader.readaloud.NEXT";
	internal const string HiddenChannelId = "read_aloud_hidden"; // Slice 598 item 11: the lowest-importance channel of a playlist read whose lock-screen card is off (a channel's importance cannot change once made)
	internal const string TitleExtra = "title";

	/// <summary>The one state holder (Slice 477 redesign): whether a service is requested, in the foreground, which card it shows, and which page may speak. Static because a service instance can be destroyed and a new one created while the page keeps asking.</summary>
	internal static ReadAloudLifecycle State { get; } = new();

	/// <summary>The running service, so a step reaches it without another start; null when none runs.</summary>
	internal static ReadAloudService? Current { get; private set; }

	internal const string SessionTag = "DinoReadAloud";

	/// <summary>Safety net: a lock never held longer than this without the renew loop renewing it, and that loop renews only while the page keeps sending card commands.</summary>
	private static readonly long WakeLockTimeoutMs = (long)TimeSpan.FromMinutes(5).TotalMilliseconds;

	private MediaSession? _session;
	/// <summary>The page must have sent some card command (even a repeat no-op) within this long, else the renew loop lets the lock go (a dead page frees the CPU).</summary>
	private static readonly long CommandFreshMs = (long)TimeSpan.FromMinutes(10).TotalMilliseconds;

	private static long _lastCommandMs = System.Environment.TickCount64;

	internal static void NoteCommand() => Interlocked.Exchange(ref _lastCommandMs, System.Environment.TickCount64);

	private PowerManager.WakeLock? _wakeLock;
	private bool _destroyed;
	private readonly Handler _renew = new(Looper.MainLooper!);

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
		if (action is PauseAction or PlayAction or PreviousAction or NextAction)
		{
			HandleControl(action, startId);
		}
		else
		{
			HandleStart(intent);
		}

		return StartCommandResult.NotSticky;
	}

	/// <summary>A notification Pause or Play. A fresh service (process recreated, stale notification) has no page to drive it: it stops itself quietly (it was started by an ordinary start, with no foreground promise).</summary>
	private void HandleControl(string action, int startId)
	{
		if (!State.ControlApplies())
		{
			if (State.Requested)
			{
				return; // a start is in flight: a service class has one instance, so the start command comes to this very instance, which keeps the foreground promise
			}

			CancelNotification(); // a stale card (the old service died while paused) whose Play would do nothing: remove it
			if (ReferenceEquals(Current, this))
			{
				Current = null; // no start in flight: this instance is only dying
			}

			StopSelf(startId); // only if no later start arrived meanwhile
			return;
		}

		switch (action)
		{
			case PlayAction:
				Execute(State.PlayPressed()); // inside the notification action's callback, where the system still allows a foreground start (Android 12+)
				ReadAloudHost.RaisePlayOnMain();
				break;
			case PreviousAction:
				ReadAloudHost.RaisePreviousOnMain();
				break;
			case NextAction:
				ReadAloudHost.RaiseNextOnMain();
				break;
			default:
				ReadAloudHost.RaisePauseOnMain();
				break;
		}
	}

	/// <summary>Slice 598 item 11: draws the card that shows again with the current <see cref="ReadAloudHost.Details"/> (the switch flipped, the page turned, a new story). The playing card goes through the foreground path, the paused one through a plain notify; nothing shows, nothing is drawn.</summary>
	internal void Redisplay()
	{
		switch (State.Shown)
		{
			case ReadAloudCard.Playing or ReadAloudCard.Loading:
				ShowPlaying();
				break;
			case ReadAloudCard.Paused:
				ShowPaused();
				break;
		}
	}

	/// <summary>The start command of <c>StartForegroundService</c>: StartForeground comes first, before anything that could throw (the system crashes the app if the promise is not kept within 5 seconds); then the state holder says what the latest card asked meanwhile needs.</summary>
	private void HandleStart(Intent? intent)
	{
		if (!GoForegroundFirst(intent?.GetStringExtra(TitleExtra) ?? State.Title))
		{
			return;
		}

		Execute(State.ForegroundEntered());
	}

	/// <summary>A minimal notification and StartForeground. False when even that was refused: the holder is reset and the service has stopped itself (stopping also ends the foreground promise).</summary>
	private bool GoForegroundFirst(string title)
	{
		try
		{
			Notification minimal = new Notification.Builder(this, ChannelFor(ReadAloudHost.Details.Mode)).SetSmallIcon(global::Android.Resource.Drawable.IcMediaPlay)!.SetContentTitle(title)!.Build()!;
			StartForegroundNow(minimal);
			return true;
		}
		catch (Exception ex)
		{
			// no-fallback: the system refused the foreground start; logged, the read carries on in the process as before this slice
			Trace($"refused {ex.GetType().Name}");
			if (ReferenceEquals(Current, this)) // a superseded instance must not reset what a newer in-flight start owns
			{
				State.ForegroundRefused();
				Current = null;
			}

			StopSelf();
			return false;
		}
	}

	/// <summary>Executes what <see cref="ReadAloudLifecycle"/> decided. Never throws into the read.</summary>
	internal void Execute(ReadAloudStep step)
	{
		switch (step)
		{
			case ReadAloudStep.ShowPlaying:
				ShowPlaying();
				break;
			case ReadAloudStep.ShowPaused:
				ShowPaused();
				break;
			case ReadAloudStep.Stop:
				Release();
				break;
			case ReadAloudStep.StopAfterGrace:
				ScheduleGrace();
				break;
		}
	}

	/// <summary>A live Off that arrived while the start was in flight: wait the grace, then stop only if no card came since.</summary>
	private void ScheduleGrace()
	{
		long version = State.Version;
		new Handler(Looper.MainLooper!).PostDelayed(() =>
		{
			if (ReferenceEquals(Current, this))
			{
				Execute(State.GraceElapsed(version));
			}
		}, (long)ReadAloudRules.OffGrace.TotalMilliseconds);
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

	/// <summary>The playing card: the session active, the foreground held. A refusal (Android 12+ from the background, as a lock-screen Play can be) keeps a card that was already shown as the paused card, never vanishing while audio resumes.</summary>
	private void ShowPlaying()
	{
		try
		{
			EnsureSession();
			ReadAloudCard card = State.Desired == ReadAloudCard.Loading ? ReadAloudCard.Loading : ReadAloudCard.Playing;
			StartForegroundNow(BuildNotification(card, State.Title));
			State.Applied(card, foregrounded: true);
			HoldWakeLock();
			Trace("foreground");
		}
		catch (Exception ex)
		{
			// no-fallback: the foreground was refused; logged, and the holder decides whether the shown card stays as a paused card or the service stops
			Trace($"refused {ex.GetType().Name}");
			Execute(State.PlayRefused());
		}
	}

	/// <summary>The paused card: leaves the foreground, keeps the notification so Play still works.</summary>
	private void ShowPaused()
	{
		try
		{
			EnsureSession();
			ReleaseWakeLock();
			Notification notification = BuildNotification(ReadAloudCard.Paused, State.Title);
			StopForeground(StopForegroundFlags.Detach);
			((NotificationManager)GetSystemService(NotificationService)!).Notify(NotificationId, notification);
			State.Applied(ReadAloudCard.Paused, foregrounded: false);
			Trace("paused-card");
		}
		catch (Exception ex)
		{
			// no-fallback: the system rejected the notification; logged, the service stops and the next Playing starts a new one
			Trace($"refused {ex.GetType().Name}");
			Release();
		}
	}

	/// <summary>A partial wake lock while the read plays: the silent beat between clips is a timer, which a foreground service alone does not keep running with the screen off. Acquired once, renewed (timeout restarted) on each Playing card; never throws into the read.</summary>
	private void HoldWakeLock()
	{
		if (Looper.MyLooper() != Looper.MainLooper)
		{
			_renew.Post(HoldWakeLock); // every wake-lock change runs on the main looper, in call order, so none races another
			return;
		}

		if (_destroyed)
		{
			return;
		}

		try
		{
			_wakeLock ??= ((PowerManager?)GetSystemService(PowerService))?.NewWakeLock(WakeLockFlags.Partial, SessionTag + ":wake");
			if (_wakeLock is not null)
			{
				_wakeLock.SetReferenceCounted(false); // one Release always frees it, however many Playing cards renewed it
				_wakeLock.Acquire(WakeLockTimeoutMs);
				_renew.RemoveCallbacks(RenewWakeLock);
				_renew.PostDelayed(RenewWakeLock, WakeLockTimeoutMs / 2); // a repeated Playing card is a no-op, so the lock renews itself while the read plays
			}
		}
		catch (Exception ex)
		{
			// no-fallback: the wake lock was refused; logged, the read carries on as before this lock
			Trace($"wakelock failed {ex.GetType().Name}");
		}
	}

	private void RenewWakeLock()
	{
		bool pageAlive = System.Environment.TickCount64 - Interlocked.Read(ref _lastCommandMs) < CommandFreshMs;
		if (ReferenceEquals(Current, this) && pageAlive && State.Shown is ReadAloudCard.Playing or ReadAloudCard.Loading)
		{
			HoldWakeLock();
		}
		else
		{
			ReleaseWakeLock(); // no live page driving this card: stop renewing
		}
	}

	private void ReleaseWakeLock()
	{
		if (Looper.MyLooper() != Looper.MainLooper)
		{
			_renew.Post(ReleaseWakeLock);
			return;
		}

		_renew.RemoveCallbacks(RenewWakeLock);
		try
		{
			if (_wakeLock?.IsHeld == true)
			{
				_wakeLock.Release();
			}
		}
		catch (Exception ex)
		{
			// no-fallback: the release failed; logged, the safety timeout frees the lock
			Trace($"wakelock release failed {ex.GetType().Name}");
		}
	}

	/// <summary>Slice 598 item 11: a media session exists only while the card shows its media parts; a playlist read with the lock-screen switch off has none (mock LockScreenHidden), so nothing media-like reaches the lock screen.</summary>
	private void EnsureSession()
	{
		if (!LockScreenCardRules.HasMediaCard(ReadAloudHost.Details.Mode))
		{
			DropSession();
			return;
		}

		if (_session is not null)
		{
			return;
		}

		_session = new MediaSession(this, SessionTag);
		_session.SetCallback(new RemoteCallback());
		_session.Active = true;
		Trace("media session on");
	}

	private void DropSession()
	{
		if (_session is null)
		{
			return;
		}

		Trace("media session off");

		_session.Active = false;
		_session.Release();
		_session = null;
	}

	private static string ChannelFor(LockScreenMode mode) => LockScreenCardRules.HasMediaCard(mode) ? ChannelId : HiddenChannelId;

	private Notification BuildNotification(ReadAloudCard card, string title)
	{
		ReadAloudDetails details = ReadAloudHost.Details;
		Notification.Builder builder = LockScreenCardRules.HasMediaCard(details.Mode) ? BuildMediaCard(card, title, details) : BuildHiddenCard(card, title);
		if (PackageManager?.GetLaunchIntentForPackage(PackageName!) is { } launch)
		{
			builder.SetContentIntent(PendingIntent.GetActivity(this, 0, launch, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent));
		}

		return builder.Build()!;
	}

	// Mock LockScreenHidden (7b): lowest importance, silent, secret on the lock screen, no actions, no style, no session.
	private Notification.Builder BuildHiddenCard(ReadAloudCard card, string title)
	{
		Trace("hidden card");
		return new Notification.Builder(this, HiddenChannelId)
			.SetSmallIcon(global::Android.Resource.Drawable.IcMediaPlay)!
			.SetContentTitle(title)!
			.SetOngoing(ReadAloudRules.HoldsForeground(card))!
			.SetOnlyAlertOnce(true)!
			.SetVisibility(NotificationVisibility.Secret)!;
	}

	// Mock LockScreen (7a) and the Slice 477 shelf-book card: a MediaStyle notification on the session. A playlist adds previous and next around Pause or Play, the cover and the playlist line.
	private Notification.Builder BuildMediaCard(ReadAloudCard card, string title, ReadAloudDetails details)
	{
		UpdateSession(card, title, details);
		Trace("media card");
		var builder = new Notification.Builder(this, ChannelId)
			.SetSmallIcon(global::Android.Resource.Drawable.IcMediaPlay)!
			.SetContentTitle(title)!
			.SetOngoing(ReadAloudRules.HoldsForeground(card))!
			.SetOnlyAlertOnce(true)!
			.SetVisibility(NotificationVisibility.Public)!;
		if (!string.IsNullOrEmpty(details.Line))
		{
			builder.SetContentText(details.Line);
		}

		if (CoverBitmap(details.CoverFile) is { } cover)
		{
			builder.SetLargeIcon(cover);
		}

		var style = new Notification.MediaStyle().SetMediaSession(_session!.SessionToken)!;
		style.SetShowActionsInCompactView(AddActions(builder, card, details));
		return builder.SetStyle(style)!;
	}

	/// <summary>Adds the card's buttons and returns the indices to show when the card is small: previous, Pause or Play and next for a playlist; Pause or Play alone for a shelf book; none while loading (Pause would do nothing yet).</summary>
	private int[] AddActions(Notification.Builder builder, ReadAloudCard card, ReadAloudDetails details)
	{
		var shown = new List<int>();
		int index = 0;
		if (LockScreenCardRules.ShowsQueueControls(details.Mode) && details.HasPrevious)
		{
			builder.AddAction(BuildAction(PreviousAction, 3, global::Android.Resource.Drawable.IcMediaPrevious, AppResources.Playlists_PreviousStory));
			shown.Add(index++);
		}

		if (card != ReadAloudCard.Loading)
		{
			bool pause = ReadAloudRules.OffersPause(card);
			builder.AddAction(BuildAction(pause ? PauseAction : PlayAction, pause ? 1 : 2, pause ? global::Android.Resource.Drawable.IcMediaPause : global::Android.Resource.Drawable.IcMediaPlay, pause ? AppResources.Reading_Pause : AppResources.Reading_Play));
			shown.Add(index++);
		}

		if (LockScreenCardRules.ShowsQueueControls(details.Mode) && details.HasNext)
		{
			builder.AddAction(BuildAction(NextAction, 4, global::Android.Resource.Drawable.IcMediaNext, AppResources.Playlists_NextStory));
			shown.Add(index);
		}

		return [.. shown];
	}

	private Notification.Action BuildAction(string action, int requestCode, int iconResource, string verb)
	{
		var intent = new Intent(this, typeof(ReadAloudService)).SetAction(action);
		PendingIntent? control = PendingIntent.GetService(this, requestCode, intent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
		return new Notification.Action.Builder(Icon.CreateWithResource(this, iconResource)!, verb, control!).Build()!;
	}

	private void UpdateSession(ReadAloudCard card, string title, ReadAloudDetails details)
	{
		MediaMetadata.Builder metadata = new MediaMetadata.Builder().PutString(MediaMetadata.MetadataKeyTitle, title)!;
		if (!string.IsNullOrEmpty(details.Line))
		{
			metadata.PutString(MediaMetadata.MetadataKeyArtist, details.Line);
		}

		if (details.DurationMs > 0)
		{
			metadata.PutLong(MediaMetadata.MetadataKeyDuration, details.DurationMs);
		}

		if (CoverBitmap(details.CoverFile) is { } cover)
		{
			metadata.PutBitmap(MediaMetadata.MetadataKeyAlbumArt, cover);
		}

		MediaSession session = _session!;
		session.SetMetadata(metadata.Build()!);
		session.SetPlaybackState(BuildPlaybackState(card, details));
	}

	private static PlaybackState BuildPlaybackState(ReadAloudCard card, ReadAloudDetails details)
	{
		PlaybackStateCode code = card switch
		{
			ReadAloudCard.Playing => PlaybackStateCode.Playing,
			ReadAloudCard.Loading => PlaybackStateCode.Buffering,
			_ => PlaybackStateCode.Paused,
		};
		long actions = card == ReadAloudCard.Loading ? 0L : PlaybackState.ActionPlay | PlaybackState.ActionPause | PlaybackState.ActionPlayPause;
		if (LockScreenCardRules.ShowsQueueControls(details.Mode))
		{
			actions |= (details.HasPrevious ? PlaybackState.ActionSkipToPrevious : 0L) | (details.HasNext ? PlaybackState.ActionSkipToNext : 0L);
		}

		long position = LockScreenCardRules.ShowsQueueControls(details.Mode) ? details.PositionMs : PlaybackState.PlaybackPositionUnknown;
		const float NoClock = 0f; // the read has no clock: the bar shows the page reached and never runs by itself
		return new PlaybackState.Builder().SetActions(actions)!.SetState(code, position, NoClock)!.Build()!;
	}

	private static string? _coverPath;
	private static Bitmap? _cover;

	private const int CoverMaxSide = 512;

	/// <summary>The cover shrunk to fit the lock screen's card, kept for the book that shows it (a page turn redraws the card and must not decode the picture again). Null for no cover or one that cannot be read.</summary>
	private static Bitmap? CoverBitmap(string? file)
	{
		if (string.IsNullOrEmpty(file))
		{
			return null;
		}

		if (file == _coverPath)
		{
			return _cover;
		}

		try
		{
			var bounds = new BitmapFactory.Options { InJustDecodeBounds = true };
			BitmapFactory.DecodeFile(file, bounds);
			var options = new BitmapFactory.Options { InSampleSize = Math.Max(1, Math.Max(bounds.OutWidth, bounds.OutHeight) / CoverMaxSide) };
			_cover = BitmapFactory.DecodeFile(file, options);
		}
		catch (Exception ex)
		{
			// no-fallback: an unreadable cover only means a card without a picture; logged
			_cover = null;
			Trace($"cover failed {ex.GetType().Name}");
		}

		_coverPath = file;
		return _cover;
	}

	private void Release()
	{
		ReleaseWakeLock();
		try
		{
			if (ReferenceEquals(Current, this)) // a superseded instance must not remove the newer one's card
			{
				StopForeground(StopForegroundFlags.Remove);
				CancelNotification();
			}

			_session?.Release();
		}
		catch (Exception ex)
		{
			// no-fallback: tearing the card down failed; logged, the holder is still reset and the service still stops below
			Trace($"release failed {ex.GetType().Name}");
		}
		finally
		{
			_session = null;
			if (ReferenceEquals(Current, this))
			{
				Current = null; // a start right after an Off must make a new service, not reach this dying one
				State.Stopped(); // nothing shown any more: a stale lock-screen action no longer applies, the next Playing starts a new service
			}

			StopSelf();
			Trace("off");
		}
	}

	private void CancelNotification()
	{
		try
		{
			((NotificationManager?)GetSystemService(NotificationService))?.Cancel(NotificationId);
		}
		catch (Exception ex)
		{
			// no-fallback: the cancel failed; logged, the notification stays until swiped
			Trace($"cancel failed {ex.GetType().Name}");
		}
	}

	public override void OnTaskRemoved(Intent? rootIntent)
	{
		Release(); // the app was swiped away (a user quit), playing or paused: the card's controls have no page to drive any more

		base.OnTaskRemoved(rootIntent);
	}

	public override void OnDestroy()
	{
		_destroyed = true;
		ReleaseWakeLock();
		_session?.Release();
		_session = null;
		if (ReferenceEquals(Current, this))
		{
			Current = null; // never clears a newer instance
			if (State.Destroyed())
			{
				CancelNotification(); // the system destroyed us while a (paused) card showed: its Play would do nothing
			}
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

		if (manager.GetNotificationChannel(HiddenChannelId) is null)
		{
			var hidden = new NotificationChannel(HiddenChannelId, AppResources.App_Name, NotificationImportance.Min);
			hidden.SetSound(null, null); // silent, and no lock-screen content (the notification itself is also secret)
			hidden.LockscreenVisibility = NotificationVisibility.Secret;
			manager.CreateNotificationChannel(hidden);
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
			Current?.Execute(State.PlayPressed());
			ReadAloudHost.RaisePlayOnMain();
		}

		public override void OnPause() => ReadAloudHost.RaisePauseOnMain();

		public override void OnSkipToPrevious() => ReadAloudHost.RaisePreviousOnMain();

		public override void OnSkipToNext() => ReadAloudHost.RaiseNextOnMain();
	}
}
