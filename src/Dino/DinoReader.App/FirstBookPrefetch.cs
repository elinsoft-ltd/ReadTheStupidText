using System.Diagnostics;
using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 459, Slice 596: the background queue every book from the store and the tour goes through (<see cref="AddFromStoreAsync"/>), owned by <see cref="StoreClient"/>: the books, then every other story language's pack of each book,
/// one job at a time, in the order and quality <see cref="DownloadPlan"/> says. It survives a closed app (<see cref="ResumeSavedAsync"/>).
/// It is one serial worker over one job list (<see cref="BackgroundQueueModel"/>, "Concurrency, one design"): a failed book or pack never stops the rest. Landed books reach the shelf through <see cref="StoreClient.LibraryChanged"/>.
/// </summary>
public sealed partial class BackgroundBooks(StoreClient store)
{
	private const string JobsKey = "dino.firstbooks.background"; // the remaining and failed jobs (BackgroundJobStore), so a kill does not lose the books the grown-up ticked

	private readonly object _gate = new();
	private readonly BackgroundQueueModel _queue = new(); // every job, one list, guarded by _gate
	private CancellationTokenSource? _jobCancel; // the running job's token, null between jobs
	private bool _running; // the one worker is alive (set and cleared under _gate)
	private string _mainLanguage = string.Empty;
	private bool _resumed;
	private readonly List<BackgroundJob> _unresumed = LoadSaved(); // an earlier run's jobs until the store's list was read (guarded by _gate); saved with the queue, so a book added before that never overwrites them

	/// <summary>Raised when a book's package landed from the queue with no store page waiting for it (the app counts it as a store download; the store page counts its own).</summary>
	public event Action<StoreItem>? BookLanded;

	/// <summary>Books whose package failed and that wait for Try again (the shelf's banner).</summary>
	public int BooksFailed { get { lock (_gate) { return _queue.BooksFailed + UnreadFailedBooks(); } } }

	/// <summary>Jobs not yet finished; 0 when the queue is idle.</summary>
	public int Remaining { get { lock (_gate) { return _queue.Remaining; } } }

	/// <summary>Raised when a book is added, starts, ends, is retried or taken out, so the shelf can redraw its covers and banner.</summary>
	public event Action? Changed;

	/// <summary>
	/// Slice 459 ("Concurrency, one design"): adds <paramref name="jobs"/> to the one queue and wakes the worker, starting it when none runs. It never drops a job, also while a queue runs or unwinds after a Cancel;
	/// a job already waiting or running is not added twice.
	/// </summary>
	public void Start(IReadOnlyList<BackgroundJob> jobs, string mainLanguage)
	{
		bool startWorker;
		lock (_gate)
		{
			if (!string.IsNullOrEmpty(mainLanguage))
			{
				_mainLanguage = mainLanguage;
			}

			int added = _queue.Add(jobs);
			Save();
			if (added == 0)
			{
				return;
			}

			startWorker = WakeWorker();
		}

		Log($"queue add jobs={jobs.Count} worker={startWorker}");
		RaiseChanged();
		if (startWorker)
		{
			_ = Task.Run(RunWorkerAsync);
		}
	}

	/// <summary>The banner's Try again: every failed job goes back into the queue (also while it runs).</summary>
	public void Retry()
	{
		RetryUnread(_ => true);
		RetryJobs(queue => queue.Retry());
	}

	private void RetryJobs(Func<BackgroundQueueModel, int> retry)
	{
		bool startWorker;
		lock (_gate)
		{
			if (retry(_queue) == 0)
			{
				return;
			}

			Save();
			startWorker = WakeWorker();
		}

		RaiseChanged();
		if (startWorker)
		{
			_ = Task.Run(RunWorkerAsync);
		}
	}

	// The caller holds _gate. True when no worker was alive: the caller starts one (the flag is set here, so two callers never start two).
	private bool WakeWorker()
	{
		if (_running)
		{
			return false;
		}

		_running = true;
		return true;
	}

	private static void CancelQuietly(CancellationTokenSource? source)
	{
		try
		{
			source?.Cancel();
		}
		catch (ObjectDisposedException)
		{
			// no-fallback: the job already ended and disposed its source
		}
	}

	/// <summary>
	/// Kill recovery (once per launch, from the shelf's first show): picks the saved jobs up again, with the main pack of the first book queued when it is on the shelf without it. Offline, it tries again at the next show.
	/// </summary>
	public async Task ResumeAsync()
	{
		lock (_gate)
		{
			if (_resumed)
			{
				return;
			}

			_resumed = true;
		}

		try
		{
			IReadOnlyList<BackgroundJob> saved;
			lock (_gate)
			{
				saved = [.. _unresumed];
			}

			if (saved.Count > 0 && !await ResumeSavedAsync(saved))
			{
				AskAgainLater(); // a listing that could not be read
			}
		}
		catch (Exception ex)
		{
			// no-fallback: a failed resume leaves the saved jobs where they are; the next show or a Try again asks again
			Debug.WriteLine($"Dino Reader could not resume the first-run queue: {ex.Message}");
			AskAgainLater();
		}
	}

	private static List<BackgroundJob> LoadSaved()
	{
		IReadOnlyList<BackgroundJob> saved = BackgroundJobStore.Parse(Preferences.Default.Get(JobsKey, string.Empty), out bool damaged);
		if (damaged && saved.Count == 0)
		{
			Preferences.Default.Remove(JobsKey); // a damaged value would fail the same way at every launch
		}

		return saved.ToList();
	}

	private async Task<bool> ResumeSavedAsync(IReadOnlyList<BackgroundJob> saved)
	{
		StoreListing listing = await store.ListAsync(CancellationToken.None);
		if (listing.Status != StoreLoadStatus.Ok)
		{
			return false;
		}

		string main = StoryLanguages.Current().Main;
		HashSet<string> onShelf = await store.InstalledIdsAsync();
		IReadOnlyList<string> missing = await store.BooksMissingPackAsync(saved.Select(job => job.BookId).Distinct(StringComparer.OrdinalIgnoreCase).Where(onShelf.Contains).ToList(), main); // a kill between a book and its main-language sound
		lock (_gate)
		{
			saved = [.. _unresumed]; // read again: a book cancelled in the store meanwhile is gone from it
			_unresumed.Clear();
		}

		IReadOnlyList<BackgroundJob> jobs = [.. BackgroundJobStore.ResumeJobs(saved, onShelf, missing, main).Where(job => !IsGivenUpAndGone(job))];
		Log($"resume saved={saved.Count} jobs={jobs.Count}");
		if (jobs.Count == 0)
		{
			lock (_gate)
			{
				Save(); // everything saved was dropped (a deleted book, an exhausted retry budget): it leaves the saved value now
			}

			RaiseChanged();
			return true;
		}

		Start(jobs, main); // saves the queue, so the dropped jobs leave the saved value with it
		return true;
	}

	// Slice 596: a job past its retry budget never runs by itself, so the worker's own "gone from the store" drop would never reach it: it is dropped here.
	private bool IsGivenUpAndGone(BackgroundJob job) => !BackgroundJobRules.WithinRetryBudget(job) && store.LiveListingRead && store.ListedItem(job.BookId) is null;

	// Slice 459 (check pass #6): a throwing subscriber never reaches the worker, so it cannot stop the queue or turn a landed book into a failed job. Called outside the lock.
	private void RaiseChanged()
	{
		try
		{
			Changed?.Invoke();
		}
		catch (Exception ex)
		{
			// no-fallback: the subscriber (the shelf's redraw) failed; the queue goes on and the next change redraws it
			Debug.WriteLine($"Dino Reader first-run queue: a Changed handler threw: {ex.Message}");
		}
	}

	private void RaiseBookLanded(StoreItem item)
	{
		try
		{
			BookLanded?.Invoke(item);
		}
		catch (Exception ex)
		{
			// no-fallback: the subscriber (the usage count) failed; the book landed and stays Done
			Debug.WriteLine($"Dino Reader first-run queue: a BookLanded handler threw: {ex.Message}");
		}
	}

	// Callers hold _gate. What is left (failed first, the running one, then not yet run, the original order) or nothing.
	private void Save()
	{
		IReadOnlyList<BackgroundJob> queued = _queue.Snapshot();
		string text = BackgroundJobStore.Serialize(_unresumed.Where(old => !queued.Any(job => BackgroundJobStore.SameJob(job, old))).Concat(queued));
		if (text.Length == 0)
		{
			Preferences.Default.Remove(JobsKey);
		}
		else
		{
			Preferences.Default.Set(JobsKey, text);
		}
	}

	// The one serial worker: takes the next job, runs it, settles it, and ends only when it finds none (that check and clearing _running are one critical section, so a job added meanwhile always finds a worker).
	private async Task RunWorkerAsync()
	{
		try
		{
			while (await RunNextJobAsync())
			{
			}
		}
		catch (Exception ex)
		{
			// no-fallback: every job's own failure is caught in RunJobAsync; this only guards a throwing callback, so the worker is never left marked as running
			Debug.WriteLine($"Dino Reader first-run queue worker stopped: {ex.Message}");
			lock (_gate)
			{
				_queue.Settle(BackgroundResult.Failed);
				_jobCancel = null;
				_running = false;
				Save();
			}

			EndAllRides(); // no store row is left waiting for a worker that stopped
		}
	}

	private void EndAllRides()
	{
		foreach (string bookId in _rides.Keys)
		{
			EndRide(bookId, null, DownloadOutcome.Failed);
		}
	}

	private async Task<bool> RunNextJobAsync()
	{
		BackgroundJob? job;
		string main;
		CancellationTokenSource? cancel = null;
		lock (_gate)
		{
			job = _queue.TakeNext();
			main = _mainLanguage;
			if (job is null)
			{
				_running = false;
				Save();
			}
			else
			{
				cancel = new CancellationTokenSource();
				_jobCancel = cancel;
			}
		}

		if (job is null)
		{
			RaiseChanged();
			return false;
		}

		Ride? ride = job.Kind == BackgroundJobKind.Package ? _rides.GetValueOrDefault(job.BookId) : null;
		RaiseChanged(); // Slice 596: this book's cover starts its clock
		BackgroundResult result;
		using (BookDownloadSignal.Shared.Begin()) // Slice 656c: books go first, the music queue pauses while a book job runs
		{
			result = await RunJobAsync(job, ride, main, cancel!.Token);
		}

		BackgroundResult counted;
		lock (_gate)
		{
			counted = _queue.Settle(result);
			_jobCancel = null;
			_unresumed.RemoveAll(old => BackgroundJobRules.DoneWith(old, job, counted)); // Slice 596: an earlier run's saved twin would keep the cover, or count as a failed book on the banner
			Save();
			cancel.Dispose();
		}

		Log($"job {job.Kind} {result} counted={counted}");
		EndRideOf(job, ride, counted);
		RaiseChanged();
		return true;
	}

	private async Task<BackgroundResult> RunJobAsync(BackgroundJob job, Ride? ride, string mainLanguage, CancellationToken cancel)
	{
		try
		{
			StoreItem? item = ride?.Item ?? store.ListedItem(job.BookId);
			bool onShelf = (await store.InstalledIdsAsync()).Contains(job.BookId);
			bool packageQueued;
			lock (_gate)
			{
				packageQueued = _queue.PackageQueued(job.BookId);
			}

			if (job.Kind == BackgroundJobKind.Package && ride is null && store.WasCancelledByUser(job.BookId))
			{
				return BackgroundResult.Done; // Slice 739 D2: the grown-up pressed Cancel on this book's download; nothing starts it again by itself this launch
			}

			if (job.Kind == BackgroundJobKind.Package && !onShelf && item is not null && store.NeedsNewerApp(item))
			{
				return ride is null ? BackgroundResult.Done : BackgroundResult.Cancelled; // Slice 806 D4: only a newer app reads it: dropped with nothing fetched and no failed cover; after an update the shop offers it again
			}

			switch (BackgroundJobRules.Verdict(job, item is not null, store.LiveListingRead, onShelf, packageQueued))
			{
				case JobVerdict.Drop:
					return BackgroundResult.Done; // gone from the store, deleted from the shelf, or already there: nothing left to fetch, never retried
				case JobVerdict.Fail:
					return BackgroundResult.Failed;
			}

			return job.Kind == BackgroundJobKind.Package ? await RunPackageAsync(job, item!, ride, mainLanguage, cancel) : await RunPackAsync(item!, job.Language!, cancel);
		}
		catch (OperationCanceledException)
		{
			// no-fallback: the job was cancelled (the grown-up's Cancel, or a joined download another owner cancelled; the queue's settle rule tells them apart)
			return BackgroundResult.Cancelled;
		}
		catch (Exception ex)
		{
			// no-fallback: one job's failure never stops the queue; the store client and the pack store report their own fallbacks
			Debug.WriteLine($"Dino Reader first-run background job failed: {ex.Message}");
			return BackgroundResult.Failed;
		}
	}

	private async Task<BackgroundResult> RunPackageAsync(BackgroundJob job, StoreItem item, Ride? ride, string mainLanguage, CancellationToken cancel)
	{
		store.DeleteLeftoverParts(item.Id); // Slice 459 (review pass 2 #10), Slice 739 B4: a kill mid-book leaves its .part; one that can be continued is kept, an old one is deleted (skipped while that book's download runs)
		DownloadOutcome outcome = await FetchFirstAsync(job, item, ride, mainLanguage, cancel);
		if (outcome == DownloadOutcome.Cancelled && ride is null && store.WasCancelledByUser(item.Id))
		{
			return BackgroundResult.Done; // Slice 739 D2: a run this job joined was cancelled from the book page: no failure banner, no second start
		}

		if (outcome != DownloadOutcome.Done)
		{
			return BackgroundJobRules.NotDone(outcome, store.DownloadErrorFor(item.Id)?.Kind, afterLagRetries: ride?.Waiting is not null); // only a Get with a row to show the wait retries the purchase lag
		}

		if (ride is null)
		{
			RaiseBookLanded(item); // counted as a store download; a book the store page waits for is counted there, with its filters
		}

		PackInstall pack = await store.EnsurePackAsync(item, mainLanguage, cancel); // Slice 459 (check pass #1): a run this job joined may not have fetched the main pack; a failed pack keeps the book, as today
		return pack == PackInstall.Cancelled ? BackgroundResult.Cancelled : BackgroundResult.Done;
	}

	// The verdict already checked that the book is on the shelf.
	private async Task<BackgroundResult> RunPackAsync(StoreItem item, string language, CancellationToken cancel)
	{
		PackInstall result = await store.EnsurePackAsync(item, language, cancel);
		return result switch
		{
			PackInstall.Cancelled => BackgroundResult.Cancelled,
			PackInstall.Failed => BackgroundResult.Failed,
			_ => BackgroundResult.Done,
		};
	}

	private static void Log(string what)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[FirstBackground] {what}");
#endif
	}
}
