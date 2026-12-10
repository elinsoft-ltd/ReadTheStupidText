namespace Sirous.Reading.Application.Crashes;

/// <summary>
/// Slice 571 item 2, iOS: MetricKit's daily payload arrives after the unclean-exit report of the dead launch was already sent. When it names foreground abnormal exits for a period
/// that covers the death, the report is sent again as a follow-up (the same build, device and launch facts, no log tail, its own kind <see cref="CrashKind.UncleanFollowUp"/> so it is
/// never counted as a second death), so the death can be told apart as memory limit, watchdog or bad access. Pure.
/// </summary>
public static class UncleanFollowUp
{
    /// <summary>The message of a follow-up starts with this.</summary>
    public const string MessagePrefix = "Follow-up to the unclean exit of ";

    private const string CountsLead = "; foreground exits in the payload's period (may include other launches): ";

    /// <summary>How long a sent unclean-exit report waits for MetricKit's payload: the daily payload is up to a day late, and counts older than two days are not about that launch.</summary>
    public static readonly TimeSpan MaxWait = TimeSpan.FromDays(2);

    private const int MaxMessageChars = 200;

    /// <summary>The follow-up of <paramref name="original"/> carrying <paramref name="exitCounts"/> (<see cref="CrashReportBuilder.ExitCountsList"/>), cut to the message cap.</summary>
    public static CrashReport Build(CrashReport original, string exitCounts)
    {
        string message = $"{MessagePrefix}{original.Minute}{CountsLead}{exitCounts}";
        return original with
        {
            Kind = CrashKind.UncleanFollowUp,
            ExceptionType = CrashKind.UncleanFollowUp,
            Message = message.Length <= MaxMessageChars ? message : message[..MaxMessageChars],
            LogTail = string.Empty,
            Stack = string.Empty,
        };
    }

    /// <summary>True for a report made by <see cref="Build"/>.</summary>
    public static bool IsFollowUp(CrashReport report) => report.Kind == CrashKind.UncleanFollowUp;

    /// <summary>A payload whose period ends after the death may name it; one that ends earlier cannot (<paramref name="periodEnd"/> is UTC).</summary>
    public static bool PeriodCoversDeath(DateTimeOffset periodEnd, DateTimeOffset death) => periodEnd > death;
}
