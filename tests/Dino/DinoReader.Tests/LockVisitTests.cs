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

    [Fact]
    public void A_sheet_that_throws_cancels_or_fails_still_ends_its_guard_in_the_apps_wrapper()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/ExternalActivityGuard.cs");

        string run = SourceText.BodyOf(source, "RunCoreAsync");
        Assert.Contains("using IDisposable guard", run); // disposed on every path, a throw included
        Assert.Contains("finally", run);
        Assert.Contains("mode.Visit.EndGuard(token)", source);
        Assert.Contains("Interlocked.Exchange(ref _ended, 1)", source); // disposing twice ends once
    }
}
