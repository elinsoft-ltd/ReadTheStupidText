namespace DinoReader.Core;

/// <summary>A tick the meter's timer thread posts to the main thread: when it was posted and which run of the meter it belongs to.</summary>
public readonly record struct StallTick(long PostedAtMilliseconds, int Generation);

/// <summary>
/// Slice 601 (Debug only): the arithmetic of the main-thread stall meter. A background timer calls <see cref="OnTimer"/> every period; it hands back a tick to post to the main thread, but never a second one
/// while the first has not run, so one long stall is one measurement. The main thread calls <see cref="OnTickRan"/> when the tick runs: the time the tick waited is how long the main thread was busy (to within one timer period).
/// A wait of <see cref="ThresholdMilliseconds"/> or more is a stall and is returned when it ENDS. When the timer thread itself has been silent for <see cref="PausedGapMilliseconds"/> or more the whole process was paused
/// (the app in the background), so that wait is dropped and never counted. The worst wait since the last <see cref="TakeWorst"/> is kept for the <c>main-stall</c> hook.
/// The clock is the caller's (milliseconds), so this class is plain code with no timers and no threads of its own.
/// </summary>
public sealed class MainThreadStallMeter
{
    /// <summary>A tick that waited this long or longer is a stall (a normal main thread runs the tick within a frame or two).</summary>
    public const long ThresholdMilliseconds = 250;

    /// <summary>The timer thread silent for this long means the process was paused, not the main thread busy.</summary>
    public const long PausedGapMilliseconds = 1000;

    private readonly object _gate = new();
    private long _lastTimer = -1;
    private int _generation;
    private bool _pending;
    private long _worst;

    /// <summary>The timer thread's call: returns the tick to post to the main thread, or null while the last tick has not run yet.</summary>
    public StallTick? OnTimer(long nowMilliseconds)
    {
        lock (_gate)
        {
            if (_lastTimer >= 0 && nowMilliseconds - _lastTimer >= PausedGapMilliseconds)
            {
                _generation++; // the process was paused: the tick waiting from before is dropped when it runs
                _pending = false;
            }

            _lastTimer = nowMilliseconds;
            if (_pending)
            {
                return null;
            }

            _pending = true;
            return new StallTick(nowMilliseconds, _generation);
        }
    }

    /// <summary>The main thread's call when <paramref name="tick"/> runs: the stall in milliseconds when it was <see cref="ThresholdMilliseconds"/> or more, else null (also null for a wait the process pause explains).</summary>
    public long? OnTickRan(StallTick tick, long nowMilliseconds)
    {
        lock (_gate)
        {
            if (tick.Generation != _generation)
            {
                return null;
            }

            _pending = false;
            if (_lastTimer >= 0 && nowMilliseconds - _lastTimer >= PausedGapMilliseconds)
            {
                return null; // the timer thread was silent too: the process was paused, the main thread was not busy
            }

            long waited = Math.Max(0, nowMilliseconds - tick.PostedAtMilliseconds);
            _worst = Math.Max(_worst, waited);
            return waited >= ThresholdMilliseconds ? waited : null;
        }
    }

    /// <summary>The worst wait since the last call (0 when none); the next call starts again from 0.</summary>
    public long TakeWorst()
    {
        lock (_gate)
        {
            long worst = _worst;
            _worst = 0;
            return worst;
        }
    }
}
