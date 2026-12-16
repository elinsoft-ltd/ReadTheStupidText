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

    // Slice 593 (item 6): source assertions compare text with every run of whitespace (CRLF, LF, tabs, spaces) folded to one space, so a line-ending or indent change never fails them.
    private static string Flat(string text) => System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ");

    private static string AppSource(string file) => Flat(File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", file)));

    [Fact]
    public void ThePriceWait_RacesTheLookupAgainstCancel_AndACancelledWaitIsNotALoadedStore()
    {
        string store = AppSource("StorePage.xaml.cs");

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
        string gallery = AppSource("GalleryPage.xaml.cs");

        Assert.Contains("if (await _actions.ReadAsync(Navigation, story, origin)) { EndNextBookHighlight();", gallery);
        Assert.DoesNotContain("EndNextBookHighlight(); // Slice 461", gallery);
    }

    // Slice 593 (item 1): a restore asked for while the store is not loaded (a cancelled price wait) shows the notice and never runs against empty rows.
    [Fact]
    public void ARestoreOnAStoreThatIsNotLoaded_ShowsTheNoticeInsteadOfNothingFound()
    {
        string store = AppSource("StorePage.xaml.cs");
        int from = store.IndexOf("private async Task RestoreNowAsync()", StringComparison.Ordinal);
        Assert.True(from >= 0);
        string body = store[from..];

        Assert.Contains("_loadCancelled = !_loaded;", store);
        Assert.Contains("_loading = true; _loadCancelled = false;", store);
        int guard = body.IndexOf("if (_loadCancelled) { ShowRestoreMessage(AppResources.Store_OfflineTitle, RestoreMessageKind.Notice);", StringComparison.Ordinal);
        Assert.True(guard > 0 && guard < body.IndexOf("_restoring = true;", StringComparison.Ordinal));
    }

    // Slice 593 (item 5): the gallery behind the first-book highlight is made fresh by each ReplaceRoot (a transient page), the highlight is armed before it is resolved, and every shelf build ends in ApplyShelfBanners.
    [Fact]
    public void TheArmedHighlight_ReachesAFreshGallery_WhoseShelfBuildAppliesTheBanners()
    {
        string root = StarterBuilder.RepoRoot();
        string registration = Flat(File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "Registration", "PagesRegistration.cs")));
        string route = AppSource("OnboardingSteps.Route.cs");
        string gallery = AppSource("GalleryPage.xaml.cs");

        Assert.Contains("services.AddTransient<GalleryPage>();", registration);
        int arm = route.IndexOf("OnboardingShelfHighlight.Arm();", StringComparison.Ordinal);
        int replace = route.IndexOf("ReplaceRoot(services.GetRequiredService<GalleryPage>())", arm, StringComparison.Ordinal);
        Assert.True(arm > 0 && replace > arm);
        Assert.Contains("ApplyShelfEdit(built, stamps); ApplyShelfBanners();", gallery); // Slice 601: the tiles are edited into the list (ShelfTileSync), then the banners follow
        Assert.Contains("ApplyNextBookBanner(_mode.Tab == CornerTab.Books);", gallery);
    }

    // Slice 593 (item 3): the sentence join takes the app language, which an async flow keeps, never CurrentUICulture.
    [Fact]
    public void TheNothingFoundMessage_JoinsWithTheAppCulture()
    {
        string store = AppSource("StorePage.xaml.cs");

        Assert.Contains("AppResources.Store_NothingBought_FreeBooks, AppResources.Culture.TwoLetterISOLanguageName)", store);
        Assert.DoesNotContain("CurrentUICulture.TwoLetterISOLanguageName", store);
    }

    // Slice 593 (item 4): any open ends the highlight (the shelf hides its banner through Ended); a lapsed book returns before that and keeps it.
    [Fact]
    public void AnyBookThatOpens_EndsTheHighlight_ALapsedOneKeepsIt()
    {
        string actions = AppSource("StoryActions.cs");
        int lapsed = actions.IndexOf("IsLocked(story)", StringComparison.Ordinal); // Slice 666: a locked book (lapsed or sold and unbought)
        int push = actions.IndexOf("await navigation.PushAsync(reading);", StringComparison.Ordinal);
        int clear = actions.IndexOf("OnboardingShelfHighlight.Clear();", StringComparison.Ordinal);

        Assert.True(lapsed > 0 && lapsed < push && push < clear);
        Assert.Contains("return false;", actions[lapsed..push]); // the lapsed book leaves before the clear
        Assert.Contains("OnboardingShelfHighlight.Ended += OnEnded;", AppSource("GalleryPage.xaml.cs"));
    }
}
