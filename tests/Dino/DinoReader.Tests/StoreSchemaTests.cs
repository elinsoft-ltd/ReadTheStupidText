using System.Text.RegularExpressions;
using System.Xml.Linq;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 806 part D: every store address says which reader asks; a book whose sound only a newer app can read is not bought, not fetched and says so; and the two counts. The rules are pure Core code, run here; the app's pages and its
/// store client cannot run in this project, so the places that must ask the rule are read from their source.
/// </summary>
public class StoreSchemaTests
{
    private const string Id = "0123456789abcdef0123456789abcdef";
    private static readonly BookSchema Ours = new(ReaderSchema.Version, []);
    private static readonly BookSchema Later = new(ReaderSchema.Version + 1, []);
    private static readonly BookSchema LaterAndOurs = new(ReaderSchema.Version + 1, [ReaderSchema.Version]);

    // ---- D1: the address ----

    [Theory]
    [InlineData("/api/stories")]
    [InlineData("/api/books?language=en&skip=100")]
    [InlineData($"/api/books/{Id}/file")]
    [InlineData($"/api/books/{Id}/file?size=hd")]
    [InlineData($"/api/books/{Id}/sound?language=fa")]
    [InlineData($"/api/books/{Id}/preview")]
    [InlineData($"/api/books/{Id}/preview-sound?language=en")]
    [InlineData($"/api/books/{Id}/cover?d=5")]
    [InlineData($"/api/stories/{Id}/download?v=3")]
    [InlineData($"/api/stories/{Id}/audio/en?v=2")]
    [InlineData($"/api/stories/{Id}/inside/1")]
    public void EveryKindOfRequestCarriesTheAppsSchemaOnce(string path)
    {
        var plain = new Uri(new Uri("https://store.example"), path);

        Uri asked = StoreSchema.On(plain);

        string[] parts = asked.Query.TrimStart('?').Split('&');
        Assert.Single(parts, part => part.StartsWith("schema=", StringComparison.Ordinal));
        Assert.Contains($"schema={ReaderSchema.Version}", parts);
        Assert.Equal(plain.AbsolutePath, asked.AbsolutePath);
        Assert.All(plain.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries), part => Assert.Contains(part, parts));
    }

    [Fact]
    public void AnAddressOfAnOlderAppsList_GetsThisAppsNumberInPlaceOfItsOwn()
    {
        Uri asked = StoreSchema.On(new Uri($"https://store.example/api/books/{Id}/sound?schema=2&language=fa"), schema: 7);

        Assert.Equal("?language=fa&schema=7", asked.Query);
        Assert.Equal(asked, StoreSchema.On(asked, schema: 7));
    }

    [Fact]
    public void NoStoreRequestTakesItsAddressFromAnywhereElse()
    {
        string client = App("StoreClient.cs") + App("StoreClient.Redirect.cs") + App("StoreClient.ListStart.cs") + App("StoreClient.ReaderSchema.cs");

        Assert.Contains("return ownHost && ownPath ? StoreSchema.On(uri)", Member(App("StoreClient.cs"), "public static Uri Resolve(string path)"));
        Assert.Single(Regex.Matches(client, @"new Uri\(new Uri\(BaseAddress\), path\)")); // Resolve's own line: every other address comes from it
        Assert.Contains("Uri uri = Resolve(path);", Member(App("StoreClient.cs"), "private static HttpRequestMessage RequestFor("));
        Assert.Contains("Uri target = Resolve(", App("StoreClient.Redirect.cs")); // the address the server points to
        Assert.All(Regex.Matches(client, @"new HttpRequestMessage\((?<args>[^)]*)\)").Select(m => m.Groups["args"].Value), args => Assert.Equal("HttpMethod.Get, uri", args));
    }

    // ---- D2: which books ----

    [Fact]
    public void ABookNeedsANewerApp_OnlyInTheLanguageItWouldOpenIn()
    {
        StoreItem book = Book(("en", Later), ("fa", Ours));

        Assert.True(book.SoundNeedsNewerApp("en", "en"));
        Assert.False(book.SoundNeedsNewerApp("fa", "en")); // the child's Farsi is readable: the book is got and opens in it
        Assert.True(book.SoundNeedsNewerApp("de", "en")); // no German sound: it would open in English
        Assert.False(book.EverySoundReadable);
    }

    [Fact]
    public void TheStoryLanguagePickedMayBeTheOneThatNeedsIt_WhileTheAppsOwnIsReadable()
    {
        StoreItem book = Book(("en", Ours), ("fa", Later));

        Assert.Equal("en", book.OpeningLanguage("fa", "en")); // as the shelf opens it: the sound that can be had
        Assert.False(book.SoundNeedsNewerApp("fa", "en"));
    }

    [Fact]
    public void AReadableBookNeverNeedsIt()
    {
        Assert.False(Book(("en", LaterAndOurs)).SoundNeedsNewerApp("en", "en")); // the newer sound lists this reader
        Assert.False(Book(("en", BookSchema.Original)).SoundNeedsNewerApp("en", "en")); // an older sound: an update would not help
        Assert.False(Book().SoundNeedsNewerApp("en", "en")); // no sound at all, or an older server with no mark
        Assert.True(Book(("en", LaterAndOurs)).EverySoundReadable);
        Assert.False(StoreSchema.NeedsNewerApp(new BookSchema(5, []), app: 5));
        Assert.True(StoreSchema.NeedsNewerApp(new BookSchema(6, [4]), app: 5));
    }

    [Fact]
    public void AnEntryWithNoFilesIsABookNoPartOfWhichThisAppReads()
    {
        Assert.True((Book() with { DownloadUrl = string.Empty }).EntryNeedsNewerApp("en", "en"));
        Assert.False(Book().EntryNeedsNewerApp("en", "en"));
    }

    // ---- D2: the book page ----

    [Theory]
    [InlineData(false, false, BookMain.Get)]
    [InlineData(true, false, BookMain.Get)]
    [InlineData(false, true, BookMain.Buy)]
    public void TheButtonShowsButDoesNothing_WhenTheBookNeedsANewerApp(bool failed, bool paid, BookMain main)
    {
        BookPageInput input = Page(paid) with { Failed = failed, NeedsNewerApp = true };

        BookPagePlan plan = BookPagePlan.Choose(input);

        Assert.Equal(failed ? BookMain.TryAgain : main, plan.Main);
        Assert.True(plan.NeedsNewerApp);
        Assert.Equal(BookTap.Nothing, plan.Tap);
        Assert.NotEqual(BookTap.Nothing, BookPagePlan.Choose(input with { NeedsNewerApp = false }).Tap);
    }

    [Fact]
    public void ABookOnTheShelfOrOnItsWayThere_SaysNothingAboutANewerApp()
    {
        Assert.False(BookPagePlan.Choose(Page(paid: false, onShelf: true) with { NeedsNewerApp = true }).NeedsNewerApp);
        Assert.False(BookPagePlan.Choose(Page(paid: false) with { Downloading = true, NeedsNewerApp = true }).NeedsNewerApp);
    }

    [Fact]
    public void ThePageDrawsTheWordsBesideAStillButton_AndATapGoesThroughTheGate()
    {
        string page = App("Store", "StorePage.NeedsUpdate.cs");

        Assert.Contains("NeedsNewerApp: _client.NeedsNewerApp(row.Item)", App("Store", "StorePage.BookPage.cs"));
        Assert.Contains("DrawNeedsUpdate(plan);", Member(App("Store", "StorePage.BookPage.cs"), "private void RefreshBookPage()"));
        Assert.Contains("press.IsEnabled = !still;", Member(page, "private static void SetStill("));
        Assert.Contains("[BookGetButton, BookBuyButton, BookTryAgainButton, BookPreviewButton]", page);
        Assert.Contains("string words = AppResources.BookPage_NeedsUpdate;", page);
        Assert.Contains("UpdatePage.GatedUpdateAsync(", Member(page, "private async void OnNeedsUpdateTapped("));
    }

    // ---- D3: the cover ----

    [Fact]
    public void TheStoreCardWearsTheShelfCoversOwnLook()
    {
        string card = App("Store", "StoreCardView.cs");

        Assert.Contains("ArrivingCover.DarkLayer", card);
        Assert.Contains("ArrivingCover.NewUpdateWords(AppResources.BookPage_UpdateApp)", card);
        Assert.Contains("_words = NewUpdateWords(AppResources.Update_Title);", App("ArrivingCover.cs")); // the shelf draws the same label with its own words (Slice 801)
        Assert.Contains("canvas.FillColor = DarkLayer;", App("ArrivingCover.cs"));
        Assert.Contains("$\"{Title}. {AppResources.BookPage_UpdateApp}\"", App("Store", "StoreRow.Pill.cs")); // spoken as the card shows it
        Assert.Contains("_needsNewerApp && !IsOnShelf && !IsDownloading", App("Store", "StoreRow.Pill.cs"));
    }

    [Fact]
    public void TheStoreCardsDarkLayerIsNotTheBackgroundOfAnInputTransparentLayout()
    {
        string draw = Member(App("Store", "StoreCardView.cs"), "private void DrawUpdateWords(StoreRow row)");

        Assert.DoesNotContain("BackgroundColor", draw); // MAUI on Windows drops the background of an input-transparent layout
        Assert.Contains("new BoxView { Color = ArrivingCover.DarkLayer, InputTransparent = true }", draw);
        Assert.Contains("AutomationId = \"StoreCardNeedsUpdate\", InputTransparent = true", draw); // taps still reach the card
        AssertInOrder(draw, "new BoxView", "ArrivingCover.NewUpdateWords("); // the words are drawn over the layer
    }

    [Fact]
    public void TheStoreCoverSaysUpdateTheApp()
    {
        XElement words = XDocument.Load(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings", "Features", "BookPage.resx")).Root!;

        XElement cover = Assert.Single(words.Elements("data"), e => (string?)e.Attribute("name") == "BookPage_UpdateApp");
        Assert.Equal("Update the app", cover.Element("value")!.Value); // the words D3 quotes; LocalizedUiTests holds every language to the same keys
    }

    // ---- D4: nothing is fetched ----

    [Fact]
    public void GetAsksTheRuleFirst_BeforeTheRowTurnsAndBeforeAnythingIsAsked()
    {
        string get = Member(App("StorePage.xaml.cs"), "private async Task GetAsync(StoreRow row, bool settleFirst = true)");

        AssertInOrder(get, "if (KeptForNewerApp(row))", "return;", "row.SetState(StoreRowState.Downloading);", "AddFromStoreAsync(");
        Assert.Contains("_client.NeedsNewerApp(row.Item)", Member(App("Store", "StorePage.NeedsUpdate.cs"), "private bool KeptForNewerApp("));
    }

    [Fact]
    public void TheDownloadAfterBuying_TheThankYouPageAndTheTour_GoThroughGet()
    {
        Assert.Contains("await GetAsync(row);", Member(App("Store", "StorePage.BuyCheck.cs"), "private async Task GetArrivedAsync("));
        Assert.Contains("GetAsync(row)", Member(App("Store", "StorePage.ThankYou.cs"), "private void FinishBought("));
        Assert.Contains("GetAsync(row, settleFirst: false)", Member(App("Tour", "StorePage.Tour.cs"), "private void TourGet("));
        Assert.Contains("!_client.NeedsNewerApp(row.Item)", Member(App("Tour", "StorePage.Tour.cs"), "private void OnHomeCardOpened("));
    }

    [Fact]
    public void BuyAndThePreviewAskTheRuleBeforeTheSheetAndTheFile()
    {
        AssertInOrder(Member(App("StorePage.xaml.cs"), "private async Task BuyAsync(StoreRow row)"), "ReadOwnListBehindWaitAsync(", "KeptForNewerApp(row)", "RecordShown(", "_wait.RunAsync(");
        AssertInOrder(Member(App("Store", "StorePage.Preview.cs"), "private async Task OpenPreviewAsync("), "ReadOwnListBehindWaitAsync(", "KeptForNewerApp(row)", "_previewStore.OpenAsync(");
    }

    [Fact]
    public void AKeptPreviewStillOpensWhenTheOlderListCannotBeReadAgain_AndFetchesNothing()
    {
        string open = Member(App("Store", "StorePage.Preview.cs"), "private async Task OpenPreviewAsync(");

        AssertInOrder(open, "bool keptOnly = list == DownloadOutcome.Failed && _previewStore.Holds(row.Item);", "(list != DownloadOutcome.Done && !keptOnly) || KeptForNewerApp(row)",
            "SetPreviewFailed(list == DownloadOutcome.Failed && !keptOnly);", "return;", "_previewStore.OpenAsync(row.Item, language, link.Token, keptOnly)");
        Assert.Contains("PreviewCache.Plan(KeptFor(item, language), item, language, mayFetchSound: !keptOnly)", App("Store", "PreviewStore.cs"));
        Assert.Contains("_previewStore.OpenAsync(item, language, cancel, keptOnly)", App("Store", "StorePage.Preview.cs")); // the preview's language switch fetches nothing either
    }

    [Fact]
    public void TheAutomaticDownloadsAndTheLastGuardFetchNothingEither()
    {
        AssertInOrder(Member(App("BackgroundBooks.Arrivals.cs"), "public async Task<DownloadOutcome> AddFromStoreAsync("), "store.NeedsNewerApp(item)", "return DownloadOutcome.Cancelled;", "new Ride(");
        AssertInOrder(Member(App("FirstBookPrefetch.cs"), "private async Task<BackgroundResult> RunJobAsync("), "store.NeedsNewerApp(item)", "BackgroundResult.Done", "RunPackageAsync(");
        AssertInOrder(Member(App("StoreClient.cs"), "private async Task<DownloadOutcome> RunDownloadHeldAsync("), "KeepFromFetchingAsync(item, cancel)", "return ended;", "RunDownloadAsync(ItemToDownload(item)");
        AssertInOrder(Member(App("StoreClient.ReaderSchema.cs"), "private async Task<DownloadOutcome?> KeepFromFetchingAsync("), "ReadOwnListAsync(cancel, item.Id)", "NeedsNewerApp(item)", "DownloadOutcome.Cancelled");
    }

    [Fact]
    public void ATestBuildsOwnPackageAddressIsNotReplacedByTheListsEntry()
    {
        string pick = Member(App("StoreClient.ReaderSchema.cs"), "private StoreItem ItemToDownload(StoreItem item)");

        AssertInOrder(pick, "#if DINO_TEST_BOOKS", "Testing.TestStore.Serves(item.DownloadUrl)", "return item;", "#endif", "return EntryToFetch(item);");
        Assert.Contains("DownloadUrl = TestStore.FileScheme + ", App("Testing", "DinoTestCommands.FullShelf.cs")); // the address the full-shelf hook gives a paid book
        Assert.Contains("url.StartsWith(FileScheme, StringComparison.Ordinal)", App("Testing", "TestStore.cs"));
    }

    [Fact]
    public void AnOlderAppsListIsReadAgainBeforeABookASoundOrAnUpdate()
    {
        AssertInOrder(Member(App("StoreClient.ReaderSchema.cs"), "private async Task<bool> ReadAgainIfOlderAsync("), "BookListPlan.IsOfAnotherReader(", "Sync.ReadAsync(cancel)", "_listOfThisReader = true;");
        AssertInOrder(Member(App("StoreClient.cs"), "private async Task<PackInstall> InstallOnePackAsync("), "ReadAgainIfOlderAsync(cancel)", "packs.InstallAsync(");
        AssertInOrder(Member(App("StoreClient.cs"), "public async Task<PackageFetch> FetchPackageFileAsync("), "ReadAgainIfOlderAsync(cancel)", "await FetchPackageAsync(");
    }

    // ---- D5: the counts ----

    [Fact]
    public void ACardsWordsCountOncePerBookAndVisit()
    {
        var watch = new CardUpdateWatch();
        Assert.False(watch.CameUp("a")); // drawn while the shop was hidden
        Assert.Equal(["a"], watch.Begin());
        Assert.Empty(watch.Begin()); // a page went away over the shop: the same visit
        Assert.False(watch.CameUp("a")); // the same book on a second card (All books), or its card drawn again
        Assert.True(watch.CameUp("b"));
        watch.WentAway("b");
        Assert.False(watch.CameUp("b"));

        watch.End();
        Assert.False(watch.CameUp("c"));
        watch.WentAway("c");
        Assert.Equal(["a", "b"], watch.Begin().Order()); // the next visit counts what it shows, and no card that is gone
    }

    [Fact]
    public void ThePagesWordsCountOncePerOpeningAndLanguage()
    {
        var page = new PageUpdateCounter();
        Assert.True(page.Take(1, "en"));
        Assert.False(page.Take(1, "en")); // a redraw
        Assert.True(page.Take(1, "fa"));
        Assert.True(page.Take(2, "fa"));
    }

    [Theory]
    [InlineData(UsageEventName.NeedsAppUpdateShown, "needs_app_update_shown")]
    [InlineData(UsageEventName.NeedsAppUpdateTapped, "needs_app_update_tapped")]
    public void BothCountsNameTheBook_TheLanguageAndThePlace(string name, string sent)
    {
        foreach (string place in NeedsAppUpdateUsage.Places)
        {
            UsageEvent counted = UsageEvent.ForShelfBook(name, Id, "fa", place, 1, "1.160.0", AppPlatform.Android, DateTimeOffset.UnixEpoch)!;
            Assert.Equal((sent, Id, "fa", place), (counted.Name, counted.Book, counted.Language, counted.Detail));
        }
    }

    [Fact]
    public void TheWorkerTakesBothWithExactlyTheAppsPlaces()
    {
        string source = WorkerEventsSource.Read(RepoRoot());
        Match list = Regex.Match(source, @"export const NEEDS_APP_UPDATE_PLACES = \[(?<names>[^\]]*)\]");

        Assert.Equal(NeedsAppUpdateUsage.Places.Order(), Regex.Matches(list.Groups["names"].Value, "\"([a-z0-9_]+)\"").Select(m => m.Groups[1].Value).Order());
        foreach (string name in new[] { UsageEventName.NeedsAppUpdateShown, UsageEventName.NeedsAppUpdateTapped })
        {
            Assert.Matches($@"\n  {name}: \{{ sources: \[SHELF_SOURCE\], detail: detailIn\(NEEDS_APP_UPDATE_PLACES\)", source);
        }
    }

    [Fact]
    public void TheThreePlacesSendThem()
    {
        string store = App("Store", "StorePage.NeedsUpdate.cs");
        string shelf = App("GalleryPage.Arrivals.cs");

        Assert.Contains("_usage.RecordShelfBook(name, item.Id, _client.OpeningLanguageOf(item), place)", store);
        Assert.Contains("_cardUpdates.CameUp(row.Item.Id)", store);
        Assert.Contains("plan.NeedsNewerApp && _pageUpdates.Take(_bookVisit,", store);
        Assert.Contains("CountNeedsUpdate(UsageEventName.NeedsAppUpdateTapped, row.Item, NeedsAppUpdateUsage.BookPage)", store);
        Assert.Contains("BeginCardUpdateCounts();", Member(App("Store", "StorePage.VisitCounts.cs"), "private void BeginVisitCounts()"));
        Assert.Contains("_cardUpdates.End();", Member(App("Store", "StorePage.VisitCounts.cs"), "private void EndVisitCounts()"));
        Assert.Contains("RecordShelfBook(UsageEventName.NeedsAppUpdateShown, id, packs.OpeningLanguage(story), NeedsAppUpdateUsage.Shelf)", Member(shelf, "private void CountClosedLook("));
        Assert.Contains("RecordShelfBook(UsageEventName.NeedsAppUpdateTapped, id, packs.OpeningLanguage(story), NeedsAppUpdateUsage.Shelf)", Member(shelf, "private async Task UpdateFromClosedBookAsync("));
    }

    [Fact]
    public void BothSavedQueriesLeaveOutTheTestVersions()
    {
        string doc = File.ReadAllText(Path.Combine(RepoRoot(), "docs", "analytics", "ninjalog-queries.md")).ReplaceLineEndings("\n");
        string section = doc[doc.IndexOf("## Sessions per reader schema", StringComparison.Ordinal)..doc.IndexOf("## App alarms", StringComparison.Ordinal)];
        string[] queries = [.. section.Split('\n').Where(line => line.StartsWith("index=dino_usage", StringComparison.Ordinal))];

        Assert.Equal(2, queries.Length);
        Assert.All(queries, query => Assert.Contains("version!=99.0.0 version!=1.199.0 ", query));
    }

    private static StoreItem Book(params (string Language, BookSchema Schema)[] sounds) =>
        new(Id, "Book", "en", 1, 1, 10, 5, null, "/dl", Audio: sounds.Length == 0 ? null : sounds.ToDictionary(s => s.Language, s => new AudioPackInfo(1, 10, "/a") { Schema = s.Schema }));

    private static BookPageInput Page(bool paid, bool onShelf = false)
    {
        StoreItem item = Book() with { Sale = paid ? BookSale.Paid : BookSale.Free };
        StoreCardPlan card = BookAccess.Plan(true, item, onShelf, new HashSet<string>(), new HashSet<string>(), paid ? "£0.99" : null, StoreAnswer.Answered);
        return new BookPageInput(card, !paid, false, false, false, false, false, "£1.99", BookPagePrices.Loaded);
    }

    private static void AssertInOrder(string source, params string[] parts)
    {
        int at = 0;
        foreach (string part in parts)
        {
            int found = source.IndexOf(part, at, StringComparison.Ordinal);
            Assert.True(found >= 0, $"not found in order: {part}");
            at = found + part.Length;
        }
    }

    private static string Member(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"not found: {signature}");
        return source[start..source.IndexOf("\n\t}", start, StringComparison.Ordinal)];
    }

    private static string App(params string[] path) => File.ReadAllText(Path.Combine([RepoRoot(), "src", "Dino", "DinoReader.App", .. path])).ReplaceLineEndings("\n");

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root (ReadTheStupidText.slnx) not found.");
    }
}
