namespace DinoReader.Core;

/// <summary>
/// One language's shelf-audio run (Slice 556, moved out of <c>ShelfAudioPacks</c>): it owns its token and its own state, built from this run only (it starts Preparing). It leaves the
/// <see cref="ShelfRunBook{TRun}"/> only through <see cref="ShelfRunBook{TRun}.Retire"/>; its token source is never disposed (it has no timer, so nothing leaks). Every mutable field is read and written
/// under the caller's lock (the page's gate); the class has none of its own.
/// </summary>
public class ShelfRun
{
    public ShelfRun(string code, bool visible, Task previous)
    {
        Code = code;
        Visible = visible;
        Previous = previous;
        Token = Cts.Token;
    }

    public string Code { get; }

    /// <summary>The Completion of the run this one replaced.</summary>
    public Task Previous { get; }

    public TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public CancellationTokenSource Cts { get; } = new();

    public CancellationToken Token { get; }

    public ShelfAudioState State { get; set; } = new(ShelfAudioPhase.Preparing);

    /// <summary>A quiet run becomes visible, never the reverse.</summary>
    public bool Visible { get; set; }

    public bool Ended { get; set; }

    /// <summary>What was asked for while this run was live (Slice 720): a follow-up run answers it (<see cref="ShelfRunBook{TRun}.EndAndFollow"/>).</summary>
    public ShelfAsks Asked { get; } = new();

    /// <summary>Something was asked for while the run was live (a book, every book, a text swap), so the language is planned again when it ends.</summary>
    public bool PlanAgain => Asked.Any;

    /// <summary>Set once the run has shown a state of its own.</summary>
    public bool Published { get; set; }

    /// <summary>Ids of the books this run still has to fetch (set when it has planned; a book leaves it once handled).</summary>
    public HashSet<string> Pending { get; } = [];

    /// <summary>
    /// The run is done with this book (installed, no pack, or given up): in one step it leaves <see cref="Pending"/> and what was asked for it until now is answered. The follow-up run is still made
    /// (Slice 720).
    /// </summary>
    public void Handled(string bookId)
    {
        Pending.Remove(bookId);
        Asked.Answer(bookId);
    }

    /// <summary>The run has worked out its plan (<see cref="Pending"/> is final once the fetch has filled it).</summary>
    public bool Planned { get; set; }

    private TaskCompletionSource? _nap; // its own signal, safe without the caller's lock

    /// <summary>The run waits before it tries the store listing again (Slice 720): nothing is on its way meanwhile.</summary>
    public bool Napping => Volatile.Read(ref _nap) is { Task.IsCompleted: false };

    private int _woken; // a wake that came while no nap was waiting (the listing request was in flight): the next nap returns at once

    /// <summary>Ends the wait before the next try, or, when none waits, the next one: somebody asked for a book now and the run must not sleep through it.</summary>
    public void Wake()
    {
        Volatile.Write(ref _woken, 1);
        Volatile.Read(ref _nap)?.TrySetResult();
    }

    /// <summary>The run was started for the opened books' own language only (the language is not in the family set): a save of the story languages leaves it running (Slice 750 G).</summary>
    public bool OpenedOnly { get; set; }

    /// <summary>
    /// A book was asked for by name after the plan was made, and the plan holds no pack for it (Slice 750 G): the run stops after the pack it is on, and the follow-up plans again with that book first,
    /// instead of fetching it after every other pack. Only a planned run says yes; "every book" asks (a text swap, the network back) never cut a run short.
    /// </summary>
    public bool AskedBeyondPlan => Planned && Asked.NamedBooks.Any(id => Asked.Covers(id) && !Pending.Contains(id));

    /// <summary>Waits <paramref name="delay"/> before the next try, or until <see cref="Wake"/>; a cancel throws.</summary>
    public async Task NapAsync(TimeSpan delay, CancellationToken cancel)
    {
        var nap = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Volatile.Write(ref _nap, nap);
        if (Interlocked.Exchange(ref _woken, 0) == 1)
        {
            nap.TrySetResult(); // woken before it slept
        }

        using var timer = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        await Task.WhenAny(nap.Task, Task.Delay(delay, timer.Token));
        timer.Cancel();
        Volatile.Write(ref _nap, null);
        Volatile.Write(ref _woken, 0);
        cancel.ThrowIfCancellationRequested();
    }
}

/// <summary>
/// The books a live run was asked for after it may have planned without them (Slice 720): named ids, or every book. A book's ask is answered once the run has handled that book; asking again makes it
/// count again. Answering never takes back the follow-up run (<see cref="Any"/>).
/// </summary>
public sealed class ShelfAsks
{
    private readonly HashSet<string> _books = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _answered = new(StringComparer.OrdinalIgnoreCase); // handled since the last ask for them
    private bool _everyBook;

    public bool Any => _everyBook || _books.Count > 0;

    /// <summary>The books asked for by name (not the "every book" ask).</summary>
    public IReadOnlyCollection<string> NamedBooks => _books;

    public bool Covers(string bookId) => (_everyBook || _books.Contains(bookId)) && !_answered.Contains(bookId);

    /// <summary>Adds the named books, or every book when <paramref name="books"/> is null.</summary>
    public void Add(IReadOnlyCollection<string>? books)
    {
        if (books is null)
        {
            _everyBook = true;
            _answered.Clear();
        }
        else
        {
            _books.UnionWith(books);
            _answered.ExceptWith(books);
        }
    }

    public void Answer(string bookId) => _answered.Add(bookId);
}

/// <summary>Which book a run fetches next (Slice 720): the one just opened if it has not been started, else the next in plan order.</summary>
public static class ShelfFetchOrder
{
    /// <summary>Removes and returns the next of <paramref name="left"/>, which is not empty.</summary>
    public static T TakeNext<T>(List<T> left, Func<T, string> bookId, string? openedBook)
    {
        int index = Math.Max(0, left.FindIndex(pick => bookId(pick) == openedBook));
        T next = left[index];
        left.RemoveAt(index);
        return next;
    }
}

/// <summary>What <see cref="ShelfRunBook{TRun}.Begin"/> decided.</summary>
public enum ShelfRunBeginKind
{
    /// <summary>The language is not in the family set, or the start rule says skip.</summary>
    Skipped,

    /// <summary>A live run for the language was joined (its visibility may have turned on).</summary>
    Joined,

    /// <summary>A new run was registered; the caller starts it.</summary>
    Started,
}

/// <summary>The result of <see cref="ShelfRunBook{TRun}.Begin"/>: what happened, and the run joined or started (null when skipped).</summary>
public readonly record struct ShelfRunBegin<TRun>(ShelfRunBeginKind Kind, TRun? Run) where TRun : ShelfRun;

/// <summary>What <see cref="ShelfRunBook{TRun}.End"/> found.</summary>
public readonly record struct ShelfRunEnd(bool Retired, bool Published);

/// <summary>
/// The bookkeeping of the shelf-audio runs (Slice 556, from <c>ShelfAudioPacks</c> lines 300-620): at most one live run per language; a run is registered by <see cref="Begin"/> (or joined), retired
/// by <see cref="Retire"/> exactly once, and the language's next run waits for the retired one's completion (<see cref="UnwindingOf"/>). Pure: no network, no disk. Not thread-safe by itself: every call
/// is made under the caller's gate, which also guards the page's states and the cancelled-language preference.
/// </summary>
public sealed class ShelfRunBook<TRun> where TRun : ShelfRun
{
    private readonly Dictionary<string, TRun> _runs = [];
    private readonly Dictionary<string, Task> _unwinding = [];

    /// <summary>The live run for a language, or false.</summary>
    public bool TryGet(string code, out TRun? run)
    {
        bool found = _runs.TryGetValue(code, out TRun? live);
        run = live;
        return found;
    }

    /// <summary>The codes with a live run.</summary>
    public IReadOnlyCollection<string> LiveCodes => [.. _runs.Keys];

    public bool IsLive(string code) => _runs.ContainsKey(code);

    /// <summary>The Completion of the language's last retired run (a finished task when none): a new run for the language waits for it before it touches the pack folders.</summary>
    public Task UnwindingOf(string code) => _unwinding.GetValueOrDefault(code) ?? Task.CompletedTask;

    /// <summary>
    /// The start decision and the registering of the run are one step. <paramref name="allowed"/> is false for a language outside the family set or one the start rule skips. A live run is joined
    /// (a quiet run turns visible, never the reverse); otherwise <paramref name="create"/> makes the run, which is registered and returned for the caller to start.
    /// </summary>
    public ShelfRunBegin<TRun> Begin(string code, bool visible, bool allowed, Func<Task, TRun> create)
    {
        if (!allowed)
        {
            return new ShelfRunBegin<TRun>(ShelfRunBeginKind.Skipped, null);
        }

        if (_runs.TryGetValue(code, out TRun? live))
        {
            live.Visible |= visible;
            return new ShelfRunBegin<TRun>(ShelfRunBeginKind.Joined, live);
        }

        TRun run = create(UnwindingOf(code));
        _runs[code] = run;
        return new ShelfRunBegin<TRun>(ShelfRunBeginKind.Started, run);
    }

    /// <summary>
    /// The run leaves the book and is marked ended in one step (a Stop after an End, or the reverse, finds no run and does nothing); returns true for the one caller that retired it, who then cancels its
    /// token after leaving the lock.
    /// </summary>
    public bool Retire(TRun run)
    {
        if (run.Ended)
        {
            return false;
        }

        run.Ended = true;
        if (_runs.TryGetValue(run.Code, out TRun? current) && current == run)
        {
            _runs.Remove(run.Code);
        }

        // The next run waits for this one and for the run this one itself still waited for: a run stopped before it unwound must not let a third run overtake the first (Slice 750 G).
        Task earlier = UnwindingOf(run.Code);
        _unwinding[run.Code] = earlier.IsCompleted ? run.Completion.Task : Task.WhenAll(earlier, run.Completion.Task);
        return true;
    }

    /// <summary>
    /// A request joined the language's live run and wants more than the run may have planned: the named <paramref name="books"/>, or every book (null). A follow-up run answers it; returns false
    /// when there is no live run.
    /// </summary>
    public bool Ask(string code, IReadOnlyCollection<string>? books)
    {
        if (!_runs.TryGetValue(code, out TRun? live))
        {
            return false;
        }

        live.Asked.Add(books);
        return true;
    }

    /// <summary>A book's text was swapped in: a language with a live run plans again when that run ends (joining it would keep the old plan), for every book; returns false when there is no live run.</summary>
    public bool MarkPlanAgain(string code) => Ask(code, books: null);

    /// <summary>
    /// Whether a run brings this book's pack (Slice 720): the live run still has to fetch it, or, for a pack the store has (<paramref name="expected"/>), it is working out its list or was asked for the
    /// book, has not handled it since, and the follow-up that answers has not planned yet. A run that waits before its next try brings nothing. <paramref name="language"/> is in any form
    /// (<c>en-GB</c>, or a book's own language the app has no words for): it is looked up as the runs are, by <see cref="BundledTranslations.Key"/>.
    /// </summary>
    public bool IsOnItsWay(string language, string? bookId, bool expected)
    {
        string code = BundledTranslations.Key(language);
        return RunIncludes(code, bookId) || (expected && bookId is not null && (IsPlanning(code) || IsAskedFor(code, bookId)));
    }

    private bool IsAskedFor(string code, string bookId) =>
        _runs.TryGetValue(code, out TRun? run) && run is { Ended: false, Napping: false } && run.Asked.Covers(bookId);

    /// <summary>Whether the live run for the language still has to fetch this book's pack. Only then does a book's status line show the run's progress.</summary>
    public bool RunIncludes(string code, string? bookId) =>
        bookId is not null && _runs.TryGetValue(code, out TRun? run) && !run.Ended && run.Pending.Contains(bookId);

    /// <summary>Whether the language's live run is working out what to fetch. A run that waits before its next try is not (Slice 720).</summary>
    public bool IsPlanning(string code) => _runs.TryGetValue(code, out TRun? run) && run is { Ended: false, Planned: false, Napping: false };

    /// <summary>The run's end: retires it and reports whether it had shown a state of its own (a quiet run that never showed anything leaves the earlier visible state alone).</summary>
    public ShelfRunEnd End(TRun run)
    {
        if (!Retire(run))
        {
            return new ShelfRunEnd(false, false);
        }

        return new ShelfRunEnd(true, run.Published);
    }

    /// <summary>
    /// <see cref="End"/> and the start of the follow-up run as one step (Slice 720), so what was asked for is never without a run. The next run (quiet; the caller starts it) is null when nothing was
    /// asked for, the run had already left the book (a cancel, a removal) or <paramref name="allowed"/> is false.
    /// </summary>
    public (ShelfRunEnd Ended, TRun? Next) EndAndFollow(TRun run, bool allowed, Func<Task, TRun> create) =>
        EndAndFollow(run, () => allowed, create);

    /// <summary>
    /// As above, but <paramref name="allowed"/> is asked only after the run has left the book, so a rule that throws can never leave a retired-in-name run registered (Slice 750 G).
    /// </summary>
    public (ShelfRunEnd Ended, TRun? Next) EndAndFollow(TRun run, Func<bool> allowed, Func<Task, TRun> create)
    {
        ShelfRunEnd ended = End(run);
        TRun? next = ended.Retired && run.PlanAgain ? Begin(run.Code, visible: false, allowed(), create).Run : null;
        return (ended, next);
    }

    /// <summary>
    /// The language's run is replaced by a fresh quiet one in one step (Slice 720: it left the family set, but an opened book is written in it), so a read that waits never finds it without a run. The
    /// caller cancels the stopped run after leaving the lock and starts the next, which is null when <paramref name="allowed"/> is false.
    /// </summary>
    public (TRun? Stopped, TRun? Next) Restart(string code, bool allowed, Func<TRun?, Task, TRun> create)
    {
        TRun? stopped = TryGet(code, out TRun? live) && Retire(live!) ? live : null;
        return (stopped, Begin(code, visible: false, allowed, previous => create(stopped, previous)).Run);
    }

    /// <summary>The state a published run leaves behind when it ends: an active one goes idle (keeping its "no audio" and "failed" lines), any other stays.</summary>
    public static ShelfAudioState StateAfterEnd(ShelfAudioState state) =>
        state.IsActive ? ShelfAudioState.Idle with { NoAudioTitles = state.NoAudioTitles, Failed = state.Failed } : state;

    /// <summary>A state published by a run: dropped once the run ended, so a late update never brings back a card the grown-up cancelled.</summary>
    public static bool TryPublish(TRun run, ShelfAudioState state)
    {
        if (run.Ended)
        {
            return false;
        }

        run.State = state;
        run.Published = true;
        return true;
    }
}

/// <summary>
/// The wait for the connection to come back (Slice 556, from <c>ShelfAudioPacks.WaitForOnlineAsync</c>): a fresh signal for every wait, so an old "back online" never makes the next wait return at once;
/// the page tells it when the network changes (<see cref="NotifyOnline"/>), and the wait also looks again every <paramref name="retry"/>.
/// </summary>
public sealed class OnlineWaiter(Func<bool> isOnline, TimeSpan retry)
{
    private TaskCompletionSource? _waiting;

    /// <summary>The network changed to something online: ends the current pause, if any.</summary>
    public void NotifyOnline() => Volatile.Read(ref _waiting)?.TrySetResult();

    /// <summary>Returns at once when online; otherwise pauses until told online or the retry time passes, and asks again.</summary>
    public async Task WaitAsync(CancellationToken cancel)
    {
        while (!isOnline())
        {
            var back = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Volatile.Write(ref _waiting, back);
            using var pause = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            await Task.WhenAny(back.Task, Task.Delay(retry, pause.Token));
            pause.Cancel();
            cancel.ThrowIfCancellationRequested();
        }
    }
}

/// <summary>The "is this pack missing" rule of the shelf audio (Slice 556, from <c>ShelfAudioPacks.PackIsMissing</c>).</summary>
public static class ShelfPackMissing
{
    /// <summary>Missing: nothing installed, or (with a known listing naming the pack) an older version than the listed one.</summary>
    public static bool IsMissing(int? installedVersion, int? listedVersion) =>
        installedVersion is null || (listedVersion is { } listed && installedVersion < listed);
}
