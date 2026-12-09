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
		Assert.Equal(LookupResult.TimedOut, await lookup.JoinOrStart(() => { starts++; return Task.CompletedTask; }, _ => { })); // the abandoned one still runs: no second beside it
		Assert.Equal(1, starts);
		hung.SetResult();
		Assert.Equal(LookupResult.Done, await lookup.JoinOrStart(() => { starts++; return Task.CompletedTask; }, _ => { }));
		Assert.Equal(2, starts);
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
		hung.SetException(new InvalidOperationException());
		await Task.Delay(50, TestContext.Current.CancellationToken);

		Assert.Equal(0, faults);
	}
}
