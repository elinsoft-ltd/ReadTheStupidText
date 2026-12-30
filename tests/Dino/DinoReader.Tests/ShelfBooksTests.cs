using System.Diagnostics;
using System.Text.RegularExpressions;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 775 C1, C4, C5: the child's shelf as a pure list (the family's books, then every other store book, with "New", the lock mark and what a tap does) and where a preview starts.
public class ShelfBooksTests(ITestOutputHelper output)
{
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly HashSet<string> None = new(StringComparer.OrdinalIgnoreCase);

    private static StoreItem Paid(string id, int day = 0) =>
        new(id, id, "en", 1, 1, null, null, null, $"/d/{id}", Sale: BookSale.Paid, UnlockedBy: [ProductOf(id), SubscriptionProducts.Yearly], AddedAt: Day.AddDays(day), PreviewUrl: $"/p/{id}");

    private static StoreItem Free(string id, int day = 0) => Paid(id, day) with { Sale = BookSale.Free, UnlockedBy = null };

    private static string ProductOf(string id) => $"book.{id}";

    private static ShelfCopy Copy(string storeId, bool locked = false) => new($"copy-{storeId}", storeId, locked);

    private static HashSet<string> Ids(params string[] ids) => new(ids, StringComparer.OrdinalIgnoreCase);

    private static IReadOnlyList<ShelfCover> Shelf(ShelfCopy[] copies, StoreItem[] listed, string[]? bought = null, bool plan = false, HashSet<string>? before = null, HashSet<string>? justBought = null)
    {
        HashSet<string> owned = [.. (bought ?? []).Select(ProductOf)];
        return ShelfBooks.Build(copies, listed, item => ShelfBooks.OpensInFull(true, item, owned, plan), before ?? None, justBought);
    }

    private static string[] Order(IEnumerable<ShelfCover> shelf) => [.. shelf.Select(book => book.Listed?.Id ?? book.StoryId!)];

    [Fact]
    public void The_familys_books_come_first_in_their_order_then_every_other_store_book_newest_first()
    {
        IReadOnlyList<ShelfCover> shelf = Shelf([Copy("old"), Copy("mid")], [Paid("first", 1), Paid("mid", 5), Paid("newest", 9), Paid("old", 0), Paid("second", 3)]);

        Assert.Equal(["old", "mid", "newest", "second", "first"], Order(shelf));
        Assert.Equal(["copy-old", "copy-mid", null, null, null], shelf.Select(book => book.StoryId));
    }

    [Fact]
    public void A_book_not_owned_wears_New_and_the_lock_and_its_tap_is_the_preview()
    {
        ShelfCover book =Assert.Single(Shelf([], [Paid("a")]));

        Assert.True(book.IsNew);
        Assert.True(book.ShowsLock);
        Assert.Equal(ShelfTap.Preview, book.Tap);
        Assert.False(book.HasMenu); // no menu and no place in the reorder view
    }

    [Fact]
    public void An_own_book_is_read_with_no_mark_and_has_its_menu()
    {
        ShelfCover book =Assert.Single(Shelf([Copy("a")], [Paid("a")], bought: ["a"]));

        Assert.Equal((ShelfTap.Read, false, false, true), (book.Tap, book.IsNew, book.ShowsLock, book.HasMenu));
    }

    [Fact]
    public void A_members_shelf_has_no_lock_mark_and_a_book_not_downloaded_is_fetched()
    {
        IReadOnlyList<ShelfCover> shelf = Shelf([Copy("a")], [Paid("a"), Paid("b"), Free("c")], plan: true);

        Assert.DoesNotContain(shelf, book => book.ShowsLock);
        Assert.Equal([ShelfTap.Read, ShelfTap.Download, ShelfTap.Download], shelf.Select(book => book.Tap));
    }

    [Fact]
    public void A_free_or_bought_book_that_is_not_on_the_device_has_no_lock_either()
    {
        IReadOnlyList<ShelfCover> shelf = Shelf([], [Free("free", 2), Paid("bought", 1), Paid("other")], bought: ["bought"]);

        Assert.Equal([ShelfTap.Download, ShelfTap.Download, ShelfTap.Preview], shelf.Select(book => book.Tap));
    }

    [Fact]
    public void A_locked_copy_stands_and_acts_like_a_book_not_owned_but_is_never_New()
    {
        IReadOnlyList<ShelfCover> shelf = Shelf([Copy("LOCKED", locked: true), Copy("mine")], [Paid("newer", 9), Paid("locked", 5), Paid("mine")], bought: ["mine"]);

        Assert.Equal(["mine", "newer", "locked"], Order(shelf));
        Assert.Equal(("copy-LOCKED", ShelfTap.Preview, false, true, false), (shelf[2].StoryId, shelf[2].Tap, shelf[2].IsNew, shelf[2].ShowsLock, shelf[2].HasMenu));
    }

    [Fact]
    public void New_shows_only_on_a_book_that_was_never_on_the_shelf()
    {
        IReadOnlyList<ShelfCover> shelf = Shelf([], [Paid("removed", 1), Paid("fresh")], before: Ids("REMOVED"));

        Assert.Equal([false, true], shelf.Select(book => book.IsNew));
    }

    [Fact]
    public void A_book_just_bought_is_first_also_when_its_locked_copy_had_an_old_place()
    {
        ShelfCopy[] copies = [Copy("a"), Copy("b"), Copy("c")];

        Assert.Equal(["c", "a", "b", "d"], Order(Shelf(copies, [Paid("a"), Paid("b"), Paid("c"), Paid("d")], justBought: Ids("C"))));
    }

    [Fact]
    public void A_new_copy_has_no_place_in_the_stored_order_so_it_comes_first_by_todays_rule()
    {
        ShelfCopy[] ordered = [.. ShelfOrder.Apply([Copy("a"), Copy("bought"), Copy("b")], copy => copy.StoryId, ["copy-b", "copy-a"])];

        Assert.Equal(["bought", "b", "a"], Order(Shelf(ordered, [Paid("a"), Paid("b"), Paid("bought")])));
    }

    [Fact]
    public void With_no_list_the_familys_books_and_their_locked_copies_stay()
    {
        IReadOnlyList<ShelfCover> shelf = Shelf([Copy("locked", locked: true), Copy("mine"), new ShelfCopy("own", null, false)], []);

        Assert.Equal(["copy-mine", "own", "copy-locked"], shelf.Select(book => book.StoryId));
        Assert.Equal([ShelfTap.Read, ShelfTap.Read, ShelfTap.Preview], shelf.Select(book => book.Tap));
    }

    [Fact]
    public void A_repeated_id_shows_once_and_a_readable_copy_wins_over_a_locked_one()
    {
        Assert.Single(Shelf([], [Paid("a"), Paid("A")]));
        ShelfCover book =Assert.Single(Shelf([Copy("a", locked: true), Copy("a") with { StoryId = "good" }], [Paid("a")]));
        Assert.Equal(("good", ShelfTap.Read), (book.StoryId, book.Tap));
    }

    [Fact]
    public void Books_with_no_date_come_last_in_the_stores_own_order()
    {
        Assert.Equal(["dated", "x", "y"], Order(Shelf([], [Paid("x") with { AddedAt = null }, Paid("y") with { AddedAt = null }, Paid("dated")])));
    }

    [Fact]
    public void With_paid_books_switched_off_nothing_is_locked()
    {
        IReadOnlyList<ShelfCover> shelf = ShelfBooks.Build([], [Paid("a")], item => ShelfBooks.OpensInFull(false, item, None, planRuns: false), None);

        Assert.Equal((ShelfTap.Download, false), (shelf[0].Tap, shelf[0].ShowsLock));
    }

    [Fact]
    public void No_tap_on_the_shelf_is_the_lock_a_price_or_a_purchase()
    {
        Assert.Equal([ShelfTap.Read, ShelfTap.Download, ShelfTap.Preview], Enum.GetValues<ShelfTap>()); // a new kind of tap has to be looked at here
    }

    // Prints how long the list takes, for the measurement of C1; only a run that is far too slow for a shelf fails.
    [Theory]
    [InlineData(5)]
    [InlineData(23)]
    [InlineData(200)]
    public void The_list_is_built_quickly(int books)
    {
        StoreItem[] listed = [.. Enumerable.Range(0, books).Select(i => Paid($"book-{i}", i))];
        ShelfCopy[] copies = [.. listed.Take(books / 2).Select((item, i) => Copy(item.Id, locked: i % 5 == 0))];
        Shelf(copies, listed); // the first call pays for the compiler

        const int Rounds = 50;
        long started = Stopwatch.GetTimestamp();
        for (int i = 0; i < Rounds; i++)
        {
            Assert.Equal(books, Shelf(copies, listed).Count);
        }

        double milliseconds = Stopwatch.GetElapsedTime(started).TotalMilliseconds / Rounds;
        output.WriteLine($"shelf list of {books} books: {milliseconds:0.000} ms");
        Assert.True(milliseconds < 100, $"{milliseconds} ms");
    }

    [Fact]
    public void The_list_does_not_depend_on_the_case_comparer_of_the_callers_sets() // small finding (a)
    {
        HashSet<string> ordinalBefore = new(["A"], StringComparer.Ordinal);
        HashSet<string> ordinalBought = new(["B"], StringComparer.Ordinal);

        IReadOnlyList<ShelfCover> shelf = Shelf([Copy("a"), Copy("b")], [Paid("a"), Paid("b"), Paid("c")], bought: ["a", "b"], before: ordinalBefore, justBought: ordinalBought);

        Assert.Equal(["b", "a", "c"], Order(shelf)); // "b" was just bought: first, though the caller's set holds "B" by ordinal comparison
        Assert.False(shelf.Single(book => book.Listed?.Id == "a").IsNew);
    }

    [Fact]
    public void A_locked_copy_the_store_no_longer_lists_stays_and_its_tap_says_calmly_there_is_no_preview() // small finding (b)
    {
        ShelfCover gone = Shelf([Copy("gone", locked: true)], [Paid("other")]).Single(book => book.StoryId == "copy-gone");

        Assert.Equal((ShelfTap.Preview, null, false), (gone.Tap, gone.Listed, gone.CanPreview));
        Assert.Equal(ShelfTapResult.PreviewUnavailable, gone.TapResult);
        Assert.True(gone.ShowsLock);
    }

    [Fact]
    public void A_listed_book_with_no_preview_file_has_no_preview_to_open()
    {
        StoreItem noPreview = Paid("a") with { PreviewUrl = null };

        Assert.Equal(ShelfTapResult.PreviewUnavailable, Assert.Single(Shelf([], [noPreview])).TapResult);
    }

    [Fact]
    public void Every_tap_result_never_opens_the_lock()
    {
        ShelfCover[] covers = [.. Shelf([Copy("own")], [Paid("own"), Paid("other"), Paid("plus")], bought: ["own"]), .. Shelf([], [Paid("plus")], plan: true)];

        Assert.Equal([ShelfTapResult.Read, ShelfTapResult.OpenPreview, ShelfTapResult.OpenPreview, ShelfTapResult.Download], covers.Select(book => book.TapResult));
    }

    [Fact]
    public void Two_copies_of_one_store_book_show_once_at_the_first_place() // small finding (c)
    {
        IReadOnlyList<ShelfCover> shelf = Shelf([Copy("a"), new ShelfCopy("second-a", "A", false), Copy("b")], [Paid("a"), Paid("b")], bought: ["a", "b"]);

        Assert.Equal(["copy-a", "copy-b"], shelf.Select(book => book.StoryId));
    }

    [Fact]
    public void The_ever_on_shelf_text_adds_ids_once_and_says_when_nothing_changed()
    {
        string? first = ShelfEver.WithAdded(null, ["b", "A"]);

        Assert.Equal("A,b", first);
        Assert.Null(ShelfEver.WithAdded(first, ["a", "B"])); // case does not make a second id
        Assert.Equal("A,b,c", ShelfEver.WithAdded(first, ["c", "", "x,y"]));
        Assert.Contains("a", ShelfEver.Parse(first));
    }

    [Fact]
    public void A_book_seen_before_wears_no_New_but_a_new_one_does()
    {
        HashSet<string> seen = ShelfEver.Parse(ShelfEver.WithAdded(null, ["Old"]));

        IReadOnlyList<ShelfCover> shelf = Shelf([], [Paid("old"), Paid("fresh")], before: seen);

        Assert.Equal([false, true], shelf.OrderBy(book => book.Listed!.Id, StringComparer.Ordinal).Select(book => book.IsNew).Reverse());
    }

    [Fact]
    public void The_origin_of_a_preview_end_goes_to_that_book_only_and_is_spent_by_the_first_page()
    {
        StoreOriginHold hold = new();
        hold.SetForBook(StoreOrigins.PreviewEnd, "book-1");
        Assert.Equal(string.Empty, hold.TakeForBook("book-2", inGroup: false));
        Assert.Equal(string.Empty, hold.TakeForBook("book-1", inGroup: false)); // spent by the page of another book

        hold.SetForBook(StoreOrigins.PreviewEnd, "Book-1");
        Assert.Equal(StoreOrigins.PreviewEnd, hold.TakeForBook("book-1", inGroup: false));
        Assert.Equal(string.Empty, hold.TakeForBook("book-1", inGroup: false));

        hold.SetForBook(StoreOrigins.PreviewEnd, "book-1");
        hold.Clear();
        Assert.Equal(string.Empty, hold.TakeForBook("book-1", inGroup: true));
    }

    [Fact]
    public void The_Worker_accepts_exactly_the_places_a_preview_starts_from()
    {
        Match list = Regex.Match(WorkerEventsSource.Read(StarterBuilder.RepoRoot()), @"export const PREVIEW_STARTED_FROM = \[(?<names>[^\]]*)\]");

        Assert.True(list.Success);
        Assert.Equal(UsageDetail.PreviewStartedFrom, Regex.Matches(list.Groups["names"].Value, "\"([a-z_]+)\"").Select(name => name.Groups[1].Value));
    }

    // The pages are MAUI code this project does not build, so their source is read.
    [Fact]
    public void The_book_pages_preview_says_it_started_there()
    {
        Assert.Contains("PreviewStarted, preview.Item.Id, preview.Item.Language, preview.StartedFrom)", SourceText.Read("src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs"));
        Assert.Contains("PreviewChosenAsync(row, choice), UsageDetail.PreviewFromBookPage,", SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Preview.cs"));
    }
}
