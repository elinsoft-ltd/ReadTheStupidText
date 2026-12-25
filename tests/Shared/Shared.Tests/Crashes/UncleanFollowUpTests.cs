using Sirous.Reading.Application.Crashes;
using Xunit;

namespace ReadTheStupidText.Tests.Crashes;

/// <summary>Slice 571 item 2 (iOS): the unclean-exit report sent before MetricKit's payload is sent again, once, as its own kind, with the foreground exit counts of a payload that covers the death; item 3: a marker cleared on purpose is a clean exit.</summary>
public sealed class UncleanFollowUpTests : IDisposable
{
    private static readonly DateTimeOffset Death = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset PeriodAfterDeath = Death.AddHours(6);
    private const string Counts = "fg memory 1";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "rtst-followup-" + Guid.NewGuid().ToString("N"));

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

    private static CrashReport Original() => new(
        CrashApp.Dino, "ios", "1.136.5", "store", CrashKind.UncleanExit, "unclean_exit", "The run marker was left behind; last page NavigationPage", string.Empty, "line one\nline two", "2026-12-03T03:03Z");

    [Fact]
    public void The_follow_up_is_its_own_kind_keeps_the_build_and_launch_facts_and_carries_the_counts_without_the_log()
    {
        CrashReport follow = UncleanFollowUp.Build(Original(), Counts);

        Assert.StartsWith("Follow-up to the unclean exit of 2026-12-03T03:03Z; ", follow.Message);
        Assert.EndsWith(Counts, follow.Message);
        Assert.Equal(CrashKind.UncleanFollowUp, follow.Kind);
        Assert.NotEqual(CrashKind.UncleanExit, follow.Kind); // never counted as a second death
        Assert.Equal("1.136.5", follow.Version);
        Assert.Equal(string.Empty, follow.LogTail);
        Assert.True(UncleanFollowUp.IsFollowUp(follow));
        Assert.False(UncleanFollowUp.IsFollowUp(Original()));
    }

    [Fact]
    public void The_follow_up_text_does_not_deny_that_the_counts_explain_the_death()
    {
        CrashReport follow = UncleanFollowUp.Build(Original(), Counts);

        Assert.DoesNotContain("not this exit's cause", follow.Message);
        Assert.Equal("fg memory 1, fg watchdog 2", CrashReportBuilder.ExitCountsList([("fg memory", 1), ("fg watchdog", 2), ("fg bad access", 0)]));
        Assert.Null(CrashReportBuilder.ExitCountsList([("fg memory", 0)]));
    }

    [Fact]
    public void A_long_count_text_is_cut_to_the_message_cap()
    {
        CrashReport follow = UncleanFollowUp.Build(Original(), new string('x', 400));

        Assert.Equal(200, follow.Message.Length);
    }

    [Fact]
    public void A_waiting_report_is_given_back_once_when_fresh_and_the_period_covers_the_death_and_has_no_log_tail()
    {
        var store = new PendingCrashStore(_folder);
        store.NoteAwaitingExitCounts(Original(), Death);

        CrashReport? taken = store.TakeAwaitingExitCounts(Death.AddHours(20), UncleanFollowUp.MaxWait, PeriodAfterDeath);

        Assert.Equal(Original() with { LogTail = string.Empty }, taken);
        Assert.Null(store.TakeAwaitingExitCounts(Death.AddHours(20), UncleanFollowUp.MaxWait, PeriodAfterDeath)); // once
    }

    [Fact]
    public void A_payload_whose_period_ended_before_the_death_leaves_the_note_for_the_payload_that_covers_it()
    {
        var store = new PendingCrashStore(_folder);
        store.NoteAwaitingExitCounts(Original(), Death);

        Assert.Null(store.TakeAwaitingExitCounts(Death.AddMinutes(5), UncleanFollowUp.MaxWait, Death.AddHours(-3)));
        Assert.NotNull(store.TakeAwaitingExitCounts(Death.AddHours(20), UncleanFollowUp.MaxWait, PeriodAfterDeath));
    }

    [Fact]
    public void A_report_older_than_the_wait_or_cleared_with_the_store_gets_no_follow_up()
    {
        var store = new PendingCrashStore(_folder);
        store.NoteAwaitingExitCounts(Original(), Death);
        Assert.Null(store.TakeAwaitingExitCounts(Death.AddDays(2).AddMinutes(1), UncleanFollowUp.MaxWait, Death.AddDays(3)));

        store.NoteAwaitingExitCounts(Original(), Death);
        store.Clear();
        Assert.Null(store.TakeAwaitingExitCounts(Death, UncleanFollowUp.MaxWait, PeriodAfterDeath));
    }

    [Fact]
    public void Discarding_the_note_when_reporting_is_off_leaves_nothing_on_disk()
    {
        var store = new PendingCrashStore(_folder);
        store.NoteAwaitingExitCounts(Original(), Death);

        store.DiscardAwaitingExitCounts();

        Assert.Null(store.TakeAwaitingExitCounts(Death, UncleanFollowUp.MaxWait, PeriodAfterDeath));
        Assert.DoesNotContain(Directory.GetFiles(_folder), f => f.Contains("awaiting", StringComparison.Ordinal));
    }

    [Fact]
    public void The_note_on_disk_holds_no_log_tail()
    {
        var store = new PendingCrashStore(_folder);
        store.NoteAwaitingExitCounts(Original(), Death);

        string text = string.Concat(Directory.GetFiles(_folder).Select(File.ReadAllText));
        Assert.DoesNotContain("line one", text);
    }

    [Fact]
    public void A_newer_death_replaces_the_waiting_report()
    {
        var store = new PendingCrashStore(_folder);
        store.NoteAwaitingExitCounts(Original(), Death);
        CrashReport newer = Original() with { Minute = "2026-12-04T10:00Z" };
        store.NoteAwaitingExitCounts(newer, Death.AddDays(1));

        Assert.Equal(newer with { LogTail = string.Empty }, store.TakeAwaitingExitCounts(Death.AddDays(1), UncleanFollowUp.MaxWait, Death.AddDays(2)));
    }

    [Fact]
    public void Clearing_the_run_marker_on_purpose_reads_as_a_clean_exit_at_the_next_start()
    {
        var store = new PendingCrashStore(_folder);
        store.MarkRunning();
        store.MarkNotRunning(); // CrashReporter.MarkCleanExit, before Application.Quit

        Assert.Null(store.TakeUncleanExit());
    }

    // Mobile.Shared is not referenced by this test project, so the call order is pinned in the source: Close clears the marker (MarkCleanExit) and only then quits;
    // MarkCleanExit writes its Note before it clears the marker (which flushes the log), so the Note reaches disk.
    [Fact]
    public void Close_marks_a_clean_exit_directly_before_Quit_and_the_marker_goes_last()
    {
        string gallery = File.ReadAllText(Path.Combine(RepoRoot(), "src/Dino/DinoReader.App/GalleryPage.xaml.cs"));
        int mark = gallery.IndexOf("CrashReporter.MarkCleanExit();", StringComparison.Ordinal);
        int quit = gallery.IndexOf("Application.Current?.Quit();", mark, StringComparison.Ordinal);
        Assert.True(mark > 0 && quit > mark, "GalleryPage must call CrashReporter.MarkCleanExit() before Application.Current?.Quit()");
        Assert.DoesNotContain("await", gallery[mark..quit]);

        string reporter = File.ReadAllText(Path.Combine(RepoRoot(), "src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs"));
        int body = reporter.IndexOf("public static void MarkCleanExit()", StringComparison.Ordinal);
        int note = reporter.IndexOf("Note(\"closing on purpose", body, StringComparison.Ordinal);
        int clear = reporter.IndexOf("SetRunning(false);", body, StringComparison.Ordinal);
        Assert.True(body > 0 && note > body && clear > note, "MarkCleanExit must write its Note before SetRunning(false)");
    }

    // Slice 720b: on Windows an ordinary close and a sign-out of a visible window raise no Stopped, so each must clear the run marker on its own.
    [Theory]
    [InlineData("window.Destroying += (_, _) => SetRunning(false);")]
    [InlineData("CrashPlatform.HookSessionEnd(EndSession);")]
    public void The_windows_window_close_and_session_end_clear_the_marker(string line) =>
        Assert.Contains(line, File.ReadAllText(Path.Combine(RepoRoot(), "src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs")));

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
