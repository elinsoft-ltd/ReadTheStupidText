using DinoReader.Core;
using DinoReader.Core.MusicDownloads;

namespace DinoReader;

/// <summary>Slice 656c (decision 1): books always go first. A book download (the first books at start-up, a shelf book's pre-made audio) holds a <see cref="Begin"/> scope while it runs; the music queue pauses while any is held.</summary>
public sealed class BookDownloadSignal
{
	/// <summary>The one signal the app's book downloads and the music queue share.</summary>
	public static BookDownloadSignal Shared { get; } = new();

	private readonly object _lock = new();
	private int _open;

	/// <summary>Raised when the signal goes busy or idle.</summary>
	public event Action? Changed;

	/// <summary>True while at least one book download runs.</summary>
	public bool Busy
	{
		get
		{
			lock (_lock)
			{
				return _open > 0;
			}
		}
	}

	/// <summary>Marks a book download as running until the returned scope is disposed.</summary>
	public IDisposable Begin()
	{
		bool wasIdle;
		lock (_lock)
		{
			wasIdle = _open++ == 0;
		}

		if (wasIdle)
		{
			RaiseChanged();
		}

		return new Scope(this);
	}

	/// <summary>Completes once no book download runs and none started during <paramref name="settle"/> (a short pause that lets the next book job begin, so the music does not start between two jobs).</summary>
	public async Task WaitIdleAsync(TimeSpan settle, CancellationToken cancel)
	{
		while (true)
		{
			while (Busy)
			{
				await Task.Delay(IdlePoll, cancel);
			}

			if (settle > TimeSpan.Zero)
			{
				await Task.Delay(settle, cancel);
			}

			if (!Busy)
			{
				return;
			}
		}
	}

	private static readonly TimeSpan IdlePoll = TimeSpan.FromMilliseconds(250);

	private void End()
	{
		bool nowIdle;
		lock (_lock)
		{
			nowIdle = --_open == 0;
		}

		if (nowIdle)
		{
			RaiseChanged();
		}
	}

	// A listener's exception never reaches the book download that raised the signal.
	private void RaiseChanged()
	{
		foreach (Action listener in Changed?.GetInvocationList().Cast<Action>() ?? [])
		{
			try
			{
				listener();
			}
			catch (Exception)
			{
				// no-fallback: a listener failed; the book download goes on
			}
		}
	}

	private sealed class Scope(BookDownloadSignal owner) : IDisposable
	{
		private int _ended;

		public void Dispose()
		{
			if (Interlocked.Exchange(ref _ended, 1) == 0)
			{
				owner.End();
			}
		}
	}
}

/// <summary>What the music page shows in place of the track list while no track is on the phone.</summary>
public enum MusicPackCard { None, Wait, Failed }

/// <summary>Slice 656c (decision 3): keeps the app alive and the network open while music downloads with the phone locked (Android: the foreground service of the voice packs); iOS uses the background transfer instead.</summary>
public interface IMusicKeepAlive
{
	IMusicKeepAliveScope Begin();
}

/// <summary>One running keep-alive; dispose it when the queue has nothing left to fetch.</summary>
public interface IMusicKeepAliveScope : IDisposable
{
	/// <summary>The fraction of the current track done, 0..1.</summary>
	void Progress(double fraction);
}

/// <summary>
/// Slice 656c: downloads the background music one track at a time, in list order, with the rules of Slice 656b (<see cref="MusicDownloadPlan"/>, <see cref="MusicRetryRule"/>, <see cref="TrackDownloadState"/>).
/// It starts with the app and never waits for the music page. Books go first (decision 1): while a <see cref="BookDownloadSignal"/> scope is open the current track is cancelled (its <c>.partial</c> file stays)
/// and, once the books are done, the track resumes with one Range request. A failed track shows RetryLater and is tried again when the app opens, when the network comes back and once an hour; it never
/// gives up (decision 4). Plain .NET, so the order, the pause and the resume are unit-tested with a fake fetcher.
/// </summary>
public sealed class MusicDownloadQueue(
	MusicPackStore store,
	IMusicTrackFetcher fetcher,
	BookDownloadSignal books,
	Func<IReadOnlyList<string>> savedOrder,
	Func<DateTimeOffset> now,
	Action<string> log,
	IMusicKeepAlive? keepAlive = null,
	TimeSpan? settle = null)
{
	private static readonly TimeSpan QuietWait = TimeSpan.FromHours(6);

	private readonly object _lock = new();
	private readonly Dictionary<string, TrackDownloadState> _states = [];
	private readonly Dictionary<string, DateTimeOffset> _failedAt = [];
	private readonly SemaphoreSlim _wake = new(0);
	private readonly TimeSpan _settle = settle ?? TimeSpan.FromSeconds(2);
	private int _passesDone;
	private bool _passRunning;
	private bool _networkBack;
	private bool _userCancelled;
	private CancellationTokenSource? _running; // the running track's pause source; set and cleared under _lock

	/// <summary>Raised with the track id when its state changed (a new 5% step, ready, failed, waiting again).</summary>
	public event Action<string>? TrackChanged;

	/// <summary>The state of one track's row: Ready once it is on the phone, else what the queue is doing with it (Waiting before the queue has seen it).</summary>
	public TrackDownloadState StateOf(string trackId)
	{
		lock (_lock)
		{
			return _states.TryGetValue(trackId, out TrackDownloadState state) ? state : TrackDownloadState.Waiting;
		}
	}

	/// <summary>Raised when a pass has ended (it fetched, failed or found no list), so a page can stop showing a wait.</summary>
	public event Action? PassFinished;

	/// <summary>True once the first pass has ended.</summary>
	public bool FirstPassDone
	{
		get
		{
			lock (_lock)
			{
				return _passesDone > 0;
			}
		}
	}

	/// <summary>Raised when a pass has begun, so a page can show its wait at once.</summary>
	public event Action? PassStarted;

	/// <summary>True for the whole of a pass, including the time it waits for a book download (a track about to be fetched has no state yet).</summary>
	public bool Running
	{
		get
		{
			lock (_lock)
			{
				return _passRunning;
			}
		}
	}

	/// <summary>The card the music page shows while no track is on the phone: a wait until the first pass ended or while a pass runs, else the failure text; None when the card is not wanted.</summary>
	public static MusicPackCard CardFor(bool dinoAndMine, bool trackInstalled, bool firstPassDone, bool running)
	{
		if (!dinoAndMine || trackInstalled)
		{
			return MusicPackCard.None;
		}

		return !firstPassDone || running ? MusicPackCard.Wait : MusicPackCard.Failed;
	}

	/// <summary>Tells the queue the network came back: a failed track is tried at once.</summary>
	public void NetworkBack()
	{
		lock (_lock)
		{
			_networkBack = true;
		}

		log("music queue: the network is back");
		_wake.Release();
	}

	/// <summary>The user cancelled the music download from the notification: the running track stops and shows RetryLater until the next trigger.</summary>
	public void CancelFromNotification()
	{
		lock (_lock)
		{
			_userCancelled = true;
			_running?.Cancel(); // stops the running fetch at once; its .partial stays
		}

		log("music queue: cancelled from the notification");
	}

	/// <summary>The queue's whole life: a pass when the app opens, then a pass when the network comes back or an hour (or, when nothing failed, six hours) has passed. Ends only when <paramref name="cancel"/> does.</summary>
	public async Task RunAsync(CancellationToken cancel)
	{
		bool appOpened = true;
		try
		{
			while (!cancel.IsCancellationRequested)
			{
				bool failures = await RunPassGuardedAsync(appOpened, cancel);
				appOpened = false;
				await WaitForTriggerAsync(failures ? MusicRetryRule.Interval : QuietWait, cancel);
			}
		}
		catch (OperationCanceledException) when (cancel.IsCancellationRequested)
		{
			// no-fallback: the caller's own stop token ended the loop mid-pass; that is a normal end, not a failure
		}
	}

	// A file error (full disk, locked file) in one pass is logged and retried at the next trigger; it never ends the queue.
	private async Task<bool> RunPassGuardedAsync(bool appOpened, CancellationToken cancel)
	{
		try
		{
			lock (_lock)
			{
				_passRunning = true;
			}

			Raise(PassStarted);
			return await RunPassAsync(appOpened, TakeNetworkBack(), cancel);
		}
		catch (Exception ex) when (!cancel.IsCancellationRequested)
		{
			// no-fallback: the pass failed (a file, a bad name, a bad index, ...); the queue keeps its loop and tries again at the next trigger
			log($"music queue: the pass failed ({ex.GetType().Name}: {ex.Message}), trying again later");
			return true;
		}
		finally
		{
			lock (_lock)
			{
				_passesDone++;
				_passRunning = false;
			}

			Raise(PassFinished);
		}
	}

	// Every event of the queue goes through here: a throwing subscriber (a page that is gone) is logged and never ends the loop.
	private void Raise(Action? handlers)
	{
		foreach (Action handler in handlers?.GetInvocationList().Cast<Action>() ?? [])
		{
			try
			{
				handler();
			}
			catch (Exception ex)
			{
				// no-fallback: a subscriber failed; the queue goes on
				log($"music queue: an event handler failed ({ex.GetType().Name}: {ex.Message})");
			}
		}
	}

	private void Raise(Action<string>? handlers, string argument)
	{
		foreach (Action<string> handler in handlers?.GetInvocationList().Cast<Action<string>>() ?? [])
		{
			try
			{
				handler(argument);
			}
			catch (Exception ex)
			{
				// no-fallback: a subscriber failed; the queue goes on
				log($"music queue: an event handler failed ({ex.GetType().Name}: {ex.Message})");
			}
		}
	}

	/// <summary>
	/// One pass: adopts the packs-13 folder, reads the track list, deletes the files no track wants, and downloads each missing track that is due, in order. Returns true when a track failed or waits to be retried.
	/// </summary>
	public async Task<bool> RunPassAsync(bool appOpened, bool networkBack, CancellationToken cancel)
	{
		store.AdoptLegacyFolder();
		if (await store.RefreshListAsync(cancel) is not { } list)
		{
			log("music queue: no track list known yet");
			return true;
		}

		MusicDownloadPlan plan = MusicDownloadPlan.Build(list.Tracks, store.FilesOnPhone(), savedOrder());
		store.Delete(plan.Delete);
		store.DeleteStalePartials(list);
		Publish(plan);
		return plan.Fetch.Count > 0 && await FetchAllAsync(plan.Fetch, appOpened, networkBack, cancel);
	}

	private async Task<bool> FetchAllAsync(IReadOnlyList<MusicListedTrack> tracks, bool appOpened, bool networkBack, CancellationToken cancel)
	{
		lock (_lock)
		{
			_userCancelled = false;
		}

		if (!tracks.Any(t => IsDue(t, appOpened, networkBack)))
		{
			return true; // every track waits for its retry time: no notification, no service
		}

		bool anyFailed = false;
		using IMusicKeepAliveScope? scope = keepAlive?.Begin();
		foreach (MusicListedTrack track in tracks)
		{
			if (!IsDue(track, appOpened, networkBack))
			{
				anyFailed = true;
				continue;
			}

			anyFailed |= !await DownloadAsync(track, scope, cancel);
			if (UserCancelled())
			{
				return true;
			}
		}

		return anyFailed;
	}

	private bool IsDue(MusicListedTrack track, bool appOpened, bool networkBack)
	{
		DateTimeOffset? failed;
		lock (_lock)
		{
			failed = _failedAt.TryGetValue(track.Id, out DateTimeOffset at) ? at : null;
		}

		return MusicRetryRule.IsDue(failed, now(), appOpened, networkBack);
	}

	// True when the track is on the phone; false when it failed (it shows RetryLater). A pause for books is not a failure: it waits and goes on from the partial file.
	private async Task<bool> DownloadAsync(MusicListedTrack track, IMusicKeepAliveScope? scope, CancellationToken cancel)
	{
		while (true)
		{
			await books.WaitIdleAsync(_settle, cancel);
			SetState(track.Id, TrackDownloadState.Downloading(0));
			using var pause = CancellationTokenSource.CreateLinkedTokenSource(cancel);
			void PauseForBooks()
			{
				try
				{
					if (books.Busy || UserCancelled())
					{
						pause.Cancel();
					}
				}
				catch (ObjectDisposedException)
				{
					// no-fallback: the track already ended and its source is gone; a music handler never throws into a book download
				}
			}

			books.Changed += PauseForBooks;
			lock (_lock)
			{
				_running = pause;
			}

			try
			{
				PauseForBooks();
				await fetcher.FetchTrackAsync(track, store.PartialPath(track), new ProgressSink(track, this, scope), pause.Token);
				return await FinishAsync(track, cancel);
			}
			catch (Exception) when (pause.IsCancellationRequested && !cancel.IsCancellationRequested)
			{
				// no-fallback: a pause is not a failure, whatever exception type the stream raised (a cancelled read can surface as an IOException); the track returns to Waiting with its partial and resumes with one Range request
				if (UserCancelled())
				{
					return Fail(track, "cancelled from the notification");
				}

				log($"music queue: {track.Id} paused for a book download, its partial file stays");
				SetState(track.Id, TrackDownloadState.Waiting);
			}
			catch (Exception ex) when (!cancel.IsCancellationRequested)
			{
				// no-fallback: a failed track shows RetryLater and is tried again at the next trigger; music never fails a book
				return Fail(track, $"{ex.GetType().Name}: {ex.Message}");
			}
			finally
			{
				lock (_lock)
				{
					_running = null; // before the source is disposed, so a late Cancel never reaches a disposed source
				}

				books.Changed -= PauseForBooks;
			}
		}
	}

	private async Task<bool> FinishAsync(MusicListedTrack track, CancellationToken cancel)
	{
		if (!await store.PublishAsync(track, cancel))
		{
			return Fail(track, "the file did not match its hash");
		}

		lock (_lock)
		{
			_failedAt.Remove(track.Id);
		}

		SetState(track.Id, TrackDownloadState.Ready);
		log($"music queue: {track.Id} is ready");
		return true;
	}

	private bool Fail(MusicListedTrack track, string reason)
	{
		DateTimeOffset at = now();
		lock (_lock)
		{
			_failedAt[track.Id] = at;
		}

		SetState(track.Id, TrackDownloadState.RetryLater(MusicRetryRule.NextTry(at)));
		log($"music queue: {track.Id} failed ({reason}), trying again later");
		return false;
	}

	private void Publish(MusicDownloadPlan plan)
	{
		foreach (MusicListedTrack track in plan.Ready)
		{
			SetState(track.Id, TrackDownloadState.Ready);
		}

		foreach (MusicListedTrack track in plan.Fetch.Where(t => StateOf(t.Id).Kind is TrackDownloadKind.Ready))
		{
			SetState(track.Id, TrackDownloadState.Waiting); // a track whose file went away
		}
	}

	private void SetState(string trackId, TrackDownloadState state)
	{
		lock (_lock)
		{
			if (_states.TryGetValue(trackId, out TrackDownloadState before) && before == state)
			{
				return;
			}

			_states[trackId] = state;
		}

		Raise(TrackChanged, trackId);
	}

	private bool UserCancelled()
	{
		lock (_lock)
		{
			return _userCancelled;
		}
	}

	private bool TakeNetworkBack()
	{
		lock (_lock)
		{
			bool back = _networkBack;
			_networkBack = false;
			return back;
		}
	}

	private async Task WaitForTriggerAsync(TimeSpan wait, CancellationToken cancel)
	{
		try
		{
			await _wake.WaitAsync(wait, cancel);
		}
		catch (OperationCanceledException)
		{
			// no-fallback: the queue's own stop; the loop ends on the cancelled token
		}
	}

	// Reports in 5% steps (decision: the Slice 596 rule), so a row changes at most 20 times a track.
	private sealed class ProgressSink(MusicListedTrack track, MusicDownloadQueue queue, IMusicKeepAliveScope? scope) : IProgress<long>
	{
		public void Report(long bytes)
		{
			double fraction = Math.Clamp((double)bytes / track.SizeBytes, 0, 1);
			scope?.Progress(fraction);
			queue.SetState(track.Id, TrackDownloadState.Downloading((int)(fraction * 100)));
		}
	}
}
