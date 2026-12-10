using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

/// <summary>How a shared lookup ended. A timed-out lookup is abandoned, so the next join starts a fresh one. Busy is not an ending of a read: none was started because an exclusive read (Restore, redeem) runs and plans the rows itself.</summary>
public enum LookupResult { Done, Failed, TimedOut, Busy }

/// <summary>Slice 461: one lookup in flight at a time (the store price lookup). Every caller joins the running one, never a second;
/// a lookup that faults or outlasts the timeout ends for everyone (the hung one is detached) and the next caller starts a new one. Used on the UI thread only.</summary>
public sealed class SharedLookup
{
	private readonly TimeSpan _timeout;
	private Task<LookupResult>? _running;
	private int _generation; // bumped per started lookup; only the newest one may clear _running

	private readonly Action? _onLateDone;

	/// <param name="onLateDone">Called on the UI thread when a lookup that already ended as <see cref="LookupResult.TimedOut"/> finishes later, successfully: a newer lookup may have started beside it (a hung store call
	/// cannot be cancelled), so its late answer changes state under rows that were planned meanwhile and the owner plans them again.</param>
	public SharedLookup(TimeSpan timeout, Action? onLateDone = null)
	{
		_timeout = timeout;
		_onLateDone = onLateDone;
	}

	public bool IsRunning => _running is not null;

	/// <summary>Joins the running lookup, or starts <paramref name="start"/>. Never faults: a fault is <see cref="LookupResult.Failed"/>, reported through <paramref name="onFault"/> once.</summary>
	public Task<LookupResult> JoinOrStart(Func<Task> start, Action<Exception> onFault, TimeSpan? timeout = null)
	{
		if (_running is { } running)
		{
			return running;
		}

		int generation = ++_generation; // a timed-out lookup is detached: a new one may start, the old one's late end is ignored
		Task<LookupResult> started = RunAsync(start, onFault, generation, timeout ?? _timeout);
		if (!started.IsCompleted)
		{
			_running = started; // one that ended synchronously has already cleared itself and is never kept
		}

		return started;
	}

	/// <summary>Like <see cref="JoinOrStart"/>, but a lookup already running only started before the caller's change (a redeemed code): wait for it to end, then read afresh.</summary>
	public async Task<LookupResult> StartAfterRunning(Func<Task> start, Action<Exception> onFault, TimeSpan? timeout = null)
	{
		while (_running is { } running)
		{
			await running; // looped: another caller may start one in the gap, and this call must never join a lookup that is not its own
		}

		return await JoinOrStart(start, onFault, timeout); // nothing runs here (no await since the check), so this always starts its own
	}

	private async Task ObserveLateEndAsync(Task lookup)
	{
		try
		{
			await lookup;
		}
		catch (Exception)
		{
			// no-fallback: a timed-out lookup's late fault was already reported as the timeout; nothing changed
			return;
		}

		if (_running is not null)
		{
			return; // a newer lookup is in flight and plans the rows itself when it ends: replanning now would flicker the prices under it
		}

		try
		{
			_onLateDone?.Invoke();
		}
		catch (Exception)
		{
			// no-fallback: the owner's callback reports its own faults; a throwing one must never become an unobserved task fault
		}
	}

	private async Task<LookupResult> RunAsync(Func<Task> start, Action<Exception> onFault, int generation, TimeSpan timeout)
	{
		using CancellationTokenSource timer = new();
		try
		{
			Task lookup = start();
			Task finished = await Task.WhenAny(lookup, Task.Delay(timeout, timer.Token));
			if (finished != lookup)
			{
				_ = BackgroundWork.Run(FallbackArea.Store, () => ObserveLateEndAsync(lookup), FallbackReason.StoreFailed); // the abandoned lookup's late fault is observed, not raised; its late success is reported
				return LookupResult.TimedOut;
			}

			timer.Cancel();
			await lookup;
			return LookupResult.Done;
		}
		catch (Exception ex)
		{
			// no-fallback: the caller's onFault callback reports the fault with its own FallbackArea
			onFault(ex);
			return LookupResult.Failed;
		}
		finally
		{
			if (generation == _generation)
			{
				_running = null; // the await continuation runs on the UI thread; an older lookup never clears a newer one
			}
		}
	}
}
