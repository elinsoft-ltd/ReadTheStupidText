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
}
