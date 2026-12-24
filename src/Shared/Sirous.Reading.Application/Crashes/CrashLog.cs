using Sirous.Reading.Application.Logging;

namespace Sirous.Reading.Application.Crashes;

/// <summary>
/// Holds the app's one <see cref="RollingLogFile"/> (Slice 227), set at start-up, so every system log on the phone writes to the same file. Lines are written only
/// while the gate set by <see cref="Use"/> allows it (crash reporting could send: an eligible build and the person's switch on), so nothing is kept otherwise.
/// </summary>
public static class CrashLog
{
    private static volatile RollingLogFile? current;
    private static volatile Func<bool>? mayWrite;

    /// <summary>The rolling file in use (to read its tail or delete it), or null before start-up (and always null in the Windows tray app).</summary>
    public static RollingLogFile? Current => current;

    /// <summary>The file to write a line to: <see cref="Current"/> while the gate allows writing, otherwise null.</summary>
    public static RollingLogFile? Writer => mayWrite is { } gate && !gate() ? null : current;

    /// <param name="file">The file to use.</param>
    /// <param name="gate">True while a line may be written; read at each call, so it must be cheap.</param>
    public static void Use(RollingLogFile file, Func<bool> gate)
    {
        mayWrite = gate;
        RollingLogFile? previous = current;
        current = file;
        if (!ReferenceEquals(previous, file))
        {
            previous?.Dispose(); // a replaced file's flush timer and handles are released; in production the one file lives until the process ends, which stops its timer
        }
    }
}

/// <summary>
/// An <see cref="ISystemLog"/> that writes each call as one line to the rolling log file (Slice 227): the part of the phone's system logs that
/// feeds the crash report's tail. It formats with <see cref="LogLineFormatter"/> and flushes on Warning and Error. Never throws.
/// </summary>
/// <param name="file">The file to write to, read at each call (so it can be set after the log is created); null drops the line.</param>
public sealed class RollingFileSystemLog(Func<RollingLogFile?> file) : ISystemLog
{
    private const char InfoLevel = 'I';
    private const char DebugLevel = 'D';
    private const char WarningLevel = 'W';
    private const char ErrorLevel = 'E';

    public void Info(string message, int? activityId = null) => Write(InfoLevel, message, activityId, null, false);

    public void Debug(string message, int? activityId = null) => Write(DebugLevel, message, activityId, null, false);

    public void Warning(string message, int? activityId = null, Exception? error = null) => Write(WarningLevel, message, activityId, error, true);

    public void Error(string message, int? activityId = null, Exception? error = null) => Write(ErrorLevel, message, activityId, error, true);

    /// <summary>The Android and iOS system logs' sink: writes to <see cref="CrashLog.Writer"/>, the message as it is. Every other writer uses <see cref="ToCurrentScrubbed"/>.</summary>
    public static RollingFileSystemLog ToCurrent() => new(() => CrashLog.Writer);

    /// <summary>The sink for every writer that also runs on Windows (Slice 720b): <see cref="ToCurrent"/> behind <see cref="ScrubbedSystemLog"/>.</summary>
    public static ScrubbedSystemLog ToCurrentScrubbed() => new(ToCurrent());

    private void Write(char level, string message, int? activityId, Exception? error, bool flush)
    {
        try
        {
            file()?.Append(LogLineFormatter.Format(DateTimeOffset.UtcNow, level, message, activityId, error), flush);
        }
        catch (Exception)
        {
            // no-fallback: a broken log must not break the caller.
        }
    }
}

/// <summary>
/// The rolling log as Windows writes it (Slice 720b): each message loses its quoted text and file paths (<see cref="LogLineFormatter.ScrubMessage"/>) before it reaches
/// <paramref name="rolling"/>, since a path there holds the person's user name. The exception goes on unchanged; <see cref="RollingFileSystemLog"/> scrubs its message itself.
/// </summary>
/// <param name="rolling">The log whose tail goes out with a crash report.</param>
public sealed class ScrubbedSystemLog(ISystemLog rolling) : ISystemLog
{
    public void Info(string message, int? activityId = null) => rolling.Info(Scrub(message), activityId);

    public void Debug(string message, int? activityId = null) => rolling.Debug(Scrub(message), activityId);

    public void Warning(string message, int? activityId = null, Exception? error = null) => rolling.Warning(Scrub(message), activityId, error);

    public void Error(string message, int? activityId = null, Exception? error = null) => rolling.Error(Scrub(message), activityId, error);

    // The whole line's cap, not an exception message's: the app's own lines hold measurements that run past that.
    private static string Scrub(string message) => LogLineFormatter.ScrubMessage(message, LogLineFormatter.MaxLineChars);
}

/// <summary>
/// A system log whose lines also feed the crash report (Slice 720b, Windows): <paramref name="local"/> keeps the full line on the PC, <paramref name="report"/>
/// gets the same call, and is the scrubbing log (<see cref="RollingFileSystemLog.ToCurrentScrubbed"/>).
/// </summary>
/// <param name="local">The log that stays on the device.</param>
/// <param name="report">The log whose tail goes out with a crash report.</param>
public class ReportedSystemLog(ISystemLog local, ISystemLog report) : ISystemLog
{
    public void Info(string message, int? activityId = null)
    {
        local.Info(message, activityId);
        report.Info(message, activityId);
    }

    public void Debug(string message, int? activityId = null)
    {
        local.Debug(message, activityId);
        report.Debug(message, activityId);
    }

    public void Warning(string message, int? activityId = null, Exception? error = null)
    {
        local.Warning(message, activityId, error);
        report.Warning(message, activityId, error);
    }

    public void Error(string message, int? activityId = null, Exception? error = null)
    {
        local.Error(message, activityId, error);
        report.Error(message, activityId, error);
    }
}
