namespace DinoReader.Core;

/// <summary>What the shop draws first (Slice 754 B).</summary>
public enum StoreListFirst
{
    /// <summary>The server's own list.</summary>
    Live,

    /// <summary>The last list saved on the phone, while the server's is still asked for (<see cref="StoreListAnswer{TList}.Later"/>).</summary>
    Saved,

    /// <summary>No list at all: every try failed and nothing is saved. <see cref="StoreListAnswer{TList}.List"/> is the last failed answer (it says why).</summary>
    Failed,

    /// <summary>The grown-up pressed Cancel and nothing is saved.</summary>
    Stopped,
}

/// <summary>The first thing to draw; <see cref="Later"/> is set only with <see cref="StoreListFirst.Saved"/>: the asking that goes on behind the saved list.</summary>
public sealed record StoreListAnswer<TList>(StoreListFirst First, TList? List, Task<TList>? Later = null)
    where TList : class;

/// <summary>
/// Slice 754 B1, B2: one load of the shop's list. The server is asked; when it fails, or has not answered after <see cref="StoreListSchedule.SavedAfter"/>, the last saved list is given back at once and the asking goes on behind it.
/// A failed ask is made again after each of <see cref="StoreListSchedule.Gaps"/>, or as soon as the network returns. Only when all of them failed and nothing is saved is the answer <see cref="StoreListFirst.Failed"/>.
/// Pure: the ask, the saved list, the clock and the network come in as functions.
/// </summary>
/// <param name="ask">One request for the live list; a failure is an answer <paramref name="answered"/> refuses, never an exception.</param>
/// <param name="answered">Whether an answer is a list (true) or a failure.</param>
/// <param name="saved">The last saved list, or null when there is none.</param>
/// <param name="delay">Waits a time.</param>
/// <param name="backOnline">Completes when the network returns.</param>
/// <param name="onAskAgain">Told the number of the ask about to run (2 is the first repeat) and whether the network's return started it; for a log line.</param>
/// <param name="onFailed">Slice 754 E: told once when the asking is over (a list, no list, Cancel or the page left) if any ask failed: the last failed answer and which try it was, so one load is one count.</param>
public sealed class StoreListRun<TList>(
    Func<CancellationToken, Task<TList>> ask, Func<TList, bool> answered, Func<Task<TList?>> saved,
    Func<TimeSpan, CancellationToken, Task> delay, Func<CancellationToken, Task> backOnline, Action<int, bool>? onAskAgain = null, Action<TList, int>? onFailed = null)
    where TList : class
{
    /// <summary>The first thing to draw. <paramref name="stop"/> is the Cancel button, <paramref name="left"/> the page being left (the only one that ends it with <see cref="OperationCanceledException"/>).</summary>
    public async Task<StoreListAnswer<TList>> FirstAsync(CancellationToken stop, CancellationToken left)
    {
        CancellationTokenSource asks = CancellationTokenSource.CreateLinkedTokenSource(left); // not disposed here: the asking may go on behind the saved list
        using CancellationTokenRegistration onStop = stop.Register(asks.Cancel);
        var firstTry = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<TList> asking = AskAsync(asks.Token, firstTry);
        await Task.WhenAny(asking, firstTry.Task, delay(StoreListSchedule.SavedAfter, asks.Token));
        if (!HasList(asking, firstTry) && await saved() is { } kept && !HasList(asking, firstTry))
        {
            left.ThrowIfCancellationRequested();
            return new StoreListAnswer<TList>(StoreListFirst.Saved, kept, asking);
        }

        try
        {
            TList last = await asking;
            return new StoreListAnswer<TList>(answered(last) ? StoreListFirst.Live : StoreListFirst.Failed, last);
        }
        catch (OperationCanceledException) when (!left.IsCancellationRequested)
        {
            // no-fallback: the grown-up pressed Cancel; the page says it has no list
            return new StoreListAnswer<TList>(StoreListFirst.Stopped, null);
        }
    }

    /// <summary>Asks until a list comes or the schedule is spent; the last answer, a list or a failure.</summary>
    public Task<TList> AskAsync(CancellationToken cancel) => AskAsync(cancel, null);

    private async Task<TList> AskAsync(CancellationToken cancel, TaskCompletionSource<bool>? firstTry)
    {
        (TList? List, int Try) failed = (null, 0);
        try
        {
            TList answer = await ask(cancel);
            firstTry?.TrySetResult(answered(answer));
            for (int repeat = 0; !answered(answer) && repeat < StoreListSchedule.Gaps.Count; repeat++)
            {
                failed = (answer, repeat + 1);
                bool networkReturned = await PauseAsync(StoreListSchedule.Gaps[repeat], cancel);
                onAskAgain?.Invoke(repeat + 2, networkReturned);
                answer = await ask(cancel);
            }

            failed = answered(answer) ? failed : (answer, StoreListSchedule.Gaps.Count + 1);
            return answer;
        }
        finally
        {
            if (failed.List is { } last)
            {
                onFailed?.Invoke(last, failed.Try);
            }
        }
    }

    // The gap before the next ask, cut short when the network returns (true).
    private async Task<bool> PauseAsync(TimeSpan gap, CancellationToken cancel)
    {
        using var over = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        Task online = backOnline(over.Token);
        Task ended = await Task.WhenAny(delay(gap, over.Token), online);
        over.Cancel(); // the one still waiting lets go of its timer or its network watch
        cancel.ThrowIfCancellationRequested();
        return ended == online;
    }

    private bool HasList(Task<TList> asking, TaskCompletionSource<bool> firstTry) =>
        firstTry.Task is { IsCompletedSuccessfully: true, Result: true } || (asking.IsCompletedSuccessfully && answered(asking.Result));
}

/// <summary>Slice 754 B: the times of a load of the shop's list.</summary>
public static class StoreListSchedule
{
    /// <summary>How long the server may take before the saved list is shown in its place.</summary>
    public static TimeSpan SavedAfter { get; } = TimeSpan.FromSeconds(3);

    /// <summary>The waits before the second, third and fourth ask.</summary>
    public static IReadOnlyList<TimeSpan> Gaps { get; } = [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)];
}
