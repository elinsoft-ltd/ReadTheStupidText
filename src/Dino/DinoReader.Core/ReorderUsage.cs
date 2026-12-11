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
/// A gap of n frame intervals between two callbacks is one shown frame and n - 1 dropped ones. Pure: the platform feeds it times in milliseconds.
/// </summary>
public sealed class ReorderFrameMeter(double expectedFrameMs)
{
    private const double SlowShare = 0.25;
    private readonly double _expectedFrameMs = expectedFrameMs > 0 ? expectedFrameMs : 1000.0 / 60;
    private double _startMs;
    private double _lastMs;
    private bool _started;

    public int Total { get; private set; }

    public int Dropped { get; private set; }

    /// <summary>True once more than a quarter of the frames of the window were dropped.</summary>
    public bool IsSlow => Total > 0 && Dropped > Total * SlowShare;

    /// <summary>Takes one callback time; returns true when the window is over (this callback is the first at or after its end).</summary>
    public bool Add(double timestampMs)
    {
        if (!_started)
        {
            _started = true;
            _startMs = timestampMs;
            _lastMs = timestampMs;
            return false;
        }

        int frames = Math.Max(1, (int)Math.Round((timestampMs - _lastMs) / _expectedFrameMs));
        Total += frames;
        Dropped += frames - 1;
        _lastMs = timestampMs;
        return timestampMs - _startMs >= ReorderUsage.SlowWindowMs;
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

    /// <summary>The mode closed: null when it was not open (nothing to count), else whether the order ended different from how it opened.</summary>
    public bool? Close(IReadOnlyList<string> order)
    {
        if (!_open)
        {
            return null;
        }

        _open = false;
        return !order.SequenceEqual(_opened);
    }
}
