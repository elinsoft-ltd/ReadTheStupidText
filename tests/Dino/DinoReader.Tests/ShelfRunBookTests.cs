using DinoReader.Core;

namespace DinoReader.Tests;

public class ShelfRunBookTests
{
    private sealed class FakeRun(string code, bool visible, Task previous) : ShelfRun(code, visible, previous);

    private static ShelfRunBegin<FakeRun> Begin(ShelfRunBook<FakeRun> book, string code, bool visible = false, bool allowed = true) =>
        book.Begin(code, visible, allowed, previous => new FakeRun(code, visible, previous));

    [Fact]
    public void A_language_that_is_not_allowed_is_skipped_and_registers_nothing()
    {
        var book = new ShelfRunBook<FakeRun>();

        ShelfRunBegin<FakeRun> begun = Begin(book, "fa", allowed: false);

        Assert.Equal(ShelfRunBeginKind.Skipped, begun.Kind);
        Assert.Null(begun.Run);
        Assert.False(book.IsLive("fa"));
    }

    [Fact]
    public void A_new_language_starts_a_run_that_begins_in_preparing()
    {
        var book = new ShelfRunBook<FakeRun>();

        ShelfRunBegin<FakeRun> begun = Begin(book, "fa");

        Assert.Equal(ShelfRunBeginKind.Started, begun.Kind);
        Assert.True(book.IsLive("fa"));
        Assert.Equal(ShelfAudioPhase.Preparing, begun.Run!.State.Phase);
    }

    [Fact]
    public void A_live_language_is_joined_and_a_quiet_run_turns_visible_never_back()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun first = Begin(book, "fa").Run!;

        ShelfRunBegin<FakeRun> shown = Begin(book, "fa", visible: true);
        Assert.Equal(ShelfRunBeginKind.Joined, shown.Kind);
        Assert.Same(first, shown.Run);
        Assert.True(first.Visible);

        Begin(book, "fa", visible: false);
        Assert.True(first.Visible);
    }

    [Fact]
    public void Retire_happens_once_and_the_next_run_waits_for_the_retired_one()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun first = Begin(book, "fa").Run!;

        Assert.True(book.Retire(first));
        Assert.False(book.Retire(first));
        Assert.False(book.IsLive("fa"));

        FakeRun second = Begin(book, "fa").Run!;
        Assert.Same(first.Completion.Task, second.Previous);
        Assert.False(second.Previous.IsCompleted);
        first.Completion.SetResult();
        Assert.True(second.Previous.IsCompleted);
    }

    [Fact]
    public void A_first_run_has_nothing_to_wait_for() =>
        Assert.True(Begin(new ShelfRunBook<FakeRun>(), "fa").Run!.Previous.IsCompleted);

    [Fact]
    public void Retiring_an_old_run_leaves_the_newer_run_registered()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun first = Begin(book, "fa").Run!;
        book.Retire(first);
        FakeRun second = Begin(book, "fa").Run!;

        Assert.False(book.Retire(first));
        Assert.True(book.TryGet("fa", out FakeRun? live));
        Assert.Same(second, live);
    }

    [Fact]
    public void Plan_again_marks_only_a_live_run()
    {
        var book = new ShelfRunBook<FakeRun>();
        Assert.False(book.MarkPlanAgain("fa"));

        FakeRun run = Begin(book, "fa").Run!;

        Assert.True(book.MarkPlanAgain("fa"));
        Assert.True(run.PlanAgain);
    }

    [Fact]
    public void A_run_includes_a_book_only_while_live_and_still_to_fetch()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = Begin(book, "fa").Run!;
        run.Pending.Add("b1");

        Assert.True(book.RunIncludes("fa", "b1"));
        Assert.False(book.RunIncludes("fa", "b2"));
        Assert.False(book.RunIncludes("fa", null));
        Assert.False(book.RunIncludes("de", "b1"));

        book.Retire(run);
        Assert.False(book.RunIncludes("fa", "b1"));
    }

    [Fact]
    public void The_end_reports_whether_the_run_showed_a_state_and_a_second_end_is_nothing()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = Begin(book, "fa").Run!;
        ShelfRunBook<FakeRun>.TryPublish(run, new ShelfAudioState(ShelfAudioPhase.Preparing));

        Assert.Equal(new ShelfRunEnd(true, true), book.End(run));
        Assert.Equal(new ShelfRunEnd(false, false), book.End(run));
    }

    [Fact]
    public void A_quiet_run_ends_without_a_published_state()
    {
        var book = new ShelfRunBook<FakeRun>();

        Assert.Equal(new ShelfRunEnd(true, false), book.End(Begin(book, "fa").Run!));
    }

    [Fact]
    public void A_late_state_from_an_ended_run_is_dropped()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = Begin(book, "fa").Run!;
        book.Retire(run);
        ShelfAudioState before = run.State;

        Assert.False(ShelfRunBook<FakeRun>.TryPublish(run, new ShelfAudioState(ShelfAudioPhase.Preparing)));
        Assert.Equal(before, run.State);
        Assert.False(run.Published);
    }

    [Fact]
    public void The_live_codes_follow_the_runs()
    {
        var book = new ShelfRunBook<FakeRun>();
        Begin(book, "fa");
        FakeRun de = Begin(book, "de").Run!;
        book.Retire(de);

        Assert.Equal(["fa"], book.LiveCodes);
    }

    [Fact]
    public void An_idle_state_keeps_its_lines_and_an_active_one_goes_idle()
    {
        ShelfAudioState active = new(ShelfAudioPhase.Preparing);

        Assert.False(ShelfRunBook<FakeRun>.StateAfterEnd(active).IsActive);
        Assert.Equal(ShelfAudioState.Idle, ShelfRunBook<FakeRun>.StateAfterEnd(ShelfAudioState.Idle));
    }

    [Theory]
    [InlineData(null, null, true)]
    [InlineData(null, 3, true)]
    [InlineData(2, 3, true)]
    [InlineData(3, 3, false)]
    [InlineData(4, 3, false)]
    [InlineData(1, null, false)]
    public void A_pack_is_missing_when_absent_or_older_than_the_listing(int? installed, int? listed, bool expected) =>
        Assert.Equal(expected, ShelfPackMissing.IsMissing(installed, listed));

    [Theory]
    [InlineData("c", "c", "a", "b")] // the book just opened goes first
    [InlineData(null, "a", "b", "c")]
    [InlineData("gone", "a", "b", "c")] // already fetched, or not in this run
    public void The_opened_book_is_fetched_next(string? opened, string first, string second, string third)
    {
        List<string> left = ["a", "b", "c"];
        List<string> taken = [];

        while (left.Count > 0)
        {
            taken.Add(ShelfFetchOrder.TakeNext(left, id => id, opened));
        }

        Assert.Equal([first, second, third], taken);
    }

    [Fact]
    public async Task A_run_napping_before_its_next_try_is_not_planning_until_it_is_woken()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = Begin(book, "fa").Run!;
        Assert.True(book.IsPlanning("fa"));

        Task nap = run.NapAsync(TimeSpan.FromHours(1), TestContext.Current.CancellationToken);
        Assert.True(run.Napping);
        Assert.False(book.IsPlanning("fa")); // nothing is on its way while it sleeps

        run.Wake();
        Assert.True(book.IsPlanning("fa"));
        await nap.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        run.Planned = true;
        Assert.False(book.IsPlanning("fa"));
        Assert.False(book.IsPlanning("de"));
    }

    // A live run that has planned one book only, then is asked for another (the phone run of Slice 720).
    private static FakeRun PlannedThenAsked(ShelfRunBook<FakeRun> book)
    {
        FakeRun run = Begin(book, "fa").Run!;
        run.Pending.Add("first");
        run.Planned = true;
        book.Ask("fa", ["asked"]);
        return run;
    }

    private static (ShelfRunEnd Ended, FakeRun? Next) EndAndFollow(ShelfRunBook<FakeRun> book, FakeRun run, bool allowed = true) =>
        book.EndAndFollow(run, allowed, previous => new FakeRun("fa", false, previous));

    [Fact]
    public void A_book_asked_for_after_the_plan_is_on_its_way_until_the_follow_up_has_planned_it()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = PlannedThenAsked(book);
        Assert.True(book.IsOnItsWay("fa", "asked", expected: true));

        FakeRun next = EndAndFollow(book, run).Next!;
        Assert.Same(run.Completion.Task, next.Previous);
        Assert.True(book.IsOnItsWay("fa", "asked", expected: true)); // the handoff leaves no gap

        next.Pending.Add("asked");
        next.Planned = true;
        Assert.True(book.IsOnItsWay("fa", "asked", expected: true));

        next.Pending.Remove("asked");
        Assert.False(book.IsOnItsWay("fa", "asked", expected: true));
    }

    [Fact]
    public void A_follow_up_that_leaves_the_book_out_ends_the_wait()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun next = EndAndFollow(book, PlannedThenAsked(book)).Next!;

        next.Planned = true; // not due, no pack, text behind, or the listing was given up on

        Assert.False(book.IsOnItsWay("fa", "asked", expected: true));
        Assert.Null(EndAndFollow(book, next).Next); // the ask is answered: nothing follows the follow-up
    }

    [Fact]
    public void Only_an_expected_pack_of_an_asked_book_is_on_its_way()
    {
        var book = new ShelfRunBook<FakeRun>();
        PlannedThenAsked(book);

        Assert.False(book.IsOnItsWay("fa", "asked", expected: false));
        Assert.False(book.IsOnItsWay("fa", "other", expected: true));
        Assert.False(book.IsOnItsWay("fa", null, expected: true));
        Assert.False(book.IsOnItsWay("de", "asked", expected: true));
    }

    [Fact]
    public void A_text_swap_asks_for_every_book()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = Begin(book, "fa").Run!;
        run.Planned = true;

        book.MarkPlanAgain("fa");

        Assert.True(book.IsOnItsWay("fa", "any", expected: true));
    }

    [Fact]
    public void A_retired_run_drops_what_it_was_asked_for_and_has_no_follow_up()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = PlannedThenAsked(book);

        book.Retire(run); // a cancel or a removed language

        Assert.False(book.IsOnItsWay("fa", "asked", expected: true));
        Assert.Null(EndAndFollow(book, run).Next);
        Assert.False(book.IsLive("fa"));
    }

    [Fact]
    public void A_skipped_follow_up_drops_the_ask()
    {
        var book = new ShelfRunBook<FakeRun>();

        Assert.Null(EndAndFollow(book, PlannedThenAsked(book), allowed: false).Next);
        Assert.False(book.IsOnItsWay("fa", "asked", expected: true));
    }

    [Fact]
    public async Task A_napping_run_brings_nothing_it_was_asked_for_until_it_is_woken()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = Begin(book, "fa").Run!;
        book.Ask("fa", ["asked"]);

        Task nap = run.NapAsync(TimeSpan.FromHours(1), TestContext.Current.CancellationToken);
        Assert.False(book.IsOnItsWay("fa", "asked", expected: true));

        run.Wake();
        Assert.True(book.IsOnItsWay("fa", "asked", expected: true));
        await nap.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }

    // A live run that has planned two books and is asked for the second while it still has to fetch it.
    private static FakeRun AskedWhileStillToFetch(ShelfRunBook<FakeRun> book)
    {
        FakeRun run = Begin(book, "fa").Run!;
        run.Pending.UnionWith(["first", "asked"]);
        run.Planned = true;
        book.Ask("fa", ["asked"]);
        return run;
    }

    [Fact]
    public void A_book_handled_after_it_was_asked_for_is_not_on_its_way_and_the_follow_up_is_still_made()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = AskedWhileStillToFetch(book);

        run.Handled("asked"); // its download failed, or the store has no pack

        Assert.False(book.IsOnItsWay("fa", "asked", expected: true));
        Assert.NotNull(EndAndFollow(book, run).Next);
    }

    [Fact]
    public void A_book_asked_for_again_after_it_was_handled_is_on_its_way()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = AskedWhileStillToFetch(book);
        run.Handled("asked");
        Assert.False(book.IsOnItsWay("fa", "asked", expected: true));

        book.Ask("fa", ["asked"]);

        Assert.True(book.IsOnItsWay("fa", "asked", expected: true));
    }

    [Fact]
    public void An_ask_for_every_book_leaves_out_only_the_ones_handled_since()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = AskedWhileStillToFetch(book);
        book.MarkPlanAgain("fa");

        run.Handled("first");

        Assert.False(book.IsOnItsWay("fa", "first", expected: true));
        Assert.True(book.IsOnItsWay("fa", "asked", expected: true));
        Assert.True(book.IsOnItsWay("fa", "other", expected: true));

        book.MarkPlanAgain("fa"); // a later ask counts for the handled book again

        Assert.True(book.IsOnItsWay("fa", "first", expected: true));
    }

    private static (FakeRun? Stopped, FakeRun? Next) Restart(ShelfRunBook<FakeRun> book, bool allowed = true) =>
        book.Restart("fa", allowed, (_, previous) => new FakeRun("fa", false, previous));

    [Fact]
    public void A_restarted_run_keeps_a_waiting_book_on_its_way()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = AskedWhileStillToFetch(book);

        (FakeRun? stopped, FakeRun? next) = Restart(book); // the family languages were saved without it, but an opened book is written in it

        Assert.Same(run, stopped);
        Assert.True(run.Ended);
        Assert.Same(run.Completion.Task, next!.Previous);
        Assert.True(book.IsOnItsWay("fa", "asked", expected: true));
        Assert.Null(EndAndFollow(book, run).Next); // the stopped run's own end makes no second run
        Assert.True(book.TryGet("fa", out FakeRun? live));
        Assert.Same(next, live);
    }

    [Fact]
    public void A_restart_that_is_not_allowed_only_stops_the_run()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = AskedWhileStillToFetch(book);

        (FakeRun? stopped, FakeRun? next) = Restart(book, allowed: false);

        Assert.Same(run, stopped);
        Assert.Null(next);
        Assert.False(book.IsLive("fa"));
    }

    [Fact]
    public void A_restart_with_no_live_run_starts_one()
    {
        (FakeRun? stopped, FakeRun? next) = Restart(new ShelfRunBook<FakeRun>());

        Assert.Null(stopped);
        Assert.NotNull(next);
    }

    // Slice 720 parts C and D together: a read looks a run up by the language its book names, the run is registered under the form OpenedBookAudio gives it.
    [Theory]
    [InlineData("sv")]
    [InlineData("en-GB")]
    [InlineData("ga-IE")] // a language the app has no words for
    public void The_run_of_an_opened_books_own_language_outside_the_family_is_found_by_the_read(string own)
    {
        var opened = new OpenedBookAudio();
        opened.Opened("b1", own);
        string code = opened.RunLanguages(["fa"], (_, _) => true)[1];
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = Begin(book, code).Run!;

        Assert.True(book.IsOnItsWay(own, "b1", expected: true)); // planning
        run.Pending.Add("b1");
        run.Planned = true;
        Assert.True(book.IsOnItsWay(own, "b1", expected: true)); // still to fetch
        book.Ask(code, ["b1"]);
        run.Pending.Clear();
        Assert.True(book.IsOnItsWay(own, "b1", expected: true)); // asked for again
        Assert.False(book.IsOnItsWay("fa", "b1", expected: true));
    }

    [Fact]
    public async Task A_cancel_ends_a_nap_and_throws()
    {
        var run = new FakeRun("fa", false, Task.CompletedTask);
        using var cts = new CancellationTokenSource();

        Task nap = run.NapAsync(TimeSpan.FromHours(1), cts.Token);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => nap.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Waiting_while_online_returns_at_once()
    {
        var waiter = new OnlineWaiter(() => true, TimeSpan.FromHours(1));

        await waiter.WaitAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Waiting_offline_ends_when_told_online()
    {
        bool online = false;
        var waiter = new OnlineWaiter(() => online, TimeSpan.FromHours(1));

        Task wait = waiter.WaitAsync(CancellationToken.None);
        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.False(wait.IsCompleted);

        online = true;
        waiter.NotifyOnline();

        await wait.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Waiting_offline_looks_again_after_the_retry_time()
    {
        int asks = 0;
        var waiter = new OnlineWaiter(() => ++asks > 2, TimeSpan.FromMilliseconds(20));

        await waiter.WaitAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.True(asks > 2);
    }

    [Fact]
    public async Task Waiting_offline_stops_when_cancelled()
    {
        var waiter = new OnlineWaiter(() => false, TimeSpan.FromHours(1));
        using var cts = new CancellationTokenSource();

        Task wait = waiter.WaitAsync(cts.Token);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => wait.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
    }

    [Fact]
    public void An_old_online_signal_does_not_end_the_next_wait()
    {
        var waiter = new OnlineWaiter(() => false, TimeSpan.FromHours(1));

        waiter.NotifyOnline(); // nobody is waiting: nothing is stored

        using var cts = new CancellationTokenSource();
        Task wait = waiter.WaitAsync(cts.Token);
        Assert.False(wait.IsCompleted);
        cts.Cancel();
    }

    [Fact]
    public async Task A_wake_that_comes_while_the_listing_request_is_in_flight_ends_the_next_nap_at_once()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = Begin(book, "fa").Run!;

        run.Wake(); // the book was opened while the store was being asked: no nap exists yet

        await run.NapAsync(TimeSpan.FromHours(1), TestContext.Current.CancellationToken).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.False(run.Napping);

        Task second = run.NapAsync(TimeSpan.FromHours(1), TestContext.Current.CancellationToken); // one wake is used up by one nap
        Assert.True(run.Napping);
        run.Wake();
        await second.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task A_run_stopped_before_it_unwound_still_makes_the_next_wait_for_the_first()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun a = Begin(book, "fa").Run!;
        book.Retire(a); // save 1 stops A, B starts and waits for A
        FakeRun b = Begin(book, "fa").Run!;
        book.Retire(b); // save 2 stops B before A has finished
        b.Completion.SetResult(); // B's wait threw at once, so it is complete

        Task third = book.UnwindingOf("fa"); // what run C waits for

        Assert.False(third.IsCompleted); // A is still unwinding
        a.Completion.SetResult();
        await third.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }

    [Fact]
    public void A_book_asked_for_by_name_outside_the_plan_cuts_the_run_short_but_an_every_book_ask_does_not()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = Begin(book, "fa").Run!;
        run.Pending.Add("first");
        Assert.False(run.AskedBeyondPlan); // not planned yet: the plan is not final

        run.Planned = true;
        book.Ask("fa", null); // a text swap or the network back
        Assert.False(run.AskedBeyondPlan);

        book.Ask("fa", ["first"]); // in the plan: the run gets to it anyway
        Assert.False(run.AskedBeyondPlan);

        book.Ask("fa", ["opened"]);
        Assert.True(run.AskedBeyondPlan);

        run.Handled("opened"); // answered
        Assert.False(run.AskedBeyondPlan);
    }

    [Fact]
    public void The_start_rule_is_asked_only_after_the_run_has_left_the_book()
    {
        var book = new ShelfRunBook<FakeRun>();
        FakeRun run = PlannedThenAsked(book);

        Assert.ThrowsAny<Exception>(() => book.EndAndFollow(run, () => throw new InvalidOperationException("preferences unreadable"), previous => new FakeRun("fa", false, previous)));

        Assert.False(book.IsLive("fa")); // the run is gone, not stuck registered with asks nobody answers
        Assert.True(run.Ended);
    }
}
