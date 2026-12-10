namespace DinoReader.Core;

/// <summary>Slice 552: a moment in a book's reading that a feature may react to. The reading page raises these; a feature (counting, a long lock read, background music, spoken titles) subscribes to the ones it needs, so a new feature adds a file and not another branch to the page.</summary>
public enum ReadingMoment
{
	BookOpened,
	PageShown,
	PieceAudioFinished,
	BookFinished,
	WindowStopped,
	WindowResumed,
	PageLeft,
}

/// <summary>
/// Slice 552: the list of listeners per <see cref="ReadingMoment"/>. Pure: no UI, no threads. A listener runs on the thread that raises the moment (the page raises on the main thread),
/// in the order it subscribed. A listener that throws is not caught here: the page's own fallback rules decide what a failed feature means, so one never hides another's failure by accident.
/// </summary>
public sealed class ReadingMoments
{
	private readonly Dictionary<ReadingMoment, List<Action>> _listeners = [];

	/// <summary>Runs <paramref name="listener"/> each time <paramref name="moment"/> is raised, until the returned handle is disposed.</summary>
	public IDisposable Subscribe(ReadingMoment moment, Action listener)
	{
		if (!_listeners.TryGetValue(moment, out List<Action>? list))
		{
			list = [];
			_listeners[moment] = list;
		}

		list.Add(listener);
		return new Subscription(this, moment, listener);
	}

	/// <summary>Runs every listener of <paramref name="moment"/>, in subscription order. A listener added or removed by a listener takes effect from the next raise.</summary>
	public void Raise(ReadingMoment moment)
	{
		if (!_listeners.TryGetValue(moment, out List<Action>? list))
		{
			return;
		}

		foreach (Action listener in list.ToArray())
		{
			listener();
		}
	}

	private void Remove(ReadingMoment moment, Action listener)
	{
		if (_listeners.TryGetValue(moment, out List<Action>? list))
		{
			list.Remove(listener);
		}
	}

	private sealed class Subscription(ReadingMoments owner, ReadingMoment moment, Action listener) : IDisposable
	{
		private bool _disposed;

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			owner.Remove(moment, listener);
		}
	}
}
