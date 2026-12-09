using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 461: the store lists the free books first, and the shelf offers its first readable book to play after the intro.</summary>
public class StoreFreeFirstTests
{
    private static StoreItem Book(string name, BookSale sale) =>
        new("0123456789abcdef0123456789abcd" + name, name, "en", 1, 1, 5, 3, null, "/d", Sale: sale, UnlockedBy: sale == BookSale.Paid ? ["p." + name] : null);

    private static readonly StoreItem[] Listing =
    [
        Book("10", BookSale.Paid), Book("11", BookSale.Free), Book("12", BookSale.Paid), Book("13", BookSale.Free), Book("14", BookSale.Paid),
    ];

    private static string[] Titles(IEnumerable<StoreItem> items) => [.. items.Select(i => i.Title)];

    [Fact]
    public void WithBooksSold_TheFreeOnesComeFirst_EachGroupKeepsTheListingsOrder()
    {
        Assert.Equal(["11", "13", "10", "12", "14"], Titles(BookAccess.FreeFirst(true, Listing, item => item)));
    }

    [Fact]
    public void WithTheSwitchOff_NothingIsSold_SoTheListingKeepsItsOrder()
    {
        Assert.Equal(["10", "11", "12", "13", "14"], Titles(BookAccess.FreeFirst(false, Listing, item => item)));
    }

    [Fact]
    public void FreeFirst_NeverDropsOrAddsARow()
    {
        IReadOnlyList<StoreItem> ordered = BookAccess.FreeFirst(true, Listing, item => item);

        Assert.Equal(Listing.Length, ordered.Count);
        Assert.Empty(Listing.Except(ordered));
        Assert.Empty(BookAccess.FreeFirst(true, Array.Empty<StoreItem>(), item => item));
    }

    [Fact]
    public void FreeFirst_WorksOverRowsThatCarryAnItem()
    {
        (string Name, StoreItem Item)[] rows = [("a", Book("10", BookSale.Paid)), ("b", Book("11", BookSale.Free))];

        Assert.Equal(["b", "a"], BookAccess.FreeFirst(true, rows, row => row.Item).Select(row => row.Name));
    }

    [Fact]
    public void TheFirstPlayableBook_IsTheFirstOneThatIsNotLocked()
    {
        string[] shelf = ["locked-1", "open-2", "open-3"];

        Assert.Equal("open-2", BookAccess.FirstPlayable(shelf, name => !name.StartsWith("locked", StringComparison.Ordinal)));
    }

    [Fact]
    public void AnEmptyShelf_OrOneWithEveryBookLocked_HasNothingToPlay()
    {
        Assert.Null(BookAccess.FirstPlayable(Array.Empty<string>(), _ => true));
        Assert.Null(BookAccess.FirstPlayable(["a", "b"], _ => false));
    }

    [Theory]
    [InlineData("en", "A. B.")]
    [InlineData("de", "A. B.")]
    [InlineData("ja", "A.B.")]
    [InlineData("zh", "A.B.")]
    public void TheNothingFoundSentences_AreJoinedWithASpace_ExceptInJapaneseAndChinese(string language, string expected)
    {
        Assert.Equal(expected, SentenceJoin.Join("A.", "B.", language));
    }

    [Fact]
    public void ThePriceWait_RacesTheLookupAgainstCancel_AndACancelledWaitIsNotALoadedStore()
    {
        string app = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        string store = File.ReadAllText(Path.Combine(app, "StorePage.xaml.cs"));

        Assert.Contains("await Task.WhenAny(lookup, stop.Task);", store);
        int from = store.IndexOf("private Task<LookupResult> RefreshPrices(", StringComparison.Ordinal);
        int to = store.IndexOf("private void ReportPriceLookupFault(", StringComparison.Ordinal);
        Assert.True(from >= 0 && to > from);
        string loadPath = store[from..to]; // the load path's own read, not the redeem path's
        Assert.Contains("RefreshAsync(listed, CancellationToken.None, interactive: true)", loadPath);
        Assert.Contains("RefreshPrices(items)", store);
        Assert.DoesNotContain("_priceWork", store);
        Assert.Contains("if (!_loadToken.IsCancellationRequested)", store);
        Assert.Contains("return await ShowItemsAsync(listing.Items, cancel);", store);
    }

    [Fact]
    public void TheNextBookHighlight_EndsOnlyAfterTheReaderOpened_ThroughOneShelfRead()
    {
        string gallery = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "GalleryPage.xaml.cs"));

        string flat = System.Text.RegularExpressions.Regex.Replace(gallery, @"\s+", " ");
        Assert.Contains("if (await _actions.ReadAsync(Navigation, story, origin)) { EndNextBookHighlight();", flat);
        Assert.DoesNotContain("EndNextBookHighlight(); // Slice 461", gallery);
    }
}
