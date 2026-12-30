using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 764 item 4: the <c>start_time</c> count: whole seconds, once per launch, Windows only, one sender, and a Worker rule for it.</summary>
public class StartTimeUsageTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(999, 0)]
    [InlineData(1000, 1)]
    [InlineData(7400, 7)]
    [InlineData(999_999_999, 86_400)]
    public void Seconds_are_whole_and_capped_at_a_day(int milliseconds, int expected) =>
        Assert.Equal(expected, StartTimeUsage.SecondsOf(TimeSpan.FromMilliseconds(milliseconds)));

    [Fact]
    public void A_negative_age_counts_as_zero() =>
        Assert.Equal(0, StartTimeUsage.SecondsOf(TimeSpan.FromSeconds(-3)));

    [Fact]
    public void It_fires_once_per_launch_on_Windows()
    {
        var rule = new StartTimeUsage(windows: true);
        Assert.Equal(4, rule.TakeOnce(TimeSpan.FromSeconds(4.6)));
        Assert.Null(rule.TakeOnce(TimeSpan.FromSeconds(9)));
        Assert.Null(rule.TakeOnce(TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void It_never_fires_off_Windows()
    {
        var rule = new StartTimeUsage(windows: false);
        Assert.Null(rule.TakeOnce(TimeSpan.FromSeconds(4)));
        Assert.Null(rule.TakeOnce(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void The_event_is_about_no_book_and_carries_no_detail()
    {
        var at = new DateTimeOffset(2026, 12, 30, 0, 0, 0, TimeSpan.Zero);
        UsageEvent counted = UsageEvent.ForNoBook(UsageEventName.StartTime, UsageEvent.NoLanguage, string.Empty, 1, "1.0", AppPlatform.Windows, at);
        Assert.Equal(("start_time", "", UsageEvent.NoLanguage), (counted.Name, counted.Detail, counted.Language));
    }

    [Fact]
    public void The_Worker_has_a_rule_for_it_and_the_app_sends_it_from_one_Windows_Release_place()
    {
        string root = StarterBuilder.RepoRoot();
        Assert.Contains($"  {UsageEventName.StartTime}: {{", WorkerEventsSource.Read(root));

        string app = Path.Combine(root, "src", "Dino", "DinoReader.App");
        string watch = File.ReadAllText(Path.Combine(app, "StartTimeWatch.cs"));
        Assert.StartsWith("#if WINDOWS && !DEBUG", watch);
        Assert.Contains("new(windows: true)", watch);
        Assert.Contains("RecordStartTime(seconds)", watch);

        string[] callers = Directory.EnumerateFiles(app, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(file => File.ReadAllText(file).Contains(".RecordStartTime("))
            .Select(Path.GetFileName)
            .ToArray()!;
        Assert.Equal(["StartTimeWatch.cs"], callers);

        string window = File.ReadAllText(Path.Combine(app, "App.xaml.cs"));
        Assert.Contains("#if WINDOWS && !DEBUG\n\t\tStartTimeWatch.Watch(", window.Replace("\r\n", "\n"));
    }
}
