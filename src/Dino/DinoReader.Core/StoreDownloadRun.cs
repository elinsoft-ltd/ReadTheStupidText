namespace DinoReader.Core;

public enum DownloadOutcome
{
    Done,
    Failed,
    Cancelled,
}

/// <summary>
/// Slice 555: the steps one store download run takes, each a call the app makes (the real fetch, import and bookkeeping) and a test fakes.
/// The run itself, <see cref="StoreDownloadRun"/>, owns the order, the outcome and which failures are reported.
/// </summary>
public sealed class StoreDownloadSteps
{
    /// <summary>True when the book is already on the shelf (the run is then done at once).</summary>
    public required Func<Task<bool>> IsInstalled { get; init; }

    /// <summary>Settles pending purchases and works out the audio packs and progress this run needs.</summary>
    public required Func<Task> Prepare { get; init; }

    /// <summary>Fetches the book package into the part file, with its lag retries and slow-link switch; returns the size that was fetched.</summary>
    public required Func<Task<PictureSize>> Fetch { get; init; }

    /// <summary>Imports the fetched package; false when it was refused (a wrong size or a package that is not the book).</summary>
    public required Func<PictureSize, Task<bool>> Import { get; init; }

    /// <summary>Records what opened the book and its picture size, once the import has finished.</summary>
    public required Action<PictureSize> RecordImported { get; init; }

    /// <summary>Installs the optional audio packs; a cancel inside it never fails the book.</summary>
    public required Func<Task> InstallPacks { get; init; }

    /// <summary>True for the failures the run turns into <see cref="DownloadOutcome.Failed"/> (network, storage, a bad package); any other exception goes to the caller.</summary>
    public required Func<Exception, bool> IsExpectedFailure { get; init; }

    /// <summary>Logs every expected failure (the debug line), including one that surfaced during a grown-up's cancel.</summary>
    public required Action<Exception> LogFailure { get; init; }

    /// <summary>Reports a failure the grown-up did not cause by cancelling.</summary>
    public required Action<Exception> ReportFailure { get; init; }

    /// <summary>Keeps the failure's kind so the row can say why.</summary>
    public required Action<Exception> RecordFailure { get; init; }
}

/// <summary>Slice 555: one store download run as a state machine over <see cref="StoreDownloadSteps"/>, so offline, a stalled part, a wrong size and a cancel at every point are tested without a device.</summary>
public static class StoreDownloadRun
{
    public static async Task<DownloadOutcome> RunAsync(StoreDownloadSteps steps, CancellationToken cancel)
    {
        bool imported = false; // a cancel after THIS run's import still leaves the book on the shelf
        try
        {
            if (await steps.IsInstalled())
            {
                return DownloadOutcome.Done;
            }

            await steps.Prepare();
            PictureSize size = await steps.Fetch();
            if (!await steps.Import(size))
            {
                return DownloadOutcome.Failed;
            }

            imported = true;
            steps.RecordImported(size);
            return await FinishAsync(steps);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            // no-fallback: the grown-up cancelled the download; a book this run imported before the cancel counts as downloaded
            return imported ? DownloadOutcome.Done : DownloadOutcome.Cancelled;
        }
        catch (Exception ex) when (steps.IsExpectedFailure(ex))
        {
            // no-fallback: the app's ReportFailure step reports it as a store fallback, except when the grown-up's own Cancel caused it
            steps.LogFailure(ex);
            if (!cancel.IsCancellationRequested)
            {
                steps.ReportFailure(ex); // a Cancel that surfaced as another exception (a stream cut mid-read) is not a store failure
            }

            steps.RecordFailure(ex);
            return DownloadOutcome.Failed;
        }
    }

    // Once the book is on the shelf it stays: the optional audio packs never fail it.
    private static async Task<DownloadOutcome> FinishAsync(StoreDownloadSteps steps)
    {
        try
        {
            await steps.InstallPacks();
        }
        catch (OperationCanceledException)
        {
            // no-fallback: the book is imported; the grown-up's cancel only stops the optional audio
        }

        return DownloadOutcome.Done;
    }
}
