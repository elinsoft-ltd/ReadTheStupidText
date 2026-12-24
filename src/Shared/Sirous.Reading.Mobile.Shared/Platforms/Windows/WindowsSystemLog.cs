using Sirous.Reading.Application.Crashes;
using Sirous.Reading.Infrastructure.Logging;

namespace Sirous.Reading.Mobile.Shared;

/// <summary>
/// Windows's <see cref="Sirous.Reading.Application.Logging.ISystemLog"/> (Slice 720b): every line goes in full to the log file on the PC (<see cref="SerilogSystemLog"/>)
/// and, scrubbed, to the small rolling log whose tail goes out with a crash report, as <c>AndroidSystemLog</c> and <c>IosSystemLog</c> do.
/// </summary>
public sealed class WindowsSystemLog(SerilogSystemLog pcLog) : ReportedSystemLog(pcLog, RollingFileSystemLog.ToCurrentScrubbed());
