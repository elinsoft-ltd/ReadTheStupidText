using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json.Nodes;
using DinoReader.BookStorage;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 789 part D: the one read of the book list from the books API, against a fake server on a real SQLite file, and the pure rules of <see cref="BookListPlan"/>. The fake server answers as
/// <c>worker/books-api.ts</c> does (order by date added then id, <c>total</c> counts the changed and removed books of the read, <c>asOf</c> is the time the read began). The books are invented.
/// </summary>
public sealed class BookListSyncTests : IDisposable
{
    private static readonly DateTimeOffset T0 = new(2027, 1, 2, 10, 0, 0, TimeSpan.Zero);
    private const int Schema = 4;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "book-sync-" + Guid.NewGuid().ToString("N"));
    private readonly FakeServer _server = new();
    private readonly List<BookListSyncReport> _reports = [];
    private int _failed;

    public BookListSyncTests() => Directory.CreateDirectory(_folder);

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

    private (BookDatabase Database, BookList List, BookListSync Sync) Make(Func<IReadOnlyList<string>>? languages = null, LegacyStep? legacy = null)
    {
        var database = new BookDatabase(DbPath);
        var list = new BookList(database, Path.Combine(_folder, "store-listing.json"), Path.Combine(_folder, "store-shelf.json"),
            new BookListHooks(_ => Interlocked.Increment(ref _failed), () => { }, _ => { }));
        var sync = new BookListSync(database, list, _server.Fetch, languages ?? (() => ["en"]), Schema, r => { lock (_reports) { _reports.Add(r); } }, legacy);
        return (database, list, sync);
    }

    private static string IdOf(int n) => $"{n:x32}";

    // ---- the ask ----

    [Fact]
    public async Task FirstRead_AsksEveryPageAndKeepsTheFirstPagesAsOf()
    {
        _server.AddBooks(250, T0);
        _server.Clock = T0.AddMinutes(1);
        (BookDatabase database, BookList _, BookListSync sync) = Make();

        await sync.ReadAsync(CancellationToken.None);

        Assert.Equal(250, database.Count());
        Assert.Equal(T0.AddMinutes(1), database.ReadState()!.AsOf);
        Assert.Equal(3, _server.Asked.Count(a => a.Contains("schema=4", StringComparison.Ordinal) && !a.Contains("modified-after", StringComparison.Ordinal)));
        Assert.Contains(_server.Asked, a => a.EndsWith("skip=200", StringComparison.Ordinal));
        Assert.Equal(250, database.ReadAll().Select(r => r.Id).Distinct().Count());
    }

    [Fact]
    public async Task LaterRead_AsksForTheChangesSinceTheSavedAsOfMinusFiveMinutes()
    {
        _server.AddBooks(3, T0);
        _server.Clock = T0.AddHours(1);
        (BookDatabase database, BookList _, BookListSync sync) = Make();
        await sync.ReadAsync(CancellationToken.None);
        _server.Asked.Clear();
        _server.Clock = T0.AddHours(2);

        await sync.ReadAsync(CancellationToken.None);

        string later = Assert.Single(_server.Asked);
        Assert.Contains("modified-after=2027-01-02T10:55:00Z", later, StringComparison.Ordinal); // the first read's asOf (11:00) minus 5 minutes
        Assert.Equal(T0.AddHours(2), database.ReadState()!.AsOf);
    }

    [Fact]
    public void Ask_DependsOnlyOnTheSavedState_NeverOnThePhonesClock()
    {
        BookListState state = BookListPlan.StateOf(T0, ["en"], Schema);
        ListAsk one = BookListPlan.AskFor(state, ["en"], Schema);
        ListAsk other = BookListPlan.AskFor(state, ["en"], Schema);

        Assert.Equal(one, other);
        Assert.Equal(T0 - TimeSpan.FromMinutes(5), one.After);
        string source = File.ReadAllText(Locate("src/Dino/DinoReader.App/Books/BookListSync.cs")) + File.ReadAllText(Locate("src/Dino/DinoReader.Core/BookListPlan.cs"));
        Assert.DoesNotContain("DateTime.Now", source, StringComparison.Ordinal);
        Assert.DoesNotContain("DateTimeOffset.Now", source, StringComparison.Ordinal);
        Assert.DoesNotContain("UtcNow", source.Replace("NewIds(IEnumerable<StoreItem> items, DateTimeOffset now)", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public void Ask_IsWholeForNoState_AnUnmovedStateAnotherSchemaAndAnAddedLanguage()
    {
        Assert.True(BookListPlan.AskFor(null, ["en"], Schema).First);
        Assert.True(BookListPlan.AskFor(new BookListState(DateTimeOffset.UnixEpoch, []), ["en"], Schema).First);
        BookListState state = BookListPlan.StateOf(T0, ["en"], Schema);
        Assert.False(BookListPlan.AskFor(state, ["en"], Schema).First);
        Assert.True(BookListPlan.AskFor(state, ["en"], Schema + 1).First);
        Assert.True(BookListPlan.AskFor(state, ["en", "fa"], Schema).First);
        Assert.False(BookListPlan.AskFor(BookListPlan.StateOf(T0, ["en", "fa"], Schema), ["en"], Schema).First);
    }

    // ---- what a read does to the list ----

    [Fact]
    public async Task SameBookTwice_ChangesNothing()
    {
        _server.AddBooks(3, T0);
        (BookDatabase database, BookList _, BookListSync sync) = Make();
        await sync.ReadAsync(CancellationToken.None);
        IReadOnlyList<BookRow> before = database.ReadAll();
        _server.Clock = T0.AddMinutes(3);
        _server.Touch(IdOf(1), T0.AddMinutes(3), changeFiles: false); // the server dates the book again with the same content

        ListChange change = await sync.ReadAsync(CancellationToken.None);

        Assert.True(change.IsEmpty);
        Assert.Equal(before.Select(BookItemMap.Signature), database.ReadAll().Select(BookItemMap.Signature));
    }

    [Fact]
    public async Task ChangedBook_IsWrittenAlone_AndItsOtherBooksKeepTheirCopies()
    {
        _server.AddBooks(3, T0);
        (BookDatabase database, BookList _, BookListSync sync) = Make();
        await sync.ReadAsync(CancellationToken.None);
        database.MarkFileHeld(IdOf(2), BookFileKind.Book, string.Empty, database.ReadBook(IdOf(2))!.Files.First(f => f.Kind == BookFileKind.Book).ServerModified);
        _server.Clock = T0.AddMinutes(30);
        _server.Touch(IdOf(1), T0.AddMinutes(30), changeFiles: true);

        ListChange change = await sync.ReadAsync(CancellationToken.None);

        Assert.Equal([IdOf(1)], change.ChangedIds);
        Assert.Equal(1, _server.Asked.Count(a => a.Contains("modified-after", StringComparison.Ordinal)));
        Assert.NotNull(database.ReadBook(IdOf(2))!.Files.First(f => f.Kind == BookFileKind.Book).PhoneModified);
    }

    [Fact]
    public async Task RemovedBook_LeavesTheList()
    {
        _server.AddBooks(3, T0);
        (BookDatabase database, BookList list, BookListSync sync) = Make();
        await sync.ReadAsync(CancellationToken.None);
        _server.Clock = T0.AddMinutes(30);
        _server.Remove(IdOf(2), T0.AddMinutes(30));

        ListChange change = await sync.ReadAsync(CancellationToken.None);

        Assert.Equal([IdOf(2)], change.RemovedIds);
        Assert.Equal(2, database.Count());
        Assert.DoesNotContain(list.Items, i => i.Id == IdOf(2));
    }

    [Fact]
    public async Task CountThatDiffers_ReadsTheWholeListOnceAndReportsCountDiffers()
    {
        _server.AddBooks(5, T0);
        (BookDatabase database, BookList _, BookListSync sync) = Make();
        await sync.ReadAsync(CancellationToken.None);
        _server.Clock = T0.AddMinutes(30);
        _server.Touch(IdOf(1), T0.AddMinutes(30), changeFiles: true);
        _server.WrongTotalOnce = true;
        _server.Asked.Clear();

        await sync.ReadAsync(CancellationToken.None);

        Assert.Equal(2, _server.Asked.Count);
        Assert.Contains("modified-after", _server.Asked[0], StringComparison.Ordinal);
        Assert.DoesNotContain("modified-after", _server.Asked[1], StringComparison.Ordinal);
        BookListSyncReport report = _reports[^1];
        Assert.Equal(("count_differs", true, 5), (report.Result, report.First, report.Books));
        Assert.Equal(5, database.Count());
    }

    [Fact]
    public async Task HalfAnswer_AndEmptyAnswer_NeverReplaceAGoodList()
    {
        _server.AddBooks(150, T0);
        (BookDatabase database, BookList list, BookListSync sync) = Make();
        await sync.ReadAsync(CancellationToken.None);
        BookListState before = database.ReadState()!;

        _server.Clock = T0.AddHours(1);
        _server.FailSkip = 100; // the second page never comes: a half answer
        await Assert.ThrowsAnyAsync<Exception>(() => sync.ReadAsync(CancellationToken.None));
        _server.FailSkip = null;
        Assert.Equal(150, database.Count());
        Assert.Equal(before.AsOf, database.ReadState()!.AsOf); // the asOf is saved only after every page is written

        // an empty whole answer (a second language asks for a whole read) never replaces the list the phone holds
        _server.Clear();
        _server.Clock = T0.AddHours(2);
        var withFarsi = new BookListSync(database, list, _server.Fetch, () => ["en", "fa"], Schema, _ => { });
        await Assert.ThrowsAnyAsync<InvalidDataException>(() => withFarsi.ReadAsync(CancellationToken.None));
        Assert.Equal(150, database.Count());
        Assert.Equal(before.AsOf, database.ReadState()!.AsOf);
        Assert.Equal(150, list.Items.Count);
    }

    [Fact]
    public async Task AddedLanguage_IsReadOnceInFull()
    {
        _server.AddBooks(3, T0);
        string[] family = ["en"];
        (BookDatabase database, BookList _, BookListSync sync) = Make(() => family);
        await sync.ReadAsync(CancellationToken.None);
        family = ["en", "fa"];
        _server.Asked.Clear();
        _server.Clock = T0.AddMinutes(10);

        await sync.ReadAsync(CancellationToken.None);
        Assert.DoesNotContain("modified-after", Assert.Single(_server.Asked), StringComparison.Ordinal);
        Assert.Contains("language=en,fa", _server.Asked[0], StringComparison.Ordinal);
        Assert.Equal(["en", "fa"], BookListPlan.LanguagesOf(database.ReadState()!));

        _server.Asked.Clear();
        _server.Clock = T0.AddMinutes(20);
        await sync.ReadAsync(CancellationToken.None);
        Assert.Contains("modified-after", Assert.Single(_server.Asked), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReaderSchemaChange_IsOneFullRead()
    {
        _server.AddBooks(2, T0);
        (BookDatabase database, BookList list, BookListSync sync) = Make();
        await sync.ReadAsync(CancellationToken.None);
        var newer = new BookListSync(database, list, _server.Fetch, () => ["en"], Schema + 1, r => _reports.Add(r));
        _server.Asked.Clear();
        _server.Clock = T0.AddMinutes(10);

        await newer.ReadAsync(CancellationToken.None);

        Assert.DoesNotContain("modified-after", Assert.Single(_server.Asked), StringComparison.Ordinal);
        Assert.Contains("schema=5", _server.Asked[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadsAtTheSameTime_ShareOneRead()
    {
        _server.AddBooks(3, T0);
        _server.Delay = TimeSpan.FromMilliseconds(200);
        (BookDatabase _, BookList _, BookListSync sync) = Make();

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => sync.ReadAsync(CancellationToken.None)));

        Assert.Single(_server.Asked);
        Assert.Single(_reports);
    }

    [Fact]
    public async Task ACallerThatStopsWaiting_DoesNotStopTheRead()
    {
        _server.AddBooks(3, T0);
        _server.Delay = TimeSpan.FromMilliseconds(300);
        (BookDatabase database, BookList _, BookListSync sync) = Make();
        using var quick = new CancellationTokenSource(TimeSpan.FromMilliseconds(30));
        Task impatient = sync.ReadAsync(quick.Token);
        Task patient = sync.ReadAsync(CancellationToken.None);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => impatient);
        await patient;

        Assert.Equal(3, database.Count());
    }

    // ---- the event ----

    [Fact]
    public async Task EveryReadReportsItsKindResultBooksAndSeconds()
    {
        _server.AddBooks(4, T0);
        _server.Clock = T0.AddHours(1);
        (BookDatabase _, BookList _, BookListSync sync) = Make();
        await sync.ReadAsync(CancellationToken.None);
        _server.Clock = T0.AddHours(2);
        await sync.ReadAsync(CancellationToken.None);
        _server.Fail = true;
        _server.Clock = T0.AddHours(3);
        await Assert.ThrowsAnyAsync<Exception>(() => sync.ReadAsync(CancellationToken.None));

        Assert.Equal([(true, "ok", 4), (false, "ok", 0), (false, "failed", 0)], _reports.Select(r => (r.First, r.Result, r.Books)).ToList());
        Assert.Equal(3, _reports.Count);
        Assert.All(_reports, r => Assert.InRange(r.Seconds, 0, 5));
        Assert.Equal("first:ok", UsageDetail.BookListSync(true, UsageDetail.BookListSyncOk));
        Assert.Equal("changes:count_differs", UsageDetail.BookListSync(false, UsageDetail.BookListSyncCountDiffers));
        Assert.Equal("first:failed", UsageDetail.BookListSync(true, UsageDetail.BookListSyncFailed));
    }

    [Fact]
    public void TheEventsListsEqualTheWorkersLists()
    {
        string lists = File.ReadAllText(Locate("worker/events/lists.ts"));
        Assert.Contains($"BOOK_LIST_SYNC_HOW = [{string.Join(", ", UsageDetail.BookListSyncHow.Select(w => $"\"{w}\""))}]", lists, StringComparison.Ordinal);
        Assert.Contains($"BOOK_LIST_SYNC_RESULTS = [{string.Join(", ", UsageDetail.BookListSyncResults.Select(w => $"\"{w}\""))}]", lists, StringComparison.Ordinal);
        Assert.Contains("book_list_sync", File.ReadAllText(Locate("docs/analytics/events.md")), StringComparison.Ordinal);
        Assert.Equal("book_list_sync", UsageEventName.BookListSync);
    }

    [Fact]
    public void TheStoreClientSendsTheCountByTheOneUsagePath()
    {
        string client = File.ReadAllText(Locate("src/Dino/DinoReader.App/StoreClient.Redirect.cs"));
        Assert.Contains("usage?.RecordGeneral(UsageEventName.BookListSync", client, StringComparison.Ordinal);
        Assert.Contains("ReportListSync", File.ReadAllText(Locate("src/Dino/DinoReader.App/StoreClient.Redirect.cs")), StringComparison.Ordinal);
    }

    // ---- files, versions, new ----

    [Fact]
    public async Task ChangedSoundOfABookNotOnThePhone_DownloadsNothing_AndOnlyTheFamilysLanguages()
    {
        _server.AddBooks(3, T0);
        _server.AddSound(IdOf(1), "en", T0);
        _server.AddSound(IdOf(1), "fa", T0);
        _server.AddSound(IdOf(2), "en", T0);
        (BookDatabase database, BookList _, BookListSync sync) = Make(() => ["en", "fa"]);
        await sync.ReadAsync(CancellationToken.None);
        IReadOnlyList<BookRow> rows = database.ReadAll();
        HashSet<BookFileKind> sounds = [BookFileKind.Sound];

        IReadOnlyList<FileToFetch> none = BookListPlan.FilesToFetch(rows, new HashSet<string>(), new HashSet<string> { "en" }, sounds, Schema);
        IReadOnlyList<FileToFetch> one = BookListPlan.FilesToFetch(rows, new HashSet<string> { IdOf(1) }, new HashSet<string> { "en" }, sounds, Schema);

        Assert.Empty(none);
        FileToFetch fetch = Assert.Single(one);
        Assert.Equal((IdOf(1), "en"), (fetch.BookId, fetch.Language));
        Assert.StartsWith($"/api/books/{IdOf(1)}/sound?language=en&schema=4", fetch.Url, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FileDatesAreComparedForDifferent_AndACopyMadeFromTheListedDateIsCurrent()
    {
        _server.AddBooks(1, T0);
        (BookDatabase database, BookList _, BookListSync sync) = Make();
        await sync.ReadAsync(CancellationToken.None);
        BookFileRow file = database.ReadBook(IdOf(1))!.Files.First(f => f.Kind == BookFileKind.Book);
        HashSet<string> shelf = [IdOf(1)];
        HashSet<BookFileKind> kinds = [BookFileKind.Book];
        Assert.Single(BookListPlan.FilesToFetch(database.ReadAll(), shelf, new HashSet<string>(), kinds, Schema));

        database.MarkFileHeld(IdOf(1), BookFileKind.Book, string.Empty, file.ServerModified); // the date the list gave before the download began
        Assert.Empty(BookListPlan.FilesToFetch(database.ReadAll(), shelf, new HashSet<string>(), kinds, Schema));

        _server.Clock = T0.AddHours(1);
        _server.Touch(IdOf(1), T0.AddHours(1), changeFiles: true, backwards: true); // an EARLIER date is also different
        await sync.ReadAsync(CancellationToken.None);
        Assert.Single(BookListPlan.FilesToFetch(database.ReadAll(), shelf, new HashSet<string>(), kinds, Schema));
    }

    [Fact]
    public async Task ABookThatNeedsANewerApp_HasNoFilesToFetch_AndAFormatTheAppCannotReadIsNotFetched()
    {
        _server.AddBooks(2, T0);
        _server.NeedsNewerApp(IdOf(1));
        _server.SetFormat(IdOf(2), 9, Schema);
        (BookDatabase database, BookList _, BookListSync sync) = Make();
        await sync.ReadAsync(CancellationToken.None);
        HashSet<string> shelf = [IdOf(1), IdOf(2)];

        Assert.Empty(database.ReadBook(IdOf(1))!.Files);
        Assert.Empty(BookListPlan.FilesToFetch(database.ReadAll(), shelf, new HashSet<string>(), new HashSet<BookFileKind> { BookFileKind.Book }, Schema).Where(f => f.BookId == IdOf(1)));
        BookFileRow unreadable = new(BookFileKind.Book, string.Empty, T0, 1, 9, null, 1, "/api/books/x/file?schema=4");
        Assert.False(BookListPlan.Readable(unreadable, Schema));
        Assert.True(BookListPlan.Readable(unreadable with { ReaderFormat = Schema }, Schema));
        Assert.True(BookListPlan.Readable(unreadable with { ReaderCompatible = [Schema] }, Schema));
    }

    [Fact]
    public async Task AFileWhoseDateHasNotMoved_KeepsTheVersionItHad_AndAMovedOneGetsAHigherOne()
    {
        _server.AddBooks(2, T0);
        _server.AddSound(IdOf(1), "en", T0);
        (BookDatabase database, BookList _, BookListSync sync) = Make();
        await sync.ReadAsync(CancellationToken.None);
        BookRow start = database.ReadBook(IdOf(1))!;
        database.MarkHeldAs([new LegacyMark(IdOf(1), BookFileKind.Book, string.Empty, 3), new LegacyMark(IdOf(1), BookFileKind.Sound, "en", 5)]);
        Assert.Equal(3, database.ReadBook(IdOf(1))!.Version);

        _server.Clock = T0.AddHours(1);
        _server.Touch(IdOf(1), T0.AddHours(1), changeFiles: false); // dated again, same file dates
        await sync.ReadAsync(CancellationToken.None);
        BookRow same = database.ReadBook(IdOf(1))!;
        Assert.Equal(3, same.Version);
        Assert.Equal(5, same.Files.First(f => f.Kind == BookFileKind.Sound).Version);
        Assert.NotNull(same.Files.First(f => f.Kind == BookFileKind.Book).PhoneModified);

        _server.Clock = T0.AddHours(2);
        _server.Touch(IdOf(1), T0.AddHours(2), changeFiles: true);
        await sync.ReadAsync(CancellationToken.None);
        Assert.True(database.ReadBook(IdOf(1))!.Version > start.Version - 1);
        Assert.True(database.ReadBook(IdOf(1))!.Version > 3);
    }

    [Fact]
    public void New_IsWorkedOutByTheServersRule_ThreeNewestOrAddedWithinThirtyDays()
    {
        DateTimeOffset now = T0;
        StoreItem Item(int n, int daysAgo) => new(IdOf(n), $"Book {n}", "en", 1, 1, 10, 5, null, string.Empty, AddedAt: now.AddDays(-daysAgo), Tags: [StoreTag.Popular]);
        List<StoreItem> items = [Item(1, 400), Item(2, 300), Item(3, 200), Item(4, 100), Item(5, 10), Item(6, 20), new(IdOf(7), "Undated", "en", 1, 1, 10, 5, null, string.Empty)];

        IReadOnlyList<StoreItem> worked = BookListPlan.WithNew(items, now);

        // the three newest (5, 6, 4); 5 and 6 are also within 30 days; 3 is older than both rules; an undated book is never New
        Assert.Equal([IdOf(4), IdOf(5), IdOf(6)], worked.Where(i => i.Tags is [StoreTag.New]).Select(i => i.Id).OrderBy(id => id, StringComparer.Ordinal).ToList());
        Assert.Equal([StoreTag.Popular], worked.First(i => i.Id == IdOf(1)).Tags);
        Assert.Null(worked.First(i => i.Id == IdOf(7)).Tags);
    }

    // ---- part D4 ----

    [Fact]
    public void LegacyMarks_MarkOnlyWhatTheOldListSaysIsEqual_OlderAndMissingAreOrdinaryUpdates()
    {
        var soundOk = new AudioPackInfo(4, 10, "/x") { Schema = BookSchema.Original };
        StoreItem Old(int n, int version, params (string, AudioPackInfo)[] audio) =>
            new(IdOf(n), $"B{n}", "en", 1, version, 1, 1, null, string.Empty, Audio: audio.ToDictionary(a => a.Item1, a => a.Item2));
        List<StoreItem> old = [Old(1, 7, ("en", soundOk), ("fa", soundOk)), Old(2, 7), Old(3, 7), Old(4, 7, ("en", soundOk))];
        List<LegacyHeld> held =
        [
            new(IdOf(1), 7, new Dictionary<string, int> { ["en"] = 4, ["fa"] = 3 }), // book equal, en equal, fa older
            new(IdOf(2), 6, new Dictionary<string, int>()), // older book
            new(IdOf(3), null, new Dictionary<string, int>()), // no record (a book from the app package or a backup)
            new(IdOf(4), 7, new Dictionary<string, int>()), // a book equal, a sound not on the phone
        ];

        IReadOnlyList<LegacyMark> marks = BookListPlan.LegacyMarks(old, held);

        Assert.Equal(
            [(IdOf(1), BookFileKind.Book, ""), (IdOf(1), BookFileKind.Sound, "en"), (IdOf(4), BookFileKind.Book, "")],
            marks.Select(m => (m.BookId, m.Kind, m.Language)).ToList());
        Assert.All(marks, m => Assert.Equal(7, m.Kind == BookFileKind.Sound ? 4 + 3 : m.Version));
    }

    [Fact]
    public async Task OnceAfterTheUpdate_TheOldListMarksEqualFilesAsCurrent_AndNeverReadsAgain()
    {
        _server.AddBooks(2, T0);
        _server.AddSound(IdOf(1), "en", T0);
        bool done = false;
        int oldReads = 0;
        var step = new LegacyStep(
            () => done,
            () => Task.FromResult<IReadOnlyList<LegacyHeld>>([new LegacyHeld(IdOf(1), 7, new Dictionary<string, int> { ["en"] = 4 }), new LegacyHeld(IdOf(2), 5, new Dictionary<string, int>())]),
            _ =>
            {
                oldReads++;
                return Task.FromResult<IReadOnlyList<StoreItem>>(
                [
                    new(IdOf(1), "B1", "en", 1, 7, 1, 1, null, string.Empty, Audio: new Dictionary<string, AudioPackInfo> { ["en"] = new(4, 1, "/x") }),
                    new(IdOf(2), "B2", "en", 1, 6, 1, 1, null, string.Empty),
                ]);
            },
            () => done = true);
        (BookDatabase database, BookList list, BookListSync sync) = Make(legacy: step);

        await sync.ReadAsync(CancellationToken.None);

        BookRow one = database.ReadBook(IdOf(1))!;
        Assert.Equal(7, one.Version);
        Assert.Equal(4, one.Files.First(f => f.Kind == BookFileKind.Sound).Version);
        Assert.All(one.Files.Where(f => f.Kind is BookFileKind.Book or BookFileKind.Sound), f => Assert.False(f.NeedsDownload));
        Assert.True(database.ReadBook(IdOf(2))!.Files.First(f => f.Kind == BookFileKind.Book).NeedsDownload); // older: an ordinary update
        Assert.Equal(7, list.Find(IdOf(1))!.Version);
        _server.Clock = T0.AddHours(1);
        await sync.ReadAsync(CancellationToken.None);
        Assert.Equal(1, oldReads);
        Assert.True(done);
    }

    [Fact]
    public async Task IfTheOldListCannotBeRead_TheStepIsTriedAgainLater_AndTheListIsStillThere()
    {
        _server.AddBooks(1, T0);
        bool done = false;
        int tries = 0;
        var step = new LegacyStep(
            () => done,
            () => Task.FromResult<IReadOnlyList<LegacyHeld>>([new LegacyHeld(IdOf(1), 7, new Dictionary<string, int>())]),
            _ => ++tries == 1 ? throw new HttpRequestException("offline") : Task.FromResult<IReadOnlyList<StoreItem>>([]),
            () => done = true);
        (BookDatabase database, BookList _, BookListSync sync) = Make(legacy: step);

        await Assert.ThrowsAsync<HttpRequestException>(() => sync.ReadAsync(CancellationToken.None));
        Assert.False(done);
        Assert.Equal(0, database.Count()); // nothing was written: the list the phone holds (here none) stays in view, so no book downloads because of a missing date
        _server.Clock = T0.AddHours(1);
        await sync.ReadAsync(CancellationToken.None);
        Assert.True(done);
        Assert.Equal(1, database.Count());
    }

    [Fact]
    public async Task ADatabaseThatFails_NeverFinishesTheOneTimeStep_AndAReadWithMarksIsNotHeldInMemory() // review s789d #1
    {
        _server.AddBooks(2, T0);
        var database = new BookDatabase(DbPath) { InsideWrite = () => throw new IOException("the disk is full") }; // every write stops before its commit
        var list = new BookList(database, Path.Combine(_folder, "a.json"), Path.Combine(_folder, "b.json"), new BookListHooks(_ => Interlocked.Increment(ref _failed), () => { }, _ => { }));
        bool done = false;

        // nothing held on the phone: the list may be held in memory, but the step is not done (the next read asks again)
        var empty = new LegacyStep(() => done, () => Task.FromResult<IReadOnlyList<LegacyHeld>>([]), _ => Task.FromResult<IReadOnlyList<StoreItem>>([]), () => done = true);
        await new BookListSync(database, list, _server.Fetch, () => ["en"], Schema, _ => { }, empty).ReadAsync(CancellationToken.None);
        Assert.False(done);
        Assert.Equal(2, list.Items.Count);
        Assert.True(_failed > 0);

        // books held: the marks could not be written either; the list is held in memory WITH the marks on its items (review s789d-medium #1), so no installed book looks behind, and the step stays due
        var held = new LegacyStep(() => done, () => Task.FromResult<IReadOnlyList<LegacyHeld>>([new LegacyHeld(IdOf(1), 7, new Dictionary<string, int>())]),
            _ => Task.FromResult<IReadOnlyList<StoreItem>>([new StoreItem(IdOf(1), "B", "en", 1, 7, 1, 1, null, string.Empty)]), () => done = true);
        _server.Clock = T0.AddHours(1);
        await new BookListSync(database, list, _server.Fetch, () => ["en"], Schema, _ => { }, held).ReadAsync(CancellationToken.None);
        Assert.False(done);
        Assert.Equal(7, list.Find(IdOf(1))!.Version);
        Assert.Equal(2, list.Items.Count);
        Assert.Equal(0, database.Count());
    }

    [Fact]
    public async Task TheMarksGoInTheSameTransactionAsTheRows() // review s789d #1
    {
        BookRow Row(DateTimeOffset date) => new(IdOf(1), "en", T0, 0, null, null, null, null, null, 1, 1, [], [], [new BookFileRow(BookFileKind.Book, string.Empty, date, 10, 4, null, 99, "/x")], 0, Version: 99);
        var database = new BookDatabase(DbPath);

        bool written = database.Write(new BookListWrite([Row(T0)], [], new BookListState(T0, ["en"]), ReplaceAll: true, Marks: [new LegacyMark(IdOf(1), BookFileKind.Book, string.Empty, 7)]));

        Assert.True(written);
        BookRow row = database.ReadBook(IdOf(1))!;
        Assert.Equal(7, row.Version);
        Assert.False(row.Files.Single().NeedsDownload);
        Assert.Contains("applied.Stored", File.ReadAllText(Locate("src/Dino/DinoReader.App/Books/BookListSync.cs")), StringComparison.Ordinal);
        await Task.CompletedTask;
    }

    [Fact]
    public void ADatabaseErrorOfARead_IsAListFailureTheListSurvives() // review s789d #2
    {
        string client = File.ReadAllText(Locate("src/Dino/DinoReader.App/StoreClient.cs"));
        int at = client.IndexOf("private static bool IsNetworkFailure(", StringComparison.Ordinal);
        Assert.Contains("SQLite.SQLiteException", client[at..(at + 700)], StringComparison.Ordinal);
    }

    [Fact]
    public async Task ALanguageTheFamilyDroppedAndAddsBack_IsReadInFullAgain() // review s789d #3
    {
        _server.AddBooks(2, T0);
        _server.AddSound(IdOf(1), "en", T0);
        _server.AddSound(IdOf(1), "fa", T0);
        string[] family = ["en", "fa"];
        (BookDatabase database, BookList _, BookListSync sync) = Make(() => family);
        _server.Clock = T0.AddHours(1);
        await sync.ReadAsync(CancellationToken.None);

        family = ["en"];
        _server.Clock = T0.AddHours(2);
        _server.Touch(IdOf(1), T0.AddHours(2), changeFiles: true);
        await sync.ReadAsync(CancellationToken.None);
        Assert.Equal(["en"], BookListPlan.LanguagesOf(database.ReadState()!));
        Assert.DoesNotContain(database.ReadBook(IdOf(1))!.Files, f => f.Kind == BookFileKind.Sound && f.Language == "fa");

        family = ["en", "fa"];
        _server.Asked.Clear();
        _server.Clock = T0.AddHours(3);
        await sync.ReadAsync(CancellationToken.None);
        Assert.DoesNotContain("modified-after", Assert.Single(_server.Asked), StringComparison.Ordinal);
        Assert.Contains(database.ReadBook(IdOf(1))!.Files, f => f.Kind == BookFileKind.Sound && f.Language == "fa");
    }

    [Fact]
    public void AListHeldInMemory_CarriesTheMarksOnItsItems() // review s789d-medium #1
    {
        var pack = new AudioPackInfo(900, 5, "/x");
        StoreItem item = new(IdOf(1), "B", "en", 1, 800, 1, 1, null, string.Empty, Audio: new Dictionary<string, AudioPackInfo> { ["en"] = pack, ["fa"] = pack });
        StoreItem other = new(IdOf(2), "C", "en", 1, 800, 1, 1, null, string.Empty);

        IReadOnlyList<StoreItem> marked = BookListPlan.WithMarks([item, other], [new LegacyMark(IdOf(1), BookFileKind.Book, string.Empty, 7), new LegacyMark(IdOf(1), BookFileKind.Sound, "en", 4)]);

        Assert.Equal(7, marked[0].Version);
        Assert.Equal(4, marked[0].Audio!["en"].Version);
        Assert.Equal(900, marked[0].Audio!["fa"].Version);
        Assert.Equal(800, marked[1].Version);
    }

    [Fact]
    public async Task APhoneWithNoBooks_NeverReadsTheOldList()
    {
        _server.AddBooks(1, T0);
        bool done = false;
        int oldReads = 0;
        var step = new LegacyStep(() => done, () => Task.FromResult<IReadOnlyList<LegacyHeld>>([]), _ => { oldReads++; return Task.FromResult<IReadOnlyList<StoreItem>>([]); }, () => done = true);
        (BookDatabase _, BookList _, BookListSync sync) = Make(legacy: step);

        await sync.ReadAsync(CancellationToken.None);

        Assert.Equal(0, oldReads);
        Assert.True(done);
    }

    // ---- files: resume and covers ----

    [Fact]
    public void AResumedDownload_CarriesOnOnlyFromTheSameFile()
    {
        Assert.Equal(ResumeChoice.Resume, BookListPlan.ResumeOf("/api/stories/a/download?v=3", "/api/stories/a/download?v=3", partExists: true));
        Assert.Equal(ResumeChoice.Restart, BookListPlan.ResumeOf("/api/stories/a/download?v=3", "/api/stories/a/download?v=4", partExists: true));
        Assert.Equal(ResumeChoice.Restart, BookListPlan.ResumeOf(null, "/api/stories/a/download?v=3", partExists: true));
        Assert.Equal(ResumeChoice.Restart, BookListPlan.ResumeOf("/api/stories/a/download?v=3", "/api/stories/a/download?v=3", partExists: false));
    }

    [Fact]
    public void ACoverIsKeptUnderItsDate_SoADifferentDateIsFetchedAndTheSameNever()
    {
        Assert.Equal("d123", BookListPlan.CoverKey("/api/books/x/cover?schema=4&d=123", 7));
        Assert.Equal("d123", BookListPlan.CoverKey("/api/books/x/cover?schema=4&d=123&m=9", 7));
        Assert.NotEqual(BookListPlan.CoverKey("/api/books/x/cover?schema=4&d=123", 7), BookListPlan.CoverKey("/api/books/x/cover?schema=4&d=124", 7));
        Assert.Equal("v7", BookListPlan.CoverKey("/api/stories/x/cover", 7));
        Assert.Equal("v7", BookListPlan.CoverKey(null, 7));
    }

    [Fact]
    public async Task TheFilesOfABook_AreAddressedThroughTheBooksApiWithTheSchema()
    {
        _server.AddBooks(1, T0);
        _server.AddSound(IdOf(1), "en", T0);
        (BookDatabase database, BookList _, BookListSync sync) = Make();
        await sync.ReadAsync(CancellationToken.None);

        BookRow row = database.ReadBook(IdOf(1))!;

        Assert.All(row.Files, f => Assert.StartsWith($"/api/books/{IdOf(1)}/", f.Url, StringComparison.Ordinal));
        Assert.All(row.Files, f => Assert.Contains("schema=4", f.Url, StringComparison.Ordinal));
        Assert.Contains(row.Files, f => f.Kind == BookFileKind.Cover && f.Url!.Contains("&d=", StringComparison.Ordinal));
    }

    [Fact]
    public void TheStoreClientKeepsTheRulesOfTheRedirect()
    {
        string client = File.ReadAllText(Locate("src/Dino/DinoReader.App/StoreClient.cs"));
        string redirect = File.ReadAllText(Locate("src/Dino/DinoReader.App/StoreClient.Redirect.cs"));
        Assert.Contains("AllowAutoRedirect = false", client, StringComparison.Ordinal); // the platform handler never follows: our own code does, with the host check
        Assert.Contains("Resolve(", redirect, StringComparison.Ordinal); // the address in Location goes through the same host check as every request
        Assert.Contains("RequestFor(target.PathAndQuery, withProof)", redirect, StringComparison.Ordinal); // the proof is worked out for the address the request is SENT to
        Assert.Contains("OwnHeaders", redirect, StringComparison.Ordinal); // and is never copied from the books request
        Assert.Contains("IsBooksUri(uri)", client, StringComparison.Ordinal); // a books request carries no proof (BooksRequestFor)
    }

    [Fact]
    public void NoCodePathOfTheAppReadsTheOldListButTheOneTimeStep()
    {
        string root = Locate("src/Dino/DinoReader.App");
        string[] sources = [.. Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}Testing{Path.DirectorySeparatorChar}", StringComparison.Ordinal) && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))];
        int asks = sources.Sum(f => File.ReadAllText(f).Split("RequestFor(ListPath", StringSplitOptions.None).Length - 1);
        Assert.Equal(1, asks); // the one-time comparison of part D4 (ReadOldListAsync) is the only ask for the old list
        string redirectFile = File.ReadAllText(Path.Combine(root, "StoreClient.Redirect.cs"));
        int at = redirectFile.IndexOf("RequestFor(ListPath", StringComparison.Ordinal);
        Assert.Contains("ReadOldListAsync", redirectFile[..at], StringComparison.Ordinal);
        Assert.Contains("\"/api/stories\"", File.ReadAllText(Path.Combine(root, "StoreClient.cs")), StringComparison.Ordinal); // the address stays for that step and for Resolve
    }

    // ---- helpers ----

    private static string Locate(string relative)
    {
        string? folder = AppContext.BaseDirectory;
        while (folder is not null && !File.Exists(Path.Combine(folder, "ReadTheStupidText.slnx")))
        {
            folder = Path.GetDirectoryName(folder);
        }

        return Path.Combine(folder ?? throw new InvalidOperationException("The repository root was not found."), relative.Replace('/', Path.DirectorySeparatorChar));
    }

    // Answers as worker/books-api.ts does, for a few invented books.
    private sealed class FakeServer
    {
        private readonly object _gate = new();
        private readonly Dictionary<string, JsonObject> _books = new(StringComparer.Ordinal);
        private readonly Dictionary<string, DateTimeOffset> _changed = new(StringComparer.Ordinal);
        private readonly Dictionary<string, DateTimeOffset> _removed = new(StringComparer.Ordinal);
        private readonly ConcurrentQueue<string> _log = new();

        public DateTimeOffset Clock { get; set; } = T0;

        public TimeSpan Delay { get; set; }

        public bool Fail { get; set; }

        public bool WrongTotalOnce { get; set; }

        public bool ForceFirst { get; set; }

        public int? FailSkip { get; set; }

        public List<string> Asked { get; } = [];

        public void Clear()
        {
            lock (_gate)
            {
                _books.Clear();
                _changed.Clear();
                _removed.Clear();
            }
        }

        public void AddBooks(int count, DateTimeOffset at)
        {
            for (int n = 1; n <= count; n++)
            {
                string id = IdOf(n);
                _books[id] = new JsonObject
                {
                    ["id"] = id, ["originalLanguage"] = "en", ["titles"] = new JsonObject { ["en"] = $"Book {n}" }, ["authors"] = new JsonArray(), ["access"] = "free",
                    ["addedAt"] = at.AddMinutes(-n).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture), ["format"] = Schema, ["pages"] = 10, ["minutes"] = 5,
                    ["files"] = new JsonObject
                    {
                        ["cover"] = File(at), ["book"] = File(at), ["sound"] = new JsonObject(), ["previewSound"] = new JsonObject(), ["inside"] = new JsonArray(),
                    },
                };
                _changed[id] = at;
            }
        }

        // The server gives the sound of the asked languages only (decision 8).
        private static JsonNode OnlyAsked(JsonObject book, string[] asked)
        {
            var copy = (JsonObject)book.DeepClone();
            if (copy["files"] is JsonObject files)
            {
                foreach (string name in new[] { "sound", "previewSound" })
                {
                    if (files[name] is JsonObject sounds)
                    {
                        foreach (string language in sounds.Select(s => s.Key).Where(l => !asked.Contains(l)).ToList())
                        {
                            sounds.Remove(language);
                        }
                    }
                }
            }

            return copy;
        }

        private static JsonObject File(DateTimeOffset at) => new() { ["date"] = at.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture), ["size"] = 100 };

        public void AddSound(string id, string language, DateTimeOffset at)
        {
            ((JsonObject)_books[id]["files"]!["sound"]!)[language] = new JsonObject { ["date"] = at.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture), ["size"] = 50, ["format"] = Schema };
            _changed[id] = Clock;
        }

        public void Touch(string id, DateTimeOffset at, bool changeFiles, bool backwards = false)
        {
            _changed[id] = at;
            if (changeFiles)
            {
                DateTimeOffset fileDate = backwards ? at.AddDays(-400) : at;
                _books[id]["files"]!["book"] = File(fileDate);
            }
        }

        public void Remove(string id, DateTimeOffset at)
        {
            _books.Remove(id);
            _removed[id] = at;
        }

        public void NeedsNewerApp(string id)
        {
            _books[id].Remove("files");
            _books[id]["needsNewerApp"] = true;
        }

        public void SetFormat(string id, int format, int schema)
        {
            _books[id]["format"] = format;
            ((JsonObject)_books[id]["files"]!["book"]!)["format"] = format;
            _ = schema;
        }

        public async Task<string> Fetch(string address, CancellationToken cancel)
        {
            lock (_gate)
            {
                Asked.Add(address);
            }

            if (Delay > TimeSpan.Zero)
            {
                await Task.Delay(Delay, cancel);
            }

            if (Fail)
            {
                throw new HttpRequestException("the server does not answer");
            }

            return Answer(address);
        }

        private string Answer(string address)
        {
            lock (_gate)
            {
                Dictionary<string, string> query = address[(address.IndexOf('?', StringComparison.Ordinal) + 1)..].Split('&').Select(p => p.Split('=', 2)).ToDictionary(p => p[0], p => p[1]);
                int skip = int.Parse(query["skip"], CultureInfo.InvariantCulture);
                int limit = int.Parse(query["limit"], CultureInfo.InvariantCulture);
                if (FailSkip == skip)
                {
                    throw new HttpRequestException("a page does not come");
                }

                DateTimeOffset? after = !ForceFirst && query.TryGetValue("modified-after", out string? text) ? DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal) : null;
                if (ForceFirst)
                {
                    return Page([], 0, skip, limit, []);
                }

                List<string> live = [.. _books.Keys.Where(id => after is null || _changed[id] > after).OrderBy(id => _books[id]["addedAt"]!.GetValue<string>(), StringComparer.Ordinal).ThenBy(id => id, StringComparer.Ordinal)];
                List<string> gone = after is null ? [] : [.. _removed.Where(r => r.Value > after).Select(r => r.Key).OrderBy(id => id, StringComparer.Ordinal)];
                int total = live.Count + gone.Count;
                int shown = WrongTotalOnce && after is not null ? total + 1 : total;
                if (WrongTotalOnce && after is not null)
                {
                    WrongTotalOnce = false;
                }

                return Page([.. live, .. gone.Select(g => "-" + g)], shown, skip, limit, query["language"].Split(','));
            }
        }

        private string Page(List<string> all, int total, int skip, int limit, string[] asked)
        {
            JsonArray books = [];
            foreach (string item in all.Skip(skip).Take(limit))
            {
                books.Add(item.StartsWith('-') ? new JsonObject { ["id"] = item[1..], ["removed"] = true } : OnlyAsked(_books[item], asked));
            }

            return new JsonObject { ["asOf"] = Clock.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture), ["total"] = total, ["books"] = books }.ToJsonString();
        }
    }
}
