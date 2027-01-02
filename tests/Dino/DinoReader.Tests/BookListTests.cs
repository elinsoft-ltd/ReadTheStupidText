using System.Collections;
using System.Reflection;
using DinoReader.BookStorage;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 789 C1 to C4: the store list in the book database, on real SQLite files, each test in its own temporary folder. Every field of today's list item survives a write and a read; an empty, broken or half
/// answer keeps the old list; the old saved file is moved once and deleted; search, filters and author pages give today's results from the rows; only changed books are reported; a removed book goes.
/// The books are invented.
/// </summary>
public sealed class BookListTests : IDisposable
{
    private static readonly DateTimeOffset T0 = new(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "book-list-" + Guid.NewGuid().ToString("N"));
    private readonly List<string> _logs = [];
    private int _failed;
    private int _unusable;

    public BookListTests() => Directory.CreateDirectory(_folder);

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

    private string OldListing => Path.Combine(_folder, "store-listing.json");

    private string OldShelf => Path.Combine(_folder, "store-shelf.json");

    private BookList NewList(BookDatabase? database = null) => new(database ?? new BookDatabase(DbPath), OldListing, OldShelf,
        new BookListHooks(_ => Interlocked.Increment(ref _failed), () => Interlocked.Increment(ref _unusable), line => { lock (_logs) { _logs.Add(line); } }));

    private static string IdOf(int n) => $"{n:x32}";

    private static StoreItem Plain(int n, string? title = null, StoreTag[]? tags = null) =>
        new(IdOf(n), title ?? $"Made-up book {n}", "en", 1, 2, 10, 5, $"/api/stories/{IdOf(n)}/cover", $"/api/stories/{IdOf(n)}/download", AgeMin: 1, AgeMax: 5, Tags: tags, AddedAt: T0.AddDays(n));

    // A book with every field of StoreItem set.
    private static StoreItem Full() => new(
        IdOf(99), "The Three Pigs", "en", 2, 7, 12, 6, "/api/stories/c/cover", "/api/stories/c/download", "Story: A. Pictures: B.",
        3, 7, "Ann Author", new Dictionary<string, string> { ["en"] = "The Three Pigs", ["fa"] = "سه بچه خوک" },
        new Dictionary<string, string> { ["en"] = "Story: A.", ["fa"] = "داستان: آ" },
        new Dictionary<string, AudioPackInfo>
        {
            ["en"] = new(3, 1_000, "/api/stories/c/audio/en") { Schema = new BookSchema(4, [3, 2]) },
            ["fa"] = new(5, null, "/api/stories/c/audio/fa"),
        },
        [StoreTag.KidsFavourite, StoreTag.Popular], 2_500_000,
        BookSale.Paid, "uk.sirous.dinoreader.book.pigs", ["uk.sirous.dinoreader.book.pigs", "uk.sirous.dinoreader.plus"],
        "/api/stories/c/hd", 9_000_000, "/api/stories/c/quick", 900_000,
        2_400_000, T0.AddDays(3),
        "group-1", "uk.sirous.dinoreader.price.pigs",
        new Dictionary<string, string> { ["en"] = "Three pigs build houses.", ["fa"] = "سه خوک خانه می‌سازند." }, [StoreTheme.FairyTales, StoreTheme.Animals],
        "/api/stories/c/preview", new Dictionary<string, AudioPackInfo> { ["en"] = new(1, 500, "/api/stories/c/preview-audio/en") { Schema = new BookSchema(2, []) } },
        ["Ann Author", "Bo Writer"], new Dictionary<string, string> { ["en"] = "https://example.com/pigs-en", ["fa"] = "https://example.com/pigs-fa" },
        new Dictionary<string, IReadOnlyDictionary<string, string>> { ["Ann Author"] = new Dictionary<string, string> { ["en"] = "Ann Author", ["fa"] = "آن" } });

    // A text that says what a value holds, with no order in a map and no difference between none and empty.
    private static string Canon(object? value) => value switch
    {
        null => "null",
        string text => $"\"{text}\"",
        IDictionary map => map.Count == 0 ? "null" : "{" + string.Join(",", map.Keys.Cast<object>().OrderBy(k => k.ToString(), StringComparer.Ordinal).Select(k => $"{k}:{Canon(map[k])}")) + "}",
        IEnumerable list => list.Cast<object?>().Any() ? "[" + string.Join(",", list.Cast<object?>().Select(Canon)) + "]" : "null",
        DateTimeOffset time => time.UtcTicks.ToString(),
        ValueType or Enum => value.ToString()!,
        _ => "{" + string.Join(",", value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.GetIndexParameters().Length == 0).Select(p => $"{p.Name}:{Canon(p.GetValue(value))}")) + "}",
    };

    [Fact]
    public void The_full_item_sets_every_field()
    {
        StoreItem full = Full();

        IEnumerable<string> unset = typeof(StoreItem).GetConstructors().Single().GetParameters()
            .Where(p => typeof(StoreItem).GetProperty(p.Name!)!.GetValue(full) is null).Select(p => p.Name!);

        Assert.Empty(unset); // a field added to StoreItem later must be added to Full() and to the tables, or this fails
    }

    [Fact]
    public async Task Every_field_of_a_list_item_survives_a_write_and_a_read_in_a_new_process()
    {
        StoreItem full = Full();
        await NewList().ReplaceAsync([full, Plain(1)], 1000);

        IReadOnlyList<StoreItem> back = await NewList().GetAsync(); // a fresh owner on the same file, as after a restart

        Assert.Equal(2, back.Count);
        Assert.Equal(Canon(Plain(1)), Canon(back.Single(i => i.Id == IdOf(1))));
        Assert.Equal(Canon(full), Canon(back.Single(i => i.Id == full.Id)));
    }

    [Fact]
    public async Task The_list_keeps_its_own_order_tagged_books_first_and_not_the_shelf_order()
    {
        StoreItem tagged = Plain(5, tags: [StoreTag.Popular]);
        await NewList().ReplaceAsync([tagged, Plain(3), Plain(1)], 1000);

        Assert.Equal([IdOf(5), IdOf(3), IdOf(1)], (await NewList().GetAsync()).Select(i => i.Id));
    }

    [Fact]
    public async Task An_empty_answer_an_answer_over_the_cap_and_a_book_less_list_leave_the_old_list()
    {
        BookList list = NewList();
        await list.ReplaceAsync([Plain(1), Plain(2)], 1000);

        Assert.Same(ListChange.None, await list.ReplaceAsync([], 20));
        Assert.Same(ListChange.None, await list.ReplaceAsync([Plain(3)], (int)KnownListing.MaxListBytes + 1));

        Assert.Equal([IdOf(1), IdOf(2)], list.Items.Select(i => i.Id));
        Assert.Equal([IdOf(1), IdOf(2)], (await NewList().GetAsync()).Select(i => i.Id));
    }

    [Fact]
    public async Task A_write_that_stops_before_the_commit_leaves_the_old_rows_and_the_shop_works_from_the_live_answer()
    {
        var database = new BookDatabase(DbPath);
        BookList list = NewList(database);
        await list.ReplaceAsync([Plain(1), Plain(2)], 1000);

        database.InsideWrite = () => throw new InvalidOperationException("stop before the commit");
        ListChange change = await list.ReplaceAsync([Plain(7), Plain(8), Plain(9)], 1000);
        database.InsideWrite = null;

        Assert.Equal(1, _failed); // counted once as a store fallback
        Assert.Equal([IdOf(7), IdOf(8), IdOf(9)], list.Items.Select(i => i.Id)); // the shop has the live answer
        Assert.Equal([IdOf(1), IdOf(2)], (await NewList().GetAsync()).Select(i => i.Id)); // the file holds the old list
        Assert.Equal(3, change.ChangedIds.Count);
        Assert.Equal(2, change.RemovedIds.Count);
    }

    [Fact]
    public async Task A_database_that_cannot_be_made_never_stops_the_list_and_is_counted()
    {
        string blocker = Path.Combine(_folder, "blocker");
        await File.WriteAllTextAsync(blocker, "a file where a folder is needed", TestContext.Current.CancellationToken);
        BookList list = NewList(new BookDatabase(Path.Combine(blocker, "books.db")));

        Assert.Empty(await list.GetAsync());
        Assert.True(list.IsSettled);
        await list.ReplaceAsync([Plain(1)], 1000);

        Assert.Equal([IdOf(1)], list.Items.Select(i => i.Id)); // the shop works from the live answer
        Assert.True(_failed >= 2);
    }

    [Fact]
    public async Task A_removed_book_leaves_the_database_and_only_changed_books_are_reported()
    {
        BookList list = NewList();
        await list.ReplaceAsync([Plain(1), Plain(2), Plain(3)], 1000);

        ListChange same = await list.ReplaceAsync([Plain(1), Plain(2), Plain(3)], 1000);
        ListChange change = await list.ReplaceAsync([Plain(1), Plain(2, title: "A new title")], 1000);

        Assert.True(same.IsEmpty);
        Assert.Equal([IdOf(2)], change.ChangedIds);
        Assert.Equal([IdOf(3)], change.RemovedIds);
        Assert.Equal([IdOf(1), IdOf(2)], (await NewList().GetAsync()).Select(i => i.Id));
        Assert.Equal("A new title", list.Find(IdOf(2))!.Title);
    }

    [Fact]
    public async Task A_moved_order_is_reported_without_any_changed_book()
    {
        BookList list = NewList();
        await list.ReplaceAsync([Plain(1), Plain(2)], 1000);

        ListChange change = await list.ReplaceAsync([Plain(2), Plain(1)], 1000);

        Assert.Empty(change.ChangedIds);
        Assert.True(change.OrderMoved);
    }

    [Fact]
    public async Task Two_books_with_one_id_keep_the_later_in_the_earlier_place()
    {
        BookList list = NewList();

        await list.ReplaceAsync([Plain(1), Plain(2), Plain(1, title: "Again")], 1000);

        Assert.Equal([IdOf(1), IdOf(2)], list.Items.Select(i => i.Id));
        Assert.Equal("Again", list.Find(IdOf(1))!.Title);
    }

    [Fact]
    public async Task Nothing_is_read_until_started_or_asked_and_the_read_happens_once()
    {
        BookList list = NewList();
        Assert.False(list.IsLoaded);
        Assert.Empty(list.Items); // a synchronous ask never waits and never opens the database
        Assert.False(File.Exists(DbPath));

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => list.GetAsync()));

        Assert.True(list.IsLoaded);
        Assert.Single(_logs, line => line.StartsWith("[BookDatabase] first open", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Two_readers_keep_the_old_list_while_a_write_is_inside_its_transaction()
    {
        var database = new BookDatabase(DbPath);
        BookList list = NewList(database);
        await list.ReplaceAsync([Plain(1)], 1000);
        using var inside = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        database.InsideWrite = () =>
        {
            inside.Set();
            release.Wait(Patience);
        };

        Task<ListChange> writing = list.ReplaceAsync([Plain(2), Plain(3)], 1000);
        Assert.True(inside.Wait(Patience, TestContext.Current.CancellationToken));
        IReadOnlyList<string> fromMemory = [.. list.Items.Select(i => i.Id)];
        IReadOnlyList<string> fromFile = [.. new BookDatabase(DbPath).ReadAll().Select(r => r.Id)];
        release.Set();
        await writing;

        Assert.Equal([IdOf(1)], fromMemory);
        Assert.Equal([IdOf(1)], fromFile);
        Assert.Equal([IdOf(2), IdOf(3)], list.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task Two_hundred_books_are_written_and_read_and_a_second_identical_read_changes_nothing()
    {
        List<StoreItem> books = [.. Enumerable.Range(200, 199).Select(n => Plain(n)), Full()];
        BookList list = NewList();

        ListChange first = await list.ReplaceAsync(books, 2_800_000);
        ListChange second = await list.ReplaceAsync(books, 2_800_000);

        Assert.Equal(200, first.ChangedIds.Count);
        Assert.True(second.IsEmpty);
        Assert.Equal(200, (await NewList().GetAsync()).Count);
    }

    [Fact]
    public async Task Search_filters_and_author_pages_give_the_same_results_from_the_rows_as_from_the_parsed_list()
    {
        List<StoreItem> parsed = [Full(), Plain(1), Plain(2, title: "Pigs and wolves"), Plain(3, tags: [StoreTag.Popular])];
        await NewList().ReplaceAsync(parsed, 1000);
        IReadOnlyList<StoreItem> rows = await NewList().GetAsync();
        IReadOnlyList<string> languages = ["en", "fa"];

        Assert.Equal(Canon(StoreSearch.Run(parsed, "pigs", languages)), Canon(StoreSearch.Run(rows, "pigs", languages)));
        Assert.Equal(Canon(StoreSearch.Run(parsed, "سه", languages)), Canon(StoreSearch.Run(rows, "سه", languages)));
        Assert.Equal(StoreSearch.WritersOf(parsed), StoreSearch.WritersOf(rows));
        Assert.Equal(StoreSearch.NameIn(parsed, "Ann Author", "fa"), StoreSearch.NameIn(rows, "Ann Author", "fa"));
        StoreFilterSelection ages = new([StoreChoice.Age(1, 5)]);
        Assert.Equal(StoreFilter.Apply(parsed, ages).Select(i => i.Id), StoreFilter.Apply(rows, ages).Select(i => i.Id));
        StoreFilterSelection author = new([StoreChoice.Author("Bo Writer")]);
        Assert.Equal(StoreFilter.Apply(parsed, author).Select(i => i.Id), StoreFilter.Apply(rows, author).Select(i => i.Id));
        Assert.Equal(parsed.Select(i => i.TitleIn("fa")), rows.Select(i => i.TitleIn("fa"))); // the language fallback is the item's own rule, unchanged
        Assert.Equal(parsed.Select(i => i.BlurbIn("de")), rows.Select(i => i.BlurbIn("de")));
    }

    [Fact]
    public async Task The_fixture_of_the_test_store_is_shown_and_never_written()
    {
        BookList list = NewList();
        await list.ReplaceAsync([Plain(1)], 1000);

        list.Hold([Plain(50), Plain(51)]);

        Assert.Equal([IdOf(50), IdOf(51)], list.Items.Select(i => i.Id));
        Assert.Equal([IdOf(1)], (await NewList().GetAsync()).Select(i => i.Id));
    }

    private const string OldFile = """
        {"stories":[
        {"id":"c0000000000000000000000000000003","title":"C","language":"en","schemaVersion":1,"version":1,"downloadUrl":"https://x/c","tags":["Popular"]},
        {"id":"a0000000000000000000000000000001","title":"A","language":"en","schemaVersion":1,"version":1,"downloadUrl":"https://x/a","authors":["Ann Author"]},
        {"id":"b0000000000000000000000000000002","title":"B","language":"en","schemaVersion":1,"version":1,"downloadUrl":"https://x/b"}]}
        """;

    [Fact]
    public async Task A_good_old_file_is_moved_into_the_database_once_and_both_old_files_are_deleted()
    {
        await File.WriteAllTextAsync(OldListing, OldFile, TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(OldShelf, "{}", TestContext.Current.CancellationToken);

        IReadOnlyList<StoreItem> read = await NewList().GetAsync();

        Assert.Equal(KnownListing.ParseSaved(OldFile)!.Values.Select(i => i.Id), read.Select(i => i.Id)); // the saved order
        Assert.False(File.Exists(OldListing));
        Assert.False(File.Exists(OldShelf));
        Assert.Equal(3, new BookDatabase(DbPath).Count());
        Assert.Contains(_logs, line => line.Contains("source=moved file", StringComparison.Ordinal));
        Assert.Equal(0, _unusable);
    }

    [Fact]
    public async Task Callers_that_ask_while_the_move_runs_all_get_the_moved_list()
    {
        await File.WriteAllTextAsync(OldListing, OldFile, TestContext.Current.CancellationToken);
        BookList list = NewList();

        IReadOnlyList<StoreItem>[] answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => list.GetAsync()));

        Assert.All(answers, answer => Assert.Equal(3, answer.Count));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"stories\":[{\"id\":\"pi")]
    [InlineData("")]
    public async Task An_unreadable_old_file_is_deleted_and_counted_and_leaves_an_empty_list(string text)
    {
        await File.WriteAllTextAsync(OldListing, text, TestContext.Current.CancellationToken);

        IReadOnlyList<StoreItem> read = await NewList().GetAsync();

        Assert.Empty(read);
        Assert.False(File.Exists(OldListing));
        Assert.Equal(1, _unusable);
        Assert.Equal(0, _failed);
    }

    [Fact]
    public async Task No_old_file_is_a_plain_read_and_nothing_is_counted()
    {
        IReadOnlyList<StoreItem> read = await NewList().GetAsync();

        Assert.Empty(read);
        Assert.Equal(0, _unusable);
        Assert.Equal(0, _failed);
        Assert.Contains(_logs, line => line.Contains("source=database", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_crash_between_the_write_and_the_delete_repeats_harmlessly()
    {
        await File.WriteAllTextAsync(OldListing, OldFile, TestContext.Current.CancellationToken);
        await NewList().GetAsync();
        await File.WriteAllTextAsync(OldListing, OldFile, TestContext.Current.CancellationToken); // the delete did not happen: the file is back, the database already holds the list

        IReadOnlyList<StoreItem> again = await NewList().GetAsync();

        Assert.Equal(3, again.Count);
        Assert.False(File.Exists(OldListing));
        Assert.Equal(3, new BookDatabase(DbPath).Count());
    }

    [Fact]
    public async Task A_live_list_already_in_the_database_is_never_overwritten_by_the_old_file()
    {
        await NewList().ReplaceAsync([Plain(1), Plain(2)], 1000);
        await File.WriteAllTextAsync(OldListing, OldFile, TestContext.Current.CancellationToken);

        IReadOnlyList<StoreItem> read = await NewList().GetAsync();

        Assert.Equal([IdOf(1), IdOf(2)], read.Select(i => i.Id));
        Assert.False(File.Exists(OldListing));
    }

    [Fact]
    public async Task A_live_read_during_the_move_is_not_undone_by_it()
    {
        await File.WriteAllTextAsync(OldListing, OldFile, TestContext.Current.CancellationToken);
        BookList list = NewList();

        await list.ReplaceAsync([Plain(1)], 1000); // waits for the move, then replaces the moved list

        Assert.Equal([IdOf(1)], (await NewList().GetAsync()).Select(i => i.Id));
    }

    [Fact]
    public void The_live_flag_is_set_only_after_the_list_in_view_is_the_live_one()
    {
        string client = SourceText.Read("src/Dino/DinoReader.App/StoreClient.cs");
        string ask = SourceText.BodyOf(client, "AskListAsync");

        int replaced = ask.IndexOf("await _books.ReplaceAsync(readable", StringComparison.Ordinal);
        int flagged = ask.IndexOf("_liveListingRead = true; // only after", StringComparison.Ordinal);

        Assert.True(replaced > 0 && flagged > replaced, "a reader that sees LiveListingRead must find the live books in view (review s789c-high #1)");
    }

    [Fact]
    public async Task A_database_of_another_layout_is_made_again_and_read_empty()
    {
        await File.WriteAllBytesAsync(DbPath, [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20], TestContext.Current.CancellationToken);

        IReadOnlyList<StoreItem> read = await NewList().GetAsync();
        await NewList().ReplaceAsync([Plain(1)], 1000);

        Assert.Empty(read);
        Assert.Equal(0, _failed);
        Assert.Equal([IdOf(1)], (await NewList().GetAsync()).Select(i => i.Id));
    }
}
