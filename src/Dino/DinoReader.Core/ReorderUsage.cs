namespace DinoReader.Core;

/// <summary>
/// Slice 604: the closed details of the reorder mode's counts (<c>reorder_entered</c>: a book-count bucket, <c>reorder_left</c>: moved or unchanged) and the one rule for a slow start of the mode.
/// <c>worker/events/dino.ts</c> holds the same two lists; <c>ReorderUsageTests</c> compares them. No book, title or id is ever carried.
/// </summary>
public static class ReorderUsage
{
    public const string Books1To5 = "1_5";
    public const string Books6To12 = "6_12";
    public const string Books13To25 = "13_25";
    public const string Books26Plus = "26_plus";

    public const string Moved = "moved";
    public const string Unchanged = "unchanged";

    /// <summary>The first this many milliseconds of the mode are the open phase (the tiles are built, the pictures load): measured for dropped frames and for the longest freeze.</summary>
    public const double SlowWindowMs = 3000;

    /// <summary>Slice 624: the steady frames, measured for this long after the open phase (the phase the 10% limit of the device check judges).</summary>
    public const double SteadyWindowMs = 3000;

    public static IReadOnlyList<string> BookBuckets { get; } = [Books1To5, Books6To12, Books13To25, Books26Plus];

    public static IReadOnlyList<string> LeftDetails { get; } = [Moved, Unchanged];

    /// <summary>The bucket of a shelf of <paramref name="books"/> books (an empty shelf counts as the smallest).</summary>
    public static string BookBucket(int books) => books switch
    {
        <= 5 => Books1To5,
        <= 12 => Books6To12,
        <= 25 => Books13To25,
        _ => Books26Plus,
    };

    /// <summary>The detail of a <c>reorder_left</c> count.</summary>
    public static string LeftDetail(bool moved) => moved ? Moved : Unchanged;
}

/// <summary>
/// Slice 604: counts the frames of the reorder mode (the open phase, the first <see cref="ReorderUsage.SlowWindowMs"/>, then the steady phase, <see cref="ReorderUsage.SteadyWindowMs"/> more) from the platform's frame callback times (Android Choreographer, iOS CADisplayLink).
/// The frame interval is measured from the gaps (lower quartile), the constructor value only serves until <see cref="MinGapsToMeasure"/> gaps are seen; a gap of n intervals is one shown frame and n - 1 dropped ones;
/// the interval is clamped to 60-120 Hz; a gap counts at most <see cref="MaxFramesPerGap"/> frames and one over <see cref="MaxGapMs"/> is not counted (the page stops the probe in the background). Pure: the platform feeds it times in milliseconds.
/// </summary>
public sealed class ReorderFrameMeter(double expectedFrameMs)
{
    public const double MaxGapMs = 5000;
    public const int MaxFramesPerGap = 30;
    public const double MinFrameMs = 1000.0 / 120;
    public const double MaxFrameMs = 1000.0 / 60;
    public const int MinGapsToMeasure = 4;
    private const double SlowShare = 0.25;
    private readonly double _fallbackFrameMs = expectedFrameMs > 0 ? expectedFrameMs : 1000.0 / 60;
    private readonly List<(double EndMs, double Gap)> _gaps = [];
    private double _startMs;
    private double _lastMs;
    private bool _started;

    /// <summary>The frames of the open phase (the first <see cref="ReorderUsage.SlowWindowMs"/>).</summary>
    public int Total => Count(open: true).Total;

    public int Dropped => Count(open: true).Dropped;

    /// <summary>Slice 624: the frames after the open phase, up to <see cref="ReorderUsage.SteadyWindowMs"/> more.</summary>
    public int SteadyTotal => Count(open: false).Total;

    public int SteadyDropped => Count(open: false).Dropped;

    /// <summary>Slice 624: the longest gap, in milliseconds, between two frame callbacks in the open phase (the freeze while the tiles are built; it includes the work before the first callback when <see cref="Begin"/> ran first).</summary>
    public double OpenStallMs => _gaps.Where(IsOpen).Select(g => g.Gap).DefaultIfEmpty(0).Max();

    /// <summary>True once more than a quarter of the frames of the open phase were dropped.</summary>
    public bool IsSlow
    {
        get
        {
            (int total, int dropped) = Count(open: true);
            return total > 0 && dropped > total * SlowShare;
        }
    }

    /// <summary>Starts the window at <paramref name="timestampMs"/> (the platform's frame clock) before the first callback, so work done before it (building the tiles) shows as a long first gap.</summary>
    public void Begin(double timestampMs)
    {
        if (!_started)
        {
            _started = true;
            _startMs = _lastMs = timestampMs;
        }
    }

    /// <summary>Takes one callback time; returns true when the window is over (this callback is the first at or after its end).</summary>
    public bool Add(double timestampMs)
    {
        if (!_started)
        {
            Begin(timestampMs);
            return false;
        }

        double gap = timestampMs - _lastMs;
        if (gap > 0 && gap <= MaxGapMs)
        {
            _gaps.Add((timestampMs, gap)); // a gap of 0 or less (a stale first callback before Begin) is no gap; the next one is measured from this callback
        } // a gap over MaxGapMs is not counted: the page stops the probe when the app goes to the background, so only a stray one is left

        _lastMs = timestampMs;
        return timestampMs - _startMs >= ReorderUsage.SlowWindowMs + ReorderUsage.SteadyWindowMs;
    }

    /// <summary>Slice 624: true once a callback at or after the end of the open phase was seen, so the open phase is complete and <c>reorder_slow</c> can be judged.</summary>
    public bool OpenPhaseOver => _started && _lastMs - _startMs >= ReorderUsage.SlowWindowMs;

    // A gap belongs to the phase it starts in: a freeze that begins in the open phase and ends after it is the open's.
    private bool IsOpen((double EndMs, double Gap) gap) => gap.EndMs - gap.Gap - _startMs < ReorderUsage.SlowWindowMs;

    private (int Total, int Dropped) Count(bool open)
    {
        double interval = FrameInterval();
        int total = 0;
        int dropped = 0;
        foreach ((_, double gap) in _gaps.Where(g => IsOpen(g) == open))
        {
            int frames = Math.Clamp((int)Math.Round(gap / interval), 1, MaxFramesPerGap); // a 2 s freeze counts, at a capped weight
            total += frames;
            dropped += frames - 1;
        }

        return (total, dropped);
    }

    // The frame interval is measured (the lower quartile of the gaps), never read from the screen's top refresh rate: a 60 fps app on a 120 Hz or adaptive panel is smooth.
    private double FrameInterval()
    {
        if (_gaps.Count < MinGapsToMeasure)
        {
            return Math.Clamp(_fallbackFrameMs, MinFrameMs, MaxFrameMs);
        }

        double[] sorted = [.. _gaps.Select(g => g.Gap).Order()];
        return Math.Clamp(sorted[(sorted.Length - 1) / 4], MinFrameMs, MaxFrameMs); // a steady 33 ms is two 60 Hz frames each, so slow; a 60 fps cap on a 120 Hz panel stays 0
    }
}

/// <summary>Slice 604: what one visit to the reorder mode did, so the counts are one <c>reorder_moved</c> per change of order and one <c>reorder_left</c> that says whether anything moved.</summary>
public sealed class ReorderUsageSession
{
    private IReadOnlyList<string> _opened = [];
    private IReadOnlyList<string> _last = [];
    private bool _open;

    public bool IsOpen => _open;

    /// <summary>The mode opened with <paramref name="order"/>.</summary>
    public void Open(IReadOnlyList<string> order)
    {
        _opened = _last = order;
        _open = true;
    }

    /// <summary>The order after a drop or a key move: true when it differs from the one counted last (a real move).</summary>
    public bool NoteOrder(IReadOnlyList<string> order)
    {
        if (!_open || order.SequenceEqual(_last))
        {
            return false;
        }

        _last = order;
        return true;
    }

    /// <summary>The mode closed: null when it was not open (nothing to count), else whether the order was saved (<paramref name="saved"/>: Done, not Cancel or an auto-lock) and ended different from how it opened.</summary>
    public bool? Close(IReadOnlyList<string> order, bool saved)
    {
        if (!_open)
        {
            return null;
        }

        _open = false;
        return saved && !order.SequenceEqual(_opened); // Cancel and an auto-lock save nothing: the order is unchanged
    }
}

/// <summary>What <see cref="ShelfCoverGuard.Lift"/> decided: the serial of the new drag, and the cover of an earlier drag that never ended and must be shown again (null when none).</summary>
public readonly record struct CoverLift(int Serial, string? RestoreId);

/// <summary>
/// Slice 788: which cover the system drag (Windows) has hidden, as a pure state machine (no MAUI). The view hides the lifted cover 100 ms after the lift and shows it again only when the drag ends; when Windows
/// sends neither Drop nor DropCompleted the cover would stay hidden. Every way out goes through here: a normal end (<see cref="End"/>, never counted), a lost end (<see cref="Abandon"/>: the next lift, the mode closing,
/// the gallery leaving the screen, a drag that went quiet with the pointer up (a focus loss ends here), counted once per cover that had to be shown again) and the delayed hide (<see cref="ShouldHide"/>, true only for the drag that is still going on).
/// A late or doubled end finds no drag and does nothing.
/// </summary>
public sealed class ShelfCoverGuard
{
    /// <summary>How long a hidden cover's drag may show no sign of life (a drag-over, the lift) with the pointer up before its end counts as lost. A live system drag keeps sending drag-over over the grid.</summary>
    public const long QuietMilliseconds = 1500;

    private int _serial;
    private string? _id;
    private bool _hidden;
    private long _lastActivityMs;

    /// <summary>How many covers had to be shown again because their normal end never came (this guard's life).</summary>
    public int Restored { get; private set; }

    /// <summary>The id of the lifted book, or null when no drag is going on.</summary>
    public string? Active => _id;

    /// <summary>The id of the book whose cover is hidden now, or null.</summary>
    public string? HiddenId => _hidden ? _id : null;

    /// <summary>A drag of <paramref name="id"/> began. An earlier drag still open lost its end: its hidden cover comes back in <see cref="CoverLift.RestoreId"/> (and is counted).</summary>
    public CoverLift Lift(string id, long nowMs)
    {
        string? restore = Abandon();
        _id = id;
        _hidden = false;
        _lastActivityMs = nowMs;
        return new CoverLift(++_serial, restore);
    }

    /// <summary>The delayed hide of drag <paramref name="serial"/> is due: true when that drag is still the one going on (hide its cover now), false when it ended or another lift followed.</summary>
    public bool ShouldHide(int serial)
    {
        if (_id is null || serial != _serial)
        {
            return false;
        }

        _hidden = true;
        return true;
    }

    /// <summary>A sign that the drag is alive (a drag-over).</summary>
    public void NoteActivity(long nowMs) => _lastActivityMs = nowMs;

    /// <summary>True when a drag is going on, has been quiet for <see cref="QuietMilliseconds"/> and the pointer is no longer down: its end was lost. Never true while the pointer is down.</summary>
    public bool IsLost(long nowMs, bool pointerDown) => _id is not null && !pointerDown && nowMs - _lastActivityMs >= QuietMilliseconds;

    /// <summary>The drag ended the normal way (drop or drop completed): the id whose cover to show, null when there is no drag (a late or doubled event). Not counted.</summary>
    public string? End()
    {
        string? id = _id;
        _id = null;
        _hidden = false;
        return id;
    }

    /// <summary>The drag's end was lost: the id whose cover to show again, null when no cover was hidden. Counted in <see cref="Restored"/> only when a cover really was hidden.</summary>
    public string? Abandon()
    {
        string? id = _id;
        bool hidden = _hidden;
        _id = null;
        _hidden = false;
        if (id is null || !hidden)
        {
            return null;
        }

        Restored++;
        return id;
    }
}
