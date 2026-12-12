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

    /// <summary>The first this many milliseconds of the mode are measured for dropped frames.</summary>
    public const double SlowWindowMs = 3000;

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
/// Slice 604: counts the frames of the reorder mode's first <see cref="ReorderUsage.SlowWindowMs"/> from the platform's frame callback times (Android Choreographer, iOS CADisplayLink).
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
    private readonly List<double> _gaps = [];
    private double _startMs;
    private double _lastMs;
    private bool _started;

    public int Total => Count().Total;

    public int Dropped => Count().Dropped;

    /// <summary>True once more than a quarter of the frames of the window were dropped.</summary>
    public bool IsSlow
    {
        get
        {
            (int total, int dropped) = Count();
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
            _gaps.Add(gap); // a gap of 0 or less (a stale first callback before Begin) is no gap; the next one is measured from this callback
        } // a gap over MaxGapMs is not counted: the page stops the probe when the app goes to the background, so only a stray one is left

        _lastMs = timestampMs;
        return timestampMs - _startMs >= ReorderUsage.SlowWindowMs;
    }

    private (int Total, int Dropped) Count()
    {
        double interval = FrameInterval();
        int total = 0;
        int dropped = 0;
        foreach (double gap in _gaps)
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

        double[] sorted = [.. _gaps.Order()];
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
