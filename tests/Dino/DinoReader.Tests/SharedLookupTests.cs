using Xunit;

namespace DinoReader.Tests;

public class SharedLookupTests
{
	private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);

	[Fact]
	public async Task A_second_caller_joins_the_running_lookup_and_never_starts_another()
	{
		SharedLookup lookup = new(Long);
		TaskCompletionSource gate = new();
		int starts = 0;
		Func<Task> start = () => { starts++; return gate.Task; };

		Task<LookupResult> first = lookup.JoinOrStart(start, _ => { });
		Task<LookupResult> second = lookup.JoinOrStart(start, _ => { });
		Assert.True(lookup.IsRunning);
		gate.SetResult();

		Assert.Equal(LookupResult.Done, await first);
		Assert.Equal(LookupResult.Done, await second);
		Assert.Equal(1, starts);
		Assert.False(lookup.IsRunning);
	}

	[Fact]
	public async Task A_fault_is_reported_once_and_the_next_caller_starts_fresh()
	{
		SharedLookup lookup = new(Long);
		int faults = 0;
		Task<LookupResult> failed = lookup.JoinOrStart(() => Task.FromException(new InvalidOperationException()), _ => faults++);

		Assert.Equal(LookupResult.Failed, await failed);
		Assert.Equal(1, faults);
		Assert.Equal(LookupResult.Done, await lookup.JoinOrStart(() => Task.CompletedTask, _ => faults++));
		Assert.Equal(1, faults);
	}

	[Fact]
	public async Task A_hung_lookup_times_out_and_try_again_starts_a_fresh_one()
	{
		SharedLookup lookup = new(TimeSpan.FromMilliseconds(50));
		TaskCompletionSource hung = new();
		int starts = 0;

		Assert.Equal(LookupResult.TimedOut, await lookup.JoinOrStart(() => { starts++; return hung.Task; }, _ => { }));
		Assert.False(lookup.IsRunning);
		Assert.Equal(LookupResult.Done, await lookup.JoinOrStart(() => { starts++; return Task.CompletedTask; }, _ => { })); // the hung one is detached: a new lookup starts beside it
		Assert.Equal(2, starts);
		hung.SetResult();
		Assert.False(lookup.IsRunning);
	}

	[Fact]
	public async Task StartAfterRunning_reads_afresh_even_while_an_older_lookup_hangs()
	{
		SharedLookup lookup = new(TimeSpan.FromMilliseconds(50));
		TaskCompletionSource hung = new();
		int starts = 0;

		Assert.Equal(LookupResult.TimedOut, await lookup.JoinOrStart(() => { starts++; return hung.Task; }, _ => { }));
		Assert.Equal(LookupResult.Done, await lookup.StartAfterRunning(() => { starts++; return Task.CompletedTask; }, _ => { }));
		Assert.Equal(2, starts);
	}

	[Fact]
	public async Task The_late_end_of_a_detached_lookup_does_not_clear_a_newer_one()
	{
		SharedLookup lookup = new(TimeSpan.FromMilliseconds(50));
		TaskCompletionSource hung = new();
		TaskCompletionSource newer = new();

		Assert.Equal(LookupResult.TimedOut, await lookup.JoinOrStart(() => hung.Task, _ => { }));
		Task<LookupResult> second = lookup.JoinOrStart(() => newer.Task, _ => { });
		hung.SetResult(); // inline: the late end has been seen when this returns

		Assert.True(lookup.IsRunning);
		newer.SetResult();
		Assert.Equal(LookupResult.Done, await second);
		Assert.False(lookup.IsRunning);
	}

	[Fact]
	public async Task StartAfterRunning_waits_for_the_running_lookup_then_reads_afresh()
	{
		SharedLookup lookup = new(Long);
		TaskCompletionSource gate = new();
		int starts = 0;

		Task<LookupResult> older = lookup.JoinOrStart(() => { starts++; return gate.Task; }, _ => { });
		Task<LookupResult> fresh = lookup.StartAfterRunning(() => { starts++; return Task.CompletedTask; }, _ => { });
		Assert.Equal(1, starts);
		gate.SetResult();

		Assert.Equal(LookupResult.Done, await older);
		Assert.Equal(LookupResult.Done, await fresh);
		Assert.Equal(2, starts);
	}

	[Fact]
	public async Task A_late_fault_from_an_abandoned_lookup_does_not_surface()
	{
		SharedLookup lookup = new(TimeSpan.FromMilliseconds(50));
		TaskCompletionSource hung = new();
		int faults = 0;

		Assert.Equal(LookupResult.TimedOut, await lookup.JoinOrStart(() => hung.Task, _ => faults++));
		hung.SetException(new InvalidOperationException()); // inline: the late observer has run when this returns

		Assert.Equal(0, faults);
	}

	[Fact]
	public async Task A_late_callback_that_throws_is_swallowed_and_a_late_success_with_a_newer_lookup_running_is_skipped()
	{
		int lateCalls = 0;
		SharedLookup lookup = new(TimeSpan.FromMilliseconds(30), () => { lateCalls++; throw new InvalidOperationException(); });
		TaskCompletionSource hung = new();
		TaskCompletionSource newer = new();

		Assert.Equal(LookupResult.TimedOut, await lookup.JoinOrStart(() => hung.Task, _ => { }));
		hung.SetResult(); // the throwing callback must not escape
		Assert.Equal(1, lateCalls);

		TaskCompletionSource hung2 = new();
		Assert.Equal(LookupResult.TimedOut, await lookup.JoinOrStart(() => hung2.Task, _ => { }));
		Task<LookupResult> running = lookup.JoinOrStart(() => newer.Task, _ => { });
		hung2.SetResult();
		Assert.Equal(1, lateCalls); // a newer lookup is in flight: the late success does not call back
		newer.SetResult();
		await running;
	}
}
