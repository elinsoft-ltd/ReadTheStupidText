using Sirous.Reading.Application.Net;

namespace DinoReader.Core;

/// <summary>What the worker does with a job once it is next (<see cref="BackgroundJobRules.Verdict"/>).</summary>
public enum JobVerdict
{
    Run,
    Drop,
    Fail,
}

/// <summary>Slice 459 (check pass #3): which files in the download folder are the <c>.part</c> of one book. The store client names a part <c>{id}-{guid:N}.part</c>.</summary>
public static class LeftoverParts
{
    private const string PartExtension = ".part";
    private const int GuidDigits = 32;

    /// <summary>True when <paramref name="fileName"/> is exactly <c>{bookId}-</c>, 32 hex digits and <c>.part</c>: the book <c>story</c> never matches the part of <c>story-fa</c>.</summary>
    public static bool IsPartOf(string fileName, string bookId)
    {
        string prefix = bookId + "-";
        if (!fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !fileName.EndsWith(PartExtension, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string middle = fileName[prefix.Length..^PartExtension.Length];
        return middle.Length == GuidDigits && middle.All(Uri.IsHexDigit);
    }
}

/// <summary>Slice 459, "Concurrency, one design": when a background job is dropped, failed or retried, as pure rules.</summary>
public static class BackgroundJobRules
{
    /// <summary>A job that failed is tried again on its own at most this many launches; then a book waits as a failed one until the grown-up asks again, and another language's sound is dropped.</summary>
    public const int MaxRetryLaunches = 3;

    /// <summary>True while the job has failed no more often than the first try plus <see cref="MaxRetryLaunches"/> retries.</summary>
    public static bool WithinRetryBudget(BackgroundJob job) => job.Attempts <= MaxRetryLaunches;

    /// <summary>
    /// Slice 596: the grown-up asked for the job again (Try again, or Get in the store): the retry budget starts over. One earlier failure is kept, so a book that lands now is still counted as retried.
    /// </summary>
    public static BackgroundJob AskedAgain(BackgroundJob job) => job with { Attempts = Math.Min(job.Attempts, 1) };

    /// <summary>
    /// Slice 596: how a book saved by an earlier run stands while the store's list is not in yet. When the list could not be read (<paramref name="listUnread"/>) no worker runs for it, so one that failed before is
    /// shown as failed, with its Try again, not as on its way.
    /// </summary>
    public static QueuedBookState UnresumedState(BackgroundJob job, bool listUnread) => listUnread && job.Attempts > 0 ? QueuedBookState.Failed : QueuedBookState.Queued;

    /// <summary>
    /// What to do with the next job. A book missing from a listing read live this launch is gone: dropped. A book missing from no live listing (a saved one that is stale, or a hidden one) is unknown, not gone: the job
    /// fails, so it counts one attempt under the retry budget and Retry keeps it. A package of a book already on the shelf has nothing left to fetch: dropped. A pack of a book that is not on the shelf is dropped
    /// (the book was deleted), unless that book's package is still queued or failed: then the pack waits as a failed job.
    /// </summary>
    public static JobVerdict Verdict(BackgroundJob job, bool listed, bool liveListingRead, bool onShelf, bool packageQueued)
    {
        if (!listed)
        {
            return liveListingRead ? JobVerdict.Drop : JobVerdict.Fail;
        }

        if (job.Kind == BackgroundJobKind.Package)
        {
            return onShelf ? JobVerdict.Drop : JobVerdict.Run;
        }

        return onShelf ? JobVerdict.Run : packageQueued ? JobVerdict.Fail : JobVerdict.Drop;
    }

    /// <summary>
    /// Slice 596: what a package download that did not end Done counts as. Permanent for the queue is only a 403 (the purchase is not valid) that came after the purchase-lag retries of a user-started Get
    /// (<paramref name="afterLagRetries"/>): the store row says why. A 402 (the proof may not be readable yet), a 403 of a resumed or retried job and every other failure stay as failed, with Try again.
    /// </summary>
    public static BackgroundResult NotDone(DownloadOutcome outcome, HttpErrorKind? error, bool afterLagRetries) =>
        outcome == DownloadOutcome.Cancelled ? BackgroundResult.Cancelled
        : error == HttpErrorKind.Forbidden && afterLagRetries ? BackgroundResult.Refused
        : BackgroundResult.Failed;

    /// <summary>Slice 596: true when a job an earlier run saved is done with now that <paramref name="ended"/> ended: its own package landed (or had nothing left to fetch), or its book was refused.</summary>
    public static bool DoneWith(BackgroundJob saved, BackgroundJob ended, BackgroundResult counted) => counted switch
    {
        BackgroundResult.Refused => string.Equals(saved.BookId, ended.BookId, StringComparison.OrdinalIgnoreCase),
        BackgroundResult.Done => ended.Kind == BackgroundJobKind.Package && BackgroundJobStore.SameJob(saved, ended),
        _ => false,
    };

    /// <summary>
    /// The result that counts once a job ended: a job of an old generation (the grown-up cancelled) is Cancelled whatever it returned and is forgotten; a Cancelled result of a current job (a joined download another owner
    /// cancelled) is a failure, so the banner shows it and the queue goes on.
    /// </summary>
    public static BackgroundResult Settle(BackgroundResult result, bool stale) =>
        stale ? BackgroundResult.Cancelled : result == BackgroundResult.Cancelled ? BackgroundResult.Failed : result;
}

/// <summary>Slice 596: where a book that is not on the shelf yet stands in the queue.</summary>
public enum QueuedBookState
{
    Queued,
    Downloading,
    Failed,
}

/// <summary>Slice 596: one book of the queue whose package is not on the shelf yet.</summary>
public readonly record struct QueuedBook(string BookId, QueuedBookState State);

/// <summary>
/// Slice 459, "Concurrency, one design": the state of the one serial background worker, pure and not thread-safe (the owner holds one lock around every call). Jobs live in one list; <see cref="Add"/> and
/// <see cref="Retry"/> only add and never drop a job; <see cref="Cancel"/> raises the generation number, forgets the waiting and failed jobs and marks the running job stale, so it is dropped when it ends while jobs
/// added after the Cancel go on.
/// </summary>
public sealed class BackgroundQueueModel
{
    private readonly List<BackgroundJob> _pending = [];
    private readonly List<BackgroundJob> _failed = [];
    private BackgroundJob? _current;
    private int _currentGeneration;
    private int _generation;

    /// <summary>The number the last Cancel raised; a job taken earlier is stale.</summary>
    public int Generation => _generation;

    /// <summary>Jobs that failed and wait for Retry (or the next launch).</summary>
    public int Failed => _failed.Count;

    /// <summary>Slice 596: books whose package failed (the failure banner's number). A failed sound of another language is not one: its book works.</summary>
    public int BooksFailed => _failed.Count(IsPackage);

    /// <summary>The job being run, null between jobs.</summary>
    public BackgroundJob? Current => _current;

    /// <summary>Jobs not yet finished, the running one included unless a Cancel made it stale.</summary>
    public int Remaining => _pending.Count + (RunningIsLive ? 1 : 0);

    /// <summary>Package jobs not yet finished (the shelf's "N more books").</summary>
    public int BooksRemaining => _pending.Count(IsPackage) + (RunningIsLive && IsPackage(_current!) ? 1 : 0);

    /// <summary>True when the running job was taken before the last Cancel.</summary>
    public bool CurrentIsStale => _current is not null && _currentGeneration != _generation;

    private bool RunningIsLive => _current is not null && !CurrentIsStale;

    private static bool IsPackage(BackgroundJob job) => job.Kind == BackgroundJobKind.Package;

    /// <summary>
    /// Adds the jobs not already waiting or running; returns how many were added. A failed twin moves back to waiting with a fresh retry budget (<see cref="BackgroundJobRules.AskedAgain"/>). A saved job past its budget
    /// waits as a failed one, so its book stays on the shelf with Try again.
    /// </summary>
    public int Add(IEnumerable<BackgroundJob> jobs)
    {
        int added = 0;
        foreach (BackgroundJob job in jobs)
        {
            if (_pending.Any(p => BackgroundJobStore.SameJob(p, job)) || (RunningIsLive && BackgroundJobStore.SameJob(_current!, job)))
            {
                continue;
            }

            Place(job);
            added++;
        }

        return added;
    }

    private void Place(BackgroundJob job)
    {
        BackgroundJob? failed = _failed.Find(f => BackgroundJobStore.SameJob(f, job));
        if (failed is not null)
        {
            _failed.Remove(failed);
            _pending.Add(BackgroundJobRules.AskedAgain(job with { Attempts = Math.Max(job.Attempts, failed.Attempts) }));
            return;
        }

        (BackgroundJobRules.WithinRetryBudget(job) ? _pending : _failed).Add(job);
    }

    /// <summary>The failed jobs go back to waiting (after the ones already waiting); returns how many.</summary>
    public int Retry()
    {
        int moved = _failed.Count;
        _pending.AddRange(_failed.Select(BackgroundJobRules.AskedAgain));
        _failed.Clear();
        return moved;
    }

    /// <summary>Slice 596: one failed book's retry badge: that book's failed jobs go back to waiting; returns how many.</summary>
    public int Retry(string bookId)
    {
        List<BackgroundJob> again = _failed.Where(job => IsOf(job, bookId)).ToList();
        _failed.RemoveAll(again.Contains);
        _pending.AddRange(again.Select(BackgroundJobRules.AskedAgain));
        return again.Count;
    }

    /// <summary>Slice 596: the grown-up cancelled one book in the store (or took it off the shelf): its waiting and failed jobs are forgotten. True when its job is the running one, which is then stale: the owner cancels it, and the other books go on.</summary>
    public bool Remove(string bookId)
    {
        _pending.RemoveAll(job => IsOf(job, bookId));
        _failed.RemoveAll(job => IsOf(job, bookId));
        if (!RunningIsLive || !IsOf(_current!, bookId))
        {
            return false;
        }

        _currentGeneration = StaleGeneration;
        return true;
    }

    private const int StaleGeneration = -1; // no Cancel ever raises the number to this, so the running job never counts as current again

    private static bool IsOf(BackgroundJob job, string bookId) => string.Equals(job.BookId, bookId, StringComparison.OrdinalIgnoreCase);

    /// <summary>Takes the next waiting job as the running one, or null when none waits. Slice 596: <see cref="DownloadPlan.NextIndex"/> says which: every book before any other language's sound.</summary>
    public BackgroundJob? TakeNext()
    {
        int next = DownloadPlan.NextIndex(_pending);
        if (next < 0)
        {
            return null;
        }

        _current = _pending[next];
        _currentGeneration = _generation;
        _pending.RemoveAt(next);
        return _current;
    }

    /// <summary>Slice 596: the books whose package is not on the shelf yet, for the dark covers: the running one, the waiting ones in the order they run, then the failed ones.</summary>
    public IReadOnlyList<QueuedBook> Books() =>
    [
        .. LiveCurrent().Where(IsPackage).Select(job => new QueuedBook(job.BookId, QueuedBookState.Downloading)),
        .. _pending.Where(IsPackage).Select(job => new QueuedBook(job.BookId, QueuedBookState.Queued)),
        .. _failed.Where(IsPackage).Select(job => new QueuedBook(job.BookId, QueuedBookState.Failed)),
    ];

    /// <summary>The running job ended with <paramref name="result"/>: it is done, failed (kept with one more attempt), refused (the book's other jobs go with it) or, when stale, forgotten. Returns the result that counted.</summary>
    public BackgroundResult Settle(BackgroundResult result)
    {
        if (_current is not { } job)
        {
            return result;
        }

        BackgroundResult counted = BackgroundJobRules.Settle(result, CurrentIsStale);
        _current = null;
        if (counted == BackgroundResult.Failed)
        {
            _failed.Add(job with { Attempts = job.Attempts + 1 });
        }
        else if (counted == BackgroundResult.Refused)
        {
            _pending.RemoveAll(other => IsOf(other, job.BookId));
            _failed.RemoveAll(other => IsOf(other, job.BookId));
        }

        return counted;
    }

    /// <summary>The grown-up's Cancel: forgets the waiting and failed jobs and makes the running one stale.</summary>
    public void Cancel()
    {
        _generation++;
        _pending.Clear();
        _failed.Clear();
    }

    /// <summary>True when a package job of <paramref name="bookId"/> waits, is running or failed.</summary>
    public bool PackageQueued(string bookId) =>
        _pending.Concat(_failed).Concat(LiveCurrent()).Any(job => IsPackage(job) && string.Equals(job.BookId, bookId, StringComparison.OrdinalIgnoreCase));

    /// <summary>What a kill must not lose, in order: the failed jobs, the running one, the waiting ones.</summary>
    public IReadOnlyList<BackgroundJob> Snapshot() => _failed.Concat(LiveCurrent()).Concat(_pending).ToList();

    private IEnumerable<BackgroundJob> LiveCurrent() => RunningIsLive ? [_current!] : Enumerable.Empty<BackgroundJob>();
}
