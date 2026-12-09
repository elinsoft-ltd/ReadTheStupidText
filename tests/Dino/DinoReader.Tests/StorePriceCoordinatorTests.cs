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
		TaskCompletionSource first = new();
		int restoreReads = 0;
		int refreshReads = 0;

		Task<LookupResult> running = rig.Coordinator.RefreshAsync(() => first.Task);
		Task<LookupResult> restore = rig.Coordinator.ReadExclusiveAsync(() => { restoreReads++; return Task.CompletedTask; });
		first.SetResult();
		Task<LookupResult> appearing = rig.Coordinator.RefreshAsync(() => { refreshReads++; return Task.CompletedTask; }); // asked as the first read ends

		await Task.WhenAll(running, restore, appearing);
		Assert.Equal(1, restoreReads);
		Assert.True(refreshReads <= 1);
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

		hung.SetResult(); // the late answer arrives after the timeout: the rows are planned again for it
		await Task.Delay(50, TestContext.Current.CancellationToken);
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
		await Task.Delay(150, TestContext.Current.CancellationToken); // well past the price timeout
		Assert.False(restore.IsCompleted);
		gate.SetResult();

		Assert.Equal(LookupResult.Done, await restore);
		Assert.Equal(1, rig.Replans);
	}

	[Fact]
	public async Task A_hung_exclusive_read_ends_at_its_cap_and_later_reads_proceed()
	{
		StorePriceCoordinator coordinator = new(Long, () => Task.CompletedTask, _ => { }, TimeSpan.FromMilliseconds(40));
		TaskCompletionSource hung = new();
		int refreshReads = 0;

		Task<LookupResult> restore = coordinator.ReadExclusiveAsync(() => hung.Task);
		Task<LookupResult> refresh = coordinator.RefreshAsync(() => { refreshReads++; return Task.CompletedTask; });

		Assert.Equal(LookupResult.TimedOut, await restore);
		Assert.Equal(LookupResult.Done, await refresh);
		Assert.Equal(1, refreshReads);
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
		Assert.Equal(LookupResult.Done, await refresh); // its own read, run after the restore ended
		Assert.Equal(1, refreshReads);
		Assert.Equal(1, rig.Replans);
	}

	[Fact]
	public async Task The_late_answer_of_a_timed_out_read_plans_the_rows_again()
	{
		Rig rig = new(TimeSpan.FromMilliseconds(30));
		TaskCompletionSource hung = new();

		Assert.Equal(LookupResult.TimedOut, await rig.Coordinator.RefreshAsync(() => hung.Task));
		Assert.Equal(0, rig.Replans);
		hung.SetResult();
		await Task.Delay(100, TestContext.Current.CancellationToken);

		Assert.Equal(1, rig.Replans);
	}
}
