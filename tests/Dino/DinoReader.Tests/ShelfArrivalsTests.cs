using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 596 items 5 to 7: the 5% steps, the clock on a dark cover, which books are dark covers, and the shelf's side of a quiet swap.</summary>
public class ShelfArrivalsTests
{
    private static readonly IReadOnlySet<string> None = new HashSet<string>();

    private static ArrivingBook Book(string id, QueuedBookState state = QueuedBookState.Queued) => new(new StoreItem(id, id, "en", 1, 1, 5, 3, null, "https://x/" + id), state, 0);

    private static string[] Ids(IEnumerable<ArrivingBook> books) => [.. books.Select(book => book.Item.Id)];

    private static string App(string file) => File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", file));

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 0)]
    [InlineData(0.04, 0)]
    [InlineData(0.05, 5)]
    [InlineData(0.35, 35)]
    [InlineData(0.47, 45)]
    [InlineData(0.999, 95)]
    [InlineData(1, 100)]
    [InlineData(2, 100)]
    public void The_percent_is_floored_to_five(double fraction, int expected) => Assert.Equal(expected, CoverProgress.Percent(fraction));

    [Fact]
    public void A_book_not_on_the_shelf_never_says_100()
    {
        Assert.Equal(95, CoverProgress.Arriving(1));
        Assert.Equal(45, CoverProgress.Arriving(0.47));
    }

    [Fact]
    public void The_clock_is_all_dark_at_0_and_all_bright_at_100()
    {
        Assert.Equal([(0, 0), (100, 0), (100, 200), (0, 200)], CoverProgress.DarkPart(0, 100, 200));
        Assert.Empty(CoverProgress.DarkPart(100, 100, 200));
        Assert.Empty(CoverProgress.DarkPart(50, 0, 0)); // not laid out yet
    }

    [Theory]
    [InlineData(25, 0.75)]
    [InlineData(50, 0.5)]
    [InlineData(75, 0.25)]
    public void The_dark_part_shrinks_with_the_percent(int percent, double share) =>
        Assert.Equal(share, Area(CoverProgress.DarkPart(percent, 100, 200)) / (100 * 200), precision: 6);

    [Fact]
    public void The_clock_runs_clockwise_from_12()
    {
        IReadOnlyList<(double X, double Y)> dark = CoverProgress.DarkPart(25, 100, 200);

        Assert.DoesNotContain((100, 0), dark); // the top right corner is lit first
        Assert.Contains((0, 0), dark); // the top left one last
    }

    private static double Area(IReadOnlyList<(double X, double Y)> points)
    {
        double twice = 0;
        for (int i = 0; i < points.Count; i++)
        {
            (double x, double y) = points[i];
            (double nextX, double nextY) = points[(i + 1) % points.Count];
            twice += (x * nextY) - (nextX * y);
        }

        return Math.Abs(twice) / 2;
    }

    [Fact]
    public void The_book_added_last_comes_first_as_it_will_on_the_shelf() =>
        Assert.Equal(["c", "b", "a"], Ids(ShelfArrivals.Dark([Book("a", QueuedBookState.Downloading), Book("b"), Book("c", QueuedBookState.Failed)], None)));

    [Fact]
    public void A_book_on_the_shelf_is_dark_only_while_its_download_still_runs()
    {
        HashSet<string> shelf = new(["A", "b", "c"], StringComparer.OrdinalIgnoreCase);

        Assert.Equal(["a"], Ids(ShelfArrivals.Dark([Book("a", QueuedBookState.Downloading), Book("b"), Book("c", QueuedBookState.Failed)], shelf)));
    }

    [Fact]
    public void A_closed_shelf_book_keeps_its_own_place_and_is_never_a_front_cover_Slice801()
    {
        HashSet<string> shelf = new(["a", "b", "c"], StringComparer.OrdinalIgnoreCase);
        HashSet<string> closed = new(["A"], StringComparer.OrdinalIgnoreCase);
        ArrivingBook[] queued = [Book("a", QueuedBookState.Downloading), Book("b", QueuedBookState.Downloading), Book("c", QueuedBookState.Failed), Book("new")];

        Assert.Equal(["new", "b"], Ids(ShelfArrivals.Dark(queued, shelf, closed))); // "a" is closed and on the shelf: its own tile draws it dark where it is
        Assert.Equal(["new", "b", "a"], Ids(ShelfArrivals.Dark(queued, shelf)));
    }

    [Theory]
    [InlineData(BookDoorReason.Coming, 0, QueuedBookState.Queued, 0)]
    [InlineData(BookDoorReason.Coming, 35, QueuedBookState.Downloading, 35)]
    [InlineData(BookDoorReason.Failed, 35, QueuedBookState.Failed, 0)]
    [InlineData(BookDoorReason.Offline, 0, QueuedBookState.Failed, 0)]
    [InlineData(BookDoorReason.NewerApp, 35, QueuedBookState.Queued, 0)]
    [InlineData(BookDoorReason.NotListed, 0, QueuedBookState.Queued, 0)]
    public void A_closed_cover_stands_as_the_reason_says_Slice801(BookDoorReason reason, int percent, QueuedBookState state, int shownPercent)
    {
        ArrivingBook cover = ShelfArrivals.ClosedCover(Book("a").Item, reason, percent);

        Assert.Equal(state, cover.State);
        Assert.Equal(shownPercent, cover.Percent);
    }

    [Fact]
    public void A_closed_book_no_list_names_is_drawn_from_the_book_on_the_phone_and_offers_nothing_to_fetch()
    {
        StoreItem item = ShelfArrivals.StandIn(new Story("folder", "Pigs", "en", DateTimeOffset.UnixEpoch, [new StoryPage("One.")], [], CoverStyle.Colour, 0, string.Empty, SourceId: "pigs"));
        ArrivingBook cover = ShelfArrivals.ClosedCover(item, BookDoorReason.Offline, 40);

        Assert.Equal(("pigs", "Pigs", 1), (item.Id, item.Title, item.PageCount));
        Assert.Null(item.CoverUrl);
        Assert.Empty(item.DownloadUrl);
        Assert.Equal((QueuedBookState.Failed, 0), (cover.State, cover.Percent)); // the drawn state with the retry badge
    }

    [Fact]
    public void The_shelf_is_built_again_only_when_a_dark_cover_comes_or_goes()
    {
        Assert.False(ShelfArrivals.Differ([Book("b"), Book("a", QueuedBookState.Failed)], ["b", "a"]));
        Assert.True(ShelfArrivals.Differ([Book("a")], ["b", "a"]));
        Assert.True(ShelfArrivals.Differ([Book("a")], []));
    }

    [Fact]
    public void The_shelf_never_waits_for_an_update_behind_an_overlay()
    {
        string gallery = App("GalleryPage.xaml.cs");
        int start = gallery.IndexOf("private async Task ReadyToListAsync()", StringComparison.Ordinal);
        string ready = gallery[start..gallery.IndexOf("\t}", start, StringComparison.Ordinal)];

        Assert.DoesNotContain("_wait", ready);
        Assert.DoesNotContain("ApplyPendingAsync", ready);
        Assert.Contains("SwapEnded", ready); // a shelf read in the middle of a swap would list the book twice
        Assert.Contains("await ReadyToListAsync();", gallery);
    }

    [Fact]
    public void A_book_is_swapped_only_when_the_shelf_says_it_is_free_and_a_tap_waits_for_that_book()
    {
        string staged = App("StagedBookUpdates.cs");
        string arrivals = App("GalleryPage.Arrivals.cs");

        Assert.Equal(3, staged.Split("await SwapWhenFreeAsync(entry, ").Length - 1); // a new version, low to standard, standard to high
        Assert.Contains("MayStartSwap?.Invoke() != true", staged);
        Assert.Contains("staged.MayStartSwap = () => _appeared && ShelfFreeForSwap();", arrivals);
        Assert.Contains(".SwapOf(story.SourceId)", arrivals);
        Assert.Contains("_actions.ReadAsync(Navigation, await CurrentCopyAsync(story), origin)", App("GalleryPage.xaml.cs"));
    }

    [Fact]
    public void A_tap_on_a_dark_cover_opens_nothing_and_a_dark_cover_has_no_menu()
    {
        string gallery = App("GalleryPage.xaml.cs");
        int open = gallery.IndexOf("private Task OpenTileAsync(StoryTile tile)", StringComparison.Ordinal);
        int notReady = gallery.IndexOf("return NotReadyAsync(tile);", open, StringComparison.Ordinal);

        Assert.True(notReady > open && notReady < gallery.IndexOf("ReadFromShelfAsync(tile.Story)", open, StringComparison.Ordinal));
        Assert.Contains("TileMenuRule.ShowMore(Mode.IsGrownUp, IsLapsed || IsArriving)", App("StoryTile.cs"));
        Assert.Contains("OpensSheet: true", App(Path.Combine("Platforms", "Windows", "GalleryPage.Desktop.cs")));
    }
}
