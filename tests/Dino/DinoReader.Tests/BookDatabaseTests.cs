using DinoReader.BookStorage;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 789 A3: the book database on a real SQLite file, each test in its own temporary folder. The books are invented.</summary>
public sealed class BookDatabaseTests : IDisposable
{
    private static readonly DateTimeOffset T0 = new(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "book-db-" + Guid.NewGuid().ToString("N"));

    public BookDatabaseTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // no-fallback: test clean-up of a temporary folder
        }
    }

    private string DbPath => Path.Combine(_folder, "books.db");

    private static BookRow Book(string id, DateTimeOffset added, int sale = 0, string language = "en", string title = "A book") => new(
        id, language, added, sale, null, null, null, 1, 5, 10, 5,
        [new BookTextRow("en", title, "About it", "Credits"), new BookTextRow("fa", title + " fa", null, null)],
        [new BookLinkRow(BookLinkKind.Author, "ann"), new BookLinkRow(BookLinkKind.Theme, "bedtime")],
        [new BookFileRow(BookFileKind.Cover, string.Empty, added, 1000, null), new BookFileRow(BookFileKind.Sound, "en", added, 5000, 4)]);

    private static BookListWrite Whole(params BookRow[] books) => new(books, [], new BookListState(T0, ["en", "fa"]), ReplaceAll: true);

    [Fact]
    public void WriteThenRead_GivesBackTheBookTheStateAndUtcTimes()
    {
        var db = new BookDatabase(DbPath);
        BookRow book = Book("b1", T0.ToOffset(TimeSpan.FromHours(5)));

        db.Write(Whole(book));

        BookRow? back = db.ReadBook("b1");
        Assert.NotNull(back);
        Assert.Equal(book.AddedAt.UtcTicks, back.AddedAt.UtcTicks);
        Assert.Equal(TimeSpan.Zero, back.AddedAt.Offset);
        Assert.Equal(2, back.Texts.Count);
        Assert.Equal(2, back.Links.Count);
        Assert.Equal(2, back.Files.Count);
        Assert.Equal(T0, db.ReadState()!.AsOf);
        Assert.Equal(["en", "fa"], db.ReadState()!.Languages);
        Assert.Equal(1, db.Count());
    }

    [Fact]
    public void AChangeReplacesOneBookDropsARemovedOneAndKeepsTheRest()
    {
        var db = new BookDatabase(DbPath);
        db.Write(Whole(Book("a", T0), Book("b", T0.AddHours(1)), Book("c", T0.AddHours(2))));

        db.Write(new BookListWrite([Book("a", T0, title: "New title")], ["c"], null, ReplaceAll: false));

        Assert.Equal(["a", "b"], db.ReadShelf("en").Select(r => r.Id));
        Assert.Equal("New title", db.ReadShelf("en").First().Title);
        Assert.Equal(2, db.ReadBook("a")!.Texts.Count);
    }

    [Fact]
    public void AHalfFinishedWrite_LeavesTheOldList()
    {
        var db = new BookDatabase(DbPath);
        db.Write(Whole(Book("old1", T0), Book("old2", T0.AddHours(1))));

        Assert.ThrowsAny<Exception>(() => db.Write(Whole(Book("x", T0), Book(null!, T0)))); // the second has no id: the write stops half way
        Assert.ThrowsAny<Exception>(() =>
        {
            db.InsideWrite = () => throw new InvalidOperationException("stop before the commit");
            db.Write(Whole(Book("new", T0)));
        });

        db.InsideWrite = null;
        Assert.Equal(["old1", "old2"], db.ReadShelf("en").Select(r => r.Id));
        Assert.NotNull(db.ReadState());
    }

    [Fact]
    public void ADamagedFile_IsDeletedWithItsSideFilesAndMadeAgain()
    {
        File.WriteAllText(DbPath, new string('x', 5000));
        File.WriteAllText(DbPath + "-wal", "junk");
        File.WriteAllText(DbPath + "-shm", "junk");
        var db = new BookDatabase(DbPath);

        Assert.Empty(db.ReadShelf("en"));
        db.Write(Whole(Book("b", T0)));

        Assert.Equal(["b"], db.ReadShelf("en").Select(r => r.Id));
        Assert.DoesNotContain("junk", File.Exists(DbPath + "-wal") ? File.ReadAllText(DbPath + "-wal") : string.Empty);
    }

    [Fact]
    public void AnOlderTableLayout_IsDeletedAndMadeAgain()
    {
        using (var old = new SQLite.SQLiteConnection(DbPath))
        {
            old.Execute("CREATE TABLE book (id TEXT)");
            old.Execute("INSERT INTO book (id) VALUES ('old')");
            old.Execute($"PRAGMA user_version = {BookDatabase.LayoutNumber - 1}");
        }

        var db = new BookDatabase(DbPath);

        Assert.Equal(0, db.Count());
        db.Write(Whole(Book("new", T0)));
        Assert.Equal(1, db.Count());
    }

    [Fact]
    public void TwoReadersKeepReadingTheOldListDuringAWrite()
    {
        var db = new BookDatabase(DbPath);
        db.Write(Whole(Book("old", T0)));
        using var inside = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        db.InsideWrite = () =>
        {
            inside.Set();
            Assert.True(release.Wait(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken));
        };

        Task writer = Task.Run(() => db.Write(Whole(Book("new1", T0), Book("new2", T0.AddHours(1)))), TestContext.Current.CancellationToken);
        Assert.True(inside.Wait(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken));
        var readers = new[] { Task.Run(() => new BookDatabase(DbPath).ReadShelf("en"), TestContext.Current.CancellationToken), Task.Run(() => db.ReadShelf("en"), TestContext.Current.CancellationToken) };
        Assert.True(Task.WhenAll(readers).Wait(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken), "a reader waited for the write");
        release.Set();
        writer.Wait(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        Assert.All(readers, r => Assert.Equal(["old"], r.Result.Select(x => x.Id)));
        Assert.Equal(["new1", "new2"], db.ReadShelf("en").Select(r => r.Id));
    }

    [Fact]
    public void TheShelfOrder_IsDateAddedThenIdWhenDatesAreEqual()
    {
        var db = new BookDatabase(DbPath);
        db.Write(Whole(Book("c", T0), Book("a", T0), Book("b", T0), Book("z", T0.AddDays(-1))));

        Assert.Equal(["z", "a", "b", "c"], db.ReadShelf("en").Select(r => r.Id));
    }

    [Fact]
    public void TheShelfQueryAndEachFilterUseAnIndex()
    {
        var db = new BookDatabase(DbPath);
        db.Write(Whole(Book("a", T0)));

        AssertIndexed(db, BookDatabase.ShelfSql, "en");
        AssertIndexed(db, BookDatabase.BySaleSql, 1);
        AssertIndexed(db, BookDatabase.ByLanguageSql, "en");
        AssertIndexed(db, BookDatabase.ByAgeSql, 3);
        AssertIndexed(db, BookDatabase.ByLinkSql, (int)BookLinkKind.Author, "ann");
        AssertIndexed(db, BookDatabase.FilesToFetchSql, (int)BookFileKind.Sound, "en");
    }

    [Fact]
    public void AFileWhoseDatesDiffer_NeedsADownloadUntilTheCopyIsMarked()
    {
        var db = new BookDatabase(DbPath);
        db.Write(Whole(Book("a", T0)));
        Assert.Equal(["a"], db.Ids(BookDatabase.FilesToFetchSql, (int)BookFileKind.Sound, "en"));

        db.MarkFileHeld("a", BookFileKind.Sound, "en", T0);

        BookFileRow sound = db.ReadBook("a")!.Files.Single(f => f.Kind == BookFileKind.Sound);
        Assert.False(sound.NeedsDownload);
        Assert.True(sound.PhoneModified is { } held && held == T0);
        Assert.Empty(db.Ids(BookDatabase.FilesToFetchSql, (int)BookFileKind.Sound, "en"));
    }

    [Fact]
    public void WritingABookAgain_KeepsTheCopiesThePhoneHolds()
    {
        var db = new BookDatabase(DbPath);
        db.Write(Whole(Book("a", T0)));
        db.MarkFileHeld("a", BookFileKind.Sound, "en", T0);

        db.Write(new BookListWrite([Book("a", T0)], [], null, ReplaceAll: false));
        Assert.Empty(db.Ids(BookDatabase.FilesToFetchSql, (int)BookFileKind.Sound, "en"));

        db.Write(new BookListWrite([Book("a", T0.AddDays(1))], [], null, ReplaceAll: false));
        Assert.Equal(["a"], db.Ids(BookDatabase.FilesToFetchSql, (int)BookFileKind.Sound, "en"));
    }

    [Fact]
    public void AWholeWriteOverHeldCopies_KeepsThem()
    {
        var db = new BookDatabase(DbPath);
        db.Write(Whole(Book("a", T0)));
        db.MarkFileHeld("a", BookFileKind.Sound, "en", T0);

        db.Write(Whole(Book("a", T0), Book("b", T0.AddHours(1))));

        Assert.Equal(["b"], db.Ids(BookDatabase.FilesToFetchSql, (int)BookFileKind.Sound, "en"));
    }

    [Fact]
    public void AChangesOnlyWrite_IntoAListWithNoStateWritesNothing()
    {
        var db = new BookDatabase(DbPath);

        bool written = db.Write(new BookListWrite([Book("a", T0)], [], new BookListState(T0, ["en"]), ReplaceAll: false));

        Assert.False(written); // Slice 789 C1: the drop is said, not silent
        Assert.Equal(0, db.Count());
        Assert.Null(db.ReadState());
    }

    private static void AssertIndexed(BookDatabase db, string sql, params object[] args)
    {
        IReadOnlyList<string> plan = db.Explain(sql, args);
        string driving = plan.First();
        Assert.Contains("USING", driving);
        Assert.DoesNotContain("SCAN book_text", string.Join('\n', plan.Take(1)));
        Assert.True(plan.All(step => !step.StartsWith("SCAN ", StringComparison.Ordinal) || step.Contains("USING", StringComparison.Ordinal)), string.Join(" | ", plan));
    }
}
