namespace DinoReader.Core;

/// <summary>What ended a visit (Slice 774 part A): the detail of the <c>lock_closed</c> count.</summary>
public enum LockCloseDetail
{
    /// <summary>The grown-up tapped the lock.</summary>
    Tap,

    /// <summary>The grown-up picked "Back to the shelf" after buying.</summary>
    AfterBuying,

    /// <summary>The app went to the background (Home, another app, the screen turning off, a minimised or closed window).</summary>
    Background,

    /// <summary>A story was opened to read.</summary>
    Story,
}

/// <summary>The words of <see cref="LockCloseDetail"/> that the counts carry.</summary>
public static class LockCloseDetails
{
    public const string Tap = "tap";
    public const string AfterBuying = "after_buying";
    public const string Background = "background";
    public const string Story = "story";

    public static string NameOf(LockCloseDetail detail) => detail switch
    {
        LockCloseDetail.Tap => Tap,
        LockCloseDetail.AfterBuying => AfterBuying,
        LockCloseDetail.Background => Background,
        LockCloseDetail.Story => Story,
        _ => throw new ArgumentOutOfRangeException(nameof(detail)),
    };
}

/// <summary>
/// One unlock lasts the visit (Slice 774 part A, replaces the 30-second and 2-minute timers of Slices 418 and 691). Locked at every start; <see cref="Open"/> (the gate passed) opens it; it closes only by
/// <see cref="Close"/> (a tap on the lock, "Back to the shelf" after buying, a story opened to read) or by <see cref="Background"/> (the app left the foreground). No clock: nothing here waits for time.
/// <para>
/// The guard (<see cref="BeginGuard"/>) is for the store's own sheets (buying, redeeming a code, managing a subscription): while at least one is open the app going to the background does not close the visit, however long
/// the sheet stays (a password or bank screen in another app belongs to the sheet's own call). Two sheets in a row or nested count; a close ends every open guard, so a token from before it can no longer release and a guard
/// can never keep a later visit open. Every member takes one lock, because a sheet starts on a background thread while the UI thread reads.
/// </para>
/// </summary>
/// <param name="closed">Told once, with the detail, for every real change from open to locked (the app counts <c>lock_closed</c> here); never for a lock that was already closed.</param>
public sealed class LockVisit(Action<LockCloseDetail>? closed = null)
{
    private readonly object _gate = new();
    private bool _open;
    private int _guards;
    private int _generation;
    private bool _stoppedGuarded;
    private DateTimeOffset? _guardEndedAt;

    /// <summary>How long after the last sheet ended the real return of the window still counts as the buyer coming back (the billing answer can reach the call just before Resumed).</summary>
    public static readonly TimeSpan ResumeGrace = TimeSpan.FromSeconds(5);

    public bool IsOpen
    {
        get
        {
            lock (_gate)
            {
                return _open;
            }
        }
    }

    /// <summary>True while at least one store sheet is open.</summary>
    public bool IsGuarded
    {
        get
        {
            lock (_gate)
            {
                return _guards > 0;
            }
        }
    }

    /// <summary>The gate was passed. True when this changed the visit from locked to open.</summary>
    public bool Open()
    {
        lock (_gate)
        {
            bool changed = !_open;
            _open = true;
            ClearMarks();
            return changed;
        }
    }

    /// <summary>Closes the visit (the caller says why with a <see cref="LockCloseDetail"/>) and ends every open guard. True only for a real change from open to locked: a lock that was already closed is not one.</summary>
    public bool Close(LockCloseDetail detail)
    {
        bool changed;
        lock (_gate)
        {
            _guards = 0;
            _generation++;
            changed = _open;
            _open = false;
            ClearMarks();
        }

        if (changed)
        {
            closed?.Invoke(detail);
        }

        return changed;
    }

    /// <summary>The app left the foreground: closes the visit (detail <see cref="LockCloseDetail.Background"/>) unless a store sheet is open. True when this closed it.</summary>
    public bool Background()
    {
        lock (_gate)
        {
            if (_guards > 0)
            {
                return false;
            }
        }

        return Close(LockCloseDetail.Background);
    }

    /// <summary>A store sheet opens: returns its token for <see cref="EndGuard"/>.</summary>
    public int BeginGuard()
    {
        lock (_gate)
        {
            _guards++;
            return _generation;
        }
    }

    /// <summary>The sheet that gave <paramref name="token"/> ended (done, failed, cancelled or threw); ignored when a close has ended that guard already.</summary>
    /// <param name="token">The token <see cref="BeginGuard"/> gave.</param>
    /// <param name="now">When it ended; kept only when the window is stopped and this was the last open guard (see <see cref="Resumed"/>).</param>
    public void EndGuard(int token, DateTimeOffset? now = null)
    {
        lock (_gate)
        {
            if (token == _generation && _guards > 0)
            {
                _guards--;
                if (_guards == 0 && _stoppedGuarded)
                {
                    _guardEndedAt = now;
                }
            }
        }
    }

    /// <summary>The live window stopped. Remembers it only while a sheet is open (the visit then stays open); true when it did.</summary>
    public bool StoppedWhileGuarded()
    {
        lock (_gate)
        {
            _stoppedGuarded = _guards > 0;
            _guardEndedAt = null;
            return _stoppedGuarded;
        }
    }

    /// <summary>
    /// The window's real Resumed event (never a sheet's end): true when the visit is open, the window stopped under a sheet, no sheet is open and the last one ended more than <paramref name="grace"/> before
    /// <paramref name="now"/> (or its end time is unknown), so the app must lock with <see cref="LockCloseDetail.Background"/> before the child touches anything. The marks are cleared either way.
    /// </summary>
    public bool Resumed(DateTimeOffset now, TimeSpan grace)
    {
        lock (_gate)
        {
            bool lateEnd = _open && _stoppedGuarded && _guards == 0 && (_guardEndedAt is not { } ended || now - ended > grace);
            ClearMarks();
            return lateEnd;
        }
    }

    private void ClearMarks()
    {
        _stoppedGuarded = false;
        _guardEndedAt = null;
    }
}
