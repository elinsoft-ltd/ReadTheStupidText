using DinoReader.Core;

namespace DinoReader;

/// <summary>What the lock screen shows for a read (Slice 477): nothing, the playing card (the phone's media service runs) or the paused card (Play stays on the lock screen, the service no longer holds the process).</summary>
internal enum ReadAloudCard
{
	Off,
	Playing,
	Paused,
}

/// <summary>
/// Slice 477: the pure rules of the read-aloud service (Android foreground media service and MediaSession, iOS Now Playing), apart from <c>ReadingSession</c> and the platform code so a unit test can drive them.
/// </summary>
internal static class ReadAloudRules
{
	/// <summary>The card for a session: a read that is loading or playing is the playing card (the service runs in the foreground), a paused one is the paused card, anything else (idle: the read ended, was stopped or the book was left) shows nothing and stops the service.</summary>
	public static ReadAloudCard CardFor(bool loadingOrPlaying, bool paused) => loadingOrPlaying ? ReadAloudCard.Playing : paused ? ReadAloudCard.Paused : ReadAloudCard.Off;

	/// <summary>True only for the playing card: a paused read must not keep the process in the foreground (the notification stays so Play works, as an ordinary notification).</summary>
	public static bool HoldsForeground(ReadAloudCard card) => card == ReadAloudCard.Playing;

	/// <summary>True when a notification Pause or Play may act on a service: only one that already showed a card. A fresh service (the process was recreated, or a stale notification was tapped) has no page to drive it and no title, so it must stop itself, not go foreground with a blank ongoing notification.</summary>
	public static bool ControlActionApplies(bool serviceShowedCard) => serviceShowedCard;

	/// <summary>How long a StartForegroundService may stay unanswered before the platform treats the start as lost (the system itself gives 5 seconds, so 10 is generous).</summary>
	public static readonly TimeSpan StartInFlightLimit = TimeSpan.FromSeconds(10);

	/// <summary>True when a start that never reached its start command (the service was killed or destroyed first) is older than the limit, so a new start may be tried instead of waiting forever.</summary>
	public static bool StartIsStale(TimeSpan age) => age > StartInFlightLimit;

	/// <summary>True when the lock screen's Pause does something: only a read that is playing is paused (a second press, or one while loading, changes nothing).</summary>
	public static bool PauseApplies(bool playing) => playing;

	/// <summary>True when the lock screen's Play does something: only a paused read resumes.</summary>
	public static bool PlayApplies(bool paused) => paused;

	/// <summary>
	/// The reason a stop is counted with. A book left while the window is stopped (lock, screen off, Home) was not left by the user: the OS took the page away, so the stop is <see cref="ReadStopReason.WindowStopped"/>
	/// (the Worker has accepted that detail since Slice 250, never emitted until now). Every other reason is kept as it is.
	/// </summary>
	public static ReadStopReason StopReasonFor(ReadStopReason reason, bool windowStopped) => reason == ReadStopReason.LeftBook && windowStopped ? ReadStopReason.WindowStopped : reason;
}

/// <summary>
/// Slice 477: counts the pages a read moved to while the window was stopped (the phone locked or the screen off), for the <c>read_stopped</c> count. A page counts once per move, not once per sentence on it.
/// </summary>
internal sealed class LockedPageTally
{
	private readonly object _gate = new(); // SetLocked runs on the main thread, NotePage on the sentence callback's thread
	private bool _locked;
	private int _lastPage = -1;
	private int _count;

	/// <summary>Pages reached while locked since the last <see cref="Reset"/>.</summary>
	public int Count
	{
		get { lock (_gate) { return _count; } }
	}

	public void SetLocked(bool locked)
	{
		lock (_gate) { _locked = locked; }
	}

	/// <summary>The read is now on <paramref name="page"/>; counted when it differs from the last page seen and the window is stopped.</summary>
	public void NotePage(int page)
	{
		lock (_gate)
		{
			if (page != _lastPage && _locked && _lastPage >= 0)
			{
				_count++;
			}

			_lastPage = page;
		}
	}

	/// <summary>A new read starts: no pages counted, no page seen.</summary>
	public void Reset()
	{
		lock (_gate)
		{
			_count = 0;
			_lastPage = -1;
		}
	}
}
