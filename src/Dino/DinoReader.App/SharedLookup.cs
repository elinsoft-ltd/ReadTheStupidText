namespace DinoReader;

/// <summary>How a shared lookup ended. A timed-out lookup is abandoned, so the next join starts a fresh one.</summary>
public enum LookupResult { Done, Failed, TimedOut }

/// <summary>Slice 461: one lookup in flight at a time (the store price lookup). Every caller joins the running one, never a second;
/// a lookup that faults or outlasts the timeout ends for everyone and the next caller starts a new one. Used on the UI thread only.</summary>
public sealed class SharedLookup
{
	private readonly TimeSpan _timeout;
	private Task<LookupResult>? _running;

	public SharedLookup(TimeSpan timeout) => _timeout = timeout;

	public bool IsRunning => _running is not null;

	/// <summary>Joins the running lookup, or starts <paramref name="start"/>. Never faults: a fault is <see cref="LookupResult.Failed"/>, reported through <paramref name="onFault"/> once.</summary>
	public Task<LookupResult> JoinOrStart(Func<Task> start, Action<Exception> onFault)
	{
		if (_running is { } running)
		{
			return running;
		}

		Task<LookupResult> started = RunAsync(start, onFault);
		if (!started.IsCompleted)
		{
			_running = started; // one that ended synchronously has already cleared itself and is never kept
		}

		return started;
	}

	private async Task<LookupResult> RunAsync(Func<Task> start, Action<Exception> onFault)
	{
		using CancellationTokenSource timer = new();
		try
		{
			Task lookup = start();
			Task finished = await Task.WhenAny(lookup, Task.Delay(_timeout, timer.Token));
			if (finished != lookup)
			{
				_ = lookup.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted); // the abandoned lookup's late fault is observed, not raised
				return LookupResult.TimedOut;
			}

			timer.Cancel();
			await lookup;
			return LookupResult.Done;
		}
		catch (Exception ex)
		{
			onFault(ex);
			return LookupResult.Failed;
		}
		finally
		{
			_running = null; // the await continuation runs on the UI thread
		}
	}
}
