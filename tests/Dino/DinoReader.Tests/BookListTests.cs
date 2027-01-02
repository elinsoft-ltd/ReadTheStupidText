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

        IReadOnlyList<StoreItem> back = [.. new BookDatabase(DbPath).ReadAll().Select(BookItemMap.ToItem)]; // every column of the file, as a restart finds it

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
        Assert.False(list.IsSettled);
        Assert.Empty(list.Items); // a synchronous ask never waits and never opens the database
        Assert.False(File.Exists(DbPath));

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => list.GetAsync()));

        Assert.True(list.IsSettled);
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

    // A list with what the shop's rules look at: writers in several scripts and spellings, a traditional tale, one book with two writers, all kinds of ages, lengths, tags, themes, paperbacks and texts, free and sold.
    private static List<StoreItem> Shop()
    {
        StoreItem aesop = Plain(2, title: "Pigs and wolves", tags: [StoreTag.Popular, StoreTag.New]) with
        {
            Author = " Aesop ", Minutes = 12, AgeMin = 5, AgeMax = 6, Themes = [StoreTheme.Animals], Titles = new Dictionary<string, string> { ["en"] = "Pigs and wolves", ["de"] = "Schweine und Wölfe" },
            Paperbacks = new Dictionary<string, string> { ["en"] = "https://www.amazon.com/dp/B0AAAAAAA1" },
            AuthorTranslations = new Dictionary<string, IReadOnlyDictionary<string, string>> { ["Aesop"] = new Dictionary<string, string> { ["fa"] = "ازوپ" } },
        };
        StoreItem traditional = Plain(3, title: "An old tale") with { Authors = ["Traditional", "Ann Author"], AddedAt = null, Themes = [StoreTheme.Animals, StoreTheme.Bedtime] };
        StoreItem swedish = Plain(4, title: "Sagan om natten") with { Language = "sv", Authors = ["ANN AUTHOR"], Minutes = null, AgeMin = null, AgeMax = null, Sale = BookSale.Paid, UnlockedBy = ["uk.sirous.dinoreader.plus"] };
        return [Full(), Plain(1, tags: [StoreTag.Popular]) with { Themes = [StoreTheme.Animals], CreditsByLanguage = new Dictionary<string, string> { ["fa"] = "داستان" }, Credits = "Story: C." }, aesop, traditional, swedish, Plain(5) with { SchemaVersion = 9999 }];
    }

    private static readonly string[] StoryLanguages = ["en", "fa", "de", "sv"];

    [Theory]
    [InlineData("pig")]
    [InlineData("سه")]
    [InlineData("schw")]
    [InlineData("ann")]
    [InlineData("ازو")]
    [InlineData("natt")]
    [InlineData("traditional")]
    [InlineData("no such words")]
    [InlineData(" ")]
    public async Task The_search_finds_the_same_in_its_own_columns_as_in_the_whole_list(string typed)
    {
        List<StoreItem> whole = Shop();
        BookList list = NewList();
        await list.ReplaceAsync(whole, 1000);
        IReadOnlyList<StoreItem> texts = (await list.ShopAsync()).Texts;

        foreach (string first in StoryLanguages)
        {
            string[] languages = [first, .. StoryLanguages.Where(l => l != first)];
            Assert.Equal(Found(StoreSearch.Run(whole, typed, languages)), Found(StoreSearch.Run(texts, typed, languages)));
            Assert.Equal(Canon(StoreFilter.AuthorPick(whole, typed, languages)), Canon(StoreFilter.AuthorPick(texts, typed, languages)));
        }
    }

    // What the page draws of a result: the writers, and each story's id, language, title, mark and writers' names.
    private static string Found(StoreSearch.Result result) => Canon(result.Authors) + Canon(result.Stories.Select(hit =>
        new object?[] { hit.Item.Id, hit.Item.Language, hit.Language, hit.Title, hit.Mark, hit.Item.AuthorNames.Select(name => StoreSearch.NameIn([hit.Item], name, hit.Language)) }).ToList());

    [Fact]
    public async Task An_authors_page_lists_and_sorts_the_same_books_from_the_searchs_columns()
    {
        List<StoreItem> whole = Shop();
        BookList list = NewList();
        await list.ReplaceAsync(whole, 1000);
        IReadOnlyList<StoreItem> texts = (await list.ShopAsync()).Texts;

        Assert.Equal(StoreSearch.WritersOf(whole), StoreSearch.WritersOf(texts));
        foreach (string writer in new[] { "Ann Author", "ann author", "Aesop", "Bo Writer", "Traditional", "Nobody" })
        {
            foreach (string language in StoryLanguages)
            {
                Assert.Equal(PageText(whole, writer, language), PageText(texts, writer, language));
            }
        }
    }

    private static string PageText(IReadOnlyList<StoreItem> items, string writer, string language) =>
        StoreAuthors.PageOf(items, writer, language) is not { } page ? "no page"
            : string.Join('|', page.Writer, page.Name, page.Original, string.Join(';', Enum.GetValues<AuthorSort>().Select(sort => string.Join(',', StoreAuthors.Sorted(page.Books, sort, language).Select(i => i.Id + StoreAuthors.TitleShown(i, language))))));

    [Fact]
    public async Task Every_filter_and_home_row_gives_the_same_books_from_the_shops_columns()
    {
        List<StoreItem> whole = Shop();
        BookList list = NewList();
        await list.ReplaceAsync(whole, 1000);
        IReadOnlyList<StoreItem> rows = (await list.ShopAsync()).Items;

        foreach (string language in StoryLanguages)
        {
            var context = new StoreFilterContext(language, new HashSet<string> { IdOf(4) });
            StoreOffer offered = StoreFilter.Offered(whole, i => i, _ => false, StoreFilterSelection.None, context);
            StoreOffer fromRows = StoreFilter.Offered(rows, i => i, _ => false, StoreFilterSelection.None, context);
            StoreChoice[] choices = [.. Enum.GetValues<StoreFilterGroup>().SelectMany(offered.In)];
            Assert.Equal(choices, Enum.GetValues<StoreFilterGroup>().SelectMany(fromRows.In));
            Assert.Contains(choices, choice => choice.Group == StoreFilterGroup.Paperback);
            Assert.All(choices, choice => Assert.Equal(Ids(StoreFilter.Apply(whole, new([choice]), null, context)), Ids(StoreFilter.Apply(rows, new([choice]), null, context))));
            Assert.Equal(HomeText(whole, context), HomeText(rows, context));
        }
    }

    private static string HomeText(IReadOnlyList<StoreItem> items, StoreFilterContext context)
    {
        StoreHomePlan<StoreItem> plan = StoreHome.Plan(items, i => i, [IdOf(3)], context.IsOnOffer, i => StoreFilter.HasPaperback(i, context.Language));
        return string.Join('|', Ids(plan.Free), Ids(plan.OnOffer), Ids(plan.Paperbacks), string.Join(';', plan.Highlights.Select(row => row.Kind + Ids(row.Books))), string.Join(',', plan.Tiles));
    }

    private static string Ids(IEnumerable<StoreItem> items) => string.Join(',', items.Select(i => i.Id));

    [Fact]
    public async Task The_cards_and_the_book_page_say_the_same_words_in_a_language_with_and_without_its_own_text()
    {
        List<StoreItem> whole = Shop();
        BookList list = NewList();
        await list.ReplaceAsync(whole, 1000);
        IReadOnlyList<StoreItem> rows = (await list.ShopAsync()).Items;

        foreach ((StoreItem item, StoreItem row) in whole.Zip(rows))
        {
            StoreItem page = BookItemMap.WithDetails(row, (await list.DetailsAsync(item.Id))!);
            foreach (string language in StoryLanguages)
            {
                ShopStoryLanguage.BookText asked = ShopStoryLanguage.TextOf(item, language, "en");
                Assert.Equal(asked with { Blurb = null }, ShopStoryLanguage.TextOf(row, language, "en")); // the card has no description to show
                Assert.Equal(asked, ShopStoryLanguage.TextOf(page, language, "en"));
                Assert.Equal(item.PaperbackFor(language), row.PaperbackFor(language));
                Assert.Equal(Canon(item.AudioIn(language)), Canon(page.AudioIn(language)));
                Assert.Equal(Canon(item.PreviewAudioIn(language)), Canon(page.PreviewAudioIn(language)));
            }

            Assert.Equal(item.PageCount, page.PageCount);
            Assert.Equal(Ids(BookPageRows.IfYouLike(item, whole, [])), Ids(BookPageRows.IfYouLike(row, rows, [])));
            Assert.Equal(Ids(BookPageRows.SameAuthor(item, whole)), Ids(BookPageRows.SameAuthor(row, rows)));
            Assert.Equal(item.HasPreview, row.HasPreview);
        }
    }

    // The names of the StoreItem fields that hold something.
    private static IEnumerable<string> Filled(StoreItem item) => typeof(StoreItem).GetConstructors().Single().GetParameters()
        .Select(p => typeof(StoreItem).GetProperty(p.Name!)!).Where(p => p.GetValue(item) is not (null or "" or 0)).Select(p => p.Name);

    private static void AssertHoldsOnly(StoreItem read, params string[] fields)
    {
        StoreItem full = Full();
        Assert.Equal(fields.Order(), Filled(read).Where(name => name != nameof(StoreItem.Sale) || read.Sale != BookSale.Free).Order());
        Assert.All(fields, name => Assert.Equal(Canon(typeof(StoreItem).GetProperty(name)!.GetValue(full)), Canon(typeof(StoreItem).GetProperty(name)!.GetValue(read))));
    }

    [Fact]
    public async Task Each_query_gives_only_the_columns_its_reader_uses()
    {
        BookList list = NewList();
        await list.ReplaceAsync([Full(), Plain(1)], 1000);
        ShopList shop = await list.ShopAsync();

        AssertHoldsOnly(list.Find(Full().Id)!, "Id", "Title", "Language", "SchemaVersion", "Version", "CoverUrl", "DownloadUrl", "Titles", "Audio", "Bytes", "Sale", "ProductId", "UnlockedBy",
            "HdDownloadUrl", "HdBytes", "QuickDownloadUrl", "QuickBytes", "ListedBytes", "PriceGroup", "PriceProductId");
        AssertHoldsOnly(shop.Items[0], "Id", "Title", "Language", "SchemaVersion", "Version", "Minutes", "CoverUrl", "DownloadUrl", "Credits", "AgeMin", "AgeMax", "Author", "Titles", "CreditsByLanguage", "Tags", "Sale",
            "ProductId", "UnlockedBy", "AddedAt", "PriceGroup", "PriceProductId", "Themes", "PreviewUrl", "Authors", "Paperbacks");
        AssertHoldsOnly(shop.Texts[0], "Id", "Title", "Language", "SchemaVersion", "Author", "Titles", "Tags", "AddedAt", "Authors", "AuthorTranslations");
        AssertHoldsOnly((await list.DetailsAsync(Full().Id))!, "Id", "PageCount", "Audio", "Blurbs", "PreviewAudio");
        Assert.Equal([Full().Id, IdOf(1)], shop.Items.Select(i => i.Id));
        Assert.Equal([Full().Id, IdOf(1)], shop.Texts.Select(i => i.Id));
        Assert.Null(await list.DetailsAsync(IdOf(77)));
        Assert.Null((await NewList().GetAsync())[0].Blurbs); // the view after a restart is the same small one
    }

    [Fact]
    public async Task The_view_in_memory_answers_the_price_the_proof_and_the_sound_as_the_whole_list_does()
    {
        List<StoreItem> whole = Shop();
        BookList list = NewList();
        await list.ReplaceAsync(whole, 1000);
        var prices = new Dictionary<string, string> { ["uk.sirous.dinoreader.book.pigs"] = "£2.99", ["uk.sirous.dinoreader.price.pigs"] = "£1.99" };

        foreach (StoreItem item in whole)
        {
            StoreItem known = list.Find(item.Id)!;
            Assert.Equal(BookAccess.PriceOf(item, prices), BookAccess.PriceOf(known, prices));
            Assert.Equal(BookAccess.OnlyInPlus(item), BookAccess.OnlyInPlus(known));
            Assert.Equal(BookAccess.BuyProductOf(item), BookAccess.BuyProductOf(known));
            Assert.All(StoryLanguages, language => Assert.Equal(Canon(item.ListedAudioIn(language)), Canon(known.ListedAudioIn(language))));
            Assert.All(Enum.GetValues<PictureSize>(), size => Assert.Equal(item.BytesFor(size), known.BytesFor(size)));
        }

        Assert.Equal(BookAccess.PriceProductsOf(whole), BookAccess.PriceProductsOf(list.Items));
    }

    [Fact]
    public async Task An_identical_answer_writes_nothing_and_tells_nobody()
    {
        var database = new BookDatabase(DbPath);
        BookList list = NewList(database);
        await list.ReplaceAsync(Shop(), 1000);
        var told = new List<ListChange>();
        list.Changed += told.Add;
        int writes = 0;
        database.InsideWrite = () => writes++;

        ListChange change = await list.ReplaceAsync(Shop(), 1000);

        Assert.Same(ListChange.None, change);
        Assert.Equal(0, writes);
        Assert.Empty(told);
    }

    [Fact]
    public async Task One_changed_one_added_and_one_removed_book_are_written_and_told_alone()
    {
        BookList list = NewList();
        List<StoreItem> books = [.. Enumerable.Range(1, 199).Where(n => n != 99).Select(n => Plain(n)), Plain(500), Full()]; // 99 is Full's own number
        await list.ReplaceAsync(books, 1000);
        var told = new List<ListChange>();
        list.Changed += told.Add;
        List<StoreItem> next = [Plain(600), .. books.Where(b => b.Id != IdOf(500)).Select(b => b.Id == IdOf(7) ? b with { Blurbs = new Dictionary<string, string> { ["en"] = "New words." } } : b)];

        ListChange change = await list.ReplaceAsync(next, 1000);

        Assert.Same(change, Assert.Single(told));
        Assert.Equal([IdOf(600), IdOf(7)], change.ChangedIds);
        Assert.Equal([IdOf(500)], change.RemovedIds);
        Assert.False(change.OrderMoved);
        Assert.Contains(_logs, line => line.StartsWith("[BookDatabase] write rows=2 changed=2 removed=1", StringComparison.Ordinal)); // the other 198 books are not written again
        Assert.Equal(next.Select(Canon), new BookDatabase(DbPath).ReadAll().Select(row => Canon(BookItemMap.ToItem(row)))); // the file holds the new list, in its order
        Assert.Equal(next.Select(b => b.Id), list.Items.Select(b => b.Id));
        Assert.Equal(next.Select(b => b.Id), (await list.ShopAsync()).Items.Select(b => b.Id));
        Assert.Equal("New words.", (await list.DetailsAsync(IdOf(7)))!.BlurbIn("en"));
    }

    [Fact]
    public async Task A_moved_book_is_told_and_its_new_place_survives_a_restart()
    {
        BookList list = NewList();
        await list.ReplaceAsync([Plain(1), Plain(2), Plain(3)], 1000);
        var told = new List<ListChange>();
        list.Changed += told.Add;

        await list.ReplaceAsync([Plain(3), Plain(1), Plain(2)], 1000);

        Assert.True(Assert.Single(told).OrderMoved);
        Assert.Equal([IdOf(3), IdOf(1), IdOf(2)], (await NewList().GetAsync()).Select(i => i.Id));
    }

    [Fact]
    public async Task An_offline_start_with_a_database_that_fails_shows_the_old_saved_file_and_counts_one_failure()
    {
        string blocker = Path.Combine(_folder, "blocker");
        await File.WriteAllTextAsync(blocker, "a file where a folder is needed", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(OldListing, OldFile, TestContext.Current.CancellationToken);
        BookList list = NewList(new BookDatabase(Path.Combine(blocker, "books.db")));

        IReadOnlyList<StoreItem> saved = await list.GetAsync();
        ShopList shop = await list.ShopAsync();
        await Task.WhenAll(list.GetAsync(), list.ShopAsync(), list.DetailsAsync(saved[0].Id));
        list.Start();

        Assert.Equal(KnownListing.ParseSaved(OldFile)!.Keys, saved.Select(i => i.Id));
        Assert.Equal(3, shop.Items.Count);
        Assert.Equal(["Ann Author"], StoreSearch.WritersOf(shop.Texts));
        Assert.True(list.IsSettled);
        Assert.Equal(1, _failed); // not once per ask
        Assert.True(File.Exists(OldListing)); // the next start can still move it
    }

    [Fact]
    public async Task The_next_answer_of_the_server_tries_a_failed_database_again()
    {
        string blocker = Path.Combine(_folder, "blocker");
        await File.WriteAllTextAsync(blocker, "a file where a folder is needed", TestContext.Current.CancellationToken);
        var database = new BookDatabase(Path.Combine(blocker, "books.db"));
        BookList list = NewList(database);
        await list.GetAsync();
        File.Delete(blocker); // what stood in the way is gone

        ListChange change = await list.ReplaceAsync([Plain(1), Full()], 1000);

        Assert.Equal(1, _failed);
        Assert.Equal(2, change.ChangedIds.Count);
        Assert.Equal(2, database.Count());
        Assert.Null(list.Find(Full().Id)!.Blurbs); // the view is the database's small one, no longer a held list
    }

    [Fact]
    public async Task A_query_that_fails_is_counted_and_draws_what_memory_knows()
    {
        BookList list = NewList();
        await list.ReplaceAsync([Plain(1), Plain(2)], 1000);
        using (var other = new SQLite.SQLiteConnection(DbPath))
        {
            other.Execute("DROP TABLE book_link");
        }

        ShopList shop = await list.ShopAsync();

        Assert.Equal([IdOf(1), IdOf(2)], shop.Items.Select(i => i.Id));
        Assert.Equal(1, _failed);
    }

    [Fact]
    public async Task The_shop_reads_two_hundred_books_with_their_words()
    {
        BookList list = NewList();
        await list.ReplaceAsync([.. Enumerable.Range(200, 199).Select(n => Plain(n)), Full()], 2_800_000);

        ShopList shop = await list.ShopAsync();

        Assert.Equal(200, shop.Items.Count);
        Assert.Equal(200, shop.Texts.Count);
        Assert.Equal(200, list.Items.Count);
    }

    [Fact]
    public void A_row_read_again_is_the_same_until_a_column_it_shows_changes()
    {
        Assert.True(BookItemMap.DiffItems([Full(), Plain(1)], [Full(), Plain(1)]).IsEmpty);
        Assert.Equal([Full().Id], BookItemMap.DiffItems([Full(), Plain(1)], [Full() with { Minutes = 7 }, Plain(1)]).ChangedIds);
        Assert.True(BookItemMap.Same(Full(), BookItemMap.WithDetails(Full(), Full())));
        Assert.False(BookItemMap.Same(Full(), Full() with { PageCount = 3 }));
    }

    private const string App = "src/Dino/DinoReader.App/";

    [Fact]
    public void No_page_reads_the_whole_list_where_a_query_of_its_own_exists()
    {
        string[] readers = ["StoreClient.cs", "StoreClient.ListStart.cs", "StorePage.xaml.cs", "Store/StorePage.ListChange.cs", "Store/StorePage.Search.cs", "Store/StorePage.BookPage.cs", "ShelfAudioPacks.cs", "FirstBookPrefetch.cs", "BackgroundBooks.Arrivals.cs", "GalleryPage.xaml.cs", "GalleryPage.Arrivals.cs", "Purchases/BookPurchases.cs"];
        Assert.All(readers, file => Assert.DoesNotContain("ReadAll()", SourceText.Read(App + file), StringComparison.Ordinal));
        Assert.All(readers.Skip(2), file => Assert.DoesNotContain("BookDatabase", SourceText.Read(App + file), StringComparison.Ordinal)); // only the client's one owner of the list opens the database

        string list = SourceText.Read(App + "Books/BookList.cs");
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Count(list, @"_database\.ReadAll\(\)")); // Slice 789 part D: the two writes compare every column (Store; WriteRead, before and after); no reader does
        Assert.Contains("_database.ReadAll()", SourceText.BodyOf(list, "Store"));
        Assert.Contains("_database.ReadAll()", SourceText.BodyOf(list, "WriteRead"));
        Assert.DoesNotContain("SELECT *", SourceText.Read(App + "Books/BookDatabase.cs"));
    }

    [Fact]
    public void The_shop_draws_its_rows_its_search_and_an_open_book_from_their_own_queries()
    {
        string page = SourceText.Read(App + "StorePage.xaml.cs");
        string change = SourceText.Read(App + "Store/StorePage.ListChange.cs");

        Assert.Contains("await _client.ShopAsync(answered)", SourceText.BodyOf(page, "ReadShopAsync"));
        Assert.Contains("ReadShopAsync(items)", SourceText.BodyOf(page, "ShowSavedAsync"));
        Assert.Contains("ReadShopAsync(items)", SourceText.BodyOf(page, "ShowItemsAsync"));
        Assert.Contains("RedrawListAsync(items, visit,", SourceText.BodyOf(page, "ReplaceSavedAsync"));
        Assert.Contains("SearchItems() => _searchTexts;", SourceText.Read(App + "Store/StorePage.Search.cs"));
        Assert.Contains("LoadBookDetails(row);", SourceText.BodyOf(SourceText.Read(App + "Store/StorePage.BookPage.cs"), "OpenBookPage"));
        Assert.Contains("await _client.DetailsAsync(row.Item.Id)", SourceText.BodyOf(change, "LoadBookDetailsAsync"));
        Assert.Contains("item = store.EntryToFetch(item);", SourceText.Read(App + "BackgroundBooks.Arrivals.cs")); // a download never works from a page's few columns
    }

    [Fact]
    public void The_search_words_are_kept_in_the_order_of_the_cards_wherever_the_shop_sets_them()
    {
        string page = SourceText.Read(App + "StorePage.xaml.cs");
        string change = SourceText.Read(App + "Store/StorePage.ListChange.cs");

        Assert.Contains("_searchTexts = TextsInShopOrder(shop);", page);
        Assert.Contains("_searchTexts = newTexts;", change);
        Assert.Contains("IReadOnlyList<StoreItem> newTexts = TextsInShopOrder(shop);", change);
        Assert.DoesNotContain("_searchTexts = shop.Texts", page + change);
    }

    [Fact]
    public void The_shop_hears_of_a_changed_list_and_leaves_the_rows_of_unchanged_books_alone()
    {
        string page = SourceText.Read(App + "StorePage.xaml.cs");
        string change = SourceText.Read(App + "Store/StorePage.ListChange.cs");

        Assert.Contains("_client.ListChanged += OnListChanged;", SourceText.BodyOf(page, "AppearingAsync"));
        Assert.Contains("_client.ListChanged -= OnListChanged;", SourceText.BodyOf(page, "OnHandlerChanged"));
        Assert.Matches(@"if \(!change\.IsEmpty\)\s*\{[^}]*DrawRows\(", SourceText.BodyOf(change, "DrawChangedRows").Replace("{ }", string.Empty));
        string row = SourceText.BodyOf(change, "LiveRow");
        Assert.Matches(@"if \(!changed\.Contains\(item\.Id\)\)\s*\{\s*return row;\s*\}", row);
        Assert.True(row.IndexOf("!changed.Contains", StringComparison.Ordinal) < row.IndexOf("row.Update(item)", StringComparison.Ordinal));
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

    [Fact]
    public async Task The_list_knows_which_languages_it_was_read_for_after_a_read_after_a_restart_and_for_a_fixture()
    {
        BookList list = NewList();
        Assert.True(list.ReadFor("de")); // nothing known: counts as read, as before
        BookListWrite write = new([BookItemMap.ToRow(Plain(1), 0)], [], new BookListState(T0, ["en", "fa"]), ReplaceAll: true);
        await list.ApplyAsync(write);
        Assert.True(list.ReadFor("en"));
        Assert.False(list.ReadFor("de"));

        BookList restarted = NewList();
        await restarted.GetAsync();
        Assert.True(restarted.ReadFor("fa"));
        Assert.False(restarted.ReadFor("de"));

        restarted.Hold([Plain(50)]);
        Assert.True(restarted.ReadFor("de")); // the Debug test store's list counts as read for every language
    }

    [Fact]
    public void A_list_read_that_began_before_a_language_change_is_followed_by_one_more_read_and_the_door_gets_the_answer()
    {
        string client = SourceText.Read(App + "StoreClient.cs");
        string ask = SourceText.BodyOf(client, "AskListAsync");
        Assert.Matches(@"await Sync\.ReadAsync\(cancel\);\s*if \(FamilyLanguages\(\)\.Any\(language => !_books\.ReadFor\(language\)\)\)\s*\{\s*await Sync\.ReadAsync\(cancel\);", ask);

        string packs = SourceText.Read(App + "ShelfAudioPacks.cs");
        string door = SourceText.BodyOf(packs, "DoorOfBook");
        Assert.Contains("bool listRead = _store.ListReadFor(key);", door);
        Assert.Contains("listKnown, listRead)", door);
        Assert.Contains("HasNetwork(id, language), listRead)", door);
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

        string fromServer = ask[ask.IndexOf("await Sync.ReadAsync(", StringComparison.Ordinal)..]; // after the fixture's branch, which sets the flag for its own list (Slice 789 part D: the read of the books API)

        int replaced = fromServer.IndexOf("await _books.GetAsync()", StringComparison.Ordinal); // the list in view after the read
        int flagged = fromServer.IndexOf("_liveListingRead = true;", StringComparison.Ordinal); // the first place the server's branch sets it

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
