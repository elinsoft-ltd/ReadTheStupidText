using System.Diagnostics;
using DinoReader.Core;

namespace DinoReader.BookStorage;

/// <summary>What one read of the list was, for its one <c>book_list_sync</c> count: which read, how it ended, how many books it received and the whole seconds it took.</summary>
public sealed record BookListSyncReport(bool First, string Result, int Books, int Seconds);

/// <summary>
/// Part D4, the one-time step after an app update. <see cref="IsDone"/> says it ran; <see cref="HeldAsync"/> gives what the phone holds of each book from before the books API; <see cref="ReadOldListAsync"/>
/// reads <c>/api/stories</c> (the only read of it, once per phone); <see cref="Finish"/> says it is done. A phone that holds no book needs nothing from the old list and never calls it.
/// </summary>
public sealed record LegacyStep(Func<bool> IsDone, Func<Task<IReadOnlyList<LegacyHeld>>> HeldAsync, Func<CancellationToken, Task<IReadOnlyList<StoreItem>>> ReadOldListAsync, Action Finish);

/// <summary>
/// Slice 789 part D1: the one read of the book list from the books API. One read runs at a time and every caller that asks meanwhile gets that one's result (the read has its own token: a caller that stops
/// waiting never stops the others). The first read asks for every page (the rest in parallel once the first page has told the total); a later one asks for the changes since the first page's <c>asOf</c> of
/// the last read minus five minutes. The phone's own clock is used nowhere here. A read is one transaction: an empty, unreadable or half answer never replaces a good list. When the number received is not
/// the number the first page counted, the whole list is read again once and the read is counted as <c>count_differs</c>. Pure .NET: the network comes in as a delegate, so Linux tests it on real SQLite.
/// </summary>
public sealed class BookListSync
{
    private const int ParallelPages = 4;

    private readonly BookDatabase _database;
    private readonly BookList _list;
    private readonly Func<string, CancellationToken, Task<string>> _fetch;
    private readonly Func<IReadOnlyList<string>> _languages;
    private readonly int _schema;
    private readonly Action<BookListSyncReport> _report;
    private readonly LegacyStep? _legacy;
    private readonly Func<Task<IReadOnlyList<LegacyHeld>>>? _copies;
    private readonly object _gate = new();
    private Task<ListChange>? _running;

    /// <param name="fetch">Gets the text of one address of the books API (<c>/api/books?...</c>) or throws; it carries the 45 second limit and the label.</param>
    /// <param name="languages">The family's languages now (the app language and the story languages), never empty.</param>
    /// <param name="schema">The reader schema of this app (<see cref="ReaderSchema.Version"/>), sent with every list address.</param>
    /// <param name="copies">The numbers the phone recorded for the copies it holds (the version bridge, <see cref="BookListPlan.Compose"/>); none: no copy is known.</param>
    public BookListSync(BookDatabase database, BookList list, Func<string, CancellationToken, Task<string>> fetch, Func<IReadOnlyList<string>> languages, int schema, Action<BookListSyncReport> report, LegacyStep? legacy = null, Func<Task<IReadOnlyList<LegacyHeld>>>? copies = null)
    {
        _copies = copies;
        _database = database;
        _list = list;
        _fetch = fetch;
        _languages = languages;
        _schema = schema;
        _report = report;
        _legacy = legacy;
    }

    /// <summary>Reads the list now, or joins the read that runs. Throws what the read threw (a network failure, a body that is no list, a database that failed); a <paramref name="cancel"/> stops only this caller's wait.</summary>
    public Task<ListChange> ReadAsync(CancellationToken cancel) => Join().WaitAsync(cancel);

    private Task<ListChange> Join()
    {
        lock (_gate)
        {
            if (_running is { IsCompleted: false } running)
            {
                return running;
            }

            return _running = Task.Run(RunOnceAsync);
        }
    }

    private async Task<ListChange> RunOnceAsync()
    {
        var clock = Stopwatch.StartNew();
        bool first = true;
        int books = 0;
        string result = BookListSyncUsage.Failed;
        try
        {
            first = BookListPlan.AskFor(_database.ReadState(), _languages(), _schema).First; // a failed read is still counted as the kind it was
            (ListChange change, ReadFacts facts) = await ReadWithCheckAsync().ConfigureAwait(false);
            (first, books, result) = (facts.First, facts.Books, facts.CountDiffered ? BookListSyncUsage.CountDiffers : BookListSyncUsage.Ok);
            return change;
        }
        finally
        {
            _report(new BookListSyncReport(first, result, books, (int)clock.Elapsed.TotalSeconds));
        }
    }

    private sealed record ReadFacts(bool First, int Books, bool CountDiffered);

    private async Task<(ListChange, ReadFacts)> ReadWithCheckAsync()
    {
        IReadOnlyList<string> languages = _languages();
        BookListState? state = _database.ReadState();
        ListAsk ask = BookListPlan.AskFor(state, languages, _schema);
        (BookListWrite? write, int received, bool matched) = await ReadPagesAsync(ask, languages, state).ConfigureAwait(false);
        bool differed = false;
        if (!matched)
        {
            differed = true; // the whole list again, once: the same check, and a second mismatch fails the read
            ask = new ListAsk(true, null);
            (write, received, matched) = await ReadPagesAsync(ask, languages, state).ConfigureAwait(false);
            if (!matched)
            {
                throw new InvalidDataException("The books read does not hold the number of books the server counted.");
            }
        }

        IReadOnlyList<LegacyMark>? marks = await LegacyMarksAsync().ConfigureAwait(false); // before anything is written: when the old list cannot be read, the read fails and the old list stays
        BookListWrite complete = marks is null ? write! : write! with { Marks = marks }; // the marks go in the same transaction as the rows
        ApplyResult applied = await _list.ApplyAsync(complete).ConfigureAwait(false);
        if (marks is not null && applied.Stored)
        {
            _legacy!.Finish(); // only when the rows and the marks are in the database: a list held in memory has neither, and the step is due again at the next read
        }

        return (applied.Change, new ReadFacts(ask.First, received, differed));
    }

    // Every page of one read. The count is of the entries (books and removed ones): the first page's total counts the same in a whole read and in a changes read.
    private async Task<(BookListWrite? Write, int Received, bool Matched)> ReadPagesAsync(ListAsk ask, IReadOnlyList<string> languages, BookListState? state)
    {
        using var stop = new CancellationTokenSource();
        BooksPage first = await PageAsync(BookListPlan.PageAddress(ask, languages, _schema, 0), stop.Token).ConfigureAwait(false);
        List<BooksPage> pages = [first];
        IReadOnlyList<int> skips = BookListPlan.LaterSkips(first.Total);
        foreach (int[] batch in skips.Chunk(ParallelPages))
        {
            BooksPage[] got = await Task.WhenAll(batch.Select(skip => PageAsync(BookListPlan.PageAddress(ask, languages, _schema, skip), stop.Token))).ConfigureAwait(false);
            pages.AddRange(got);
        }

        int received = pages.Sum(p => p.Entries.Count);
        bool matched = BookListPlan.CountMatches(first.Total, received);
        IReadOnlyList<BookRow> held = _database.ReadAll();
        if (matched && ask.First && received == 0 && held.Count > 0)
        {
            throw new InvalidDataException("The books read is empty; the list the phone holds stays.");
        }

        IReadOnlyList<LegacyHeld> copies = matched && _copies is not null ? await _copies().ConfigureAwait(false) : [];
        return (matched ? BookListPlan.Compose(ask, pages, held, state, languages, _schema, copies) : null, received, matched);
    }

    private async Task<BooksPage> PageAsync(string address, CancellationToken cancel) =>
        BooksApiReader.ParsePage(await _fetch(address, cancel).ConfigureAwait(false), _schema);

    // Part D4: once per phone, in the read that gives the books their dates. The marks are worked out BEFORE the rows are written: when the old list cannot be read, the whole read fails and the list the phone holds
    // (whose versions match what is installed) stays in view, so nothing downloads because of a missing date; the next read tries again. A phone that holds no book has nothing to protect and never asks.
    // null: the step is not due; an empty list: due, and nothing to mark.
    private async Task<IReadOnlyList<LegacyMark>?> LegacyMarksAsync()
    {
        if (_legacy is null || _legacy.IsDone())
        {
            return null;
        }

        IReadOnlyList<LegacyHeld> held = await _legacy.HeldAsync().ConfigureAwait(false);
        if (held.Count == 0)
        {
            return [];
        }

        IReadOnlyList<StoreItem> old = await _legacy.ReadOldListAsync(CancellationToken.None).ConfigureAwait(false);
        return BookListPlan.LegacyMarks(old, held);
    }
}

/// <summary>The two halves of the <c>book_list_sync</c> detail that the pure sync names (the same words as <c>UsageDetail</c>, which the App project links to).</summary>
internal static class BookListSyncUsage
{
    public const string Ok = "ok";
    public const string Failed = "failed";
    public const string CountDiffers = "count_differs";
}
