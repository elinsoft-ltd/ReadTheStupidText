namespace DinoReader.Core;

/// <summary>
/// Slice 739 C2: the decisions of a store download whose audio pack downloads next to the book, without any download, so a test can call the code the app runs.
/// One per run. The book's fetch tells it two things: the server accepted the book's own request (<see cref="BookAccepted"/>, the first body bytes) and, in a run whose book is judged by a
/// <see cref="SlowLinkWatch"/>, the watch has given its judgement (<see cref="Judged"/>). The audio starts only when both are in, so a fresh purchase's 403 lag never reaches the audio and the audio never takes
/// bandwidth from the measurement. The pack publishes only after the book is on the shelf (<see cref="OnShelf"/>); a book that failed, was dropped or was cancelled stops the audio and publishes nothing
/// (<see cref="AbandonAsync"/>), and the call returns only when the audio task has ended, so no task and no file is left behind.
/// </summary>
public sealed class SideBySideAudio
{
    private readonly TaskCompletionSource _accepted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _judged = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool> _onShelf = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private CancellationTokenSource? _stop;
    private Task _task = Task.CompletedTask;
    private volatile bool _keepPart;
    private int _unsettled;

    /// <param name="needsJudgement">True when the book's fetch runs under a slow-link watch: the audio then also waits for the watch's judgement.</param>
    public SideBySideAudio(bool needsJudgement)
    {
        if (!needsJudgement)
        {
            _judged.TrySetResult();
        }
    }

    /// <summary>Completes with true once the book is on the shelf, with false when it will not be (failed, dropped, cancelled).</summary>
    public Task<bool> OnShelf => _onShelf.Task;

    /// <summary>True when the audio was stopped because the book dropped: the audio's part file is then kept for a resume. Read by the pack store when the stop reaches it.</summary>
    public bool KeepPartOnStop => _keepPart;

    /// <summary>True, once the audio task has ended, when the grown-up's Cancel stopped or prevented at least one wanted pack.</summary>
    public bool CancelStoppedAudio { get; private set; }

    /// <summary>How many packs this run wants beside the book; told before <see cref="Start"/>.</summary>
    public void Wants(int packs) => _unsettled = packs;

    /// <summary>A wanted pack ended on its own (installed, already there or failed): a Cancel from now on takes nothing of it away.</summary>
    public void PackSettled() => Interlocked.Decrement(ref _unsettled);

    /// <summary>The server accepted the book's request: its first body bytes arrived.</summary>
    public void BookAccepted() => _accepted.TrySetResult();

    /// <summary>The slow-link watch gave its judgement (or its last watched fetch ended).</summary>
    public void Judged() => _judged.TrySetResult();

    /// <summary>The book's package is whole on disk: nothing is measured or waited for any more.</summary>
    public void BookFetchEnded()
    {
        _accepted.TrySetResult();
        _judged.TrySetResult();
    }

    /// <summary>True when the audio may start: the book was accepted and, where it is judged, judged.</summary>
    public bool CanStart => _accepted.Task.IsCompleted && _judged.Task.IsCompleted;

    /// <summary>
    /// Starts the audio task: it waits for <see cref="CanStart"/>, then runs <paramref name="install"/> (given this object, for <see cref="OnShelf"/>, and the token that stops it). Whatever it throws never reaches the
    /// book. <paramref name="runCancel"/> is the grown-up's Cancel: it stops the audio too.
    /// </summary>
    public void Start(Func<SideBySideAudio, CancellationToken, Task> install, CancellationToken runCancel)
    {
        _stop = CancellationTokenSource.CreateLinkedTokenSource(runCancel);
        CancellationToken token = _stop.Token;
        _task = Task.Run(() => RunAsync(install, token, runCancel), CancellationToken.None);
    }

    private async Task RunAsync(Func<SideBySideAudio, CancellationToken, Task> install, CancellationToken token, CancellationToken runCancel)
    {
        try
        {
            await Task.WhenAll(_accepted.Task, _judged.Task).WaitAsync(token);
            await install(this, token);
        }
        catch (OperationCanceledException)
        {
            // no-fallback: the book ended or the grown-up cancelled before or during the audio; nothing is published and the run reads the outcome from the book
        }
        catch (Exception ex)
        {
            // no-fallback: audio is optional and the app's install step reports its own failures; a failure here never fails the book
            System.Diagnostics.Debug.WriteLine($"Dino Reader side-by-side audio ended with {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            CancelStoppedAudio = runCancel.IsCancellationRequested && Volatile.Read(ref _unsettled) > 0; // also when the Cancel came before the audio had started
        }
    }

    /// <summary>The book is on the shelf: lets the pack publish and returns when the audio has ended (a Cancel after this keeps the book and stops the audio).</summary>
    public async Task LandedAsync()
    {
        _onShelf.TrySetResult(true);
        await _task;
        _stop?.Dispose();
    }

    /// <summary>The book will not be on the shelf: stops the audio, publishes nothing and returns when the audio task has ended. <paramref name="keepAudioPart"/> is true for a dropped connection.</summary>
    public async Task AbandonAsync(bool keepAudioPart)
    {
        _keepPart = keepAudioPart;
        _onShelf.TrySetResult(false);
        _stop?.Cancel();
        await _task;
        _stop?.Dispose();
    }
}
