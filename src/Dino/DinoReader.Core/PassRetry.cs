namespace DinoReader.Core;

/// <summary>What to do about one failed pass (Slice 746 line g).</summary>
/// <param name="Report">The first failure of a streak: count it once.</param>
/// <param name="Retry">Ask for another pass after <see cref="PassRetry.Delay"/>.</param>
public readonly record struct PassFailure(bool Report, bool Retry);

/// <summary>
/// The bounded retry of the gallery's UI pass (Slice 746 line g): a corner-tab build that threw on a cold start left the rail without its lock row until something else asked for a pass.
/// Up to <see cref="MaxTries"/> more passes are asked for in a row, each after <see cref="Delay"/>; only a pass that worked starts the count again.
/// </summary>
public sealed class PassRetry
{
    /// <summary>How many passes a streak of failures may ask for.</summary>
    public const int MaxTries = 3;

    /// <summary>The wait before the next try: long enough for the failing pass and the layout it left behind to finish, short enough to be hardly seen.</summary>
    public static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(300);

    private readonly object _lock = new();
    private int _failures;

    /// <summary>A pass threw.</summary>
    public PassFailure Failed()
    {
        lock (_lock)
        {
            bool first = _failures == 0;
            bool retry = _failures < MaxTries;
            _failures = Math.Min(_failures + 1, MaxTries + 1);
            return new PassFailure(first, retry);
        }
    }

    /// <summary>A pass did all its work. True when that ended a streak of failures.</summary>
    public bool Succeeded()
    {
        lock (_lock)
        {
            bool recovered = _failures > 0;
            _failures = 0;
            return recovered;
        }
    }
}
