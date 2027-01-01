using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 775 part D (D1, D4, D5): "Thank you!" after a purchase, the offer look of a price, and the two counts of the book page. The Worker takes exactly the words the app sends, and each count is fired from its page.
public class ThankYouTests
{
    private static string[] WorkerList(string name)
    {
        Match list = Regex.Match(WorkerEventsSource.Read(RepoRoot()), @"export const " + name + @" = \[(?<names>[^\]]*)\]");
        Assert.True(list.Success, name);
        return [.. Regex.Matches(list.Groups["names"].Value, "\"([a-z0-9_]+)\"").Select(m => m.Groups[1].Value)];
    }

    [Theory]
    [InlineData(true, StoreAction.OnShelf, true)]
    [InlineData(true, StoreAction.Get, true)]
    [InlineData(true, StoreAction.Waiting, false)] // a purchase that waits keeps today's screen
    [InlineData(true, StoreAction.Finishing, false)] // so does one the store is still finishing
    [InlineData(false, StoreAction.OnShelf, false)] // cancelled or failed: nothing to thank for
    public void ThankYouShowsOnlyForAFinishedPurchase(bool bought, StoreAction after, bool shown)
    {
        Assert.Equal(shown, ThankYouRules.Shows(bought, after));
    }

    [Fact]
    public void BackToTheShelfLocks_AndKeepLookingStaysUnlocked()
    {
        Assert.True(ThankYouRules.Locks(AfterPurchaseChoice.Shelf));
        Assert.False(ThankYouRules.Locks(AfterPurchaseChoice.Store));
        Assert.Equal(BookPageUsage.AfterShelf, ThankYouRules.DetailOf(AfterPurchaseChoice.Shelf));
        Assert.Equal(BookPageUsage.AfterStore, ThankYouRules.DetailOf(AfterPurchaseChoice.Store));
    }

    [Fact]
    public void EveryChoiceHasAWordTheWorkerTakes()
    {
        foreach (AfterPurchaseChoice choice in Enum.GetValues<AfterPurchaseChoice>())
        {
            Assert.Contains(ThankYouRules.DetailOf(choice), WorkerList("AFTER_PURCHASE_CHOICES"));
        }

        Assert.Equal(BookPageUsage.AfterPurchaseChoices.Order(), WorkerList("AFTER_PURCHASE_CHOICES").Order());
    }

    [Fact]
    public void TheWorkerListsExactlyTheOfferStatesTheAppCanSend()
    {
        Assert.Equal(BookPageUsage.OfferStates.Order(), WorkerList("BOOK_OFFER_STATES").Order());
    }

    [Fact]
    public void TheWorkerAcceptsBothEventsAboutAStoreBook()
    {
        string source = WorkerEventsSource.Read(RepoRoot());

        Assert.Matches($@"\n  {UsageEventName.BookOfferState}: \{{ sources: \[SHELF_SOURCE\], detail: detailIn\(BOOK_OFFER_STATES\)", source);
        Assert.Matches($@"\n  {UsageEventName.AfterPurchaseChoice}: \{{ sources: \[SHELF_SOURCE\], detail: detailIn\(AFTER_PURCHASE_CHOICES\)", source);
    }

    [Fact]
    public void ThePageFiresBothCounts_WithNoPersonalWords()
    {
        string root = RepoRoot();
        string page = File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "Store", "StorePage.BookPage.cs"));
        string thanks = File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "Store", "StorePage.ThankYou.cs"));

        Assert.Contains("RecordShelfBook(UsageEventName.BookOfferState, row.Item.Id, row.Item.Language, state)", page);
        Assert.Contains("RecordShelfBook(UsageEventName.AfterPurchaseChoice, row.Item.Id, row.Item.Language, ThankYouRules.DetailOf(choice))", thanks);
    }

    [Fact]
    public void TheChildsShelfIsBuiltWithTheJustBoughtBooks_AndIsRebuiltWhenTheVisitLocks()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string shelf = File.ReadAllText(Path.Combine(app, "GalleryPage.ShelfPreview.cs"));
        string gallery = File.ReadAllText(Path.Combine(app, "GalleryPage.xaml.cs"));

        Assert.Contains("ShelfBooks.Own(", shelf);
        Assert.Contains("JustBoughtBooks.Snapshot())", shelf);
        Assert.Contains("RequestShelfRefresh(true)", gallery[gallery.IndexOf("void OnModeChanged", StringComparison.Ordinal)..]);
    }

    [Fact]
    public void TheShelfLocksAfterBuying_AndTheBoughtBookIsRemembered()
    {
        string thanks = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Store", "StorePage.ThankYou.cs"));

        Assert.Contains("_mode.Lock(LockCloseDetail.AfterBuying)", thanks);
        Assert.Contains("JustBoughtBooks.Add(row.Item.Id)", thanks);
    }

    [Fact]
    public void ThankYouCoversThePageBehindIt_BackIsACountedChoice_AndOlderFlowsSkipIt()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string thanks = File.ReadAllText(Path.Combine(app, "Store", "StorePage.ThankYou.cs"));
        string back = File.ReadAllText(Path.Combine(app, "Store", "StorePage.DinoPlus.cs"));
        string hook = File.ReadAllText(Path.Combine(app, "Testing", "DinoTestCommands.Purchases.cs"));

        string store = File.ReadAllText(Path.Combine(app, "StorePage.xaml.cs"));
        Assert.Contains("|| ThankYouShown)", store); // review 2 #1: every sync of the covered pages counts it as a full page over the store
        Assert.Contains("SyncCoveredPages();", thanks);
        StoreCovered covered = StorePaneRules.Covered(allBooks: false, filterSheet: false, bookPage: true, plus: true); // the Plus rule that "Thank you!" shares
        Assert.True(covered.Home && covered.AllBooks && covered.BookPage); // review 1 #3: no second Buy reachable behind it
        Assert.Contains("OnThankYouChoice(AfterPurchaseChoice.Store)", back); // Android Back and Esc are the "keep looking" choice
        Assert.Contains("if (!ThankYouInTests)", thanks); // review 1 #2: a Debug build shows it only when a flow says thanks=1
        Assert.Contains("StorePage.ThankYouInTests = command.Flag(PurchasesHookPlan.ThanksKey)", hook);
    }

    [Fact]
    public void ThankYouIsAttachedToTheStoreItself_NotThroughAPageThatMayNotBeInTheTreeYet()
    {
        string page = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.ThankYou.cs"), "NewThankYou");

        // The Plus page is out of StoreRoot until first shown: attached through its parent, "Thank you!" was silently never on screen.
        Assert.DoesNotContain("PlusPage", page);
        Assert.DoesNotContain("?.Add", page);
        Assert.Contains("StoreRoot.Children.Insert(DeferredChildren.AddOnTop<IView>(_firstOrder, [.. StoreRoot.Children], page, _waitOverlay!, RestoreResultView), page);", page);
        Assert.Contains("Grid.SetRowSpan(page, Math.Max(StoreRoot.RowDefinitions.Count, 1));", page);
        Assert.Contains("Grid.SetColumnSpan(page, Math.Max(StoreRoot.ColumnDefinitions.Count, 1));", page);
    }

    [Fact]
    public void ACoverThatHasNotArrivedIsFetched_WithASpinnerPastHalfASecond_OnABlockOfItsSize()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.ThankYou.cs");
        string load = SourceText.BodyOf(source, "LoadThankYouCover");
        string picture = SourceText.BodyOf(source, "NewThankYouPicture");

        Assert.Contains("LoadThankYouCover(row);", SourceText.BodyOf(source, "FillThankYou"));
        string fetch = SourceText.BodyOf(source, "FetchThankYouCoverAsync");
        Assert.Contains("BackgroundWork.Run(FallbackArea.Store, () => FetchThankYouCoverAsync(row.Item, visit, cancel), FallbackReason.StoreFailed)", load);
        Assert.Contains("_client.CoverPathAsync(item, cancel)", fetch);
        Assert.Contains("Task.WhenAny(fetch, Task.Delay(PictureLoadingDelay, cancel)) != fetch", fetch);
        Assert.Contains("ShowThankYouSpinner(visit, loading: true)", fetch);
        Assert.Contains("ShowThankYouSpinner(visit, loading: false)", fetch[fetch.IndexOf("finally", StringComparison.Ordinal)..]);
        Assert.Contains("visit == _thankYouVisit", SourceText.BodyOf(source, "ShowThankYouSpinner"));
        Assert.Contains("visit == _thankYouVisit && path is not null", SourceText.BodyOf(source, "ShowThankYouCover")); // another book's cover never lands here
        Assert.Contains("DropThankYouCoverLoad();", SourceText.BodyOf(source, "HideThankYou"));
        Assert.Contains("_thankYouVisit++;", SourceText.BodyOf(source, "DropThankYouCoverLoad"));
        Assert.Contains("BackgroundColor = (Color)Resources[\"CoverPlaceholder\"]", picture);
        Assert.Contains("_thankYouCover, _thankYouSpinner", picture);
        Assert.Contains("Color.FromArgb(\"#1A2B2540\")", source); // the mock's soft lower edge
    }

    [Fact]
    public void TheTwoButtonsAreTheMocks_AnIconWrappingWords_AndATransparentButtonWithTheId()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.ThankYou.cs");
        string buttons = SourceText.BodyOf(source, "NewThankYouButtons");
        string face = SourceText.BodyOf(source, "NewThankYouFace");
        string icons = SourceText.Read("src/Dino/DinoReader.App/IconView.cs");

        Assert.Contains("NewThankYouButton(IconKind.PlainLock, AppResources.BookPage_ThankYouShelf, \"StoreThankYouShelf\", primary: true)", buttons);
        Assert.Contains("NewThankYouButton(IconKind.Bag, AppResources.BookPage_ThankYouStore, \"StoreThankYouStore\", primary: false)", buttons);
        Assert.Contains("Size = 20, StrokeWidth = 2.4", face);
        Assert.Contains("LineBreakMode = LineBreakMode.WordWrap", face);
        Assert.Contains("MinimumHeightRequest", face); // a long translation grows the button instead of being cut
        Assert.Contains("SemanticProperties.SetDescription(press, text);", source);
        Assert.Contains("new Button { AutomationId = id, Style = (Style)Resources[\"CardPressButton\"]", source);
        Assert.Contains("AddThankYouEdge(button, face, press, radius);", source);
        Assert.Contains("BackgroundColor = ThankYouBrandEdge", SourceText.BodyOf(source, "AddThankYouEdge"));
        Assert.Contains("[IconKind.Bag] = \"M4 9h16l-1 11H5zM8 9V7a4 4 0 0 1 8 0v2\"", icons);
        Assert.Contains("[IconKind.PlainLock] = ", icons);
    }

    [Fact]
    public void BuyThisBooksLowerEdgeIsInsideItsOwnBox_SoNothingCutsItFlat()
    {
        string xaml = SourceText.Read("src/Dino/DinoReader.App/StorePage.xaml");
        int from = xaml.IndexOf("<Grid x:Name=\"BookBuyButton\">", StringComparison.Ordinal);
        Assert.True(from >= 0);
        string button = xaml[from..(xaml.IndexOf("</Grid>", from, StringComparison.Ordinal))];

        Assert.DoesNotContain("<Shadow", button);
        Assert.Contains("HeightRequest=\"54\" Margin=\"0,4,0,0\" BackgroundColor=\"#3f3bc4\"", button);
        Assert.Contains("HeightRequest=\"54\" Margin=\"0,0,0,4\" BackgroundColor=\"#5B57E8\"", button);
        Assert.Contains("AutomationId=\"StoreRowBuy\" Margin=\"0,0,0,4\"", button);
    }

    [Fact]
    public void TheTwoPaneButtonSizesReachEveryPill_SoBuysEdgeDoesNotTakeTheFacesPlace()
    {
        string body = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Shape.cs"), "ApplyBookButtonLook");

        Assert.Contains("foreach (Border pill in host.Children.OfType<Border>())", body);
        Assert.Contains("LabelsOf(pill)", body);
        Assert.DoesNotContain("OfType<Border>().First", body);
    }

    [Theory]
    [InlineData(".maestro/dino/store-thank-you.yaml")]
    [InlineData(".maestro/dino/ios-store-thank-you.yaml")]
    public void TheFlowsExpectTheEventsAsTheLogWritesThem(string flow)
    {
        string text = SourceText.Read(flow);

        Assert.Contains($"# expect-log: analytics-event {UsageEventName.AfterPurchaseChoice}", text);
        Assert.Contains($"# expect-log: analytics-event {UsageEventName.BookOfferState}", text);
        Assert.DoesNotContain("expect-log: [Usage]", text);
    }

    [Fact]
    public void ABookAnsweredButNotYetReadIsLoadingPrices_NotAnUnpricedRowWithNoStrip()
    {
        StoreCardPlan card = BookAccess.Plan(true, new StoreItem("b", "b", "en", 1, 1, 10, 5, null, "/dl", Sale: BookSale.Paid), false, new HashSet<string>(), new HashSet<string>(), null, StoreAnswer.Answered, priceRead: false);

        Assert.Equal(StoreAction.PricesLoading, card.Action);
        Assert.False(card.PlusOnly);
    }

    [Fact]
    public void CantBeBoughtRightNow_IsGoneFromTheAppAndEveryLanguage()
    {
        string root = RepoRoot();
        string strings = Path.Combine(root, "src", "Dino", "DinoReader.App", "Resources", "Strings");

        // the base words, the typed property and two languages; LocalizedUiTests keeps every other language file's keys equal to the base
        foreach (string name in new[] { "AppResources.resx", "AppResources.cs", "AppResources.de.resx", "AppResources.fa.resx", "AppResources.zh.resx" })
        {
            Assert.DoesNotContain("Store_NotForSale", File.ReadAllText(Path.Combine(strings, name)));
        }

        Assert.DoesNotContain("NotForSaleNow", File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "StorePage.xaml")));
        Assert.DoesNotContain("BookMain.NotForSaleNow", File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.Core", "BookPagePlan.cs")));
        Assert.DoesNotContain("StoreRowState.NotForSaleNow", File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "StorePage.xaml.cs")));
    }

    [Fact]
    public void ThePageAsksTheStoreForPlusOnlyOnlyAfterItsReadEnded()
    {
        string page = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "StorePage.xaml.cs"));

        Assert.Contains("priceRead: _client.Sales.Purchases.PriceReadEnded", page);
        Assert.Contains("detail: BookAccess.DetailOf(item, _client.Sales.Purchases.LiveDetails)", page);
    }

    [Fact]
    public void ABookOnTheShelfOnceCountsOncePerStateAVisitShows()
    {
        var counter = new BookOfferCounter();

        Assert.Null(counter.Take(1, null)); // loading: nothing to count
        Assert.Equal("connect", counter.Take(1, "connect"));
        Assert.Null(counter.Take(1, "connect")); // the same state redrawn
        Assert.Equal("buy", counter.Take(1, "buy")); // the store answered
        Assert.Null(counter.Take(1, null)); // a state with no word does not reset the last one
        Assert.Null(counter.Take(1, "buy"));
        Assert.Equal("buy", counter.Take(2, "buy")); // the page opened again
    }

    [Theory]
    [InlineData("£0.99", 1.99, "£1.99")]
    [InlineData("0,99 €", 1.99, "1,99 €")]
    [InlineData("$0.99", 2, "$2.00")]
    [InlineData("¥120", 300, "¥300")]
    [InlineData("1.299,00 kr", 1999, "1.999,00 kr")]
    [InlineData("US$ 12.50", 25, "US$ 25.00")]
    [InlineData("1 299 Ft", 1999, "1 999 Ft")]
    public void TheNormalPriceIsWrittenInTheBuyersOwnFormat(string shown, double normal, string expected)
    {
        Assert.Equal(expected, OfferText.Normal(shown, (decimal)normal));
    }

    [Theory]
    [InlineData("Free", 1.99)]
    [InlineData("١٫٩٩ ر.س", 2.99)] // other digits: no price is crossed out
    [InlineData("£0.99", -1)]
    public void WhenTheFormatCannotBeFollowedNoPriceIsCrossedOut(string shown, double normal)
    {
        Assert.Null(OfferText.Normal(shown, (decimal)normal));
    }

    [Fact]
    public void AnOfferShowsTheCrossedOutPriceOnlyWhenTheNormalOneIsHigherAndKnown()
    {
        Assert.Null(BookPriceLook.Of("£0.99", null)!.CrossedOut);
        Assert.Null(BookPriceLook.Of("£0.99", new BookPrice("£0.99", 0.99m, "GBP"))!.CrossedOut);
        Assert.Null(BookPriceLook.Of("£0.99", BookPrice.From("£0.99", 0.99m, "GBP", null, 0.99m))!.CrossedOut); // not higher: dropped
        Assert.Null(BookPriceLook.Of("£0.99", new BookPrice("£0.49", 0.49m, "GBP", null, 1.99m))!.CrossedOut); // the details are about another price
        Assert.Equal("£1.99", BookPriceLook.Of("£0.99", new BookPrice("£0.99", 0.99m, "GBP", null, 1.99m))!.CrossedOut);
        Assert.True(BookPriceLook.Of("£0.99", new BookPrice("£0.99", 0.99m, "GBP", null, 1.99m))!.IsOffer);
        Assert.Equal("£2.49", BookPriceLook.Of("£0.99", new BookPrice("£0.99", null, "GBP", "£2.49", null, true))!.CrossedOut); // Microsoft's own text
        Assert.Null(BookPriceLook.Of(" ", null));
    }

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
