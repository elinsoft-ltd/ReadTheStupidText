namespace DinoReader.Core;

/// <summary>
/// Slice 764 item 4: the rules of the <c>start_time</c> count (<see cref="UsageEventName.StartTime"/>). Pure, so the Dino tests reach it: the count is made on Windows only, once per launch,
/// and its value is whole seconds from the process start to the first page's first layout.
/// </summary>
public sealed class StartTimeUsage
{
    /// <summary>The cap of the count: one day, like <see cref="UsageContext.MaxSinceLaunch"/>.</summary>
    public const int MaxSeconds = UsageContext.MaxSinceLaunch;

    private readonly bool _windows;
    private bool _counted;

    /// <param name="windows">True only on the Windows head; every other platform never counts a start time.</param>
    public StartTimeUsage(bool windows) => _windows = windows;

    /// <summary>Whole seconds in <paramref name="sinceProcessStart"/>, from 0 up to <see cref="MaxSeconds"/>.</summary>
    public static int SecondsOf(TimeSpan sinceProcessStart) => (int)Math.Clamp(Math.Floor(sinceProcessStart.TotalSeconds), 0, MaxSeconds);

    /// <summary>The seconds to count the first time it is asked on Windows; null on any other platform and on every later ask (once per launch).</summary>
    public int? TakeOnce(TimeSpan sinceProcessStart)
    {
        if (!_windows || _counted)
        {
            return null;
        }

        _counted = true;
        return SecondsOf(sinceProcessStart);
    }
}
