using System.Text.RegularExpressions;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 805 (Decision 183): the child's shelf holds only the books the family got or bought; every other book of the store lives in the Store. Before: Slice 775 C1 put the whole store on the shelf.
public class ShelfBooksTests
{
    private static ShelfCopy Copy(string storeId, bool locked = false) => new($"copy-{storeId}", storeId, locked);

    private static HashSet<string> Ids(params string[] ids) => new(ids, StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void A_family_of_two_books_gets_two_tiles_whatever_the_store_lists()
    {
        // the store's list (23 books) is not an input of the shelf at all: the answer comes from the family's copies only
        Assert.Equal(["copy-a", "copy-b"], ShelfBooks.Own([Copy("a"), Copy("b")]));
    }

    [Fact]
    public void The_familys_books_keep_their_order()
    {
        Assert.Equal(["copy-c", "copy-a", "copy-b"], ShelfBooks.Own([Copy("c"), Copy("a"), Copy("b")]));
    }

    [Fact]
    public void A_locked_copy_is_hidden()
    {
        Assert.Equal(["copy-mine"], ShelfBooks.Own([Copy("locked", locked: true), Copy("mine")]));
        Assert.Empty(ShelfBooks.Own([Copy("locked", locked: true)]));
    }

    [Fact]
    public void A_book_just_bought_is_first_also_when_its_copy_had_an_old_place()
    {
        Assert.Equal(["copy-c", "copy-a", "copy-b"], ShelfBooks.Own([Copy("a"), Copy("b"), Copy("c")], Ids("C")));
    }

    [Fact]
    public void A_new_copy_has_no_place_in_the_stored_order_so_it_comes_first_by_todays_rule()
    {
        ShelfCopy[] ordered = [.. ShelfOrder.Apply([Copy("a"), Copy("bought"), Copy("b")], copy => copy.StoryId, ["copy-b", "copy-a"])];

        Assert.Equal(["copy-bought", "copy-b", "copy-a"], ShelfBooks.Own(ordered, Ids("bought")));
    }

    [Fact]
    public void A_copy_with_no_store_id_is_its_own_book()
    {
        Assert.Equal(["own", "copy-a"], ShelfBooks.Own([new ShelfCopy("own", null, false), Copy("a")]));
    }

    [Fact]
    public void Two_copies_of_one_store_book_show_once_at_the_first_place_and_a_readable_copy_wins_over_a_locked_one()
    {
        Assert.Equal(["copy-a", "copy-b"], ShelfBooks.Own([Copy("a"), Copy("b"), Copy("A") with { StoryId = "again" }]));
        Assert.Equal(["good"], ShelfBooks.Own([Copy("a", locked: true), Copy("a") with { StoryId = "good" }]));
    }

    [Fact]
    public void The_list_does_not_depend_on_the_case_comparer_of_the_callers_set()
    {
        HashSet<string> exact = new(["C"], StringComparer.Ordinal);

        Assert.Equal(["copy-c", "copy-a"], ShelfBooks.Own([Copy("a"), Copy("c")], exact));
    }

    [Fact]
    public void The_shelf_never_reads_the_stores_list_to_add_tiles()
    {
        string shelf = SourceText.Read("src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs");
        string gallery = SourceText.Read("src/Dino/DinoReader.App/GalleryPage.xaml.cs");
        string tile = SourceText.Read("src/Dino/DinoReader.App/StoryTile.cs");

        Assert.Contains("ShelfBooks.Own(", shelf);
        Assert.DoesNotMatch(@"StoreClient|StoreItem|ShelfListAsync|FullEntryAsync|CoverPathAsync|PreviewStore", shelf);
        Assert.DoesNotMatch(@"ChildShelfListAsync|ShelfListAsync|StoreItem> listed|ChildShelfPrep", gallery);
        Assert.DoesNotMatch(@"ShelfCover|ShelfTap|Previewing\(|ShowsNew|ShowsPreviewLock", tile);
        Assert.DoesNotContain("ShelfNewBadge", SourceText.Read("src/Dino/DinoReader.App/GalleryPage.xaml"));
        Assert.DoesNotContain("ShelfLockMark", SourceText.Read("src/Dino/DinoReader.App/GalleryPage.xaml"));
        Assert.False(File.Exists(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.Core", "ShelfListIndex.cs")));
    }

    [Fact]
    public void The_old_shelf_index_file_is_deleted_from_a_phone_that_has_it()
    {
        string client = SourceText.Read("src/Dino/DinoReader.App/StoreClient.ListStart.cs");
        string list = SourceText.Read("src/Dino/DinoReader.App/Books/BookList.cs");

        Assert.Contains("store-shelf.json", client);
        Assert.Contains("File.Delete(", SourceText.BodyOf(list, "DeleteOld"));
        Assert.Contains("DeleteOld(_oldShelfPath)", SourceText.BodyOf(list, "MoveOldFiles"));
        Assert.Contains("_books.Start()", SourceText.BodyOf(client, "StartListAsync"));
        Assert.Contains("StartListAfterFirstLayout()", SourceText.Read("src/Dino/DinoReader.App/StoreClient.cs"));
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

    // Slice 805: previews start in the Store alone; the shelf detail stays accepted for older apps only.
    [Fact]
    public void A_preview_starts_only_from_the_book_page_and_the_shelf_detail_is_kept_for_older_apps()
    {
        Assert.Contains("PreviewStarted, preview.Item.Id, preview.Item.Language, preview.StartedFrom)", SourceText.Read("src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs"));
        Assert.Contains("PreviewChosenAsync(row, choice), UsageDetail.PreviewFromBookPage,", SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Preview.cs"));
        Assert.DoesNotContain("PreviewFromShelf", SourceText.Read("src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs"));
        Assert.Contains(UsageDetail.PreviewFromShelf, UsageDetail.PreviewStartedFrom);
    }
}
