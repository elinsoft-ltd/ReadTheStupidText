using Sirous.Reading.Infrastructure.Logging;

namespace ReadTheStupidText.Tests;

/// <summary>Serilog.Sinks.File 8 upgrade: the system log still rolls to <c>system-yyyyMMdd.log</c>, the name <see cref="LogPaths.PurgeOlderThan"/> sweeps.</summary>
public sealed class SerilogSystemLogTests : IDisposable
{
    private const string Line = "hello system log";

    private readonly string _folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "rtst-syslog-" + Guid.NewGuid().ToString("N"));

    public SerilogSystemLogTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Writes_a_dated_system_log_file_that_purge_sweeps()
    {
        LogPaths paths = new(_folder);
        DateTime before = DateTime.Now;
        using (SerilogSystemLog log = new(paths))
        {
            log.Info(Line);
        }

        // The write may cross midnight, so accept the day read before it or the next.
        string expected = new[] { before, before.AddDays(1) }
            .Select(d => System.IO.Path.Combine(_folder, $"system-{d:yyyyMMdd}.log"))
            .FirstOrDefault(File.Exists)
            ?? string.Empty;
        Assert.True(expected.Length > 0, "files: " + string.Join(", ", Directory.GetFiles(_folder)));
        File.SetLastWriteTime(expected, DateTime.Now.AddDays(-30));

        string content = File.ReadAllText(expected);
        Assert.Contains(Line, content);

        paths.PurgeOlderThan(TimeSpan.FromDays(7));
        Assert.False(File.Exists(expected));
    }
}
