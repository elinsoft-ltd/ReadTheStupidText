namespace DinoReader.Core;

/// <summary>Why the shelf locked (Slice 418): the timer ran out, or a grown-up tapped the lock. Decides which short message shows.</summary>
public enum LockReason
{
    Timer,
    ByHand,
}

/// <summary>The part of the app the grown-up is in (Slice 691): decides how long the lock stays open. <see cref="None"/> is any place that is not a grown-up place (a story, the gate, onboarding).</summary>
public enum LockArea
{
    None,
    GrownUp,
    Store,
}

/// <summary>
/// Which taps count as a grown-up tap for the lock's timer (Slice 418 decision 13): a press inside the grown-up places (the unlocked shelf's Books tab, Store, Settings, their sub-pages, Record, Backup, ...). Reading, turning pages,
/// the reading-language button and a tap on a cover (which reads) do not. Pure on the screen and control names the usage counts already carry (<see cref="UiScreens"/>, <see cref="UiControls"/>).
/// </summary>
public static class LockTapRules
{
    private static readonly HashSet<string> GrownUpScreens =
    [
        UiScreens.CornerBooks, UiScreens.CornerStore, UiScreens.CornerSettings, UiScreens.CornerPlaylists, UiScreens.StoryLanguages, UiScreens.Language, UiScreens.ReadingSpeed, UiScreens.AnimalSounds, UiScreens.Music,
        UiScreens.RecordIntro, UiScreens.Record, UiScreens.Backup, UiScreens.UsageCounts, UiScreens.About, UiScreens.ReportProblem, UiScreens.DropLanguage,
    ];

    /// <summary>True for a screen that is a grown-up place: any press, toggle, drag or key there (not on a cover) counts as a grown-up tap.</summary>
    public static bool IsGrownUpScreen(string screen) => GrownUpScreens.Contains(screen);

    /// <summary>
    /// The lock's area for <paramref name="screen"/> (Slice 691): the Store tab, or any screen while a free preview is on top of it, is <see cref="LockArea.Store"/> (2 minutes); the other grown-up screens are
    /// <see cref="LockArea.GrownUp"/> (30 seconds); a story, the gate and onboarding are <see cref="LockArea.None"/>.
    /// </summary>
    public static LockArea AreaOf(string screen, bool previewOnTop)
    {
        if (previewOnTop || screen == UiScreens.CornerStore)
        {
            return LockArea.Store;
        }

        return IsGrownUpScreen(screen) ? LockArea.GrownUp : LockArea.None;
    }

    /// <summary>True when any touch (a tap on an empty spot, a scroll, a swipe) on <paramref name="screen"/> restarts the lock's time: every grown-up place and a free preview on top of the Store.</summary>
    public static bool TouchCounts(string screen, bool previewOnTop) => AreaOf(screen, previewOnTop) != LockArea.None;

    /// <summary>True when a press of <paramref name="control"/> on <paramref name="screen"/> is the child's (a cover, the highlight's Play, the reading-language button and its list on the Books list): the touch that began it must not have restarted the time.</summary>
    public static bool IsChildPress(string screen, string control) =>
        screen == UiScreens.CornerBooks && control is UiControls.Book or UiControls.Language or UiControls.Play or UiControls.NotReady; // Slice 596: a cover still downloading is a cover too

    /// <summary>
    /// True when a key press on <paramref name="screen"/> is a grown-up tap (decision 13): only inside Store, Settings, their sub-pages, a ••• sheet or the reorder mode (<paramref name="sheetOrReorderOpen"/>).
    /// A key on the Books list or in the reader (arrows between covers, Esc, Enter on a cover) is the child's and never resets the timer.
    /// </summary>
    public static bool IsGrownUpKey(string screen, bool sheetOrReorderOpen) =>
        IsGrownUpScreen(screen) && (screen != UiScreens.CornerBooks || sheetOrReorderOpen);

    /// <summary>True when a press of <paramref name="control"/> on <paramref name="screen"/> is a grown-up tap.</summary>
    public static bool IsGrownUpTap(string screen, string control)
    {
        if (!IsGrownUpScreen(screen))
        {
            return false;
        }

        return !IsChildPress(screen, control); // Slice 461: the highlight's Play is a read, like a cover
    }
}

/// <summary>
/// The shelf's lock (Slice 418, decisions 8, 12, 13, 16) as a pure clock: locked by default, <see cref="Unlock"/> starts a 30-second
/// countdown, every <see cref="GrownUpTap"/> puts it back to the full time, <see cref="Hold"/> (counted) stops it while the store's buying
/// sheet or a recording is open, and <see cref="Tick"/> locks at zero with <see cref="LockReason.Timer"/>. Every member takes one lock, because a hold
/// can start on a background thread (a purchase) while the UI thread ticks.
/// </summary>
public sealed class LockClock
{
    /// <summary>The seconds a grown-up has after the last grown-up tap; the Debug hook <c>lock-seconds</c> can shorten it for a flow.</summary>
    public const int DefaultSeconds = GrownUpSeconds;

    /// <summary>The seconds a grown-up has in Settings and the other grown-up places (Slice 418 decision 13).</summary>
    public const int GrownUpSeconds = 30;

    /// <summary>The seconds a grown-up has in the whole Store, a free preview included (Slice 691): long enough to read a page.</summary>
    public const int StoreSeconds = 120;

    /// <summary>How long after the last touch event a press of a child's control (a cover, Play, the reading-language button) still puts the time back to what it was before that finger went down.</summary>
    public const int TouchUndoGraceMilliseconds = 1500;

    /// <summary>How long a finger counts as still down without any touch event after it (a long still hold): older than this, a missing Up is taken as lost and the finger is no longer down.</summary>
    public const int StaleFingerMilliseconds = 10_000;

    private readonly object _gate = new();
    private readonly Func<long> _nowMilliseconds;
    private int? _override; // the Debug hook lock-seconds: one time for every area
    private LockArea _area = LockArea.None;
    private TimeSpan _total = TimeSpan.FromSeconds(GrownUpSeconds);
    private TimeSpan? _beforeTouch; // the time left before the finger that is down (or just lifted) restarted it; counts down with the clock so a press of a child's control can put it back
    private long _touchAt;
    private bool _fingerDown; // a Down was seen and no Up yet: the press that follows is not aged
    private bool _openedInNone; // the lock was opened (Unlock) during this stay in LockArea.None, with no other area in between: the gate's unlock, not a story's way back
    private TimeSpan _left;
    private int _holds;
    private int _generation;
    private bool _locked = true;
    private LockReason? _lastReason;

    /// <param name="nowMilliseconds">A steady clock in milliseconds for the touch grace (a test passes its own); null uses the system's.</param>
    public LockClock(Func<long>? nowMilliseconds = null)
    {
        _nowMilliseconds = nowMilliseconds ?? (() => Environment.TickCount64);
    }

    /// <summary>The area the grown-up is in now (<see cref="SetArea"/>); <see cref="LockArea.None"/> before the first screen.</summary>
    public LockArea Area
    {
        get
        {
            lock (_gate)
            {
                return _area;
            }
        }
    }

    /// <summary>The seconds one full time is in <paramref name="area"/>: 120 in the Store, 30 elsewhere, or the Debug hook's single value for both.</summary>
    public int SecondsFor(LockArea area) => _override ?? (area == LockArea.Store ? StoreSeconds : GrownUpSeconds);

    public bool Locked
    {
        get
        {
            lock (_gate)
            {
                return _locked;
            }
        }
    }

    /// <summary>The reason of the last lock, or null while unlocked or before the first unlock.</summary>
    public LockReason? LastReason
    {
        get
        {
            lock (_gate)
            {
                return _lastReason;
            }
        }
    }

    /// <summary>True while at least one <see cref="Hold"/> is open.</summary>
    public bool IsHeld
    {
        get
        {
            lock (_gate)
            {
                return _holds > 0;
            }
        }
    }

    /// <summary>The whole seconds left, rounded up (24 for 23.2 s), 0 while locked.</summary>
    public int SecondsLeft
    {
        get
        {
            lock (_gate)
            {
                return _locked ? 0 : (int)Math.Ceiling(_left.TotalSeconds);
            }
        }
    }

    public void SetTotalSeconds(int seconds)
    {
        lock (_gate)
        {
            _override = Math.Max(1, seconds);
            _total = TimeSpan.FromSeconds(_override.Value);
            _beforeTouch = null;
            if (!_locked)
            {
                _left = _total;
            }
        }
    }

    /// <summary>Back to the real times (30 and 120 seconds) after the Debug hook <c>lock-seconds</c> shortened them; starts the current area's full time while unlocked.</summary>
    public void ClearOverride()
    {
        lock (_gate)
        {
            _override = null;
            _total = TotalFor(_area);
            _beforeTouch = null;
            if (!_locked)
            {
                _left = _total;
            }
        }
    }

    public void Unlock()
    {
        lock (_gate)
        {
            EndHolds();
            _locked = false;
            _lastReason = null;
            _openedInNone = _area == LockArea.None;
            _total = TotalFor(_area);
            _left = _total;
        }
    }

    /// <summary>
    /// The grown-up moved to <paramref name="area"/> (Slice 691). Moving from another grown-up area to one with a longer time (Settings to the Store) gives its full time, and so does the first move out of the gate's
    /// <see cref="LockArea.None"/> when the lock was opened there. Any other move keeps what is left, at most the new time, and never adds any (so "Read now" from the Store leaves at most 30 seconds, a story with 12 seconds
    /// left stays at 12, and the way back from a story to the Store adds nothing). While locked only the area is remembered, for the next unlock.
    /// </summary>
    public void SetArea(LockArea area)
    {
        lock (_gate)
        {
            bool fromNone = _area == LockArea.None;
            if (area != _area)
            {
                _beforeTouch = null; // a repeated report of the same area (every page appearing) must not forget the touch that is open
                _fingerDown = false;
            }

            _area = area;
            TimeSpan total = TotalFor(area);
            bool fullTime = total > _total && (!fromNone || _openedInNone);
            _openedInNone &= fromNone && area == LockArea.None;
            _total = total;
            if (!_locked)
            {
                _left = fullTime ? total : TimeSpan.FromTicks(Math.Min(_left.Ticks, total.Ticks));
            }
        }
    }

    /// <summary>
    /// A touch of the screen (Slice 691): a finger going down, moving or lifting. Down and Move put the time back to the full time of the current area; Down also remembers what was left, so a press that turns out to be a
    /// child's (a cover, the highlight's Play, the reading-language button on Books) can put it back with <see cref="UndoTouch"/>. Ignored while locked and in <see cref="LockArea.None"/>, a story included.
    /// </summary>
    public void Touch(LockTouchPhase phase)
    {
        lock (_gate)
        {
            if (_locked || _area == LockArea.None)
            {
                return;
            }

            long now = _nowMilliseconds();
            bool touchOpen = _beforeTouch is not null && FingerIsDown(now); // only a finger that is still down: a Down after an Up (a flick, a quick second tap) remembers anew, or the first one's time would run out under a grown-up who keeps touching
            _fingerDown = phase != LockTouchPhase.Up && (FingerIsDown(now) || phase == LockTouchPhase.Down);
            _touchAt = now;
            if (phase == LockTouchPhase.Up)
            {
                return; // lifting a finger restarts nothing; it only keeps the undo window open for the press that follows it
            }

            if (phase == LockTouchPhase.Down && !touchOpen)
            {
                _beforeTouch = _left; // a second finger or button while a touch is open keeps what the first one remembered
            }

            _left = _total;
        }
    }

    /// <summary>
    /// The press that followed the last touch was a child's control: puts the time back to what it was before that finger went down, minus the time that passed since (one clock, so no race with <see cref="Tick"/>).
    /// Does nothing when no touch is remembered, when it is older than <see cref="TouchUndoGraceMilliseconds"/> (a key, TalkBack or VoiceOver pressed the control with no touch), or after any other restart.
    /// </summary>
    public void UndoTouch()
    {
        lock (_gate)
        {
            TimeSpan? before = _beforeTouch;
            _beforeTouch = null;
            long now = _nowMilliseconds();
            bool aged = !FingerIsDown(now) && now - _touchAt > TouchUndoGraceMilliseconds; // a finger still down is not aged: its Up has not been seen yet (FingerIsDown forgets a hold after 10 s without a touch event)
            if (_locked || before is not { } restored || aged)
            {
                return;
            }

            _left = restored > TimeSpan.Zero ? restored : TimeSpan.FromMilliseconds(1); // already at zero: the next tick locks, as it would have without the touch
        }
    }

    public void Lock(LockReason reason)
    {
        lock (_gate)
        {
            LockCore(reason);
        }
    }

    /// <summary>A grown-up tap (Store, Settings, a ••• menu, anything inside them): the full time again. Ignored while locked.</summary>
    public void GrownUpTap()
    {
        lock (_gate)
        {
            _beforeTouch = null;
            _fingerDown = false; // a press was handled: whatever finger began it is over
            if (!_locked)
            {
                _left = _total;
            }
        }
    }

    /// <summary>Opens a hold and returns its token; pass the token to <see cref="Release"/>. A lock ends every open hold, so a token from before the last lock is ignored when it comes back.</summary>
    public int Hold()
    {
        lock (_gate)
        {
            _holds++;
            return _generation;
        }
    }

    /// <summary>Closes the hold that <see cref="Hold"/> gave <paramref name="token"/> for; ignored when a lock has ended that hold already.</summary>
    public void Release(int token)
    {
        lock (_gate)
        {
            if (token != _generation)
            {
                return;
            }

            if (_holds > 0)
            {
                _holds--;
            }

            _beforeTouch = null;
            _fingerDown = false;
            if (_holds == 0 && !_locked)
            {
                _left = _total; // a purchase or a recording is a grown-up action: the time starts again when it ends
            }
        }
    }

    /// <summary>Counts down <paramref name="elapsed"/> (not while held) and locks at zero with <see cref="LockReason.Timer"/>. Returns true when that tick locked.</summary>
    public bool Tick(TimeSpan elapsed)
    {
        lock (_gate)
        {
            if (_locked || _holds > 0)
            {
                return false;
            }

            _left -= elapsed;
            _beforeTouch -= elapsed;
            if (_left > TimeSpan.Zero)
            {
                return false;
            }

            LockCore(LockReason.Timer);
            return true;
        }
    }

    // A finger is down until its Up is seen; an Up that never comes (the window lost focus mid-press) is dropped after StaleFingerMilliseconds without any touch event.
    private bool FingerIsDown(long now) => _fingerDown && now - _touchAt <= StaleFingerMilliseconds;

    private TimeSpan TotalFor(LockArea area) => TimeSpan.FromSeconds(SecondsFor(area));

    private void LockCore(LockReason reason)
    {
        EndHolds(); // also when already locked: a hold opened while locked (an alert or picker on the locked shelf) must not outlive the next unlock
        if (_locked)
        {
            return;
        }

        _locked = true;
        _lastReason = reason;
        _left = TimeSpan.Zero;
    }

    // Holds only count while unlocked: every lock and every unlock ends the open ones, so a token from before can no longer release.
    private void EndHolds()
    {
        _holds = 0;
        _beforeTouch = null;
        _fingerDown = false;
        _openedInNone = false;
        _generation++;
    }
}

/// <summary>The three moments of a touch the lock watches (Slice 691): a finger going down, moving, lifting.</summary>
public enum LockTouchPhase
{
    Down,
    Move,
    Up,
}

/// <summary>Lets every finger-down and finger-up through but a move at most once per interval (Slice 691: twice a second while a finger moves), so the touch watcher costs next to nothing during a scroll. Used on the UI thread only.</summary>
public sealed class TouchThrottle(int moveIntervalMilliseconds, Func<long> nowMilliseconds)
{
    /// <summary>The interval the watcher uses: at most two moves a second.</summary>
    public const int DefaultMoveIntervalMilliseconds = 500;

    private long _lastMove = long.MinValue;

    public bool Allow(LockTouchPhase phase)
    {
        if (phase != LockTouchPhase.Move)
        {
            return true;
        }

        long now = nowMilliseconds();
        if (_lastMove != long.MinValue && now - _lastMove < moveIntervalMilliseconds)
        {
            return false;
        }

        _lastMove = now;
        return true;
    }
}
