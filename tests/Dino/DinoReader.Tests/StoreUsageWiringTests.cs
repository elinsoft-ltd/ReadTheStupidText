using System.Text.RegularExpressions;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 754 E: that the app's files no test project can compile (MAUI pages, the counter, the store client) call the Core rules at the right places. The rules themselves run in <see cref="StoreUsageVisitTests"/> and <see cref="StoreUsageCallFactsTests"/>.</summary>
public class StoreUsageWiringTests
{
    private static string Source(params string[] path) =>
        Regex.Replace(File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. path])), @"\s+", " ");

    private static readonly string Page = Source("StorePage.xaml.cs");
    private static readonly string Visit = Source("Store", "StorePage.VisitCounts.cs");
    private static readonly string Counter = Source("UsageCounter.cs");
    private static readonly string Client = Source("StoreClient.cs");
    private static readonly string Purchases = Source("Purchases", "BookPurchases.cs");

    private static string Method(string source, string head, string next)
    {
        int from = source.IndexOf(head, StringComparison.Ordinal);
        Assert.True(from >= 0, head);
        int to = source.IndexOf(next, from + head.Length, StringComparison.Ordinal);
        Assert.True(to > from, next);
        return source[from..to];
    }

    [Fact]
    public void A_visit_opens_when_the_shop_appears_and_ends_when_it_goes()
    {
        Assert.Contains("BeginVisitCounts();", Method(Page, "private async Task AppearingAsync()", "if (_loading)"));
        Assert.Contains("EndVisitCounts();", Method(Page, "public void Disappearing()", "_lifetime.Cancel();"));
        Assert.Contains("EndVisitCounts();", Method(Page, "private void OnHandlerChanged(", "private readonly WaitController _wait;"));
        Assert.Contains("window.Stopped += OnVisitWindowStopped;", Visit);
        Assert.Contains("old.Stopped -= OnVisitWindowStopped;", Visit);
    }

    [Fact]
    public void The_list_is_counted_where_it_is_shown_and_the_offer_at_every_redraw_of_the_cards()
    {
        Assert.Matches(@"Show\(ListPanel\); CountListShown\(\);", Page);
        Assert.Matches(@"Show\(_allRows\.Count == 0 \? EmptyView : ListPanel\); CountListShown\(\);", Page);
        Assert.Equal(3, Regex.Matches(Page, @"CountListShown\(\);").Count); // saved, live, and a visit that finds the list there
        Assert.Contains("CountOffer();", Method(Page, "private void ApplyPricesNotice()", "RefreshBookPage();"));
    }

    [Fact]
    public void Every_place_that_says_no_payments_counts_it()
    {
        Assert.Contains("CountIfPaymentsBlocked(notice);", Page);
        Assert.Contains("CountIfPaymentsBlocked(hold);", Page);
        Assert.Contains("CountIfPaymentsBlocked(page.Hold);", Source("Store", "StorePage.DinoPlus.cs"));
        Assert.Contains("CountIfPaymentsBlocked(outcome);", Source("Store", "StorePage.BuyCheck.cs"));
        Assert.Contains("RecordPaymentsBlocked();", Source("GalleryPage.xaml.cs"));
        Assert.Contains("new PaymentsBlockedOnce(", Counter);
    }

    [Fact]
    public void One_failed_load_of_the_list_is_one_count()
    {
        Assert.Contains("new StoreListRun<StoreListing>(client.AskListAsync,", Page);
        Assert.Contains("(listing, tryNo) => client.ReportListFailure(listing, tryNo));", Page);
        string ask = Method(Client, "public async Task<StoreListing> AskListAsync(", "public async Task<string?> CoverPathAsync(");
        Assert.DoesNotContain("ReportFallback(", ask); // the listing carries its failure; whoever asked counts it
        Assert.DoesNotContain("ReportListFailure(", ask);
        Assert.Contains("StoreListing listing = await AskListAsync(cancel); ReportListFailure(listing, null);", Client); // every other caller of the list, as before
    }

    [Fact]
    public void Every_store_failure_of_the_client_and_the_page_says_whose_it_was()
    {
        Assert.Single(Regex.Matches(Client, @"Fallbacks\.Report\(FallbackArea\.Store")); // the settle time-out, whose reason alone says it
        Assert.DoesNotMatch(@"Fallbacks\.Report\(FallbackArea\.Store", Page);
        Assert.Contains("NoteStoreFallback(reason, string.Empty, readIn, null, storeCode);", Counter); // and one with no facts still gets who that reason is about
        Assert.Contains("StoreCodes.OfStoreKitPrices(answer is not null,", Source("Platforms", "iOS", "Purchases", "IosPurchases.cs"));
    }

    [Fact]
    public void The_shops_counts_wait_for_the_settings_and_nothing_waits_for_the_counts()
    {
        Assert.Contains("config.Fetched += (_, _) => ReleaseHeld();", Counter);
        Assert.Contains("_held.Clear();", Method(Counter, "public bool Enabled", "private bool Queue("));
        Assert.DoesNotMatch(@"await [^;]*(_visitCounts|FinishingCount|RecordPaymentsBlocked|RecordShop)", Page + Visit + Purchases);
    }

    [Fact]
    public void A_purchase_being_finished_is_counted_beside_the_ledger_that_decides_it()
    {
        Assert.Contains("_ownership.NoteBought(productId); FinishingCount.Bought(productId);", Purchases);
        Assert.Contains("FinishingCount.Shown(productId); RaiseChanged();", Purchases);
        Assert.Contains("FinishingCount.Read(finishingBefore, Finishing, listed);", Method(Purchases, "private void NoteOwnership(", "public sealed class BookSales("));
    }

    [Fact]
    public void The_network_is_read_where_the_call_failed_and_travels_with_the_failure()
    {
        // The list is counted when its retry run ends and a price problem when the schedule ends: by then an offline phone may be online again.
        Assert.Contains("ElapsedMs: MillisecondsSince(asked), Network: UsageCounter.NetworkKind());", Method(Client, "private static StoreCallFacts FactsOf(", "private static StoreListFailure FailureOf("));
        Assert.Equal(1, Regex.Matches(Client, @"Network: UsageCounter\.NetworkKind\(\)").Count); // a failed call (Slice 789 part D: the books API lists no malformed entries to lose, so the second, for a list that lost books, is gone)
        Assert.Contains("Network: UsageCounter.NetworkKind());", Method(Purchases, "private StoreCallFacts StoreFacts(", "private static int MillisecondsSince("));
        Assert.Equal(3, Regex.Matches(Purchases, @"Network: UsageCounter\.NetworkKind\(\)").Count); // the store's own calls, and the two plan end rows
        Assert.Contains("problem with { Call = StoreFacts(StoreCallSite.Prices, _storeAskMs, tryNo) }", Purchases);
        Assert.Contains("fallbacks.ReportStore(FallbackArea.Store, problem.Reason, problem.Call", Method(Purchases, "private void SendPriceProblem(", "private void ReportFallback("));
        Assert.Contains("public static string NetworkKind() { try {", Counter);
    }

    [Fact]
    public void A_failed_read_says_which_try_it_was_by_the_retry_schedules_own_count()
    {
        Assert.Contains("int tryNo = Retry.CountRead(ReadFailed(read));", Purchases);
        Assert.Contains("StoreCallSite.Prices, MillisecondsSince(asked), Retry.CountRead(failed: true));", Purchases);
        Assert.Contains("StoreCallSite.Owned, _storeAskMs, tryNo);", Purchases);
        Assert.DoesNotContain("ReadTry", Purchases); // the session's price read number said 1 twice for two thrown reads, and 8 for a first failure
    }

    [Fact]
    public void A_Dino_Plus_opening_and_the_plan_bought_from_it_name_the_book_whose_page_led_there() // Slice 793
    {
        string plus = Source("Store", "StorePage.DinoPlus.cs");
        string preview = Source("Store", "StorePage.Preview.cs");

        Assert.Contains("string? book = BookAccess.PlanBookOf(from, _bookRow?.Item.Id);", Method(plus, "private void OpenPlusPage(string from)", "_plusOpen = true;"));
        Assert.Contains("_client.Sales.Purchases.PlanBook = book; RecordPlusOpened(from, book);", plus);
        Assert.Contains("_usage.RecordShelfBook(UsageEventName.DinoPlusOpened, bookId, UsageEvent.NoLanguage, from);", Method(preview, "private void RecordPlusOpened(string from, string? bookId)", "private void RecordFiltersApplied("));
        Assert.Contains("return new PurchaseCount(what, outcome, offer, PlanBook);", Method(Purchases, "private PurchaseCount? CountOf(", "return book is null ? null"));
        Assert.Contains("_openPurchases.Begin(productId, askedOffer, count.BookId, count.Language,", Purchases);
        Assert.Contains("_client.Sales.Purchases.PlanBook = null;", Method(plus, "private void OnMemberBadgeClicked(", "OpenMemberSheet();")); // the badge opens no plan from a book: an earlier book never stays
    }

    [Fact]
    public void A_purchase_says_that_its_sheet_opened_with_ownership_unread() =>
        Assert.Contains("BeginBuy(productId, listed, askedOffer, planHeld, ownedUnread: MustReadBeforeBuy(productId, listed));", Method(Purchases, "public async Task<BuyOutcome> BuyAsync(", "PlatformBuyAsync("));
}
