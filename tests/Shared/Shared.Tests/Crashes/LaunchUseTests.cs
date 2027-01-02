using Sirous.Reading.Application.Crashes;
using Xunit;

namespace ReadTheStupidText.Tests.Crashes;

/// <summary>Slice 720 E1: what a report about a launch that died says of it: its last screen, the minutes it was in front and whether memory was short; what that launch did not know is left out, never guessed.</summary>
public sealed class LaunchUseTests : IDisposable
{
    private const long Minute = 60_000;
    private static readonly DateTimeOffset Start = new(2026, 12, 24, 3, 0, 0, TimeSpan.Zero);
    private static readonly LaunchFacts Launch = new("1.170.0", "1170000", null);
    private static readonly CrashContext Now = new(CrashApp.Dino, "android", "1.171.0", InstallChannel.Store, null);
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "rtst-launch-use-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, true);
        }
        catch (IOException)
        {
            // a temp folder left behind is harmless
        }
    }

    private static CrashReport Report(CrashFacts facts) => new(
        CrashApp.Dino, "android", "1.170.0", "store", CrashKind.UncleanExit, "unclean_exit", "The run marker was left behind", string.Empty, "tail", "2026-12-24T03:00Z", Facts: facts);

    [Fact]
    public void The_three_fields_round_trip_and_zero_and_false_are_kept()
    {
        CrashReport full = Report(new CrashFacts("1170000", LastScreen: "ReadingPage", MinutesInUse: 12, MemoryWarning: true));
        CrashReport zero = Report(new CrashFacts(LastScreen: "GalleryPage", MinutesInUse: 0, MemoryWarning: false));

        Assert.Equal(full, CrashReportJson.Parse(CrashReportJson.ToJson(full)));
        Assert.Equal(zero, CrashReportJson.Parse(CrashReportJson.ToJson(zero)));
    }

    [Theory]
    [InlineData("ReadingPage", null, null)]
    [InlineData(null, 0, null)]
    [InlineData(null, null, false)]
    public void One_known_field_alone_is_sent_and_read_back(string? screen, int? minutes, bool? warning)
    {
        CrashReport report = Report(new CrashFacts(LastScreen: screen, MinutesInUse: minutes, MemoryWarning: warning));

        Assert.Equal(report, CrashReportJson.Parse(CrashReportJson.ToJson(report)));
    }

    [Fact]
    public void Unknown_fields_are_not_in_the_body()
    {
        string json = CrashReportJson.ToJson(Report(new CrashFacts("1170000")));

        Assert.DoesNotContain("lastScreen", json);
        Assert.DoesNotContain("minutesInUse", json);
        Assert.DoesNotContain("memoryWarning", json);
    }

    [Fact]
    public void The_facts_file_keeps_the_use_and_the_warning_for_the_next_start()
    {
        var file = new LaunchFactsFile(_folder);
        LaunchFacts begun = file.Begin(Launch, Start);
        file.Write((begun with { Foreground = true }).WithState(null, "ReadingPage", null).WithUse(754, true));

        file.Begin(Launch, Start.AddHours(1)); // the next start
        CrashFacts facts = LaunchFacts.About(Now, file.ReadPrevious()).Facts!;

        Assert.Equal("ReadingPage", facts.LastScreen);
        Assert.Equal(12, facts.MinutesInUse); // 12 min 34 s: whole minutes
        Assert.True(facts.MemoryWarning);
    }

    [Fact]
    public void A_facts_file_of_an_older_app_version_reads_as_unknown_not_as_zero_or_false()
    {
        LaunchFacts? old = LaunchFactsFile.Parse("""{"Version":"1.169.0","Build":"1169000","BinaryUuid":null,"Since":"2026-12-24T03:00:00+00:00","Foreground":true,"Session":null,"LastPage":"ReadingPage","State":"foreground"}""");

        CrashFacts facts = LaunchFacts.About(Now, old).Facts!;

        Assert.Equal("ReadingPage", facts.LastScreen);
        Assert.Null(facts.MinutesInUse);
        Assert.Null(facts.MemoryWarning);
    }

    [Fact]
    public void A_new_launch_does_not_start_with_the_last_ones_use_or_warning()
    {
        var file = new LaunchFactsFile(_folder);
        file.Write(file.Begin(Launch, Start).WithUse(600, true));

        LaunchFacts begun = file.Begin(Launch, Start.AddHours(1));

        Assert.Null(begun.UseSeconds);
        Assert.Null(begun.MemoryWarning);
        Assert.Null(file.ReadCurrent()!.MemoryWarning);
    }

    [Fact]
    public void A_warning_that_came_stays_and_an_unknown_answer_changes_nothing()
    {
        Assert.Null(Launch.WithUse(1, null).MemoryWarning);
        Assert.False(Launch.WithUse(1, false).MemoryWarning);
        Assert.False(Launch.WithUse(1, false).WithUse(2, null).MemoryWarning);
        Assert.True(Launch.WithUse(1, false).WithUse(2, true).WithUse(3, false).MemoryWarning);
    }

    [Theory]
    [InlineData(null, false, null)] // a look that sees no shortage leaves it unknown: memory may have run short between looks
    [InlineData(null, null, null)]
    [InlineData(null, true, true)]
    [InlineData(true, false, true)] // one shortage counts for the whole launch
    [InlineData(true, null, true)]
    [InlineData(false, false, false)] // warnings are heard and none came
    [InlineData(false, true, true)]
    public void A_sampled_look_only_ever_turns_the_answer_to_true(bool? answer, bool? low, bool? expected)
    {
        Assert.Equal(expected, LaunchMemoryWarning.AfterLook(answer, low));
    }

    [Theory]
    [InlineData(null, false, false)] // warnings are heard and none came
    [InlineData(null, true, true)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    public void A_notification_says_whether_a_warning_came(bool? answer, bool came, bool? expected)
    {
        Assert.Equal(expected, LaunchMemoryWarning.AfterNotice(answer, came));
    }

    // Pinned in the source (Mobile.Shared is not referenced here): the minute's look and each page change sample the memory on the way to their one facts write, and only a system
    // that notifies the app may answer "none came".
    [Fact]
    public void The_reporter_looks_at_memory_each_minute_and_page_and_only_a_notifying_system_says_none_came()
    {
        string shared = Path.Combine(RepoRoot(), "src/Shared/Sirous.Reading.Mobile.Shared");
        string reporter = File.ReadAllText(Path.Combine(shared, "Crashes/CrashReporter.cs")).ReplaceLineEndings("\n");
        string android = File.ReadAllText(Path.Combine(shared, "Platforms/Android/Crashes/AndroidLifecycleTrace.cs")).ReplaceLineEndings("\n");

        Assert.Contains("LookAtMemory();\n        RecordLaunchState(null, null);", reporter);
        Assert.Contains("LookAtMemory();\n        RecordLaunchState(pageName, null);", reporter);
        Assert.Contains("memoryWarning = LaunchMemoryWarning.AfterLook(memoryWarning, low);", reporter);
        Assert.Contains("if (!OperatingSystem.IsAndroidVersionAtLeast(FirstVersionWithoutShortageLevels))\n            {\n                CrashReporter.MemoryWarningsAreHeard();", android);
        Assert.Contains("FirstVersionWithoutShortageLevels = 34;", android);
    }

    [Fact]
    public void Time_counts_only_while_the_app_is_in_front()
    {
        long now = 5_000;
        var clock = new ForegroundClock(() => now);
        now += Minute;
        Assert.Equal(0, clock.Seconds()); // never in front yet

        clock.Enter();
        now += Minute;
        clock.Leave();
        now += 100 * Minute; // in the background
        Assert.Equal(60, clock.Seconds());

        clock.Enter();
        now += 30_000;
        Assert.Equal(90, clock.Seconds());
    }

    [Fact]
    public void Coming_to_the_front_twice_or_leaving_twice_counts_the_time_once()
    {
        long now = 0;
        var clock = new ForegroundClock(() => now);
        clock.Enter();
        now += 40_000;
        clock.Enter();
        now += 20_000;
        clock.Leave();
        now += Minute;
        clock.Leave();

        Assert.Equal(60, clock.Seconds());
    }

    [Fact]
    public void Looking_often_loses_no_part_of_a_second()
    {
        long now = 0;
        var clock = new ForegroundClock(() => now);
        clock.Enter();
        for (int i = 0; i < 100; i++)
        {
            now += 990;
            clock.Seconds();
        }

        Assert.Equal(99, clock.Seconds());
    }

    [Fact]
    public void A_gap_longer_than_the_minute_tick_allows_is_a_sleeping_device_and_counts_as_the_cap_only()
    {
        long now = 0;
        var clock = new ForegroundClock(() => now);
        clock.Enter();
        now += 600 * Minute;

        Assert.Equal(ForegroundClock.MaxStepMs / 1000, clock.Seconds());
    }

    [Theory]
    [InlineData(5, true)] // RUNNING_MODERATE
    [InlineData(10, true)] // RUNNING_LOW
    [InlineData(15, true)] // RUNNING_CRITICAL
    [InlineData(20, false)] // UI_HIDDEN: every time the app is left
    [InlineData(40, false)] // BACKGROUND
    [InlineData(60, false)] // MODERATE
    [InlineData(80, true)] // COMPLETE
    [InlineData(0, false)]
    public void Only_the_trim_levels_that_mean_memory_is_short_count_as_a_warning(int level, bool warning)
    {
        Assert.Equal(warning, AndroidTrimLevel.MeansMemoryIsShort(level));
    }

    [Fact]
    public void The_ios_follow_up_carries_the_fields_of_the_death_it_is_about()
    {
        var facts = new CrashFacts("1170000", LastScreen: "ReadingPage", MinutesInUse: 7, MemoryWarning: true);

        Assert.Equal(facts, UncleanFollowUp.Build(Report(facts), "fg memory 1").Facts);
    }

    // Mobile.Shared is not referenced by this test project, so this is pinned in the source: the navigation container must never be recorded as the last screen.
    [Fact]
    public void The_reporter_records_the_page_a_navigation_container_shows()
    {
        string reporter = File.ReadAllText(Path.Combine(RepoRoot(), "src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs"));

        Assert.Contains("OnPageShown(ScreenName(page))", reporter);
        Assert.Contains("page is NavigationPage { CurrentPage: { } shown } ? shown : page", reporter);
    }

    // The whole way off the device: what a Windows launch left in its facts file is in the body its next start posts.
    [Fact]
    public void A_windows_unclean_exit_is_posted_with_the_dead_launchs_screen_minutes_and_warning()
    {
        var file = new LaunchFactsFile(_folder);
        LaunchFacts begun = file.Begin(Launch, Start);
        file.Write((begun with { Foreground = true }).WithState(null, "StorePage", CrashAppState.Foreground).WithUse(1_530, true));
        LaunchFacts running = file.Begin(Launch, Start.AddHours(1)); // the next start

        LaunchFacts? dead = LaunchFactsChoice.ForUncleanExit(file.ReadPrevious(), running);
        CrashContext windows = LaunchFacts.About(Now with { Platform = "windows" }, dead);
        CrashReport report = CrashReportBuilder.FromDescription(windows, CrashKind.UncleanExit, "unclean_exit", CrashReportBuilder.UncleanExitMessage(null, dead?.LastPage), string.Empty, "tail", Start.AddHours(1))!;
        string body = CrashReportJson.ToJson(report);

        Assert.Contains("\"platform\":\"windows\"", body);
        Assert.Contains("\"lastScreen\":\"StorePage\"", body);
        Assert.Contains("\"minutesInUse\":25", body);
        Assert.Contains("\"memoryWarning\":true", body);
    }

    // Pinned in the source for the same reason: every way a Windows window leaves the front goes through SetRunning, the only place that starts and stops the clock and its timer.
    [Fact]
    public void Closing_a_window_or_ending_the_windows_session_stops_the_clock_too()
    {
        string reporter = File.ReadAllText(Path.Combine(RepoRoot(), "src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs")).ReplaceLineEndings("\n");
        string platform = File.ReadAllText(Path.Combine(RepoRoot(), "src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashPlatform.cs")).ReplaceLineEndings("\n");

        Assert.Contains("window.Activated += (_, _) => SetRunning(true);", reporter);
        Assert.Contains("window.Stopped += (_, _) => SetRunning(false);", reporter);
        Assert.Contains("#if WINDOWS || IOS\n", reporter); // Slice 840 A: iOS clears the marker on Destroying too (an app swiped away in front); never Android
        Assert.Contains("window.Destroying += (_, _) => SetRunning(false);\n#endif\n#if WINDOWS\n        CrashPlatform.HookSessionEnd(EndSession);", reporter);
        Assert.Contains("run marker cleared\");\n        SetRunning(false);", reporter);
        Assert.Contains("            CountUse(running);", reporter);
        Assert.Contains("#elif WINDOWS\n        return WindowsMemorySignal.IsLow();", platform);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root (ReadTheStupidText.slnx) not found.");
    }
}
