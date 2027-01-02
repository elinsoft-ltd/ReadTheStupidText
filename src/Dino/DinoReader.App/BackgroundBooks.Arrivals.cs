using System.Collections.Concurrent;
using DinoReader.Core;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

// Slice 596: the store and the tour put their books in the queue here, the shelf reads its dark covers here, and the run's one judgement of the internet is made here.
public sealed partial class BackgroundBooks
{
	/// <summary>The store page's side of a queued book: who sees its progress, who hears that the shop is still waiting for the purchase, and who waits for the end.</summary>
	private sealed record Ride(StoreItem Item, IProgress<double> Progress, IProgress<bool>? Waiting, bool UserStarted, TaskCompletionSource<DownloadOutcome> Ended);

	private readonly ConcurrentDictionary<string, Ride> _rides = new(StringComparer.OrdinalIgnoreCase);
	private readonly ConcurrentDictionary<string, int> _percents = new(StringComparer.OrdinalIgnoreCase);
	private int _highOnlyCounted;
	private bool _listUnread; // the last resume could not read the store's list (guarded by _gate)

	/// <summary>The one judgement of this run of the app (its first book).</summary>
	public LinkJudgement Link { get; } = new();

	/// <summary>The quality the first book of this run is fetched in; standard until one was fetched.</summary>
	public BookVariant FirstQuality { get; private set; } = BookVariant.Standard;

	/// <summary>Raised (on a background thread) when a book on its way reached the next 5% step: its id and percent.</summary>
	public event Action<string, int>? Progressed;

	/// <summary>
	/// A book the grown-up gets in the store: its package goes in the queue, then the sound of the other story languages. Ends when the package is on the shelf, failed (it then also waits as a failed book on the shelf), or was cancelled
	/// (<paramref name="cancel"/> takes only this book out of the queue). <paramref name="userStarted"/> false: nobody tapped Get (a bought book the store listed late), so its stage times are not counted.
	/// </summary>
	public async Task<DownloadOutcome> AddFromStoreAsync(StoreItem item, IProgress<double> progress, IProgress<bool>? waiting, CancellationToken cancel, bool userStarted = true)
	{
		item = store.EntryToFetch(item); // Slice 789 C2: the caller's entry holds only what its page shows; answered from memory, so the book is in the queue before any wait
		if (store.NeedsNewerApp(item))
		{
			return DownloadOutcome.Cancelled; // Slice 806 D4: only a newer app reads it: no job, no dark cover, nothing fetched
		}

		if (userStarted)
		{
			store.ForgetUserCancel(item.Id); // Slice 739 D1 (review 2): a Get after a Cancel ends the "cancelled" note BEFORE its ride exists, so the cancelled job's end can never end this new ride
		}

		var ride = new Ride(item, progress, waiting, userStarted, new TaskCompletionSource<DownloadOutcome>(TaskCreationOptions.RunContinuationsAsynchronously));
		if (_rides.TryGetValue(item.Id, out Ride? earlier))
		{
			_ = ride.Ended.Task.ContinueWith(done => earlier.Ended.TrySetResult(done.Result), TaskContinuationOptions.OnlyOnRanToCompletion); // Slice 760 item 16: a second caller must not leave the first one waiting for ever; it ends with the new ride
		}

		_rides[item.Id] = ride;
		StoryLanguageSet languages = StoryLanguages.Current();
		Start(DownloadPlan.JobsFor(item, languages.Main, languages.All), languages.Main);
		using CancellationTokenRegistration cancelled = cancel.Register(() => Remove(item.Id));
		return await ride.Ended.Task;
	}

	/// <summary>Takes one book out of the queue: its waiting jobs go, and a download that runs is cancelled. The other books go on.</summary>
	public void Remove(string bookId)
	{
		CancellationTokenSource? running;
		lock (_gate)
		{
			running = _queue.Remove(bookId) ? _jobCancel : null;
			_unresumed.RemoveAll(job => string.Equals(job.BookId, bookId, StringComparison.OrdinalIgnoreCase));
			Save();
		}

		Log($"removed one book, running={running is not null}");
		if (running is null)
		{
			EndRide(bookId, null, DownloadOutcome.Cancelled); // a running one ends with its job, so nothing can join a download that is still unwinding
		}

		CancelQuietly(running);
		RaiseChanged();
	}

	/// <summary>The retry badge on one failed cover.</summary>
	public void Retry(string bookId)
	{
		RetryUnread(job => string.Equals(job.BookId, bookId, StringComparison.OrdinalIgnoreCase));
		RetryJobs(queue => queue.Retry(bookId));
	}

	// Callers hold _gate. The books of an earlier run shown as failed because the store's list could not be read.
	private int UnreadFailedBooks() =>
		_unresumed.Count(job => job.Kind == BackgroundJobKind.Package && BackgroundJobRules.UnresumedState(job, _listUnread) == QueuedBookState.Failed && !_queue.PackageQueued(job.BookId));

	// The jobs stay saved and the next show or Try again resumes them.
	private void AskAgainLater()
	{
		lock (_gate)
		{
			_resumed = false;
			_listUnread = true;
		}

		RaiseChanged(); // the covers of the books that failed before now say so
	}

	// Try again on a book of an earlier run: it has no job in the queue yet, so the store's list is asked for again, with a fresh retry budget.
	private void RetryUnread(Func<BackgroundJob, bool> wanted)
	{
		lock (_gate)
		{
			if (!_listUnread || !_unresumed.Any(wanted))
			{
				return;
			}

			for (int i = 0; i < _unresumed.Count; i++)
			{
				_unresumed[i] = wanted(_unresumed[i]) ? BackgroundJobRules.AskedAgain(_unresumed[i]) : _unresumed[i];
			}

			_listUnread = false;
			Save();
		}

		RaiseChanged();
		_ = BackgroundWork.Run(FallbackArea.Store, ResumeAsync, FallbackReason.StoreFailed);
	}

	/// <summary>The books not on the shelf yet, the one downloading first. A book no listing names has no cover to show and is left out.</summary>
	public IReadOnlyList<ArrivingBook> Arrivals()
	{
		List<QueuedBook> books;
		lock (_gate)
		{
			books = _queue.Books().ToList();
			books.AddRange(_unresumed.Where(job => job.Kind == BackgroundJobKind.Package).Select(job => new QueuedBook(job.BookId, BackgroundJobRules.UnresumedState(job, _listUnread)))); // saved by an earlier run, waiting for the store's list
		}

		return books.DistinctBy(book => book.BookId, StringComparer.OrdinalIgnoreCase)
			.Select(book => (Book: book, Item: ItemOf(book.BookId)))
			.Where(known => known.Item is not null)
			.Select(known => new ArrivingBook(known.Item!, known.Book.State, known.Book.State == QueuedBookState.Downloading ? _percents.GetValueOrDefault(known.Book.BookId) : 0))
			.ToList();
	}

	/// <summary>Where the book <paramref name="bookId"/> stands now, or null when it is in no queue (it landed, or was taken out).</summary>
	public ArrivingBook? ArrivalOf(string bookId) => Arrivals().FirstOrDefault(book => string.Equals(book.Item.Id, bookId, StringComparison.OrdinalIgnoreCase));

	private StoreItem? ItemOf(string bookId) => _rides.TryGetValue(bookId, out Ride? ride) ? ride.Item : store.ListedItem(bookId);

	// `only` null: whoever rides now; otherwise only that ride (a book cancelled and asked for again has a new one, which the old job's end must not touch).
	private void EndRide(string bookId, Ride? only, DownloadOutcome outcome)
	{
		if (!_rides.TryGetValue(bookId, out Ride? ride) || (only is not null && !ReferenceEquals(ride, only)))
		{
			return;
		}

		_rides.TryRemove(new KeyValuePair<string, Ride>(bookId, ride));
		ride.Ended.TrySetResult(outcome);
	}

	private void EndRideOf(BackgroundJob job, Ride? atStart, BackgroundResult counted)
	{
		if (job.Kind != BackgroundJobKind.Package)
		{
			return;
		}

		_percents.TryRemove(job.BookId, out _);
		if (counted == BackgroundResult.Cancelled)
		{
			if (atStart is not null)
			{
				EndRide(job.BookId, atStart, DownloadOutcome.Cancelled);
			}
			else if (store.WasCancelledByUser(job.BookId))
			{
				EndRide(job.BookId, null, DownloadOutcome.Cancelled); // Slice 739 D1: a job that started before the page's ride (an earlier launch's queue) ends the ride the grown-up cancelled; never one made after a new Get (that clears the note)
			}

			return;
		}

		EndRide(job.BookId, null, counted == BackgroundResult.Done ? DownloadOutcome.Done : DownloadOutcome.Failed);
	}

	private void OnBookProgress(string bookId, double fraction)
	{
		if (_rides.TryGetValue(bookId, out Ride? ride))
		{
			ride.Progress.Report(fraction);
		}

		int percent = CoverProgress.Arriving(fraction);
		if (_percents.TryGetValue(bookId, out int before) && before == percent)
		{
			return;
		}

		_percents[bookId] = percent;
		RaiseProgressed(bookId, percent);
	}

	private void RaiseProgressed(string bookId, int percent)
	{
		try
		{
			Progressed?.Invoke(bookId, percent);
		}
		catch (Exception ex)
		{
			// no-fallback: the subscriber (one cover's clock) failed; the download goes on and the next step redraws it
			System.Diagnostics.Debug.WriteLine($"Dino Reader background books: a Progressed handler threw: {ex.Message}");
		}
	}

	// One try of a book's first download, as the plan says, with its count.
	private async Task<DownloadOutcome> FetchFirstAsync(BackgroundJob job, StoreItem item, Ride? ride, string mainLanguage, CancellationToken cancel)
	{
		DownloadConditions now = store.Conditions;
		FirstDownload plan = DownloadPlan.First(now, item);
		Log($"plan size={plan.Size} judge={plan.Judge} device={now.Device} network={now.Network} speed={now.Speed} onlyHigh={now.HighOnlyNow}");
		CountHighOnly(now);
		PictureSize tried = plan.Size;
		PictureSize? landed = null;
		NoteFirstQuality(plan, tried);
		var first = new FirstFetch(plan,
			speed =>
			{
				tried = speed == LinkSpeed.Slow && plan.MayGoQuick ? PictureSize.Quick : tried;
				NoteFirstQuality(plan, tried);
				OnJudged(now, speed);
			},
			size => landed = size);
		IProgress<bool>? waiting = ride?.Waiting is null ? null : new SyncProgress<bool>(waits => ride.Waiting.Report(waits));
		DownloadOutcome outcome = await store.DownloadAsync(item, new SyncProgress<double>(fraction => OnBookProgress(item.Id, fraction)), cancel, waiting, [mainLanguage], first, userStarted: ride is { UserStarted: true });
		CountFirst(job, outcome, landed, tried);
		return outcome;
	}

	private void NoteFirstQuality(FirstDownload plan, PictureSize size)
	{
		if (plan.Judge || Link.Speed == LinkSpeed.Unjudged)
		{
			FirstQuality = DownloadPlan.VariantOf(size);
		}
	}

	private void OnJudged(DownloadConditions now, LinkSpeed speed)
	{
		if (!Link.Judge(speed))
		{
			return;
		}

		Log($"link judged {speed}");
		UiUsage.Downloads(UsageEventName.DownloadPlan, DownloadUsage.Plan(now.Device, speed, onlyHigh: false));
		if (speed == LinkSpeed.Slow && now.BigScreenOnWifi)
		{
			DownloadQuality.SlowSeen = true;
			RaiseChanged(); // the shelf may be in front already: it shows the pop-up
		}
	}

	private void CountHighOnly(DownloadConditions now)
	{
		if (now.HighOnlyNow && Interlocked.Exchange(ref _highOnlyCounted, 1) == 0)
		{
			UiUsage.Downloads(UsageEventName.DownloadPlan, DownloadUsage.Plan(now.Device, now.Speed, onlyHigh: true));
		}
	}

	// A cancel is not a result, and a book that turned out to be on the shelf already was not downloaded.
	private static void CountFirst(BackgroundJob job, DownloadOutcome outcome, PictureSize? landed, PictureSize tried)
	{
		if (outcome == DownloadOutcome.Failed)
		{
			UiUsage.Downloads(UsageEventName.FirstDownload, DownloadUsage.First(DownloadPlan.VariantOf(tried), done: false, job.Attempts));
		}
		else if (outcome == DownloadOutcome.Done && landed is { } size)
		{
			UiUsage.Downloads(UsageEventName.FirstDownload, DownloadUsage.First(DownloadPlan.VariantOf(size), done: true, job.Attempts));
		}
	}
}
