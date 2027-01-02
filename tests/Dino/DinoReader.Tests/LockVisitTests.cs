using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 774 part A: one unlock lasts the visit. The rule is pure and has no clock, so nothing here waits: "30 minutes later" is the same state as "now".</summary>
public sealed class LockVisitTests
{
    private static (LockVisit Visit, List<LockCloseDetail> Counted) Make()
    {
        var counted = new List<LockCloseDetail>();
        return (new LockVisit(counted.Add), counted);
    }

    [Fact]
    public void A_cold_start_is_locked_and_counts_nothing()
    {
        (LockVisit visit, List<LockCloseDetail> counted) = Make();

        Assert.False(visit.IsOpen);
        Assert.False(visit.Background()); // a start that goes to the background is no lock closing
        Assert.Empty(counted);
    }

    [Fact]
    public void The_gate_opens_it_and_a_second_open_is_no_change()
    {
        (LockVisit visit, _) = Make();

        Assert.True(visit.Open());
        Assert.False(visit.Open());
        Assert.True(visit.IsOpen);
    }

    [Fact]
    public void One_unlock_lasts_the_visit_across_the_store_settings_playlists_a_preview_and_a_recording()
    {
        (LockVisit visit, List<LockCloseDetail> counted) = Make();
        visit.Open();

        // None of these places or actions is one of the four closings, and no time passes in the rule: still open after "30 minutes" of any of them.
        for (int place = 0; place < 5; place++)
        {
            int sheet = visit.BeginGuard(); // a store sheet in between is no closing either
            visit.EndGuard(sheet);
            Assert.True(visit.IsOpen);
        }

        Assert.Empty(counted);
    }

    [Theory]
    [InlineData(LockCloseDetail.Tap, "tap")]
    [InlineData(LockCloseDetail.AfterBuying, "after_buying")]
    [InlineData(LockCloseDetail.Story, "story")]
    public void Each_closing_locks_and_counts_its_detail_once(LockCloseDetail detail, string name)
    {
        (LockVisit visit, List<LockCloseDetail> counted) = Make();
        visit.Open();

        Assert.True(visit.Close(detail));
        Assert.False(visit.IsOpen);
        Assert.Equal([detail], counted);
        Assert.Equal(name, LockCloseDetails.NameOf(detail));
    }

    [Fact]
    public void The_app_going_to_the_background_locks_and_counts_background_once()
    {
        (LockVisit visit, List<LockCloseDetail> counted) = Make();
        visit.Open();

        Assert.True(visit.Background());
        Assert.False(visit.Background()); // already locked: no second count
        Assert.Equal([LockCloseDetail.Background], counted);
        Assert.Equal("background", LockCloseDetails.NameOf(LockCloseDetail.Background));
    }

    [Theory]
    [InlineData(LockCloseDetail.Tap)]
    [InlineData(LockCloseDetail.AfterBuying)]
    [InlineData(LockCloseDetail.Background)]
    [InlineData(LockCloseDetail.Story)]
    public void A_lock_that_was_already_closed_counts_nothing(LockCloseDetail detail)
    {
        (LockVisit visit, List<LockCloseDetail> counted) = Make();

        Assert.False(visit.Close(detail));
        visit.Open();
        visit.Close(detail);
        Assert.False(visit.Close(detail));
        Assert.Single(counted);
    }

    [Fact]
    public void Every_detail_has_one_distinct_name_and_the_Worker_lists_the_same_four()
    {
        string[] names = Enum.GetValues<LockCloseDetail>().Select(LockCloseDetails.NameOf).ToArray();

        Assert.Equal(4, names.Distinct().Count());
        string worker = SourceText.Read("worker/events/dino.ts");
        string list = worker[worker.IndexOf("LOCK_CLOSE_DETAILS", StringComparison.Ordinal)..];
        list = list[..list.IndexOf(';', StringComparison.Ordinal)];
        Assert.All(names, name => Assert.Contains($"\"{name}\"", list));
        Assert.Contains("lock_closed: { sources: [NO_BOOK]", worker);
        Assert.Equal("lock_closed", UsageEventName.LockClosed);
    }

    [Fact]
    public void A_background_while_a_store_sheet_is_open_keeps_the_visit_open_however_long_the_sheet_stays()
    {
        (LockVisit visit, List<LockCloseDetail> counted) = Make();
        visit.Open();
        int token = visit.BeginGuard();

        Assert.False(visit.Background()); // a buying sheet, 3 minutes or 3 hours: the rule has no time in it
        Assert.True(visit.IsOpen);
        visit.EndGuard(token);
        Assert.False(visit.IsGuarded);
        Assert.True(visit.Background());
        Assert.Equal([LockCloseDetail.Background], counted);
    }

    [Fact]
    public void Two_sheets_in_a_row_and_two_nested_each_count()
    {
        (LockVisit visit, _) = Make();
        visit.Open();

        int first = visit.BeginGuard();
        visit.EndGuard(first);
        int second = visit.BeginGuard();
        Assert.True(visit.IsGuarded);
        visit.EndGuard(second);
        Assert.False(visit.IsGuarded);

        int outer = visit.BeginGuard();
        int inner = visit.BeginGuard();
        visit.EndGuard(inner);
        Assert.True(visit.IsGuarded); // the outer sheet is still open
        Assert.False(visit.Background());
        visit.EndGuard(outer);
        Assert.False(visit.IsGuarded);
    }

    [Fact]
    public void A_guard_ended_twice_ends_once_and_never_goes_below_zero()
    {
        (LockVisit visit, _) = Make();
        visit.Open();
        int token = visit.BeginGuard();

        visit.EndGuard(token);
        visit.EndGuard(token);
        Assert.False(visit.IsGuarded);
        visit.BeginGuard();
        Assert.True(visit.IsGuarded);
    }

    [Fact]
    public void A_close_ends_every_guard_so_a_late_end_from_before_it_cannot_unguard_the_next_visit()
    {
        (LockVisit visit, _) = Make();
        visit.Open();
        int stale = visit.BeginGuard();
        visit.Close(LockCloseDetail.Tap);
        Assert.False(visit.IsGuarded); // never stays guarded for good

        visit.Open();
        int fresh = visit.BeginGuard();
        visit.EndGuard(stale); // a sheet that failed late: ignored
        Assert.True(visit.IsGuarded);
        visit.EndGuard(fresh);
        Assert.False(visit.IsGuarded);
        Assert.True(visit.Background()); // so the app can lock again
    }

    // Slice 774a batch 3: a sheet that ends while the window is stopped is judged at the window's real Resumed event, with times passed in.
    private static readonly DateTimeOffset T0 = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Grace = LockVisit.ResumeGrace;

    private static (LockVisit Visit, List<LockCloseDetail> Counted, int Token) StoppedUnderSheet()
    {
        (LockVisit visit, List<LockCloseDetail> counted) = Make();
        visit.Open();
        int token = visit.BeginGuard();
        Assert.True(visit.StoppedWhileGuarded());
        return (visit, counted, token);
    }

    [Fact]
    public void A_sheet_that_ended_within_the_grace_keeps_the_visit_open()
    {
        (LockVisit visit, List<LockCloseDetail> counted, int token) = StoppedUnderSheet();
        visit.EndGuard(token, T0);

        Assert.False(visit.Resumed(T0 + Grace, Grace));
        Assert.True(visit.IsOpen);
        Assert.Empty(counted);
    }

    [Fact]
    public void A_sheet_that_ended_long_before_the_resume_says_to_lock_and_the_lock_counts_background_once()
    {
        (LockVisit visit, List<LockCloseDetail> counted, int token) = StoppedUnderSheet();
        visit.EndGuard(token, T0);

        Assert.True(visit.Resumed(T0 + Grace + TimeSpan.FromMilliseconds(1), Grace));
        Assert.True(visit.Close(LockCloseDetail.Background)); // what the app's close path does
        Assert.False(visit.Close(LockCloseDetail.Background));
        Assert.Equal([LockCloseDetail.Background], counted);
    }

    [Fact]
    public void A_sheet_still_open_at_the_resume_keeps_the_visit_open_however_long_it_stays()
    {
        (LockVisit visit, _, _) = StoppedUnderSheet();

        Assert.False(visit.Resumed(T0 + TimeSpan.FromHours(1), Grace));
        Assert.True(visit.IsOpen);
        Assert.True(visit.IsGuarded);
    }

    [Fact]
    public void With_two_sheets_only_the_end_of_the_last_one_counts()
    {
        (LockVisit visit, _, int first) = StoppedUnderSheet();
        int second = visit.BeginGuard();
        visit.EndGuard(first, T0);
        Assert.False(visit.Resumed(T0 + TimeSpan.FromMinutes(5), Grace)); // one sheet is still open

        Assert.True(visit.StoppedWhileGuarded());
        visit.EndGuard(second, T0 + TimeSpan.FromMinutes(5));
        Assert.True(visit.Resumed(T0 + TimeSpan.FromMinutes(6), Grace));
    }

    [Fact]
    public void An_open_or_a_close_clears_the_marks_of_an_earlier_visit()
    {
        (LockVisit visit, _, int token) = StoppedUnderSheet();
        visit.EndGuard(token, T0);
        visit.Close(LockCloseDetail.Tap);
        visit.Open();
        Assert.False(visit.Resumed(T0 + TimeSpan.FromHours(1), Grace)); // nothing left over from before the close

        (LockVisit other, _, int token2) = StoppedUnderSheet();
        other.EndGuard(token2, T0);
        other.Open(); // a new open clears them too
        Assert.False(other.Resumed(T0 + TimeSpan.FromHours(1), Grace));
    }

    [Fact]
    public void A_stop_with_no_sheet_locks_as_before_and_marks_nothing()
    {
        (LockVisit visit, List<LockCloseDetail> counted) = Make();
        visit.Open();

        Assert.False(visit.StoppedWhileGuarded());
        Assert.True(visit.Background());
        Assert.Equal([LockCloseDetail.Background], counted);
        Assert.False(visit.Resumed(T0, Grace));
    }

    [Fact]
    public void The_marks_are_cleared_by_the_real_resume_so_a_second_resume_changes_nothing()
    {
        (LockVisit visit, _, int token) = StoppedUnderSheet();
        visit.EndGuard(token, T0);

        Assert.True(visit.Resumed(T0 + TimeSpan.FromMinutes(1), Grace));
        Assert.False(visit.Resumed(T0 + TimeSpan.FromMinutes(2), Grace));
    }

    [Fact]
    public void A_sheet_that_ends_while_the_window_is_in_front_marks_nothing()
    {
        (LockVisit visit, _) = Make();
        visit.Open();
        int token = visit.BeginGuard();
        visit.EndGuard(token, T0); // no stop was seen under it

        Assert.False(visit.Resumed(T0 + TimeSpan.FromHours(1), Grace));
    }

    [Fact]
    public void The_apps_real_resume_runs_the_check_and_the_sheet_end_never_does()
    {
        string app = SourceText.Read("src/Dino/DinoReader.App/App.xaml.cs");
        string guard = SourceText.Read("src/Dino/DinoReader.App/ExternalActivityGuard.cs");

        Assert.Contains("window.Resumed += (_, _) => ResumedWork(window, \"App.OnWindowResumed\", () => { if (IsLive(window)) { OnWindowResumed(NavigationOf(window)); } });", app); // Slice 819: on Windows the work runs after the activation
        Assert.Contains("Visit.Resumed(DateTimeOffset.UtcNow, LockVisit.ResumeGrace)", SourceText.BodyOf(app, "OnWindowResumed"));
        Assert.Contains("CloseGrownUpPagesAsync", SourceText.BodyOf(app, "OnWindowResumed"));
        Assert.DoesNotContain("Visit.Resumed(", SourceText.BodyOf(app, "OnResumed")); // the sheet's own end calls OnResumed: it must not run the check
        Assert.Contains("OnStopped(NavigationOf(window), external, IsLive(window))", app);
        Assert.Contains("StoppedWhileGuarded()", SourceText.BodyOf(app, "OnStopped"));
        Assert.Contains("mode.Visit.EndGuard(token, DateTimeOffset.UtcNow)", guard);
    }

    [Fact]
    public void A_sheet_that_throws_cancels_or_fails_still_ends_its_guard_in_the_apps_wrapper()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/ExternalActivityGuard.cs");

        string run = SourceText.BodyOf(source, "RunCoreAsync");
        Assert.Contains("using IDisposable guard", run); // disposed on every path, a throw included
        Assert.Contains("finally", run);
        Assert.Contains("mode.Visit.EndGuard(token, DateTimeOffset.UtcNow)", source);
        Assert.Contains("Interlocked.Exchange(ref _ended, 1)", source); // disposing twice ends once
    }
}
