using DinoReader.Core;
using SQLite;

namespace DinoReader.BookStorage;

/// <summary>
/// Slice 789 A2: the book list as tables in one SQLite file. It is a cache of what the server said, so a damaged file, or one made by another table layout (<see cref="LayoutNumber"/>,
/// kept in <c>PRAGMA user_version</c>), is deleted with its <c>-wal</c> and <c>-shm</c> files and made again, never a crash. Only "not a database" and "corrupt" answers delete the file;
/// a busy database or a full disk is a passing error and is thrown as it is. One write is one transaction, so a write that stops half way leaves the old list. The file is in WAL mode and
/// every call opens its own short connection, so readers keep working during a write. No MAUI type here: the caller gives the file path, so the tests run it on a real file.
/// All times are stored as UTC ticks; the shelf's order is date added, then id.
/// </summary>
public sealed class BookDatabase(string path)
{
    /// <summary>Raised when the tables change: an older file is then deleted and made again.</summary>
    public const int LayoutNumber = 1;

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

    private static readonly string[] Schema =
    [
        "CREATE TABLE book (id TEXT NOT NULL PRIMARY KEY, original_language TEXT NOT NULL, added_at INTEGER NOT NULL, sale INTEGER NOT NULL, product_id TEXT, price_group TEXT, price_product_id TEXT, age_min INTEGER, age_max INTEGER, pages INTEGER, minutes INTEGER)",
        "CREATE INDEX ix_book_shelf ON book (added_at, id)",
        "CREATE INDEX ix_book_sale ON book (sale, added_at, id)",
        "CREATE INDEX ix_book_language ON book (original_language, added_at, id)",
        "CREATE INDEX ix_book_age ON book (age_min, id)",
        "CREATE TABLE book_text (book_id TEXT NOT NULL, language TEXT NOT NULL, title TEXT NOT NULL, blurb TEXT, credits TEXT, PRIMARY KEY (book_id, language))",
        "CREATE TABLE book_link (book_id TEXT NOT NULL, kind INTEGER NOT NULL, value TEXT NOT NULL, PRIMARY KEY (book_id, kind, value))",
        "CREATE INDEX ix_book_link_filter ON book_link (kind, value, book_id)",
        "CREATE TABLE book_file (book_id TEXT NOT NULL, kind INTEGER NOT NULL, language TEXT NOT NULL, server_modified INTEGER NOT NULL, bytes INTEGER, reader_format INTEGER, phone_modified INTEGER, PRIMARY KEY (book_id, kind, language))",
        "CREATE INDEX ix_book_file_fetch ON book_file (kind, language, book_id)",
        "CREATE TABLE list_state (id INTEGER NOT NULL PRIMARY KEY CHECK (id = 1), as_of INTEGER NOT NULL, languages TEXT NOT NULL)",
    ];

    private readonly object _gate = new();
    private bool _ready;

    /// <summary>Test seam: runs inside a write's transaction, after the rows are written and before the commit.</summary>
    internal Action? InsideWrite { get; set; }

    /// <summary>The file this database lives in.</summary>
    public string Path => path;

    /// <summary>Puts the books in one transaction: the whole list replaced, or these books replaced and the removed ones dropped, and the state saved with them. A failure leaves the old list.</summary>
    public void Write(BookListWrite write) => RunVoid(connection => connection.RunInTransaction(() => WriteRows(connection, write)));

    /// <summary>The shelf's rows in its order, each with its title in <paramref name="language"/> (null when the book has none in it).</summary>
    public IReadOnlyList<ShelfRow> ReadShelf(string language) =>
        Run(connection => connection.Query<ShelfEntity>(ShelfSql, language).Select(e => new ShelfRow(e.Id, e.OriginalLanguage, Time(e.AddedAtTicks), e.Sale, e.ProductId, e.Title)).ToList());

    /// <summary>The number of books held.</summary>
    public int Count() => Run(connection => connection.ExecuteScalar<int>("SELECT COUNT(*) FROM book"));

    /// <summary>The books' ids for one filter query (<see cref="BySaleSql"/> and its kin) with its arguments.</summary>
    internal IReadOnlyList<string> Ids(string sql, params object[] args) => Run(connection => connection.QueryScalars<string>(sql, args));

    /// <summary>One book with its texts, links and files, or null.</summary>
    public BookRow? ReadBook(string id) => Run(connection => ReadBookRows(connection, id));

    /// <summary>The state of the list, or null before the first write.</summary>
    public BookListState? ReadState() => Run(connection => connection.Query<StateEntity>("SELECT as_of AS AsOfTicks, languages AS Languages FROM list_state").FirstOrDefault() is { } s
        ? new BookListState(Time(s.AsOfTicks), s.Languages.Split(',', StringSplitOptions.RemoveEmptyEntries)) : null);

    /// <summary>Saves the server date of the copy the phone now holds of one file (its two dates are compared for different, never newer).</summary>
    public void MarkFileHeld(string bookId, BookFileKind kind, string language, DateTimeOffset serverModified) =>
        Run(connection => connection.Execute("UPDATE book_file SET phone_modified = ? WHERE book_id = ? AND kind = ? AND language = ?", serverModified.UtcTicks, bookId, (int)kind, language));

    /// <summary>The query plan's text for <paramref name="sql"/>, one line per step (for the tests of the indexes).</summary>
    internal IReadOnlyList<string> Explain(string sql, params object[] args) =>
        Run(connection => connection.Query<PlanEntity>("EXPLAIN QUERY PLAN " + sql, args).Select(p => p.Detail).ToList());

    /// <summary>Deletes the file with its <c>-wal</c> and <c>-shm</c> files; the next call makes it again.</summary>
    public void Reset()
    {
        lock (_gate)
        {
            DeleteFiles();
            _ready = false;
        }
    }

    private T Run<T>(Func<SQLiteConnection, T> work)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                EnsureReady();
                using SQLiteConnection connection = Open();
                return work(connection);
            }
            catch (SQLiteException ex) when (attempt == 0 && IsDamage(ex))
            {
                // no-fallback: the list is a cache; a damaged file is deleted and made again, and the caller then reads an empty list that the next server read fills
                Reset();
            }
        }
    }

    private void RunVoid(Action<SQLiteConnection> work) => Run<int>(connection =>
    {
        work(connection);
        return 0;
    });

    private void EnsureReady()
    {
        lock (_gate)
        {
            if (_ready)
            {
                return;
            }

            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path))!);
            if (!PrepareFile())
            {
                DeleteFiles();
                PrepareFile();
            }

            _ready = true;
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
        var connection = new SQLiteConnection(path, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex, storeDateTimeAsTicks: true)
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

    private void DeleteFiles()
    {
        foreach (string file in new[] { path, path + Wal, path + Shm })
        {
            if (File.Exists(file))
            {
                File.Delete(file);
            }
        }
    }

    private void WriteRows(SQLiteConnection connection, BookListWrite write)
    {
        // A changes-only write into a list with no saved state (a file that was just made again) would leave a few books and a new asOf: write nothing, the next read is a whole one.
        if (!write.ReplaceAll && connection.ExecuteScalar<int>("SELECT COUNT(*) FROM list_state") == 0)
        {
            return;
        }

        Dictionary<(string BookId, int Kind, string Language), long> held = HeldDates(connection);
        if (write.ReplaceAll)
        {
            foreach (string table in new[] { "book_file", "book_link", "book_text", "book" })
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

        if (write.State is { } state)
        {
            connection.Execute("INSERT OR REPLACE INTO list_state (id, as_of, languages) VALUES (1, ?, ?)", state.AsOf.UtcTicks, string.Join(',', state.Languages));
        }

        InsideWrite?.Invoke();
    }

    private static void DeleteBook(SQLiteConnection connection, string id)
    {
        foreach (string table in new[] { "book_file", "book_link", "book_text" })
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
            "INSERT INTO book (id, original_language, added_at, sale, product_id, price_group, price_product_id, age_min, age_max, pages, minutes) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)",
            b.Id, b.OriginalLanguage, b.AddedAt.UtcTicks, b.Sale, b.ProductId, b.PriceGroup, b.PriceProductId, b.AgeMin, b.AgeMax, b.Pages, b.Minutes);
        foreach (BookTextRow t in b.Texts)
        {
            connection.Execute("INSERT INTO book_text (book_id, language, title, blurb, credits) VALUES (?, ?, ?, ?, ?)", b.Id, t.Language, t.Title, t.Blurb, t.Credits);
        }

        foreach (BookLinkRow l in b.Links)
        {
            connection.Execute("INSERT OR IGNORE INTO book_link (book_id, kind, value) VALUES (?, ?, ?)", b.Id, (int)l.Kind, l.Value);
        }

        foreach (BookFileRow f in b.Files)
        {
            connection.Execute(
                "INSERT INTO book_file (book_id, kind, language, server_modified, bytes, reader_format, phone_modified) VALUES (?, ?, ?, ?, ?, ?, ?)",
                b.Id, (int)f.Kind, f.Language, f.ServerModified.UtcTicks, f.Bytes, f.ReaderFormat,
                f.PhoneModified?.UtcTicks ?? (held.TryGetValue((b.Id, (int)f.Kind, f.Language), out long ticks) ? ticks : null));
        }
    }

    private static BookRow? ReadBookRows(SQLiteConnection connection, string id)
    {
        BookEntity? b = connection.Query<BookEntity>("SELECT id AS Id, original_language AS OriginalLanguage, added_at AS AddedAtTicks, sale AS Sale, product_id AS ProductId, price_group AS PriceGroup, price_product_id AS PriceProductId, age_min AS AgeMin, age_max AS AgeMax, pages AS Pages, minutes AS Minutes FROM book WHERE id = ?", id).FirstOrDefault();
        if (b is null)
        {
            return null;
        }

        var texts = connection.Query<TextEntity>("SELECT language AS Language, title AS Title, blurb AS Blurb, credits AS Credits FROM book_text WHERE book_id = ? ORDER BY language", id)
            .Select(t => new BookTextRow(t.Language, t.Title, t.Blurb, t.Credits)).ToList();
        var links = connection.Query<LinkEntity>("SELECT kind AS Kind, value AS Value FROM book_link WHERE book_id = ? ORDER BY kind, value", id)
            .Select(l => new BookLinkRow((BookLinkKind)l.Kind, l.Value)).ToList();
        var files = connection.Query<FileEntity>("SELECT kind AS Kind, language AS Language, server_modified AS ServerTicks, bytes AS Bytes, reader_format AS ReaderFormat, phone_modified AS PhoneTicks FROM book_file WHERE book_id = ? ORDER BY kind, language", id)
            .Select(f => new BookFileRow((BookFileKind)f.Kind, f.Language, Time(f.ServerTicks), f.Bytes, f.ReaderFormat, f.PhoneTicks is { } p ? Time(p) : null)).ToList();
        return new BookRow(b.Id, b.OriginalLanguage, Time(b.AddedAtTicks), b.Sale, b.ProductId, b.PriceGroup, b.PriceProductId, b.AgeMin, b.AgeMax, b.Pages, b.Minutes, texts, links, files);
    }

    private static DateTimeOffset Time(long utcTicks) => new(utcTicks, TimeSpan.Zero);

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
        public long AddedAtTicks { get; set; }
        public int Sale { get; set; }
        public string? ProductId { get; set; }
        public string? PriceGroup { get; set; }
        public string? PriceProductId { get; set; }
        public int? AgeMin { get; set; }
        public int? AgeMax { get; set; }
        public int? Pages { get; set; }
        public int? Minutes { get; set; }
    }

    internal sealed class TextEntity
    {
        public string Language { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Blurb { get; set; }
        public string? Credits { get; set; }
    }

    internal sealed class LinkEntity
    {
        public int Kind { get; set; }
        public string Value { get; set; } = string.Empty;
    }

    internal sealed class FileEntity
    {
        public int Kind { get; set; }
        public string Language { get; set; } = string.Empty;
        public long ServerTicks { get; set; }
        public long? Bytes { get; set; }
        public int? ReaderFormat { get; set; }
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
