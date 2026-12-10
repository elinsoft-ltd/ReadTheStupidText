using DinoReader.Core;

namespace DinoReader;

/// <summary>What the lock screen shows for a read (Slice 477): nothing, the playing card (the phone's media service runs) or the paused card (Play stays on the lock screen, the service no longer holds the process).</summary>
internal enum ReadAloudCard
{
	Off,
	Playing,
	Paused,
	/// <summary>A read is starting but no sound plays yet (a slow first piece or pack load): the service holds the foreground, the card offers no Pause (there is nothing to pause yet).</summary>
	Loading,
}

/// <summary>
/// Slice 477: the pure rules of the read-aloud service (Android foreground media service and MediaSession, iOS Now Playing), apart from <c>ReadingSession</c> and the platform code so a unit test can drive them.
/// </summary>
internal static class ReadAloudRules
{
	/// <summary>The card for a session: a read that is loading or playing is the playing card (the service runs in the foreground), a paused one is the paused card, anything else (idle: the read ended, was stopped or the book was left) shows nothing and stops the service.</summary>
	public static ReadAloudCard CardFor(bool loading, bool playing, bool paused) => playing ? ReadAloudCard.Playing : loading ? ReadAloudCard.Loading : paused ? ReadAloudCard.Paused : ReadAloudCard.Off;

	/// <summary>True for the playing and loading cards: a paused read must not keep the process in the foreground (the notification stays so Play works, as an ordinary notification).</summary>
	public static bool HoldsForeground(ReadAloudCard card) => card is ReadAloudCard.Playing or ReadAloudCard.Loading;

	/// <summary>True when the card offers the Pause action: only while sound plays (while loading Pause would do nothing, so none is offered).</summary>
	public static bool OffersPause(ReadAloudCard card) => card == ReadAloudCard.Playing;

	/// <summary>True when a notification Pause or Play may act on a service: only one that already showed a card. A fresh service (the process was recreated, or a stale notification was tapped) has no page to drive it and no title, so it must stop itself, not go foreground with a blank ongoing notification.</summary>
	public static bool ControlActionApplies(bool serviceShowedCard) => serviceShowedCard;

	/// <summary>How long a StartForegroundService may stay unanswered before the platform treats the start as lost (the system itself gives 5 seconds, so 10 is generous).</summary>
	public static readonly TimeSpan StartInFlightLimit = TimeSpan.FromSeconds(10);

	/// <summary>True when a start that never reached its start command (the service was killed or destroyed first) is older than the limit, so a new start may be tried instead of waiting forever.</summary>
	public static bool StartIsStale(TimeSpan age) => age > StartInFlightLimit;

	/// <summary>How long an Off the page saw while still live waits before the service stops: an idle between two reads (a story switch, a restart) is followed by Playing within a tick and must not stop and restart the service from the background.</summary>
	public static readonly TimeSpan OffGrace = TimeSpan.FromSeconds(2);

	/// <summary>True when a card from <paramref name="generation"/> (one per page visit) comes from an older page than the one that last spoke: it is ignored, so the old page's Off cannot stop what a newer page started.</summary>
	public static bool IsStaleGeneration(long current, long generation) => generation < current;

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

/// <summary>What the Android service must do next (the answer of <see cref="ReadAloudLifecycle"/>); the platform code only executes it.</summary>
internal enum ReadAloudStep
{
	None,
	/// <summary>Ask the system for the foreground service (<c>StartForegroundService</c>).</summary>
	StartService,
	/// <summary>Show the playing card and hold the foreground.</summary>
	ShowPlaying,
	/// <summary>Show the paused card, leave the foreground, keep the notification.</summary>
	ShowPaused,
	/// <summary>Stop in <see cref="ReadAloudRules.OffGrace"/> unless another card arrives first (a transient idle between two reads is not a stop).</summary>
	StopAfterGrace,
	/// <summary>Remove everything and stop the service.</summary>
	Stop,
}

/// <summary>
/// Slice 477: the ONE state holder of the Android read-aloud service. The page only sends a card (Playing, Paused or Off) with its generation; this class alone knows whether the service is requested, has answered the
/// system's foreground promise, is in the foreground, and which card it shows. Pure (no Android types) so every transition is a unit test. A request from an older page (a lower generation) is ignored, so the old
/// page's Off cannot stop the service a newer page started. An Off that arrives before the service has gone foreground is only remembered, and applied right after StartForeground (a stop before it would crash the app).
/// </summary>
internal sealed class ReadAloudLifecycle
{
	private readonly object _gate = new();
	private long _generation;
	private long _requestedAtMs;
	private bool _requested;
	private bool _entered;
	private bool _foregrounded;
	private ReadAloudCard _desired;
	private ReadAloudCard _shown;
	private bool _offImmediate;
	private long _version;
	private string _title = string.Empty;

	public ReadAloudCard Desired { get { lock (_gate) { return _desired; } } }

	public ReadAloudCard Shown { get { lock (_gate) { return _shown; } } }

	public bool Requested { get { lock (_gate) { return _requested; } } }

	public bool Entered { get { lock (_gate) { return _entered; } } }

	public bool Foregrounded { get { lock (_gate) { return _foregrounded; } } }

	public long Generation { get { lock (_gate) { return _generation; } } }

	/// <summary>The last non-empty title asked (a blank title never replaces a real one).</summary>
	public string Title { get { lock (_gate) { return _title; } } }

	/// <summary>The page's card. <paramref name="immediate"/> is true for a real stop (the page left), false for an idle the page saw while live (it may be a gap between two reads).</summary>
	public ReadAloudStep Request(long generation, ReadAloudCard card, string title, bool immediate, long nowMs)
	{
		lock (_gate)
		{
			if (ReadAloudRules.IsStaleGeneration(_generation, generation))
			{
				return ReadAloudStep.None;
			}

			_generation = generation;
			if (card == ReadAloudCard.Off && !immediate && _desired == ReadAloudCard.Off && !_offImmediate)
			{
				return ReadAloudStep.None; // a repeated live Off: the grace already pending (or nothing to stop) must not restart, or a page that re-sends every tick never lets the stop happen
			}

			_version++;
			if (!string.IsNullOrEmpty(title))
			{
				_title = title;
			}

			_desired = card;
			_offImmediate = immediate;
			if (_requested && !_entered && ReadAloudRules.StartIsStale(TimeSpan.FromMilliseconds(nowMs - _requestedAtMs)))
			{
				_requested = false; // a start that never answered (the service was killed first): a new one may be tried
			}

			if (!_requested)
			{
				return StartOrNothing(nowMs);
			}

			return _entered ? Next() : ReadAloudStep.None; // the start is in flight: ForegroundEntered applies the latest card
		}
	}

	private ReadAloudStep StartOrNothing(long nowMs)
	{
		if (!ReadAloudRules.HoldsForeground(_desired))
		{
			return ReadAloudStep.None; // nothing runs: a paused or off card has nothing to show
		}

		_requested = true;
		_entered = false;
		_foregrounded = false;
		_shown = ReadAloudCard.Off;
		_requestedAtMs = nowMs;
		return ReadAloudStep.StartService;
	}

	private ReadAloudStep Next()
	{
		switch (_desired)
		{
			case ReadAloudCard.Playing:
			case ReadAloudCard.Loading:
				return _shown == _desired && _foregrounded ? ReadAloudStep.None : ReadAloudStep.ShowPlaying;
			case ReadAloudCard.Paused:
				return _shown == ReadAloudCard.Paused ? ReadAloudStep.None : ReadAloudStep.ShowPaused;
			default:
				return _offImmediate ? ReadAloudStep.Stop : ReadAloudStep.StopAfterGrace;
		}
	}

	/// <summary>The service's start command has run and StartForeground (the minimal notification) succeeded: the system's promise is kept, and the latest card asked meanwhile is applied (an Off then stops, after the foreground call).</summary>
	public ReadAloudStep ForegroundEntered()
	{
		lock (_gate)
		{
			if (!_requested)
			{
				_entered = true; // a start nobody asked for (a stale start): the promise is kept, then it stops
				_foregrounded = true;
				return ReadAloudStep.Stop;
			}

			_entered = true;
			_foregrounded = true;
			_shown = ReadAloudCard.Off; // the start command replaced any card with the minimal notification, so the card must be built again
			ReadAloudStep step = Next();
			return step; // the promise is kept: a live Off meanwhile waits its grace (the service schedules it), a real stop stops now
		}
	}

	/// <summary>StartForeground was refused in the start command: the service stops itself and nothing is left requested, so the next Playing asks again.</summary>
	public void ForegroundRefused() => Stopped();

	/// <summary>StartForegroundService itself threw: nothing runs.</summary>
	public void StartRefused() => Stopped();

	/// <summary>The playing card was applied (<paramref name="foregrounded"/> true) or the paused card was.</summary>
	public void Applied(ReadAloudCard card, bool foregrounded)
	{
		lock (_gate)
		{
			_shown = card;
			_foregrounded = foregrounded;
		}
	}

	/// <summary>The playing card could not hold the foreground (Android 12+ refuses a start from the background, as a lock-screen Play can be). A service that already showed a card keeps it as the paused card, never vanishing while audio resumes; a first start with no card to keep stops.</summary>
	public ReadAloudStep PlayRefused()
	{
		lock (_gate)
		{
			_foregrounded = false;
			if (_shown == ReadAloudCard.Off)
			{
				return ReadAloudStep.Stop;
			}

			_shown = ReadAloudCard.Paused;
			return ReadAloudStep.ShowPaused;
		}
	}

	/// <summary>A notification Pause or Play acts only on a service that already showed a card (a recreated process or a stale notification has no page to drive it).</summary>
	public bool ControlApplies()
	{
		lock (_gate) { return ReadAloudRules.ControlActionApplies(_shown != ReadAloudCard.Off); }
	}

	/// <summary>Play from the lock screen, a notification or a media button: re-enter the foreground in that callback (the one place the system still allows it) when the service had left it; nothing otherwise.</summary>
	public ReadAloudStep PlayPressed()
	{
		lock (_gate)
		{
			return _entered && _shown != ReadAloudCard.Off && !_foregrounded ? ReadAloudStep.ShowPlaying : ReadAloudStep.None;
		}
	}

	/// <summary>The grace after an Off ran out: stop only if nothing was asked since (the version is the Request count at scheduling) and the card is still Off.</summary>
	public ReadAloudStep GraceElapsed(long version)
	{
		lock (_gate)
		{
			return _version == version && _desired == ReadAloudCard.Off && _entered ? ReadAloudStep.Stop : ReadAloudStep.None;
		}
	}

	/// <summary>The Request count now, taken when a grace is scheduled.</summary>
	public long Version { get { lock (_gate) { return _version; } } }

	/// <summary>The service released itself or was destroyed (by us or the system): nothing runs and nothing is shown, so a stale notification action no longer passes <see cref="ControlApplies"/> and the next Playing starts a new service. The generation stays, so an older page still cannot act.</summary>
	/// <returns>True when a card was shown, so a notification may still be posted that the caller must cancel.</returns>
	public bool Stopped()
	{
		return Reset();
	}

	/// <summary>The service instance was destroyed. A newer start already in flight (requested, not yet in the foreground) belongs to the next instance, so its request is kept.</summary>
	/// <returns>True when a card was shown, so a notification may still be posted that the caller must cancel.</returns>
	public bool Destroyed()
	{
		lock (_gate)
		{
			return _requested && !_entered ? false : Reset();
		}
	}

	private bool Reset()
	{
		lock (_gate)
		{
			bool hadCard = _shown != ReadAloudCard.Off;
			_requested = false;
			_entered = false;
			_foregrounded = false;
			_shown = ReadAloudCard.Off;
			_desired = ReadAloudCard.Off;
			return hadCard;
		}
	}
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
