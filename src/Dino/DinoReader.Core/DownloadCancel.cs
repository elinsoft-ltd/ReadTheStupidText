namespace DinoReader.Core;

/// <summary>Slice 739 D1: when the book page's Cancel shows. One rule for the whole download (purchase wait, network wait, book, audio); a row already cancelling shows none.</summary>
public static class DownloadCancelRules
{
    public static bool IsCancelVisible(bool isDownloading, bool isCancelling) => isDownloading && !isCancelling;
}

/// <summary>Slice 739 D4: where a Cancel was pressed (<c>download_cancel_tapped</c> detail); the wire names are the Worker's <c>DOWNLOAD_CANCEL_STAGES</c>.</summary>
public enum DownloadCancelStage
{
    PurchaseWait,
    NetworkWait,
    Book,
    Audio,
}

/// <summary>Slice 739 D4: how a run started on the store page ended (<c>store_download_ended</c> detail); the wire names are the Worker's <c>DOWNLOAD_ENDED_OUTCOMES</c>.</summary>
public enum DownloadEndedOutcome
{
    Done,
    Failed,
    Cancelled,
    AudioCancelled,
}

/// <summary>Slice 739 D4: the closed wire names of the three Cancel counts' details.</summary>
public static class DownloadCancelWire
{
    public static string NameOf(DownloadCancelStage stage) => stage switch
    {
        DownloadCancelStage.PurchaseWait => "purchase_wait",
        DownloadCancelStage.NetworkWait => "network_wait",
        DownloadCancelStage.Book => "book",
        DownloadCancelStage.Audio => "audio",
        _ => throw new ArgumentOutOfRangeException(nameof(stage)),
    };

    public static string NameOf(DownloadEndedOutcome outcome) => outcome switch
    {
        DownloadEndedOutcome.Done => "done",
        DownloadEndedOutcome.Failed => "failed",
        DownloadEndedOutcome.Cancelled => "cancelled",
        DownloadEndedOutcome.AudioCancelled => "audio_cancelled",
        _ => throw new ArgumentOutOfRangeException(nameof(outcome)),
    };
}

/// <summary>
/// Slice 739 D4: where one store download run is, as far as its Cancel count needs to know: the book's retry wait (set by <see cref="ResumeTally"/> around each wait), the audio step, and whether a cancel stopped only the audio.
/// One per run, read from the UI thread and written from the run's threads.
/// </summary>
public sealed class DownloadRunState
{
    private volatile bool _networkWait;
    private volatile bool _audio;
    private volatile bool _audioCancelled;

    public void SetNetworkWait(bool waiting) => _networkWait = waiting;

    public void BeginAudio() => _audio = true;

    public void MarkAudioCancelled() => _audioCancelled = true;

    /// <summary>The stage a Cancel pressed now belongs to; the purchase wait comes first, then the book's retry wait, then the audio, else the book.</summary>
    public DownloadCancelStage StageNow(bool waitingForPurchase) =>
        waitingForPurchase ? DownloadCancelStage.PurchaseWait
        : _networkWait ? DownloadCancelStage.NetworkWait
        : _audio ? DownloadCancelStage.Audio
        : DownloadCancelStage.Book;

    /// <summary>How the run ended for <c>store_download_ended</c>: a Done run whose audio was stopped by a cancel is <see cref="DownloadEndedOutcome.AudioCancelled"/>.</summary>
    public DownloadEndedOutcome EndedAs(DownloadOutcome outcome) => outcome switch
    {
        DownloadOutcome.Done when _audioCancelled => DownloadEndedOutcome.AudioCancelled,
        DownloadOutcome.Done => DownloadEndedOutcome.Done,
        DownloadOutcome.Cancelled => DownloadEndedOutcome.Cancelled,
        _ => DownloadEndedOutcome.Failed,
    };
}

/// <summary>
/// Slice 739 D2: the store download runs in flight, one per book. A call for a book already running joins it, and a Cancel from the page trips the run's own cancel source (linked to the starter's token), so whoever started
/// the run gets Cancelled. A run that was cancelled is never joined: a call that arrives before it has ended waits for its end and then starts a fresh run. A joiner that merely goes away stops nothing.
/// </summary>
public sealed class DownloadRuns
{
    private readonly object _gate = new();
    private readonly Dictionary<string, Run> _runs = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _cancelledByUser = new(StringComparer.OrdinalIgnoreCase);

    private sealed class Run(CancellationTokenSource source)
    {
        public CancellationTokenSource Source { get; } = source;

        public Task<DownloadOutcome> Task { get; set; } = null!;

        public bool Tripped { get; set; }

        public bool Ended { get; set; }
    }

    /// <summary>True while a run for <paramref name="id"/> has not ended.</summary>
    public bool IsRunning(string id)
    {
        lock (_gate)
        {
            return _runs.ContainsKey(id);
        }
    }

    /// <summary>True when the user pressed Cancel on this book's run this launch and has not started it again since (the background queue then leaves the book alone).</summary>
    public bool WasCancelledByUser(string id)
    {
        lock (_gate)
        {
            return _cancelledByUser.Contains(id);
        }
    }

    /// <summary>A person starting the book again from the store page ends its "cancelled" note.</summary>
    public void ForgetUserCancel(string id)
    {
        lock (_gate)
        {
            _cancelledByUser.Remove(id);
        }
    }

    /// <summary>The run for <paramref name="id"/>: the one in flight, or the one <paramref name="start"/> makes (given the run's own token, linked to <paramref name="starterCancel"/>). A cancelled run still ending is waited for first.</summary>
    public async Task<Task<DownloadOutcome>> JoinOrStartAsync(string id, CancellationToken starterCancel, Func<CancellationToken, Task<DownloadOutcome>> start)
    {
        while (true)
        {
            Task<DownloadOutcome>? ending = null;
            lock (_gate)
            {
                if (!_runs.TryGetValue(id, out Run? current))
                {
                    return StartLocked(id, starterCancel, start);
                }

                if (!current.Tripped)
                {
                    return current.Task;
                }

                ending = current.Task;
            }

            await WaitForEndAsync(ending);
        }
    }

    /// <summary>The user's Cancel: trips the run in flight for <paramref name="id"/> (a no-op once it ended). Returns true when a run was tripped.</summary>
    public bool Cancel(string id)
    {
        CancellationTokenSource source;
        lock (_gate)
        {
            if (!_runs.TryGetValue(id, out Run? run) || run.Ended)
            {
                return false;
            }

            run.Tripped = true;
            _cancelledByUser.Add(id);
            source = run.Source;
        }

        try
        {
            source.Cancel(); // outside the lock: a registered callback may come back here
        }
        catch (ObjectDisposedException)
        {
            // no-fallback: the run ended and disposed its source between the check and the cancel; there is nothing left to stop
        }

        return true;
    }

    private Task<DownloadOutcome> StartLocked(string id, CancellationToken starterCancel, Func<CancellationToken, Task<DownloadOutcome>> start)
    {
        var run = new Run(CancellationTokenSource.CreateLinkedTokenSource(starterCancel));
        _runs[id] = run;
        run.Task = Task.Run(async () =>
        {
            try
            {
                return await start(run.Source.Token);
            }
            finally
            {
                End(id, run);
            }
        });
        return run.Task;
    }

    private void End(string id, Run run)
    {
        lock (_gate)
        {
            run.Ended = true;
            if (_runs.TryGetValue(id, out Run? current) && current == run)
            {
                _runs.Remove(id);
            }

            run.Source.Dispose();
        }
    }

    private static async Task WaitForEndAsync(Task<DownloadOutcome> ending)
    {
        try
        {
            await ending;
        }
        catch (Exception)
        {
            // no-fallback: only waiting for the cancelled run to end; its own caller gets its outcome or its exception
        }
    }
}
