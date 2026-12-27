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

    /// <summary>Slice 739 D4: told when a cancel stopped only the audio of a book that is already on the shelf (the run then still ends Done).</summary>
    public Action? OnAudioCancelled { get; init; }

    /// <summary>Slice 739 C2: the audio pack's side-by-side run; null keeps <see cref="InstallPacks"/> after the import. The book's fetch tells it when the audio may start.</summary>
    public SideBySideAudio? Side { get; init; }

    /// <summary>Slice 739 C2: installs the packs beside the book (waits for <see cref="SideBySideAudio.OnShelf"/> before it publishes). Used with <see cref="Side"/>.</summary>
    public Func<SideBySideAudio, CancellationToken, Task>? InstallSide { get; init; }
}

/// <summary>Slice 555: one store download run as a state machine over <see cref="StoreDownloadSteps"/>, so offline, a stalled part, a wrong size and a cancel at every point are tested without a device.</summary>
public static class StoreDownloadRun
{
    public static async Task<DownloadOutcome> RunAsync(StoreDownloadSteps steps, CancellationToken cancel)
    {
        bool imported = false; // a cancel after THIS run's import still leaves the book on the shelf
        bool keepAudioPart = false; // Slice 739 C2: a dropped book keeps the audio's part for a resume; anything else deletes it
        bool landed = false;
        SideBySideAudio? side = steps.Side;
        try
        {
            if (await steps.IsInstalled())
            {
                return DownloadOutcome.Done;
            }

            await steps.Prepare();
            side?.Start(steps.InstallSide!, cancel);
            PictureSize size = await steps.Fetch();
            side?.BookFetchEnded();
            if (!await steps.Import(size))
            {
                return DownloadOutcome.Failed;
            }

            imported = true;
            steps.RecordImported(size);
            landed = true;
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
            keepAudioPart = !cancel.IsCancellationRequested && ResumeRetry.IsDrop(ex, false);
            if (!cancel.IsCancellationRequested)
            {
                steps.ReportFailure(ex); // a Cancel that surfaced as another exception (a stream cut mid-read) is not a store failure
            }

            steps.RecordFailure(ex);
            return DownloadOutcome.Failed;
        }
        finally
        {
            if (side is not null && !landed)
            {
                await side.AbandonAsync(keepAudioPart); // Slice 739 C2: stops the audio and returns only when its task has ended: no unobserved task, no open file when the parts are deleted
            }
        }
    }

    /// <summary>Slice 577: how long one part of a store call may go without a byte (headers or body) before it counts as stalled; restarted after every chunk.</summary>
    public static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Slice 577: the message of the failure raised for a package bigger than the cap.</summary>
    public const string TooLargeMessage = "The download is larger than allowed.";

    /// <summary>Slice 577: a part that stalls surfaces as a cancel nobody asked for: true when <paramref name="ex"/> is a cancel and the caller's own token is not the one that was cancelled.</summary>
    public static bool IsStall(Exception ex, bool callerCancelled) => ex is OperationCanceledException && !callerCancelled;

    /// <summary>Slice 577: a wrong size: a package that declares (or has delivered) more than <paramref name="cap"/> bytes fails as a storage failure (an <see cref="IOException"/>). An unknown size passes.</summary>
    public static void ThrowIfOverCap(long? size, long cap, string message = TooLargeMessage)
    {
        if (size > cap)
        {
            throw new IOException(message);
        }
    }

    // Once the book is on the shelf it stays: the optional audio packs never fail it.
    private static async Task<DownloadOutcome> FinishAsync(StoreDownloadSteps steps)
    {
        try
        {
            if (steps.Side is { } side)
            {
                await side.LandedAsync(); // Slice 739 C2: the audio has been downloading beside the book; it publishes now
                if (side.CancelStoppedAudio)
                {
                    steps.OnAudioCancelled?.Invoke(); // the audio task swallows its cancel, so it is asked, not caught
                }
            }
            else
            {
                await steps.InstallPacks();
            }
        }
        catch (OperationCanceledException)
        {
            // no-fallback: the book is imported; the grown-up's cancel only stops the optional audio
            steps.OnAudioCancelled?.Invoke();
        }

        return DownloadOutcome.Done;
    }
}

/// <summary>
/// Slice 739 A2: lets a download's 0..1 progress through only when the whole percentage changes (the same integer arithmetic as <c>StoreRow.ProgressText</c>), so at most 101 reports leave one download
/// however many small reads it makes. One gate per download, put in front of the reporter that posts to the main thread: the post itself is part of the cost.
/// </summary>
public sealed class PercentGate(IProgress<double> inner) : IProgress<double>
{
    private const int PercentScale = 100;

    private readonly object _lock = new();
    private int _lastPercent = -1;

    /// <summary>The whole percent a 0..1 fraction shows as (clamped, truncated, as the row's text does).</summary>
    public static int PercentOf(double fraction) => (int)(Math.Clamp(fraction, 0, 1) * PercentScale);

    public void Report(double value)
    {
        int percent = PercentOf(value);
        lock (_lock)
        {
            if (percent == _lastPercent)
            {
                return;
            }

            _lastPercent = percent;
        }

        inner.Report(value);
    }
}

/// <summary>Slice 739 A3: which of a store row's property changes are only a progress step (ring, percentage, its spoken description) and so need no full redraw of the book page or the card.</summary>
public static class StoreRowChange
{
    public const string Progress = "Progress";
    public const string ProgressText = "ProgressText";
    public const string ProgressHint = "ProgressHint";
    public const string CardDescription = "CardDescription";

    /// <summary>True for the four names a progress step raises; any other name (state, cover, error, waiting, cancelling, edge) is a full redraw.</summary>
    public static bool IsProgressOnly(string? propertyName) => propertyName is Progress or ProgressText or ProgressHint or CardDescription;

    /// <summary>The card redraws fully unless it is already showing the progress label of a row that is still downloading, in which case only the label's text changes.</summary>
    public static bool CardNeedsFullRedraw(bool rowDownloading, bool progressLabelShown) => !(rowDownloading && progressLabelShown);
}
