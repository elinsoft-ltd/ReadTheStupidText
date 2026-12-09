using Xunit;

namespace DinoReader.Tests;

public class StorePriceCoordinatorTests
{
	private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);

	private sealed class Rig
	{
		public int Replans;
		public List<string> Faults = [];
		public StorePriceCoordinator Coordinator;

		public Rig(TimeSpan timeout) =>
			Coordinator = new StorePriceCoordinator(timeout, () => { Replans++; return Task.CompletedTask; }, ex => Faults.Add(ex.GetType().Name));
	}

	[Fact]
	public async Task Appearing_and_load_share_one_read_and_one_replan()
	{
		Rig rig = new(Long);
		TaskCompletionSource gate = new();
		int reads = 0;
		Func<Task> read = () => { reads++; return gate.Task; };

		Task<LookupResult> load = rig.Coordinator.RefreshAsync(read);
		Task<LookupResult> appearing = rig.Coordinator.RefreshAsync(read);
		gate.SetResult();

		Assert.Equal(LookupResult.Done, await load);
		Assert.Equal(LookupResult.Done, await appearing);
		Assert.Equal(1, reads);
		Assert.Equal(1, rig.Replans);
	}

	[Fact]
	public async Task Restore_never_overlaps_a_running_refresh_and_runs_after_it()
	{
		Rig rig = new(Long);
		TaskCompletionSource refreshGate = new();
		List<string> order = [];

		Task<LookupResult> refresh = rig.Coordinator.RefreshAsync(async () => { order.Add("refresh-start"); await refreshGate.Task; order.Add("refresh-end"); });
		Task<LookupResult> restore = rig.Coordinator.ReadExclusiveAsync(() => { order.Add("restore-start"); return Task.CompletedTask; });
		Assert.Equal(["refresh-start"], order);
		refreshGate.SetResult();

		Assert.Equal(LookupResult.Done, await refresh);
		Assert.Equal(LookupResult.Done, await restore);
		Assert.Equal(["refresh-start", "refresh-end", "restore-start"], order);
		Assert.Equal(2, rig.Replans); // one per read, never two for the same one
	}

	[Fact]
	public async Task Restore_runs_its_own_read_and_never_joins_the_refresh_that_started_in_the_gap()
	{
		Rig rig = new(Long);
		TaskCompletionSource first = new(TaskCreationOptions.RunContinuationsAsynchronously); // the end of the first read is delivered later, so the gap below is real
		TaskCompletionSource restoreGate = new(TaskCreationOptions.RunContinuationsAsynchronously); // holds the restore open, so it is provably pending (queued or running) at the check below
		int restoreReads = 0;
		int refreshReads = 0;

		Task<LookupResult> running = rig.Coordinator.RefreshAsync(() => first.Task);
		Task<LookupResult> restore = rig.Coordinator.ReadExclusiveAsync(() => { restoreReads++; return restoreGate.Task; });
		first.SetResult();
		await running; // the refresh is over, the restore (queued behind it) has not necessarily started: the gap
		Task<LookupResult> appearing = rig.Coordinator.RefreshAsync(() => { refreshReads++; return Task.CompletedTask; });

		Assert.Equal(LookupResult.Busy, await appearing); // never starts a read beside the restore, never joins it
		restoreGate.SetResult();
		Assert.Equal(LookupResult.Done, await restore);
		Assert.Equal(1, restoreReads);
		Assert.Equal(0, refreshReads);
	}

	[Fact]
	public async Task Two_exclusive_reads_run_one_after_the_other_each_with_its_own_read()
	{
		Rig rig = new(Long);
		TaskCompletionSource gate = new();
		List<string> order = [];

		Task<LookupResult> restore = rig.Coordinator.ReadExclusiveAsync(async () => { order.Add("restore"); await gate.Task; });
		Task<LookupResult> redeem = rig.Coordinator.ReadExclusiveAsync(() => { order.Add("redeem"); return Task.CompletedTask; });
		Assert.Equal(["restore"], order);
		gate.SetResult();

		await Task.WhenAll(restore, redeem);
		Assert.Equal(["restore", "redeem"], order);
	}

	[Fact]
	public async Task A_timed_out_read_does_not_replan_until_its_late_end_and_try_again_starts_fresh()
	{
		Rig rig = new(TimeSpan.FromMilliseconds(50));
		TaskCompletionSource hung = new();

		Assert.Equal(LookupResult.TimedOut, await rig.Coordinator.RefreshAsync(() => hung.Task));
		Assert.Equal(0, rig.Replans);
		Assert.False(rig.Coordinator.IsRunning);

		hung.SetResult(); // the late answer arrives after the timeout: the rows are planned again for it (inline: its observer has run when this returns)
		Assert.Equal(1, rig.Replans);
		Assert.Equal(LookupResult.Done, await rig.Coordinator.RefreshAsync(() => Task.CompletedTask)); // Try again starts a fresh read
		Assert.Equal(2, rig.Replans);
	}

	[Fact]
	public async Task A_failed_read_is_reported_once_and_leaves_the_rows_unplanned()
	{
		Rig rig = new(Long);

		Assert.Equal(LookupResult.Failed, await rig.Coordinator.RefreshAsync(() => Task.FromException(new InvalidOperationException())));
		Assert.Equal(["InvalidOperationException"], rig.Faults);
		Assert.Equal(0, rig.Replans);
	}

	[Fact]
	public async Task A_replan_that_throws_is_reported_and_never_escapes()
	{
		List<string> faults = [];
		StorePriceCoordinator coordinator = new(Long, () => throw new InvalidOperationException(), ex => faults.Add(ex.GetType().Name));

		Assert.Equal(LookupResult.Failed, await coordinator.RefreshAsync(() => Task.CompletedTask));
		Assert.Equal(["InvalidOperationException"], faults);
	}

	[Fact]
	public async Task A_restore_after_a_refresh_sees_the_refresh_finished_and_replanned()
	{
		Rig rig = new(Long);
		TaskCompletionSource gate = new();
		int replansWhenRestoreStarted = -1;

		Task<LookupResult> refresh = rig.Coordinator.RefreshAsync(() => gate.Task);
		gate.SetResult();
		await refresh; // the Appearing path awaits the refresh before it asks for the restore
		Task<LookupResult> restore = rig.Coordinator.ReadExclusiveAsync(() => { replansWhenRestoreStarted = rig.Replans; return Task.CompletedTask; });

		Assert.Equal(LookupResult.Done, await restore);
		Assert.Equal(1, replansWhenRestoreStarted);
		Assert.Equal(2, rig.Replans);
	}

	[Fact]
	public async Task A_slow_exclusive_read_with_no_timeout_still_ends_done_and_replans()
	{
		Rig rig = new(TimeSpan.FromMilliseconds(30));
		TaskCompletionSource gate = new();

		Task<LookupResult> restore = rig.Coordinator.ReadExclusiveAsync(() => gate.Task, Timeout.InfiniteTimeSpan);
		Task first = await Task.WhenAny(restore, Task.Delay(200, TestContext.Current.CancellationToken)); // a bounded wait for a result that must NOT come: well past the 30 ms price timeout
		Assert.NotSame(restore, first);
		gate.SetResult();

		Assert.Equal(LookupResult.Done, await restore);
		Assert.Equal(1, rig.Replans);
	}

	[Fact]
	public async Task A_timed_out_exclusive_read_frees_the_queue_while_its_call_runs_on_detached()
	{
		StorePriceCoordinator coordinator = new(Long, () => Task.CompletedTask, _ => { }, TimeSpan.FromMilliseconds(40));
		TaskCompletionSource hung = new();
		int refreshReads = 0;
		int secondExclusiveReads = 0;

		Assert.Equal(LookupResult.TimedOut, await coordinator.ReadExclusiveAsync(() => hung.Task));
		// the hung store call is still in flight, yet nothing waits for it for ever
		Assert.Equal(LookupResult.Done, await coordinator.RefreshAsync(() => { refreshReads++; return Task.CompletedTask; }));
		Assert.Equal(LookupResult.Done, await coordinator.ReadExclusiveAsync(() => { secondExclusiveReads++; return Task.CompletedTask; }));
		Assert.Equal(1, refreshReads);
		Assert.Equal(1, secondExclusiveReads);
		hung.SetResult();
	}

	[Fact]
	public async Task A_late_exclusive_answer_is_applied_though_nobody_waits_for_it_any_more()
	{
		int replans = 0;
		StorePriceCoordinator coordinator = new(Long, () => { replans++; return Task.CompletedTask; }, _ => { }, TimeSpan.FromMilliseconds(30));
		TaskCompletionSource hung = new(); // the restore the grown-up left the tab on: no caller awaits it, the page is gone

		Assert.Equal(LookupResult.TimedOut, await coordinator.ReadExclusiveAsync(() => hung.Task));
		Assert.Equal(0, replans);
		hung.SetResult(); // inline: the late observer has run when this returns

		Assert.Equal(1, replans); // the late "these books are owned" is applied at once, by the coordinator, not by a page
	}

	[Fact]
	public async Task A_refresh_asked_during_an_exclusive_read_answers_busy_at_once_and_reads_nothing()
	{
		Rig rig = new(Long);
		TaskCompletionSource gate = new();
		int refreshReads = 0;

		Task<LookupResult> restore = rig.Coordinator.ReadExclusiveAsync(() => gate.Task);
		Task<LookupResult> refresh = rig.Coordinator.RefreshAsync(() => { refreshReads++; return Task.CompletedTask; });

		Assert.True(refresh.IsCompleted); // the free list shows at once, never queued behind the restore
		Assert.Equal(LookupResult.Busy, await refresh); // not TimedOut: the store is not offline, so no offline notice
		gate.SetResult();
		Assert.Equal(LookupResult.Done, await restore);
		Assert.Equal(0, refreshReads);
	}

	[Fact]
	public async Task A_guard_that_wraps_the_exclusive_read_stays_held_until_it_ends_and_drops_a_buy()
	{
		Rig rig = new(Long);
		BusyGuard guard = new();
		TaskCompletionSource gate = new();
		bool buyRan = false;

		Task restore = guard.RunWhenFreeAsync(() => rig.Coordinator.ReadExclusiveAsync(() => gate.Task), TestContext.Current.CancellationToken);
		Assert.True(guard.IsBusy);
		await guard.RunAsync(() => { buyRan = true; return Task.CompletedTask; }); // Buy and Get use RunAsync: dropped while the restore is inside the queue
		Assert.False(buyRan);
		gate.SetResult();
		await restore;

		Assert.False(guard.IsBusy);
	}

	[Fact]
	public async Task A_guard_that_wraps_a_timed_out_exclusive_read_is_released_with_its_cap()
	{
		StorePriceCoordinator coordinator = new(Long, () => Task.CompletedTask, _ => { }, TimeSpan.FromMilliseconds(30));
		BusyGuard guard = new();
		TaskCompletionSource hung = new();

		await guard.RunWhenFreeAsync(() => coordinator.ReadExclusiveAsync(() => hung.Task), TestContext.Current.CancellationToken);

		Assert.False(guard.IsBusy); // the cap passed: the page is usable again, the queue is free
		hung.SetResult();
	}

	[Fact]
	public async Task A_refresh_never_joins_an_exclusive_read_and_its_failure_is_not_the_refreshs()
	{
		Rig rig = new(Long);
		TaskCompletionSource restoreGate = new();
		int refreshReads = 0;

		Task<LookupResult> restore = rig.Coordinator.ReadExclusiveAsync(() => restoreGate.Task);
		Task<LookupResult> refresh = rig.Coordinator.RefreshAsync(() => { refreshReads++; return Task.CompletedTask; });
		restoreGate.SetException(new InvalidOperationException());

		Assert.Equal(LookupResult.Failed, await restore);
		Assert.Equal(LookupResult.Busy, await refresh); // never queued behind the restore, never its answer
		Assert.Equal(0, refreshReads);
		Assert.Equal(0, rig.Replans);
	}

	[Fact]
	public async Task A_late_answer_that_arrives_while_a_newer_read_runs_does_not_replan_under_it()
	{
		Rig rig = new(TimeSpan.FromMilliseconds(30));
		TaskCompletionSource hung = new();
		TaskCompletionSource newer = new();

		Assert.Equal(LookupResult.TimedOut, await rig.Coordinator.RefreshAsync(() => hung.Task));
		Task<LookupResult> fresh = rig.Coordinator.RefreshAsync(() => newer.Task); // the Try again, in flight
		hung.SetResult(); // the late answer, inline

		Assert.Equal(0, rig.Replans); // no flicker of the prices under the newer read
		newer.SetResult();
		Assert.Equal(LookupResult.Done, await fresh);
		Assert.Equal(1, rig.Replans); // the newer read plans the rows once
	}
}
