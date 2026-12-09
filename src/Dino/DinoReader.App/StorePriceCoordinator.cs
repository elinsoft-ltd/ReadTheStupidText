namespace DinoReader;

/// <summary>Slice 461: the ONE owner of every read of the store account on the Store tab (the first load, the silent refresh on Appearing, redeem, Restore). It sits on <see cref="SharedLookup"/> (one read at a time,
/// a timeout, a late result ignored) and owns the one replan: after a read that finished, the rows are planned again once, however many callers joined it.
/// <see cref="RefreshAsync"/> joins a refresh already running (load and Appearing want the same answer); <see cref="ReadExclusiveAsync"/> never joins one: it waits its turn behind everything running, then runs its own read
/// (Restore and a redeem need their own answer, never a lookup that began before them). Used on the UI thread only.</summary>
public sealed class StorePriceCoordinator
{
	private readonly SharedLookup _lookup;
	private readonly Func<Task> _replan;
	private readonly Action<Exception> _onFault;
	private Task<LookupResult>? _refresh; // the running refresh with its replan: every joiner gets this one task, so the rows are planned once
	private Task _exclusiveTail = Task.CompletedTask; // exclusive reads run in the order they were asked

	/// <param name="replan">Plans the rows again; the page decides whether it still shows (a page that was left skips it).</param>
	/// <param name="onFault">Reports a read that threw (once); the read's result is then <see cref="LookupResult.Failed"/>.</param>
	public StorePriceCoordinator(TimeSpan timeout, Func<Task> replan, Action<Exception> onFault)
	{
		_lookup = new SharedLookup(timeout, () => _ = ReplanSafeAsync());
		_replan = replan;
		_onFault = onFault;
	}

	public bool IsRunning => _lookup.IsRunning;

	/// <summary>Joins the refresh that is running, or starts <paramref name="read"/>; after a read that finished the rows are planned again once. Never faults.</summary>
	public Task<LookupResult> RefreshAsync(Func<Task> read)
	{
		if (_refresh is { IsCompleted: false } running)
		{
			return running;
		}

		return _refresh = _exclusiveTail.IsCompleted
			? ReadAndReplanAsync(() => _lookup.JoinOrStart(read, _onFault))
			: RefreshAfterExclusiveAsync(read); // a Restore or redeem lookup is never joined: its answer, failure and replan are its own
	}

	private async Task<LookupResult> RefreshAfterExclusiveAsync(Func<Task> read)
	{
		while (!_exclusiveTail.IsCompleted)
		{
			await _exclusiveTail;
		}

		return await ReadAndReplanAsync(() => _lookup.JoinOrStart(read, _onFault));
	}

	/// <summary>Waits for the reads before it (a refresh, an earlier exclusive one), then runs <paramref name="read"/> as a read of its own; the rows are planned again once if it finished. Never faults.</summary>
	/// <param name="timeout">Null is the price timeout. A read that waits for the person (a store sign-in sheet in Restore or redeem) passes <see cref="Timeout.InfiniteTimeSpan"/>, so a slow answer is still applied.</param>
	public async Task<LookupResult> ReadExclusiveAsync(Func<Task> read, TimeSpan? timeout = null)
	{
		Task before = _exclusiveTail;
		TaskCompletionSource mine = new(TaskCreationOptions.RunContinuationsAsynchronously);
		_exclusiveTail = mine.Task;
		try
		{
			await before;
			return await ReadAndReplanAsync(() => _lookup.StartAfterRunning(read, _onFault, timeout));
		}
		finally
		{
			mine.SetResult();
		}
	}

	private async Task<LookupResult> ReadAndReplanAsync(Func<Task<LookupResult>> run)
	{
		LookupResult result = await run();
		if (result != LookupResult.Done)
		{
			return result; // a timed-out or failed read changes nothing: the rows stay as they were
		}

		return await ReplanSafeAsync();
	}

	private async Task<LookupResult> ReplanSafeAsync()
	{
		try
		{
			await _replan();
			return LookupResult.Done;
		}
		catch (Exception ex)
		{
			// no-fallback: the caller's onFault callback reports the fault with its own FallbackArea
			_onFault(ex);
			return LookupResult.Failed;
		}
	}
}
