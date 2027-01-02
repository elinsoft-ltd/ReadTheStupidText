using System.Collections.Concurrent;
using DinoReader.Core;
using SQLite;

namespace DinoReader.BookStorage;

/// <summary>
/// Slice 789 A2, C1: the book list as tables in one SQLite file. It is a cache of what the server said, so a damaged file, or one made by another table layout (<see cref="LayoutNumber"/>,
/// kept in <c>PRAGMA user_version</c>), is deleted with its <c>-wal</c> and <c>-shm</c> files and made again, never a crash. Only "not a database" and "corrupt" answers delete the file;
/// a busy database or a full disk is a passing error and is thrown as it is. One write is one transaction, so a write that stops half way leaves the old list. The file is in WAL mode and
/// every call opens its own short connection, so readers keep working during a write. No MAUI type here: the caller gives the file path, so the tests run it on a real file.
/// All times are stored as UTC ticks; the shelf's order is date added, then id; the list's own order is <c>position</c>.
/// Two instances on one path share one state (lock, "ready" flag and a count of calls in flight), so neither can make the tables while the other checks them, and
/// <see cref="Reset"/> waits for every call of this process to end before it deletes the files (the Windows file lock a live connection holds).
/// </summary>
public sealed class BookDatabase
{
    /// <summary>Raised when the tables change: an older file is then deleted and made again. Slice 789 C1: layout 2 holds every field of today's list item.</summary>
    public const int LayoutNumber = 2;

    private const int BusySeconds = 5;
    private const string Wal = "-wal";
    private const string Shm = "-shm";

    /// <summary>The shelf's query: the columns it draws, in the shelf's order. Every filter query below reads through an index too.</summary>
    internal const string ShelfSql =
        "SELECT b.id AS Id, b.original_language AS OriginalLanguage, b.added_at AS AddedAtTicks, b.sale AS Sale, b.product_id AS ProductId, t.title AS Title " +
        "FROM book b LEFT JOIN book_text t ON t.book_id = b.id AND t.language = ? ORDER BY b.added_at, b.id";

    internal const string BySaleSql = "SELECT id FROM book WHERE sale = ? ORDER BY added_at, id";
    internal const string ByLanguageSql = "SELECT id FROM book WHERE original_language = ? ORDER BY added_at, id";
    internal const string ByAgeSql = "SELECT id FROM book WHERE age_min <= ? ORDER BY age_min, id";
    internal const string ByLinkSql = "SELECT book_id FROM book_link WHERE kind = ? AND value = ? ORDER BY book_id";
    internal const string FilesToFetchSql = "SELECT book_id FROM book_file WHERE kind = ? AND language = ? AND (phone_modified IS NULL OR server_modified <> phone_modified) ORDER BY book_id";

    // Slice 789 C2: what each reader's query names. Everything a query leaves out reads as not set (null, 0 or an empty list).
    private const string IdColumns = "id AS Id, original_language AS OriginalLanguage, title AS Title, package_schema AS PackageSchema, position AS Position";
    private const string SaleColumns = "version AS Version, sale AS Sale, product_id AS ProductId, price_group AS PriceGroup, price_product_id AS PriceProductId";
    private const string TitleColumns = "language AS Language, title AS Title";
    private const string FileColumns = "kind AS Kind, language AS Language, bytes AS Bytes, reader_format AS ReaderFormat, reader_compat AS ReaderCompat, version AS Version, url AS Url";

    /// <summary>Every column of every table: what a write compares the new list with.</summary>
    private static readonly Columns Every = new(
        $"{IdColumns}, {SaleColumns}, added_at AS AddedAtTicks, age_min AS AgeMin, age_max AS AgeMax, pages AS Pages, minutes AS Minutes, credits AS Credits, author AS Author, listed_bytes AS ListedBytes",
        $"{TitleColumns}, blurb AS Blurb, credits AS Credits, paperback AS Paperback", AnyKind, AuthorNames: true,
        $"{FileColumns}, server_modified AS ServerTicks, phone_modified AS PhoneTicks", AnyKind);

    /// <summary>What the callers that cannot wait ask of any listed book: what it costs and which product opens it, its titles, and the files a download or the sound check looks at.</summary>
    private static readonly Columns Known = new(
        $"{IdColumns}, {SaleColumns}, listed_bytes AS ListedBytes", TitleColumns, KindsOf(BookLinkKind.UnlockedBy), AuthorNames: false,
        FileColumns, KindsOf(BookFileKind.Cover, BookFileKind.Book, BookFileKind.BookHd, BookFileKind.BookQuick, BookFileKind.Sound));

    /// <summary>What the shop's cards, home rows and filters show or sort by; the three addresses are the cover, the Get button's file and the preview button's.</summary>
    private static readonly Columns ShopRows = new(
        $"{IdColumns}, {SaleColumns}, added_at AS AddedAtTicks, age_min AS AgeMin, age_max AS AgeMax, minutes AS Minutes, credits AS Credits, author AS Author",
        $"{TitleColumns}, credits AS Credits, paperback AS Paperback", AnyKind, AuthorNames: false,
        "kind AS Kind, language AS Language, url AS Url", KindsOf(BookFileKind.Cover, BookFileKind.Book, BookFileKind.Preview));

    /// <summary>What the search, the author picker and an author's page look in and sort by.</summary>
    private static readonly Columns ShopTexts = new(
        $"{IdColumns}, added_at AS AddedAtTicks, author AS Author", TitleColumns, KindsOf(BookLinkKind.Author, BookLinkKind.Tag), AuthorNames: true, null, null);

    /// <summary>What a book's page shows beyond its card: the pages, the description and the languages it can be heard in (the writers' names come with the search's texts).</summary>
    private static readonly Columns Details = new(
        "id AS Id, pages AS Pages", "language AS Language, blurb AS Blurb", null, AuthorNames: false, FileColumns, KindsOf(BookFileKind.Sound, BookFileKind.PreviewSound));

    private const string AnyKind = "";

    private static string KindsOf(params BookLinkKind[] kinds) => string.Join(',', kinds.Select(kind => (int)kind));

    private static string KindsOf(params BookFileKind[] kinds) => string.Join(',', kinds.Select(kind => (int)kind));

    private static readonly string[] Schema =
    [
        "CREATE TABLE book (id TEXT NOT NULL PRIMARY KEY, original_language TEXT NOT NULL, added_at INTEGER NOT NULL, sale INTEGER NOT NULL, product_id TEXT, price_group TEXT, price_product_id TEXT, age_min INTEGER, age_max INTEGER, pages INTEGER, minutes INTEGER, position INTEGER NOT NULL, title TEXT NOT NULL, credits TEXT, author TEXT, package_schema INTEGER NOT NULL, version INTEGER NOT NULL, listed_bytes INTEGER)",
        "CREATE INDEX ix_book_shelf ON book (added_at, id)",
        "CREATE INDEX ix_book_position ON book (position)",
        "CREATE INDEX ix_book_sale ON book (sale, added_at, id)",
        "CREATE INDEX ix_book_language ON book (original_language, added_at, id)",
        "CREATE INDEX ix_book_age ON book (age_min, id)",
        "CREATE TABLE book_text (book_id TEXT NOT NULL, language TEXT NOT NULL, title TEXT, blurb TEXT, credits TEXT, paperback TEXT, PRIMARY KEY (book_id, language))",
        "CREATE TABLE book_link (book_id TEXT NOT NULL, kind INTEGER NOT NULL, value TEXT NOT NULL, position INTEGER NOT NULL, PRIMARY KEY (book_id, kind, value))",
        "CREATE INDEX ix_book_link_filter ON book_link (kind, value, book_id)",
        "CREATE TABLE book_author_name (book_id TEXT NOT NULL, writer TEXT NOT NULL, language TEXT NOT NULL, name TEXT NOT NULL, PRIMARY KEY (book_id, writer, language))",
        "CREATE TABLE book_file (book_id TEXT NOT NULL, kind INTEGER NOT NULL, language TEXT NOT NULL, server_modified INTEGER NOT NULL, bytes INTEGER, reader_format INTEGER, reader_compat TEXT, version INTEGER, url TEXT, phone_modified INTEGER, PRIMARY KEY (book_id, kind, language))",
        "CREATE INDEX ix_book_file_fetch ON book_file (kind, language, book_id)",
        "CREATE TABLE list_state (id INTEGER NOT NULL PRIMARY KEY CHECK (id = 1), as_of INTEGER NOT NULL, languages TEXT NOT NULL)",
    ];

    private static readonly ConcurrentDictionary<string, PathState> States = new(StringComparer.Ordinal);

    private readonly string _path;
    private readonly PathState _state;

    /// <param name="path">The database file; the folder is made when it is missing.</param>
    public BookDatabase(string path)
    {
        _path = path;
        _state = States.GetOrAdd(System.IO.Path.GetFullPath(path), _ => new PathState());
    }

    /// <summary>Test seam: runs inside a write's transaction, after the rows are written and before the commit.</summary>
    internal Action? InsideWrite { get; set; }

    /// <summary>The file this database lives in.</summary>
    public string Path => _path;

    /// <summary>
    /// Puts the books in one transaction: the whole list replaced, or these books replaced and the removed ones dropped, and the state saved with them. A failure leaves the old list.
    /// Slice 789 C1: true when the rows were written; false when nothing was (a changes-only write into a list with no state: the caller then reads the whole list).
    /// </summary>
    public bool Write(BookListWrite write)
    {
        bool written = false;
        RunVoid(connection => connection.RunInTransaction(() => written = WriteRows(connection, write)));
        return written;
    }

    /// <summary>The shelf's rows in its order, each with its title in <paramref name="language"/> (null when the book has none in it).</summary>
    public IReadOnlyList<ShelfRow> ReadShelf(string language) =>
        Run(connection => connection.Query<ShelfEntity>(ShelfSql, language).Select(e => new ShelfRow(e.Id, e.OriginalLanguage, Time(e.AddedAtTicks), e.Sale, e.ProductId, e.Title)).ToList());

    /// <summary>The number of books held.</summary>
    public int Count() => Run(connection => connection.ExecuteScalar<int>("SELECT COUNT(*) FROM book"));

    /// <summary>The books' ids for one filter query (<see cref="BySaleSql"/> and its kin) with its arguments.</summary>
    internal IReadOnlyList<string> Ids(string sql, params object[] args) => Run(connection => connection.QueryScalars<string>(sql, args));

    /// <summary>One book with its texts, links and files, or null.</summary>
    public BookRow? ReadBook(string id) => InOneRead(connection => ReadRows(connection, Every, id).FirstOrDefault());

    /// <summary>Slice 789 C1: every book with all its rows, in the list's own order, in one transaction (one read of the file, so a write that comes meanwhile is not half seen). Only a write needs it; a screen has its own query below.</summary>
    public IReadOnlyList<BookRow> ReadAll() => InOneRead(connection => ReadRows(connection, Every));

    /// <summary>Slice 789 C2: every book with what the callers that cannot wait ask for (<c>StoreClient.ListedItem</c>), in the list's own order.</summary>
    public IReadOnlyList<BookRow> ReadKnown() => InOneRead(connection => ReadRows(connection, Known));

    /// <summary>Slice 789 C2: the shop's rows, and the texts its search and author pages look in, from one read of the file, so the two hold the same books.</summary>
    public (IReadOnlyList<BookRow> Rows, IReadOnlyList<BookRow> Texts) ReadShop() =>
        InOneRead<(IReadOnlyList<BookRow>, IReadOnlyList<BookRow>)>(connection => (ReadRows(connection, ShopRows), ReadRows(connection, ShopTexts)));

    /// <summary>Slice 789 C2: what a book's page shows beyond its card, or null when the list has no such book.</summary>
    public BookRow? ReadDetails(string id) => InOneRead(connection => ReadRows(connection, Details, id).FirstOrDefault());

    /// <summary>The state of the list, or null before the first write.</summary>
    public BookListState? ReadState() => Run(connection => connection.Query<StateEntity>("SELECT as_of AS AsOfTicks, languages AS Languages FROM list_state").FirstOrDefault() is { } s
        ? new BookListState(Time(s.AsOfTicks), s.Languages.Split(',', StringSplitOptions.RemoveEmptyEntries)) : null);

    /// <summary>Saves the server date of the copy the phone now holds of one file (its two dates are compared for different, never newer).</summary>
    public void MarkFileHeld(string bookId, BookFileKind kind, string language, DateTimeOffset serverModified) =>
        Run(connection => connection.Execute("UPDATE book_file SET phone_modified = ? WHERE book_id = ? AND kind = ? AND language = ?", serverModified.UtcTicks, bookId, (int)kind, language));

    /// <summary>
    /// Slice 789 part D4: marks the files the phone already holds, found by the one comparison with the old list, in one transaction: the date of the copy becomes the date the list gave, and the file keeps
    /// the version the phone holds (for the book file, the book's too), so nothing that is current is fetched again.
    /// </summary>
    public void MarkHeldAs(IReadOnlyList<LegacyMark> marks) =>
        RunVoid(connection => connection.RunInTransaction(() => ApplyMarks(connection, marks)));

    private static void ApplyMarks(SQLiteConnection connection, IReadOnlyList<LegacyMark> marks)
    {
        foreach (LegacyMark mark in marks)
        {
            connection.Execute("UPDATE book_file SET phone_modified = server_modified, version = ? WHERE book_id = ? AND kind = ? AND language = ?", mark.Version, mark.BookId, (int)mark.Kind, mark.Language);
            if (mark.Kind == BookFileKind.Book)
            {
                connection.Execute("UPDATE book SET version = ? WHERE id = ?", mark.Version, mark.BookId);
            }
        }
    }

    /// <summary>The query plan's text for <paramref name="sql"/>, one line per step (for the tests of the indexes).</summary>
    internal IReadOnlyList<string> Explain(string sql, params object[] args) =>
        Run(connection => connection.Query<PlanEntity>("EXPLAIN QUERY PLAN " + sql, args).Select(p => p.Detail).ToList());

    /// <summary>
    /// Deletes the file with its <c>-wal</c> and <c>-shm</c> files; the next call makes it again. Waits until every call of this process on the path has ended (so no live connection holds a file open).
    /// Slice 789 C1: true when all three are gone; a file the system would not delete (another process holds it) stays, is not thrown, and the next call meets it again.
    /// </summary>
    public bool Reset()
    {
        _state.Users.EnterWriteLock();
        try
        {
            lock (_state.Gate)
            {
                bool gone = TryDeleteFiles();
                _state.Ready = false;
                return gone;
            }
        }
        finally
        {
            _state.Users.ExitWriteLock();
        }
    }

    private T Run<T>(Func<SQLiteConnection, T> work)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                return RunOnce(work);
            }
            catch (SQLiteException ex) when (attempt == 0 && IsDamage(ex))
            {
                // no-fallback: the list is a cache; a damaged file is deleted and made again, and the caller then reads an empty list that the next server read fills
                Reset();
            }
        }
    }

    // The read lock is held only while one call runs, and released before a damage retry calls Reset (which takes the write lock).
    private T RunOnce<T>(Func<SQLiteConnection, T> work)
    {
        _state.Users.EnterReadLock();
        try
        {
            EnsureReady();
            using SQLiteConnection connection = Open();
            return work(connection);
        }
        finally
        {
            _state.Users.ExitReadLock();
        }
    }

    private T InOneRead<T>(Func<SQLiteConnection, T> read) => Run(connection =>
    {
        T result = default!;
        connection.RunInTransaction(() => result = read(connection));
        return result;
    });

    private void RunVoid(Action<SQLiteConnection> work) => Run<int>(connection =>
    {
        work(connection);
        return 0;
    });

    private void EnsureReady()
    {
        lock (_state.Gate)
        {
            if (_state.Ready)
            {
                return;
            }

            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(_path))!);
            if (!PrepareFile())
            {
                if (!TryDeleteFiles() || !PrepareFile())
                {
                    throw new IOException("The book database could not be made again: its file is held by another process.");
                }
            }

            _state.Ready = true;
        }
    }

    /// <summary>Makes the tables when the file is empty; true when the file is usable as it is, false when it holds another layout (and must go).</summary>
    private bool PrepareFile()
    {
        try
        {
            using SQLiteConnection connection = Open();
            int tables = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM sqlite_master");
            int layout = connection.ExecuteScalar<int>("PRAGMA user_version");
            if (tables > 0)
            {
                return layout == LayoutNumber;
            }

            connection.RunInTransaction(() =>
            {
                Schema.ToList().ForEach(statement => connection.Execute(statement));
                connection.Execute($"PRAGMA user_version = {LayoutNumber}");
            });
            return true;
        }
        catch (SQLiteException ex) when (IsDamage(ex))
        {
            // no-fallback: a file that is not a database is a broken cache; the caller deletes it and makes it again
            return false;
        }
    }

    private SQLiteConnection Open()
    {
        var connection = new SQLiteConnection(_path, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex, storeDateTimeAsTicks: true)
        {
            BusyTimeout = TimeSpan.FromSeconds(BusySeconds),
        };
        try
        {
            connection.ExecuteScalar<string>("PRAGMA journal_mode = WAL");
        }
        catch
        {
            // no-fallback: the handle is closed before the error goes on, so a damaged file can be deleted on Windows too
            connection.Dispose();
            throw;
        }

        return connection;
    }

    private static bool IsDamage(SQLiteException ex) => ex.Result is SQLite3.Result.NonDBFile or SQLite3.Result.Corrupt;

    private bool TryDeleteFiles()
    {
        bool allGone = true;
        foreach (string file in new[] { _path, _path + Wal, _path + Shm })
        {
            try
            {
                File.Delete(file); // no error when the file is not there
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // no-fallback: another process holds the file (Windows); the caller is told by the false and the next call meets the file again
                allGone = false;
            }
        }

        return allGone;
    }

    private bool WriteRows(SQLiteConnection connection, BookListWrite write)
    {
        // A changes-only write into a list with no saved state (a file that was just made again) would leave a few books and a new asOf: write nothing and say so (false), the next read is a whole one.
        if (!write.ReplaceAll && connection.ExecuteScalar<int>("SELECT COUNT(*) FROM list_state") == 0)
        {
            return false;
        }

        Dictionary<(string BookId, int Kind, string Language), long> held = HeldDates(connection);
        if (write.ReplaceAll)
        {
            foreach (string table in new[] { "book_file", "book_link", "book_text", "book_author_name", "book" })
            {
                connection.Execute($"DELETE FROM {table}");
            }
        }

        write.RemovedIds.ToList().ForEach(id => DeleteBook(connection, id));
        foreach (BookRow book in write.Books)
        {
            DeleteBook(connection, book.Id);
            InsertBook(connection, book, held);
        }

        foreach (BookPlace moved in write.Moved ?? [])
        {
            connection.Execute("UPDATE book SET position = ? WHERE id = ?", moved.Position, moved.Id);
        }

        ApplyMarks(connection, write.Marks ?? []); // part D4: in the same transaction as the rows, so a book never has a date and no mark

        if (write.State is { } state)
        {
            connection.Execute("INSERT OR REPLACE INTO list_state (id, as_of, languages) VALUES (1, ?, ?)", state.AsOf.UtcTicks, string.Join(',', state.Languages));
        }

        InsideWrite?.Invoke();
        return true;
    }

    private static void DeleteBook(SQLiteConnection connection, string id)
    {
        foreach (string table in new[] { "book_file", "book_link", "book_text", "book_author_name" })
        {
            connection.Execute($"DELETE FROM {table} WHERE book_id = ?", id);
        }

        connection.Execute("DELETE FROM book WHERE id = ?", id);
    }

    /// <summary>The server dates of every copy the phone holds, read before anything is deleted, so writing a book again (one by one or in a whole read) keeps them (a book may come twice).</summary>
    private static Dictionary<(string BookId, int Kind, string Language), long> HeldDates(SQLiteConnection connection) =>
        connection.Query<HeldEntity>("SELECT book_id AS BookId, kind AS Kind, language AS Language, phone_modified AS PhoneTicks FROM book_file WHERE phone_modified IS NOT NULL")
            .ToDictionary(f => (f.BookId, f.Kind, f.Language), f => f.PhoneTicks);

    private static void InsertBook(SQLiteConnection connection, BookRow b, Dictionary<(string BookId, int Kind, string Language), long> held)
    {
        connection.Execute(
            "INSERT INTO book (id, original_language, added_at, sale, product_id, price_group, price_product_id, age_min, age_max, pages, minutes, position, title, credits, author, package_schema, version, listed_bytes) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)",
            b.Id, b.OriginalLanguage, b.AddedAt.UtcTicks, b.Sale, b.ProductId, b.PriceGroup, b.PriceProductId, b.AgeMin, b.AgeMax, b.Pages, b.Minutes, b.Position, b.Title ?? string.Empty, b.Credits, b.Author, b.PackageSchema, b.Version, b.ListedBytes);
        foreach (BookTextRow t in b.Texts)
        {
            connection.Execute("INSERT INTO book_text (book_id, language, title, blurb, credits, paperback) VALUES (?, ?, ?, ?, ?, ?)", b.Id, t.Language, t.Title, t.Blurb, t.Credits, t.Paperback);
        }

        int place = 0;
        foreach (BookLinkRow l in b.Links)
        {
            connection.Execute("INSERT OR IGNORE INTO book_link (book_id, kind, value, position) VALUES (?, ?, ?, ?)", b.Id, (int)l.Kind, l.Value, place++);
        }

        foreach (BookAuthorNameRow n in b.AuthorNames ?? [])
        {
            connection.Execute("INSERT OR REPLACE INTO book_author_name (book_id, writer, language, name) VALUES (?, ?, ?, ?)", b.Id, n.Writer, n.Language, n.Name);
        }

        foreach (BookFileRow f in b.Files)
        {
            connection.Execute(
                "INSERT INTO book_file (book_id, kind, language, server_modified, bytes, reader_format, reader_compat, version, url, phone_modified) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)",
                b.Id, (int)f.Kind, f.Language, f.ServerModified.UtcTicks, f.Bytes, f.ReaderFormat, f.ReaderCompatible is { Count: > 0 } c ? string.Join(',', c) : null, f.Version, f.Url,
                f.PhoneModified?.UtcTicks ?? (held.TryGetValue((b.Id, (int)f.Kind, f.Language), out long ticks) ? ticks : null));
        }
    }

    // The wanted columns of one book, or of the whole list: then one query per table (a few hundred rows each), grouped by book here, so 200 books cost at most five reads, not a thousand.
    private static List<BookRow> ReadRows(SQLiteConnection connection, Columns wanted, string? id = null)
    {
        object[] args = id is null ? [] : [id];
        List<BookEntity> books = connection.Query<BookEntity>($"SELECT {wanted.Book} FROM book{(id is null ? string.Empty : " WHERE id = ?")} ORDER BY position, id", args);
        List<TextEntity> texts = wanted.Text is null ? [] : connection.Query<TextEntity>(PartSql("book_text", wanted.Text, AnyKind, "language", id), args);
        List<LinkEntity> links = wanted.LinkKinds is null ? [] : connection.Query<LinkEntity>(PartSql("book_link", "kind AS Kind, value AS Value", wanted.LinkKinds, "kind, position", id), args);
        List<NameEntity> names = !wanted.AuthorNames ? [] : connection.Query<NameEntity>(PartSql("book_author_name", "writer AS Writer, language AS Language, name AS Name", AnyKind, "writer, language", id), args);
        List<FileEntity> files = wanted.File is null || wanted.FileKinds is null ? [] : connection.Query<FileEntity>(PartSql("book_file", wanted.File, wanted.FileKinds, "kind, language", id), args);
        return Group(books, texts, links, names, files);
    }

    private static string PartSql(string table, string columns, string kinds, string order, string? id)
    {
        string[] conditions = [.. new[] { id is null ? null : "book_id = ?", kinds == AnyKind ? null : $"kind IN ({kinds})" }.OfType<string>()];
        string where = conditions.Length == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions);
        return $"SELECT book_id AS BookId, {columns} FROM {table}{where} ORDER BY book_id, {order}";
    }

    private static List<BookRow> Group(List<BookEntity> books, List<TextEntity> texts, List<LinkEntity> links, List<NameEntity> names, List<FileEntity> files)
    {
        ILookup<string, TextEntity> textsOf = texts.ToLookup(t => t.BookId);
        ILookup<string, LinkEntity> linksOf = links.ToLookup(l => l.BookId);
        ILookup<string, NameEntity> namesOf = names.ToLookup(n => n.BookId);
        ILookup<string, FileEntity> filesOf = files.ToLookup(f => f.BookId);
        return [.. books.Select(b => Assemble(b, textsOf[b.Id], linksOf[b.Id], namesOf[b.Id], filesOf[b.Id]))];
    }

    private static BookRow Assemble(BookEntity b, IEnumerable<TextEntity> texts, IEnumerable<LinkEntity> links, IEnumerable<NameEntity> names, IEnumerable<FileEntity> files) => new(
        b.Id, b.OriginalLanguage, Time(b.AddedAtTicks), b.Sale, b.ProductId, b.PriceGroup, b.PriceProductId, b.AgeMin, b.AgeMax, b.Pages, b.Minutes,
        [.. texts.Select(t => new BookTextRow(t.Language, t.Title, t.Blurb, t.Credits, t.Paperback))],
        [.. links.Select(l => new BookLinkRow((BookLinkKind)l.Kind, l.Value))],
        [.. files.Select(FileOf)],
        b.Position, b.Title, b.Credits, b.Author, b.PackageSchema, b.Version, b.ListedBytes,
        [.. names.Select(n => new BookAuthorNameRow(n.Writer, n.Language, n.Name))]);

    private static BookFileRow FileOf(FileEntity f) => new(
        (BookFileKind)f.Kind, f.Language, Time(f.ServerTicks), f.Bytes, f.ReaderFormat, f.PhoneTicks is { } p ? Time(p) : null,
        f.Version, f.Url, f.ReaderCompat is { Length: > 0 } compat ? [.. compat.Split(',').Select(int.Parse)] : null);

    private static DateTimeOffset Time(long utcTicks) => new(utcTicks, TimeSpan.Zero);

    /// <summary>What two instances on one path share: the lock that orders making and deleting the file, whether the tables are ready, and the calls in flight.</summary>
    private sealed class PathState
    {
        public readonly object Gate = new();
        public readonly ReaderWriterLockSlim Users = new(LockRecursionPolicy.NoRecursion);
        public bool Ready;
    }

    /// <summary>The columns one reader shows. <see cref="Text"/>, <see cref="LinkKinds"/>, <see cref="File"/> and <see cref="FileKinds"/>: null asks that table nothing; kinds are numbers with commas, empty for every kind.</summary>
    private sealed record Columns(string Book, string? Text, string? LinkKinds, bool AuthorNames, string? File, string? FileKinds);

    internal sealed class ShelfEntity
    {
        public string Id { get; set; } = string.Empty;
        public string OriginalLanguage { get; set; } = string.Empty;
        public long AddedAtTicks { get; set; }
        public int Sale { get; set; }
        public string? ProductId { get; set; }
        public string? Title { get; set; }
    }

    internal sealed class BookEntity
    {
        public string Id { get; set; } = string.Empty;
        public string OriginalLanguage { get; set; } = string.Empty;
        public long AddedAtTicks { get; set; } = BookRow.NoAddedAt.UtcTicks; // a query that leaves the date out reads as "no date", never as the year 1
        public int Sale { get; set; }
        public string? ProductId { get; set; }
        public string? PriceGroup { get; set; }
        public string? PriceProductId { get; set; }
        public int? AgeMin { get; set; }
        public int? AgeMax { get; set; }
        public int? Pages { get; set; }
        public int? Minutes { get; set; }
        public int Position { get; set; }
        public string? Title { get; set; }
        public string? Credits { get; set; }
        public string? Author { get; set; }
        public int PackageSchema { get; set; }
        public int Version { get; set; }
        public long? ListedBytes { get; set; }
    }

    internal sealed class TextEntity
    {
        public string BookId { get; set; } = string.Empty;
        public string Language { get; set; } = string.Empty;
        public string? Title { get; set; }
        public string? Blurb { get; set; }
        public string? Credits { get; set; }
        public string? Paperback { get; set; }
    }

    internal sealed class LinkEntity
    {
        public string BookId { get; set; } = string.Empty;
        public int Kind { get; set; }
        public string Value { get; set; } = string.Empty;
    }

    internal sealed class NameEntity
    {
        public string BookId { get; set; } = string.Empty;
        public string Writer { get; set; } = string.Empty;
        public string Language { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    internal sealed class FileEntity
    {
        public string BookId { get; set; } = string.Empty;
        public int Kind { get; set; }
        public string Language { get; set; } = string.Empty;
        public long ServerTicks { get; set; }
        public long? Bytes { get; set; }
        public int? ReaderFormat { get; set; }
        public string? ReaderCompat { get; set; }
        public int? Version { get; set; }
        public string? Url { get; set; }
        public long? PhoneTicks { get; set; }
    }

    internal sealed class HeldEntity
    {
        public string BookId { get; set; } = string.Empty;
        public int Kind { get; set; }
        public string Language { get; set; } = string.Empty;
        public long PhoneTicks { get; set; }
    }

    internal sealed class StateEntity
    {
        public long AsOfTicks { get; set; }
        public string Languages { get; set; } = string.Empty;
    }

    internal sealed class PlanEntity
    {
        public string Detail { get; set; } = string.Empty;
    }
}
