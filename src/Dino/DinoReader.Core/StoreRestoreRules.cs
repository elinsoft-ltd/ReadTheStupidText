namespace DinoReader.Core;

/// <summary>What the Store tab does with a restore request that Settings left (Slice 399).</summary>
public enum RestoreRequestAction
{
    /// <summary>No request, or the tab is not showing: nothing is consumed (an off-screen request waits for the next Appearing or expires).</summary>
    Ignore,

    /// <summary>The request was older than its lifetime: it is dropped silently.</summary>
    Expired,

    /// <summary>The catalog is not loaded or the grown-up gate is not met: the "could not ask the store" notice shows.</summary>
    ShowNotice,

    /// <summary>A restore is already running: its message is the answer.</summary>
    AlreadyRunning,

    /// <summary>Start a restore now (its "Restoring..." text shows at once).</summary>
    Run,
}

/// <summary>What the restore does after the exclusive store read (Slice 461).</summary>
public enum RestoreReadStep
{
    /// <summary>The read finished: use the snapshot it returned.</summary>
    UseSnapshot,

    /// <summary>The read passed its cap but the store call is still running (a sign-in sheet may be open): wait for its late answer.</summary>
    WaitForLateAnswer,

    /// <summary>The store could not be asked: the notice shows.</summary>
    ShowNotice,

    /// <summary>The store could not be asked, but nobody is watching (left the tab or the grown-up corner): nothing shows.</summary>
    Nothing,
}

/// <summary>What the restore does with the store's answer.</summary>
public enum RestoreSnapshotStep
{
    /// <summary>No answer, the corner is closed or the tab was left: nothing more, no message.</summary>
    Stop,

    /// <summary>The store answered that it could not be reached: the notice shows rather than "nothing found".</summary>
    ShowNotice,

    /// <summary>Put the bought books on the shelf and show the result line.</summary>
    PutOnShelf,
}

/// <summary>Which notice a restore that threw shows.</summary>
public enum RestoreFailureNotice
{
    /// <summary>A network error: "offline".</summary>
    Offline,

    /// <summary>Anything else: the server error line.</summary>
    Server,

    /// <summary>The tab is gone or the run was cancelled: nothing shows.</summary>
    None,
}

/// <summary>
/// Slice 555: the restore-purchases run's decisions (Slices 396, 399, 461) as data in and data out; the page keeps the call and the drawing.
/// <see cref="StoreRowRestore.LineFor"/> stays the one place that counts arrivals: <see cref="ShelfLine"/> only adds the cases around it.
/// </summary>
public static class StoreRestoreRules
{
    /// <summary>A request older than this is dropped silently.</summary>
    public static readonly TimeSpan RequestLifetime = TimeSpan.FromSeconds(30);

    /// <summary>
    /// The one decision about a pending request. <paramref name="requestAge"/> is null when none is pending. Off screen the request is kept (Ignore); every other answer consumes it.
    /// </summary>
    public static RestoreRequestAction RequestAction(TimeSpan? requestAge, bool onScreen, bool catalogLoaded, bool grownUp, bool restoring)
    {
        if (requestAge is null || !onScreen)
        {
            return RestoreRequestAction.Ignore;
        }

        if (requestAge > RequestLifetime)
        {
            return RestoreRequestAction.Expired;
        }

        if (!catalogLoaded || !grownUp)
        {
            return RestoreRequestAction.ShowNotice;
        }

        return restoring ? RestoreRequestAction.AlreadyRunning : RestoreRequestAction.Run;
    }

    /// <summary>
    /// The step after the exclusive read. <paramref name="readDone"/>: it returned an answer; <paramref name="timedOut"/> and <paramref name="callStillRunning"/>: it passed its cap with the store call not finished.
    /// A read that failed otherwise shows the notice, unless the run was cancelled or the grown-up corner closed.
    /// </summary>
    public static RestoreReadStep ReadStep(bool readDone, bool timedOut, bool callStillRunning, bool cancelled, bool grownUp)
    {
        if (readDone)
        {
            return RestoreReadStep.UseSnapshot;
        }

        if (timedOut && callStillRunning)
        {
            return RestoreReadStep.WaitForLateAnswer;
        }

        return !cancelled && grownUp ? RestoreReadStep.ShowNotice : RestoreReadStep.Nothing;
    }

    /// <summary>The step once the snapshot (or its absence) is known.</summary>
    public static RestoreSnapshotStep SnapshotStep(bool hasSnapshot, bool reachable, bool grownUp, bool cancelled)
    {
        if (!hasSnapshot || !grownUp || cancelled)
        {
            return RestoreSnapshotStep.Stop;
        }

        return reachable ? RestoreSnapshotStep.PutOnShelf : RestoreSnapshotStep.ShowNotice;
    }

    /// <summary>The notice for a restore that threw: only a network error says "offline"; nothing shows once the run was cancelled (the tab is gone).</summary>
    public static RestoreFailureNotice FailureNotice(bool networkError, bool cancelled) =>
        cancelled ? RestoreFailureNotice.None : networkError ? RestoreFailureNotice.Offline : RestoreFailureNotice.Server;

    /// <summary>Whether the late answer's failure shows the notice (the tab and corner are still there).</summary>
    public static bool LateFailureShowsNotice(bool cancelled, bool grownUp) => !cancelled && grownUp;

    /// <summary>
    /// The result line once the books have been fetched. <see cref="RestoreLine.None"/> (no message) when the catalog is empty but the store says something is owned (it cannot be matched to books, so nothing is guessed);
    /// otherwise <see cref="StoreRowRestore.LineFor"/> over what the run fetched, awaited and saw arrive. <paramref name="arriving"/> is every bought book that was fetched or already downloading.
    /// </summary>
    public static RestoreLine ShelfLine(int catalogRows, int ownedCount, bool subscriptionActive, bool catalogOwnsBook, int arriving, int alreadyDownloading, int arrived)
    {
        if (catalogRows == 0 && (ownedCount > 0 || subscriptionActive))
        {
            return RestoreLine.None;
        }

        bool ownsBooks = ownedCount > 0 || catalogOwnsBook; // the store's own list counts even for a book the catalog does not show
        return StoreRowRestore.LineFor(arriving - alreadyDownloading, arrived, alreadyDownloading, subscriptionActive, ownsBooks);
    }
}
