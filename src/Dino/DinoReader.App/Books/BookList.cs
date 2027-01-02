using System.Diagnostics;
using DinoReader.Core;

namespace DinoReader.BookStorage;

/// <summary>What <see cref="BookList"/> tells its owner: a database that failed (counted by the owner as a store fallback), an old saved-list file that could not be used (same), and a line for the Debug log.</summary>
public sealed record BookListHooks(Action<Exception> DatabaseFailed, Action SavedFileUnusable, Action<string> Log);

/// <summary>Slice 789 part D1: what one read of the books API did to the list: which books changed, and whether the rows really reached the database (false: the whole list is held in memory only).</summary>
public sealed record ApplyResult(ListChange Change, bool Stored);

/// <summary>Slice 789 C2: the same books twice, each time with other fields: the shop's rows (<see cref="Items"/>: the cards, home rows and filters) and the words its search and author pages look in (<see cref="Texts"/>).</summary>
public sealed record ShopList(IReadOnlyList<StoreItem> Items, IReadOnlyList<StoreItem> Texts)
{
    /// <summary>No books.</summary>
    public static ShopList None { get; } = new([], []);
}

/// <summary>
/// Slice 789 C1 to C4: the one owner of the store's book list on the phone. The list lives in the database (<see cref="BookDatabase"/>). A screen that can wait asks it here for the columns it shows
/// (<see cref="ShopAsync"/>, <see cref="DetailsAsync"/>); a caller that cannot (<c>StoreClient.ListedItem</c>) is served from one small in-memory view that holds only what those callers use
/// (<see cref="BookDatabase.ReadKnown"/>). That view is replaced only with rows just read back from the database after a write, so the two cannot disagree. Nothing here queries or opens the database on
/// the caller's thread: <see cref="Items"/> never waits, and every read runs on the thread pool.
/// A database that is broken, locked or full never stops the app: the list read from the server (or the old saved file) is then held in memory only (<see cref="SourceKind.Held"/>), the failure is reported to
/// the owner once, and the next read from the server tries the database again. Pure .NET: the file paths and reports come in, so the tests run it on real files.
/// </summary>
public sealed class BookList
{
    private static readonly Snapshot Empty = new([], new Dictionary<string, StoreItem>(StringComparer.OrdinalIgnoreCase), SourceKind.Database);
    private static readonly BookListState NoServerTime = new(DateTimeOffset.UnixEpoch, []); // /api/stories gives no time and no language choice

    private readonly BookDatabase _database;
    private readonly string _oldListingPath;
    private readonly string _oldShelfPath;
    private readonly BookListHooks _hooks;
    private readonly object _gate = new();
    private readonly SemaphoreSlim _writes = new(1, 1);
    private volatile Snapshot? _current;
    private volatile IReadOnlyList<string>? _readLanguages; // the languages the list in view was asked for; null when not known
    private Task<Snapshot>? _loading;

    /// <param name="database">The database; never opened on the caller's thread.</param>
    /// <param name="oldListingPath">The saved list file of the apps before this one (<c>store-listing.json</c>), read once into the database and deleted.</param>
    /// <param name="oldShelfPath">The shelf index file of 1.152.x (<c>store-shelf.json</c>), deleted.</param>
    public BookList(BookDatabase database, string oldListingPath, string oldShelfPath, BookListHooks hooks)
    {
        _database = database;
        _oldListingPath = oldListingPath;
        _oldShelfPath = oldShelfPath;
        _hooks = hooks;
    }

    /// <summary>Where the rows in view came from.</summary>
    public enum SourceKind
    {
        /// <summary>Read from the database.</summary>
        Database,

        /// <summary>Held whole from a read of the server or from the old saved file because the database could not be used (or, in the Debug test store, a fixture): never saved.</summary>
        Held,
    }

    /// <summary>Raised after an answer of the server changed the list, with the books it changed; never for an answer that says the same. On a thread-pool thread.</summary>
    public event Action<ListChange>? Changed;

    /// <summary>The first load has ended, well or by a failure, so a synchronous ask knows all there is to know for now.</summary>
    public bool IsSettled => _current is not null;

    /// <summary>The books in the list's order, with the fields of <see cref="BookDatabase.ReadKnown"/>; empty until the first load ends. Never waits and never touches the database.</summary>
    public IReadOnlyList<StoreItem> Items => (_current ?? Empty).Items;

    /// <summary>The books by id, letter case ignored; empty until the first load ends.</summary>
    public IReadOnlyDictionary<string, StoreItem> ById => (_current ?? Empty).ById;

    /// <summary>The book's entry, or null.</summary>
    public StoreItem? Find(string id) => ById.GetValueOrDefault(id);

    /// <summary>
    /// Slice 832 B2: whether the list in view was read for this language (the server gives a book's sound only for the languages asked for). Unknown (an old file, a list of /api/stories, the Debug test store's fixture)
    /// counts as read, as before. Never touches the database: the languages are kept in memory when the list loads and after each read.
    /// </summary>
    public bool ReadFor(string languageKey) => _readLanguages is not { } languages || languages.Contains(languageKey, StringComparer.Ordinal);

    /// <summary>Starts the load in the background when nothing is loaded or loading yet; never waits.</summary>
    public void Start() => _ = Begin();

    /// <summary><see cref="Items"/> once the first load has ended: the old file moved into the database first when one is there, so a screen that asks during the move waits for it instead of seeing an empty list.</summary>
    public async Task<IReadOnlyList<StoreItem>> GetAsync() => (await InViewAsync().ConfigureAwait(false)).Items;

    /// <summary>Slice 789 C2: the shop's rows and the texts its search looks in, each only with the columns it shows, in the list's own order.</summary>
    public Task<ShopList> ShopAsync() => ReadAsync(ReadShop, view => new ShopList(view.Items, view.Items));

    private ShopList ReadShop()
    {
        (IReadOnlyList<BookRow> rows, IReadOnlyList<BookRow> texts) = _database.ReadShop();
        return new ShopList(ItemsOf(rows), ItemsOf(texts));
    }

    /// <summary>Slice 789 C2: what a book's page shows beyond its card (<see cref="BookItemMap.WithDetails"/>), or null when the list has no such book.</summary>
    public Task<StoreItem?> DetailsAsync(string id) => ReadAsync(
        () => _database.ReadDetails(id) is { } row ? BookItemMap.ToItem(row) : null,
        view => view.Source == SourceKind.Held ? view.ById.GetValueOrDefault(id) : null);

    // One screen's query on the thread pool. A list held in memory is not in the database, so it answers from there, and so does a query that failed.
    private async Task<T> ReadAsync<T>(Func<T> query, Func<Snapshot, T> fromView)
    {
        Snapshot view = await InViewAsync().ConfigureAwait(false);
        return view.Source == SourceKind.Held ? fromView(view) : await Task.Run(() => QueryOr(query, () => fromView(view))).ConfigureAwait(false);
    }

    private T QueryOr<T>(Func<T> query, Func<T> otherwise)
    {
        try
        {
            return query();
        }
        catch (Exception ex)
        {
            // no-fallback: the owner's DatabaseFailed hook reports it; the screen draws what the view in memory knows, and the next ask queries again
            _hooks.DatabaseFailed(ex);
            return otherwise();
        }
    }

    private async Task<Snapshot> InViewAsync()
    {
        Snapshot loaded = await Begin().ConfigureAwait(false);
        return _current ?? loaded;
    }

    /// <summary>The Debug test store's fixture list: shown, never written to the database (the family's rows are never a fixture's).</summary>
    public void Hold(IReadOnlyList<StoreItem> items)
    {
        _readLanguages = null; // a fixture counts as read for every language
        _current = Of(items, SourceKind.Held);
    }

    /// <summary>
    /// Puts what a list read from the server changes in the database in one transaction and replaces the view with what the database then holds. An empty list or one over the cap
    /// (<see cref="KnownListing.IsSavable(int, int)"/>) leaves the old list as it is, and a list that says the same writes nothing: both are <see cref="ListChange.None"/>. A book missing from the new list leaves the
    /// database. Returns which books changed, and tells the screens (<see cref="Changed"/>).
    /// </summary>
    public async Task<ListChange> ReplaceAsync(IReadOnlyList<StoreItem> items, int textLength)
    {
        await Begin().ConfigureAwait(false); // the old list is in view (and the old file moved) before any answer is judged, so a refused answer leaves it there
        if (!KnownListing.IsSavable(items.Count, textLength))
        {
            return ListChange.None;
        }

        ListChange change = await InTurnAsync(Dedupe(items)).ConfigureAwait(false);
        _readLanguages = null; // the list of /api/stories holds every language's sound
        if (!change.IsEmpty)
        {
            Changed?.Invoke(change);
        }

        return change;
    }

    /// <summary>
    /// Slice 789 part D1: puts one read of the books API in the database in one transaction (the changed books, the removed ones, the places and the state) and replaces the view with what the database then
    /// holds. An exception of the database is thrown to the caller, who counts the read as failed; the old list stays. Returns which books changed, and tells the screens (<see cref="Changed"/>).
    /// </summary>
    public async Task<ApplyResult> ApplyAsync(BookListWrite write)
    {
        await Begin().ConfigureAwait(false); // the old file is moved first, so the read's rows replace the moved ones
        await _writes.WaitAsync().ConfigureAwait(false);
        try
        {
            (ListChange change, bool stored) = await Task.Run(() => WriteReadOrHold(write)).ConfigureAwait(false);
            if (!change.IsEmpty)
            {
                Changed?.Invoke(change);
            }

            return new ApplyResult(change, stored);
        }
        finally
        {
            _writes.Release();
        }
    }

    // A whole read whose database failed is held in memory only (the shop still works, as for the list of /api/stories before); a changes-only read cannot be held, so it fails and the next read tries again.
    // A list held in memory carries the marks of copies the phone holds (part D4) on its items, so no installed file looks behind; the step stays due (Stored is false) until a read reaches the database.
    private (ListChange Change, bool Stored) WriteReadOrHold(BookListWrite write)
    {
        try
        {
            ListChange written = WriteRead(write);
            _readLanguages = LanguagesOfWrite(write);
            return (written, true);
        }
        catch (Exception ex) when (write.ReplaceAll)
        {
            // no-fallback: the owner's DatabaseFailed hook reports it; the whole list the server gave is held in memory and the next read from the server tries the database again
            _hooks.DatabaseFailed(ex);
            IReadOnlyList<StoreItem> before = (_current ?? Empty).Items;
            IReadOnlyList<StoreItem> items = BookListPlan.WithMarks([.. write.Books.Select(BookItemMap.ToItem)], write.Marks ?? []);
            _readLanguages = LanguagesOfWrite(write);
            _current = Of(items, SourceKind.Held);
            _hooks.Log($"[StoreList] source=live held books={items.Count}");
            return (BookItemMap.DiffItems(before, items), false);
        }
    }

    // A read of the books API carries the languages it asked for; a write with no state (or the moved old file's) keeps what was known.
    private IReadOnlyList<string>? LanguagesOfWrite(BookListWrite write) =>
        write.State is { } state && state.AsOf != DateTimeOffset.UnixEpoch ? BookListPlan.LanguagesOf(state) : _readLanguages;

    // The marks of the copies the phone holds (part D4) are part of the write's one transaction, so no screen or updater ever sees a book with a date and no mark.
    private ListChange WriteRead(BookListWrite write)
    {
        var clock = Stopwatch.StartNew();
        IReadOnlyList<BookRow> before = _database.ReadAll();
        if (!_database.Write(write))
        {
            throw new IOException("The books read was not written.");
        }

        IReadOnlyList<BookRow> after = _database.ReadAll();
        ListChange change = BookItemMap.Diff(before, after);
        _current = FromRows(_database.ReadKnown());
        _hooks.Log($"[BookDatabase] read write rows={write.Books.Count} changed={change.ChangedIds.Count} removed={change.RemovedIds.Count} ms={clock.ElapsedMilliseconds}");
        return change;
    }

    private async Task<ListChange> InTurnAsync(IReadOnlyList<StoreItem> items)
    {
        await _writes.WaitAsync().ConfigureAwait(false);
        try
        {
            return await Task.Run(() => StoreOrHold(items)).ConfigureAwait(false);
        }
        finally
        {
            _writes.Release();
        }
    }

    private Task<Snapshot> Begin()
    {
        lock (_gate)
        {
            if (_current is { } known)
            {
                return Task.FromResult(known);
            }

            return _loading ??= Task.Run(LoadOnce);
        }
    }

    private Snapshot LoadOnce()
    {
        var clock = Stopwatch.StartNew();
        try
        {
            _database.Count(); // the first open: makes the file and the tables
            long openMs = clock.ElapsedMilliseconds;
            bool moved = MoveOldFiles();
            IReadOnlyList<BookRow> rows = _database.ReadKnown();
            long readMs = clock.ElapsedMilliseconds - openMs;
            _hooks.Log($"[BookDatabase] first open ms={openMs} first read ms={readMs} books={rows.Count}");
            _hooks.Log($"[StoreList] source={(moved ? "moved file" : "database")} books={rows.Count}");
            BookListState? state = _database.ReadState();
            return Keep(FromRows(rows), state is { } s && s.AsOf != DateTimeOffset.UnixEpoch ? BookListPlan.LanguagesOf(s) : null);
        }
        catch (Exception ex)
        {
            // no-fallback: the owner's DatabaseFailed hook reports it, once: the old saved file (left where it is) or an empty list is held, no ask loads again, and the next list read from the server tries the database
            _hooks.DatabaseFailed(ex);
            IReadOnlyList<StoreItem> old = OldListingOrNone();
            _hooks.Log($"[StoreList] source=held file books={old.Count}");
            return Keep(Of(old, SourceKind.Held));
        }
    }

    private IReadOnlyList<StoreItem> OldListingOrNone()
    {
        try
        {
            return File.Exists(_oldListingPath) && ReadOldListing() is { } saved ? [.. saved.Values] : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // no-fallback: the failed load is already counted; with no readable file there is no list, as on a first launch
            Debug.WriteLine($"Dino Reader could not read the old saved list: {ex.Message}");
            return [];
        }
    }

    private Snapshot Keep(Snapshot read, IReadOnlyList<string>? readLanguages = null)
    {
        lock (_gate)
        {
            if (_current is null)
            {
                _readLanguages = readLanguages;
                _current = read;
            }

            return _current; // a list the server gave (or a fixture) while this read ran is newer than what this read saw
        }
    }

    // What changed is said against what the screens had: the database's rows, or the list that was held in memory.
    private ListChange StoreOrHold(IReadOnlyList<StoreItem> items)
    {
        Snapshot before = _current ?? Empty;
        try
        {
            ListChange change = Store([.. items.Select(BookItemMap.ToRow)], viewIsOld: before.Source == SourceKind.Held);
            return before.Source == SourceKind.Held ? BookItemMap.DiffItems(before.Items, items) : change;
        }
        catch (Exception ex)
        {
            // no-fallback: the owner's DatabaseFailed hook reports it; the shop works from the list the server just gave, and the next read from the server tries the database again
            _hooks.DatabaseFailed(ex);
            _current = Of(items, SourceKind.Held);
            _hooks.Log($"[StoreList] source=live held books={items.Count}");
            return BookItemMap.DiffItems(before.Items, items);
        }
    }

    // An answer that says the same as the database writes nothing and leaves the view as it is (unless the view was held in memory: the database can be used again, so its rows take over).
    private ListChange Store(IReadOnlyList<BookRow> incoming, bool viewIsOld)
    {
        IReadOnlyList<BookRow> held = _database.ReadAll();
        ListChange change = BookItemMap.Diff(held, incoming);
        if (!change.IsEmpty)
        {
            WriteChanges(held, incoming, change);
        }

        if (!change.IsEmpty || viewIsOld)
        {
            _current = ReadBack(incoming);
        }

        _hooks.Log($"[StoreList] source=live books={incoming.Count} same={change.IsEmpty}");
        return change.IsEmpty ? ListChange.None : change;
    }

    private void WriteChanges(IReadOnlyList<BookRow> held, IReadOnlyList<BookRow> incoming, ListChange change)
    {
        var clock = Stopwatch.StartNew();
        BookListWrite write = held.Count == 0 ? new BookListWrite(incoming, [], NoServerTime, ReplaceAll: true) : BookItemMap.ChangesOnly(held, incoming, change);
        if (!_database.Write(write))
        {
            throw new InvalidOperationException("The book list was not written.");
        }

        _hooks.Log($"[BookDatabase] write rows={write.Books.Count} changed={change.ChangedIds.Count} removed={change.RemovedIds.Count} ms={clock.ElapsedMilliseconds}");
    }

    private Snapshot ReadBack(IReadOnlyList<BookRow> incoming)
    {
        IReadOnlyList<BookRow> back = _database.ReadKnown();
        return back.Select(r => r.Id).SequenceEqual(incoming.Select(r => r.Id), StringComparer.Ordinal)
            ? FromRows(back)
            : throw new InvalidOperationException($"The book list read back {back.Count} books that are not the {incoming.Count} written.");
    }

    // The same id twice keeps the later entry in the earlier one's place, as the saved list always did.
    private static IReadOnlyList<StoreItem> Dedupe(IReadOnlyList<StoreItem> items) => [.. SavedListIndex(items).Values];

    private static Dictionary<string, StoreItem> SavedListIndex(IEnumerable<StoreItem> items)
    {
        var index = new Dictionary<string, StoreItem>(StringComparer.OrdinalIgnoreCase);
        foreach (StoreItem item in items)
        {
            index[item.Id] = item;
        }

        return index;
    }

    private static Snapshot FromRows(IReadOnlyList<BookRow> rows) => Of(ItemsOf(rows), SourceKind.Database);

    private static IReadOnlyList<StoreItem> ItemsOf(IReadOnlyList<BookRow> rows) => [.. rows.Select(BookItemMap.ToItem)];

    private static Snapshot Of(IReadOnlyList<StoreItem> items, SourceKind source) => new(items, SavedListIndex(items), source);

    // Once, before the first read: the list file of the last app is read into the database unless the database already holds a list, then it and the shelf index file are deleted.
    private bool MoveOldFiles()
    {
        bool moved = File.Exists(_oldListingPath) && MoveListing();
        DeleteOld(_oldShelfPath);
        return moved;
    }

    // Safe order: write in one transaction, check it, only then delete the file. A crash between the two repeats harmlessly: the next start finds a list in the database and only deletes.
    private bool MoveListing()
    {
        bool moved = false;
        if (_database.Count() == 0)
        {
            IReadOnlyDictionary<string, StoreItem>? saved = ReadOldListing();
            if (saved is null)
            {
                _hooks.SavedFileUnusable(); // an unreadable old file is deleted and counted, as it always was
            }
            else if (saved.Count > 0)
            {
                WriteMoved(Dedupe([.. saved.Values]));
                moved = true;
            }
        }

        DeleteOld(_oldListingPath);
        return moved;
    }

    private IReadOnlyDictionary<string, StoreItem>? ReadOldListing() =>
        new FileInfo(_oldListingPath).Length > KnownListing.MaxListBytes ? null : KnownListing.ParseSaved(File.ReadAllText(_oldListingPath));

    private void WriteMoved(IReadOnlyList<StoreItem> items)
    {
        List<BookRow> rows = [.. items.Select(BookItemMap.ToRow)];
        if (!_database.Write(new BookListWrite(rows, [], NoServerTime, ReplaceAll: true)) || _database.Count() != rows.Count)
        {
            throw new InvalidOperationException("The old saved list was not written into the database.");
        }
    }

    private static void DeleteOld(string path)
    {
        try
        {
            File.Delete(path); // no error when the file is not there
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // no-fallback: a few kilobytes stay on the phone and nothing reads them; the next start tries again, and the database already holds the list
            Debug.WriteLine($"Dino Reader could not delete an old list file: {ex.Message}");
        }
    }

    private sealed record Snapshot(IReadOnlyList<StoreItem> Items, IReadOnlyDictionary<string, StoreItem> ById, SourceKind Source);
}
