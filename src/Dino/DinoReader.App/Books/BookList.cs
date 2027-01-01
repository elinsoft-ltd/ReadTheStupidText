using System.Diagnostics;
using DinoReader.Core;

namespace DinoReader.BookStorage;

/// <summary>What <see cref="BookList"/> tells its owner: a database that failed (counted by the owner as a store fallback), an old saved-list file that could not be used (same), and a line for the Debug log.</summary>
public sealed record BookListHooks(Action<Exception> DatabaseFailed, Action SavedFileUnusable, Action<string> Log);

/// <summary>
/// Slice 789 C1 to C4: the one owner of the store's book list on the phone. The list lives in the database (<see cref="BookDatabase"/>); this class reads it off the caller's thread, holds the rows it read
/// as the one in-memory view that every synchronous ask (<c>StoreClient.ListedItem</c>) is served from, and replaces that view only with rows it has just read back from the database after a write, so the two
/// cannot disagree. No caller queries or opens the database on the UI thread: <see cref="Current"/> never waits, and the loading happens in <see cref="GetAsync"/> on the thread pool, once.
/// A database that is broken, locked or full never stops the app: the list read from the server is then held in memory only (<see cref="SourceKind.Held"/>), the failure is reported to the owner, and the
/// next read from the server tries the database again. Pure .NET: the file paths and reports come in, so the tests run it on real files.
/// </summary>
public sealed class BookList
{
    private static readonly Snapshot Empty = new([], new Dictionary<string, StoreItem>(StringComparer.OrdinalIgnoreCase), SourceKind.Database);

    private readonly BookDatabase _database;
    private readonly string _oldListingPath;
    private readonly string _oldShelfPath;
    private readonly BookListHooks _hooks;
    private readonly object _gate = new();
    private readonly SemaphoreSlim _writes = new(1, 1);
    private volatile Snapshot? _current;
    private volatile bool _loadFailed;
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

        /// <summary>Held from a read of the server because the database could not be used (or, in the Debug test store, a fixture): never saved.</summary>
        Held,
    }

    /// <summary>The list in view is in memory.</summary>
    public bool IsLoaded => _current is not null;

    /// <summary>A load has ended, well or by a failure, so a synchronous ask knows all there is to know for now.</summary>
    public bool IsSettled => _current is not null || _loadFailed;

    /// <summary>The books in the list's order; empty until the first load ends. Never waits and never touches the database.</summary>
    public IReadOnlyList<StoreItem> Items => (_current ?? Empty).Items;

    /// <summary>The books by id, letter case ignored; empty until the first load ends.</summary>
    public IReadOnlyDictionary<string, StoreItem> ById => (_current ?? Empty).ById;

    /// <summary>The book's entry, or null.</summary>
    public StoreItem? Find(string id) => ById.GetValueOrDefault(id);

    /// <summary>Starts the load in the background when nothing is loaded or loading yet; never waits.</summary>
    public void Start() => _ = Begin();

    /// <summary>The list, read once: the old file moved into the database first when one is there, so a screen that asks during the move waits for it instead of seeing an empty list.</summary>
    public Task<IReadOnlyList<StoreItem>> GetAsync() => ItemsOf(Begin());

    private static async Task<IReadOnlyList<StoreItem>> ItemsOf(Task<Snapshot> loading) => (await loading).Items;

    /// <summary>The Debug test store's fixture list: shown, never written to the database (the family's rows are never a fixture's).</summary>
    public void Hold(IReadOnlyList<StoreItem> items) => _current = Of(items, SourceKind.Held);

    /// <summary>
    /// Puts a list read from the server in the database in one transaction and replaces the view with what the database then holds. An empty list or one over the cap (<see cref="KnownListing.IsSavable(int, int)"/>)
    /// leaves the old list as it is (<see cref="ListChange.None"/>). A book missing from the new list leaves the database. Returns which books changed, for the screens.
    /// </summary>
    public async Task<ListChange> ReplaceAsync(IReadOnlyList<StoreItem> items, int textLength)
    {
        await Begin().ConfigureAwait(false); // the old list is in view (and the old file moved) before any answer is judged, so a refused answer leaves it there
        if (!KnownListing.IsSavable(items.Count, textLength))
        {
            return ListChange.None;
        }

        await _writes.WaitAsync().ConfigureAwait(false);
        try
        {
            return await Task.Run(() => WriteAndReadBack(Dedupe(items))).ConfigureAwait(false);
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
            IReadOnlyList<BookRow> rows = _database.ReadAll();
            long readMs = clock.ElapsedMilliseconds - openMs;
            _hooks.Log($"[BookDatabase] first open ms={openMs} first read ms={readMs} books={rows.Count}");
            _hooks.Log($"[StoreList] source={(moved ? "moved file" : "database")} books={rows.Count}");
            return Keep(FromRows(rows));
        }
        catch (Exception ex)
        {
            // no-fallback: the owner's DatabaseFailed hook reports it; nothing is kept, the next ask loads again and the list read from the server is held in memory meanwhile
            lock (_gate)
            {
                _loadFailed = true;
                _loading = null;
            }

            _hooks.DatabaseFailed(ex);
            return _current ?? Empty;
        }
    }

    private Snapshot Keep(Snapshot read)
    {
        lock (_gate)
        {
            _current ??= read; // a list the server gave (or a fixture) while this read ran is newer than what this read saw
            return _current;
        }
    }

    private ListChange WriteAndReadBack(IReadOnlyList<StoreItem> items)
    {
        List<BookRow> incoming = [.. items.Select(BookItemMap.ToRow)];
        Snapshot before = _current ?? Empty;
        try
        {
            IReadOnlyList<BookRow> held = _database.ReadAll();
            ListChange change = BookItemMap.Diff(held, incoming);
            var clock = Stopwatch.StartNew();
            if (!_database.Write(new BookListWrite(incoming, [], new BookListState(DateTimeOffset.UnixEpoch, []), ReplaceAll: true)))
            {
                throw new InvalidOperationException("The book list was not written.");
            }

            IReadOnlyList<BookRow> back = _database.ReadAll();
            if (back.Count != incoming.Count)
            {
                throw new InvalidOperationException($"The book list read back {back.Count} books of {incoming.Count} written.");
            }

            _current = FromRows(back);
            _hooks.Log($"[BookDatabase] write rows={incoming.Count} changed={change.ChangedIds.Count} removed={change.RemovedIds.Count} ms={clock.ElapsedMilliseconds}");
            _hooks.Log($"[StoreList] source=live books={incoming.Count}");
            return change;
        }
        catch (Exception ex)
        {
            // no-fallback: the owner's DatabaseFailed hook reports it; the shop works from the list the server just gave, and the next read from the server tries the database again
            _hooks.DatabaseFailed(ex);
            _current = Of(items, SourceKind.Held);
            _hooks.Log($"[StoreList] source=live held books={items.Count}");
            return BookItemMap.Diff([.. before.Items.Select(BookItemMap.ToRow)], incoming);
        }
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

    private static Snapshot FromRows(IReadOnlyList<BookRow> rows) => Of([.. rows.Select(BookItemMap.ToItem)], SourceKind.Database);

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
        if (!_database.Write(new BookListWrite(rows, [], new BookListState(DateTimeOffset.UnixEpoch, []), ReplaceAll: true)) || _database.Count() != rows.Count)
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
