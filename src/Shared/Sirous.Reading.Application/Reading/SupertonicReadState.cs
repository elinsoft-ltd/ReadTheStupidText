namespace Sirous.Reading.Application.Reading;

/// <summary>
/// The read bookkeeping the Android, iOS and Windows Supertonic readers each used to carry a copy of
/// (Slice 562): the generation counter that tells a current synthesis from a superseded one, the
/// synthesis and prepare cancellation tokens, the gate they share with the readers' active-read
/// field, and the pure decisions around a mid-read voice change and a chunk-duration record. It
/// touches no engine, player or file. <see cref="Gate"/> is the lock the readers also take for their
/// own active-read field, so a read starting and a prepare starting stay one atomic choice.
/// </summary>
public sealed class SupertonicReadState
{
    private int _generation;
    private CancellationTokenSource? _synthCts;
    private CancellationTokenSource? _prepareCts;

    /// <summary>The reader's lock for this state and its active-read field. Reentrant (Monitor).</summary>
    public object Gate { get; } = new();

    /// <summary>True while <paramref name="generation"/> is the newest one: nothing stopped or replaced it.</summary>
    public bool IsCurrent(int generation) => Volatile.Read(ref _generation) == generation;

    /// <summary>
    /// Opens a new generation and cancels the previous synthesis, so a superseded long synthesis stops
    /// wasting CPU and never reaches the player. A skip and a voice swap both start one.
    /// </summary>
    public (int Generation, CancellationToken Token) BeginGeneration()
    {
        lock (Gate)
        {
            _synthCts?.Cancel();
            _synthCts?.Dispose();
            _synthCts = new CancellationTokenSource();
            return (++_generation, _synthCts.Token);
        }
    }

    /// <summary>
    /// Stop: cancels the synthesis and bumps the generation so every in-flight chunk sees itself as
    /// superseded. Must run under <see cref="Gate"/> together with the reader clearing its active read.
    /// </summary>
    public void InvalidateGeneration()
    {
        lock (Gate)
        {
            _synthCts?.Cancel();
            _generation++;
        }
    }

    /// <summary>Cancels the prepare in flight, if any.</summary>
    public void CancelPrepare()
    {
        lock (Gate)
        {
            CancelPrepareLocked();
        }
    }

    /// <summary>The read start's half of the atomic switch from prepare to read. Call under <see cref="Gate"/>.</summary>
    public void CancelPrepareLocked()
    {
        _prepareCts?.Cancel();
        _prepareCts?.Dispose();
        _prepareCts = null;
    }

    /// <summary>
    /// A newer prepare supersedes the one in flight; null when a read is in progress, which must never
    /// share the engine with a prepare. <paramref name="readInProgress"/> runs under the same lock a read
    /// start takes.
    /// </summary>
    public CancellationToken? BeginPrepare(Func<bool> readInProgress)
    {
        lock (Gate)
        {
            if (readInProgress())
            {
                return null;
            }

            CancelPrepareLocked();
            _prepareCts = new CancellationTokenSource();
            return _prepareCts.Token;
        }
    }

    /// <summary>Dispose: cancels and drops the prepare and the synthesis.</summary>
    public void Dispose()
    {
        CancelPrepare();
        CancellationTokenSource? synth;
        lock (Gate)
        {
            synth = _synthCts;
            _synthCts = null;
        }

        synth?.Cancel();
        synth?.Dispose();
    }

    /// <summary>
    /// Whether a skip may start: a read must exist and the player must not be idle (a finished read
    /// keeps its chunk count, so only the playback state tells it from one in progress).
    /// </summary>
    public static bool CanSkip(bool hasActiveRead, bool idle) => hasActiveRead && !idle;

    /// <summary>
    /// Whether the read restarts at the next chunk in a changed voice. False when the voice is the same,
    /// when there is no next chunk (<paramref name="isLastChunk"/>: the end of a read that cannot grow),
    /// or when the next chunk names its own voice (a segment read never follows the narrator picker).
    /// </summary>
    public static bool ShouldSwapVoice(bool sameVoice, bool isLastChunk, bool nextChunkHasOwnVoice) =>
        !sameVoice && !isLastChunk && !nextChunkHasOwnVoice;

    /// <summary>A voice with its own model folder needs its own engine (Slice 89).</summary>
    public static bool NeedsOwnEngine(string? targetModelDir, string? engineModelDir) => targetModelDir != engineModelDir;

    /// <summary>
    /// Records a chunk's real duration and says whether that made the read's total known, which is when
    /// the reader must raise timing at once instead of waiting for the next tick.
    /// </summary>
    public static bool RecordChunkDuration(ReadTimingTracker timing, int index, TimeSpan duration)
    {
        bool totalWasUnknown = timing.CurrentTiming(TimeSpan.Zero).Total is null;
        timing.RecordChunkDuration(index, duration);
        return totalWasUnknown && timing.CurrentTiming(TimeSpan.Zero).Total is not null;
    }
}
