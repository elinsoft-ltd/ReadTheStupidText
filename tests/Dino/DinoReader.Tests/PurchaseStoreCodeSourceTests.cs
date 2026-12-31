using System.Text.RegularExpressions;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>
/// Slice 754 part C: that the app's files no test project can compile (Play Billing, StoreKit, MAUI) call the Core rules, and in the right order. The rules themselves are run in <see cref="PurchaseOwnershipTests"/> and
/// <see cref="PriceWithoutGroupProductTests"/>.
/// </summary>
public class PurchaseStoreCodeSourceTests
{
    private static string Source(params string[] path) =>
        Regex.Replace(File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. path])), @"\s+", " ");

    private static readonly string Android = Source("Platforms", "Android", "Purchases", "AndroidPurchases.cs");
    private static readonly string Ios = Source("Platforms", "iOS", "Purchases", "IosPurchases.cs");
    private static readonly string Purchases = Source("Purchases", "BookPurchases.cs");
    private static readonly string Store = Source("StorePage.xaml.cs");

    private static void InOrder(string source, params string[] parts)
    {
        int at = 0;
        foreach (string part in parts)
        {
            int next = source.IndexOf(part, at, StringComparison.Ordinal);
            Assert.True(next >= 0, $"missing, or out of order: {part}");
            at = next + part.Length;
        }
    }

    [Fact]
    public void Every_owned_query_on_Android_has_the_time_limit_of_the_other_Play_calls_and_the_plans_failure_is_asked_again()
    {
        Assert.Contains("StoreTimeLimit.AnswerAsync(client.QueryPurchasesAsync(query), SetupTimeout)", Android);
        Assert.Single(Regex.Matches(Android, @"\.QueryPurchasesAsync\("));
        Assert.Contains("PriceReadRetry.RetriesPlayRead(null, planFailure)", Android);
    }

    [Fact]
    public void Both_phones_ask_the_own_products_and_hand_the_prices_over_before_they_wait_for_ownership_which_is_read_once()
    {
        InOrder(Android, "await ask.CompleteAsync(", "= QueryOwnedAsync(client);", "await ask.TellUnlessQuickAsync(", "= await ownership;");
        InOrder(Ios, "await ReadPricesAsync(", "= ReadEntitlementsAsync(bridge, cancel);", "await ask.TellUnlessQuickAsync(", "= await entitlements;", "await ask.CompleteAsync(");
        Assert.Equal(2, Regex.Matches(Ios, @"ReadEntitlementsAsync\(").Count); // the one call and the method
    }

    [Fact]
    public void No_platform_sheet_opens_before_the_ownership_check()
    {
        InOrder(Purchases, "public async Task<BuyOutcome> BuyAsync(", "EndedWithoutAsking(productId, listed, withTrial) : await CheckBeforeBuyAsync(productId, listed, cancel, withTrial)", "BeginBuy(", "await PlatformBuyAsync(");
        Assert.Single(Regex.Matches(Purchases, @"platform\.BuyAsync\("));
        Assert.Contains("BookAccess.Plan(SwitchKnownOn, item, onShelf, purchases.OwnedShown,", Purchases);
        Assert.Contains("BookAccess.Plan(SoldHere, item, onShelf, _client.Sales.Purchases.OwnedShown,", Store); // the shop's cards
        Assert.Contains("BookAccess.BoughtProduct(row.Item, _client.Sales.Purchases.OwnedShown)", Source("Store", "StorePage.BookPage.cs")); // the book page says "bought" from the same set as the card
    }

    [Fact]
    public void Ownership_is_noted_after_the_snapshot_it_speaks_of_is_in_place() =>
        InOrder(Purchases, "private bool Keep(", "_snapshot = MergeOwned(", "NoteOwnership(read, hasInternet, ownershipStarted);");

    [Fact]
    public void Every_press_the_check_ends_is_counted_also_when_the_person_cancels() // Slice 754
    {
        InOrder(Purchases, "Task<BuyOutcome?> CheckBeforeBuyAsync(", "return EndedWithoutAsking(", "_ownership.AskAsync(", "CountEnded(productId, listed, withTrial, ended, pressed);", "catch (OperationCanceledException)", "CountEnded(productId, listed, withTrial, BuyOutcome.Cancelled, pressed);", "throw;");
        InOrder(Purchases, "private void CountEnded(", "BeginBuy(", "_openPurchases.Settle(", "BuyCheck.Count(");
        Assert.Equal(2, Regex.Matches(Store, @"ownedChecked: true").Count); // Buy and Subscribe asked already, under the wait with Cancel
    }

    [Fact]
    public void The_shop_and_the_shelfs_locked_books_run_one_check_under_a_wait_with_Cancel_before_they_buy() // Slice 754
    {
        string check = Source("Store", "StorePage.BuyCheck.cs");
        InOrder(check, "CheckOwnedFirstAsync(string product) => OwnedFirstCheck.RunAsync(", "static class OwnedFirstCheck", "AppResources.Wait_CheckingPurchases, canCancel: true", "CheckBeforeBuyAsync(", "return BuyOutcome.Cancelled;", "CountLeftBeforeSheet(");
        InOrder(Source("GalleryPage.xaml.cs"), "private Task<BuyOutcome> BuyFromShelfAsync(", "OwnedFirstCheck.RunAsync(_wait, purchases, product,", "_wait.RunAsync(", "purchases.BuyAsync(product, listed, CancellationToken.None, ownedChecked: true)"); // the order they run in is ShelfPressTests
    }

    [Fact]
    public void The_shelfs_press_is_decided_by_ShelfPress_with_the_pages_lock_and_both_counts() // Slice 754 part D: the decisions are run in ShelfPressTests
    {
        InOrder(Source("GalleryPage.xaml.cs"), "new ShelfPress(", "Unlocked: () => _mode.IsGrownUp,", "purchases.CountNoProduct(story.SourceId, story.Language, end)", "purchases.CountLeftBeforeSheet(product, listed, withTrial: true)).RunAsync(buy);");
        InOrder(Purchases, "public void CountNoProduct(", "BuyCheck.CountNoProduct(_openPurchases, storeId, language, end, usage.Record);");
    }

    [Fact]
    public void The_shelfs_Buy_hands_on_the_book_itself_and_what_the_phone_knows() // Slice 754 part D: the choice is run in ShelfLockRulesTests
    {
        InOrder(Source("GalleryPage.xaml.cs"), "BuyLapsedBookAsync(tile.Story)", "private async Task BuyLapsedBookAsync(Story story)", "store.ListAsync(", "store.SavedListAsync()", "ShelfBuy.Of(story, listing.Items, saved, store.ListedItem)");
        Assert.DoesNotContain("BuyLapsedBookAsync(tile.Story.Id)", Source("GalleryPage.xaml.cs"));
    }

    [Fact]
    public void A_Subscribe_that_reaches_no_store_says_so_in_the_check_and_at_the_sheet() => // Slice 754
        InOrder(Store, "private async Task SubscribeAsync(string plan)", "await OfferSubscribeAgainAsync(plan, settled);", "BuyAsync(plan, ", "await OfferSubscribeAgainAsync(plan, outcome);");

    [Fact]
    public void The_redeem_screen_makes_ownership_unread_and_the_start_of_a_read_is_noted_before_the_store_is_asked() // Slice 754
    {
        InOrder(Purchases, "_ownership.RedeemOpening();", "await platform.RedeemCodeAsync()", "_ownership.NoteRedeemScreen();");
        InOrder(Purchases, "private void OnStoreChanged()", "_ownership.NoteStoreUpdate()", "ReadAfterStoreUpdateAsync(listed)");
        InOrder(Purchases, "int ownershipStarted = _ownership.ReadStarting();", "await AskStoreAsync(ask, restore,");
    }

    [Fact]
    public void A_sheet_that_was_cancelled_or_refused_frees_the_page_and_every_other_end_is_told_after_the_account_was_read_again() => // Slice 754
        InOrder(Purchases, "public async Task<BuyOutcome> BuyAsync(", "return await ReadUnansweredBuyAsync(", "if (!BuyCheck.NeedsRead(outcome, note.AlreadyOwned))", "_ = BackgroundWork.Run(FallbackArea.Store, () => CountAndReadAfterBuyAsync(", "return outcome;", "NoteBought(productId, outcome, note);", "await CountAndReadAfterBuyAsync(", "finally", "!LeaveFinishing(productId)", "return note.AlreadyOwned ? AfterAlreadyOwned(productId, listed) : listedNow ? outcome : BuyOutcome.Finishing;"); // part D: noted as bought before the read, so no read can bring the Buy back between them

    [Fact]
    public void What_the_store_cannot_take_payments_for_is_worked_out_once_and_every_page_reads_it() // Slice 754 part D: the rules are run in PurchasePaymentsBlockedTests and PurchaseFinishingTests
    {
        Assert.Single(Regex.Matches(Purchases, @"PaymentsBlock\.After\("));
        Assert.Contains("blocked: _paymentsBlocked)", Purchases);
        InOrder(Purchases, "public void RetryPrices()", "TriggerRetry(force: Answer is StoreAnswer.PaymentsBlocked or StoreAnswer.Restricted);", "KickFinishing(now: true);"); // D2: coming back to the app
        InOrder(Purchases, "ShownPrices()", "if (NoPayments)", "return NoPrices;"); // no saved price brings a Buy back
        Assert.Contains("SheetOpened: sheet.WasOpen", Android);
        Assert.Contains("finishing: _client.Sales.IsFinishing(item)", Store);
        InOrder(Source("Store", "StorePage.DinoPlus.cs"), "StoreAnswer answer = purchases.Answer;", "DinoPlusPage.PriceReadFailed(_plusPriceFailed, answer)", "DinoPlusPage.HoldOf(answer, purchases.Finishing)");
        Assert.Contains("PurchaseText.Of(outcome)", Source("GalleryPage.xaml.cs")); // the shelf's locked books say the same
    }

    [Fact]
    public void The_check_before_a_Buy_reads_the_answer_of_its_own_read() => // Slice 754 part D
        InOrder(Purchases, "Task<BuyOutcome?> CheckBeforeBuyAsync(", "read = JoinOwnershipRead(listed)", "BuyCheck.RefusalOf(platform.StoreName, done.Result.Fresh, done.Result.HadInternet)", "BuyCheck.Ended(step, asked: true, refusal)");

    [Fact]
    public void The_previews_end_sheet_has_nothing_to_draw_from_the_plan() // Slice 775 C3: it sells nothing, so no plan reaches it
    {
        Assert.DoesNotContain("PlanNow", Source("Store", "StorePage.Preview.cs"));
        Assert.DoesNotContain("PlanNow", Source("Reading", "ReadingPage.Preview.cs"));
        Assert.DoesNotContain("BookPagePlan", Source("Reading", "PreviewEndSheet.cs"));
    }

    [Fact]
    public void A_bought_book_the_store_lists_late_is_told_after_the_cards_were_drawn_again_and_downloads_in_every_chosen_language() // Slice 754 part D
    {
        string client = Source("StoreClient.cs");
        InOrder(Purchases, "Task<ReadResult> ReadInTurnAsync(", "RaiseChanged();", "TellArrived(listed);");
        InOrder(client, "private void OnBoughtBookListed(", "_arrivals?.Invoke(item) != true", "GetArrivedBookAsync(item)");
        InOrder(client, "public async Task GetArrivedBookAsync(", "InstalledIdsAsync()", "Background.AddFromStoreAsync(item,", "userStarted: false)"); // Slice 596: through the one queue; nobody tapped Get, so its stage times are not counted
        InOrder(Source("BackgroundBooks.Arrivals.cs"), "AddFromStoreAsync(StoreItem item,", "DownloadPlan.JobsFor(item, languages.Main, languages.All)"); // all the chosen languages
        InOrder(Source("Store", "StorePage.BuyCheck.cs"), "private async Task GetArrivedAsync(", "await ReplanRowsAsync();", "await GetAsync(row);");
    }

    [Fact]
    public void The_read_after_a_purchase_ends_one_still_running_and_an_ended_read_keeps_nothing() // Slice 754: the rule itself is run in PurchaseOwnershipTests
    {
        InOrder(Purchases, "Task<BuyOutcome> ReadUnansweredBuyAsync(", "ReadCoreAsync(listed, restore: false, interactive: false, cancel, endsRunning: true)");
        InOrder(Purchases, "private async Task CountAndReadAfterBuyAsync(", "endsRunning: BuyCheck.NeedsRead(outcome, note.AlreadyOwned)", "Task ReadThenCountAfterTestCheckAsync(", "endsRunning: true", "Task ReadThenCountBoughtAsync(", "endsRunning: true");
        InOrder(Purchases, "Task<ReadResult> ReadInTurnAsync(", "await AskStoreAsync(ask, restore,", "if (!KeepsAnswer(turn))", "return new ReadResult(", "ReportReadProblems(", "catch (Exception ex)", "if (!KeepsAnswer(turn))", "return new ReadResult(", "ReportFallback(FallbackArea.Store,");
        InOrder(Purchases, "private void ShowPricesEarly(", "if (!_gate.IsRunning(turn))", "return;", "KeepLivePrices(", "_gate.TellPrices(turn);");
    }

    [Fact]
    public void A_Subscribe_whose_promised_trial_changed_is_counted_before_the_press_ends() => // Slice 754
        InOrder(Store, "private async Task SubscribeAsync(string plan)", "if (withTrial != trialPromised || !SoldHere)", "CountLeftBeforeSheet(plan, _allRows.Select(r => r.Item), trialPromised);", "return;", "BuyAsync(plan, ");

    [Fact]
    public void A_Buy_opens_no_sheet_when_the_settings_made_the_book_free_during_the_check() => // Slice 754
        InOrder(Store, "private async Task BuyAsync(StoreRow row)", "BuyOutcome? settled = await CheckOwnedFirstAsync(product);", "if (settled is null && !SoldHere)", "CountLeftBeforeSheet(product, ", "return;", "settled ?? await _wait.RunAsync(", "Purchases.BuyAsync(product, ");

    [Fact]
    public void Every_platforms_plan_verdict_goes_through_the_one_mapping_and_every_Windows_query_has_a_limit() // Slice 754: the mapping is run in PriceReadRetryTests
    {
        string windows = Source("Platforms", "Windows", "Purchases", "WindowsPurchases.cs");
        Assert.Contains("BuyTimeAsk.Verdict(ended, HasInternet, SubscriptionProducts.Is(productId), platform.StoreName, platform.LastBuyNote.StoreCode, platform.LastBuyNote.SheetOpened)", Purchases);
        Assert.Contains("BuyTimeAsk.WithoutProduct(asked, isPlan,", Android);
        Assert.Contains("BuyTimeAsk.WithoutProduct(asked, isPlan,", windows);
        Assert.Contains("BuyTimeAsk.OfFailedWindowsPurchase((int)result.Status, isPlan)", windows);
        foreach (string call in new[] { "GetUserCollectionAsync([DurableKind])", "GetAssociatedStoreProductsAsync([DurableKind])", "GetCustomerCollectionsIdAsync(ticket, PublisherUserId)" })
        {
            Assert.Contains($"StoreTimeLimit.AnswerAsync(context.{call}.AsTask(), QueryTimeout)", windows);
        }
    }

    [Fact]
    public void The_long_limit_of_a_press_is_30_s_above_any_one_store_calls_own_and_Try_again_joins_the_read_that_still_runs() // Slice 754
    {
        static int Seconds(string source, string name) => int.Parse(Regex.Match(source, $@" {name} = TimeSpan\.FromSeconds\((\d+)\)").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        int limit = Seconds(Purchases, "SignLimit");

        Assert.Equal(5, Seconds(Purchases, "NoSignLimit"));
        Assert.Equal(30, limit);
        Assert.True(limit > Seconds(Android, "SetupTimeout") && limit > Seconds(Ios, "QueryTimeout"));
        InOrder(Purchases, "private Task<ReadResult> JoinOwnershipRead(", "if (_ownershipRead is { IsCompleted: false } running && _ownershipReadStarted == now)", "return running;", "_ownershipRead = ReadCoreAsync(listed, restore: false, interactive: true, CancellationToken.None);");
    }

    [Fact]
    public void A_missing_price_is_judged_only_on_the_books_that_have_a_product_of_their_own() // Slice 793
    {
        Assert.DoesNotMatch(@"BookSale\.Paid[^;]*PriceOf\(", Purchases);
        InOrder(Purchases, "private PriceProblem? PriceProblemOf(", "= BookAccess.SoldAlone(items);", "FallbackReason.PricesMissing");
        Assert.Equal(4, Regex.Matches(Purchases, @"BookAccess\.SoldAlone\(").Count); // the problem and the three places that note a read for the ledger and its retries
    }

    [Fact]
    public void A_locked_book_only_Dino_Plus_has_shows_no_Buy_and_the_shelf_redraws_when_that_becomes_known() // Slice 793
    {
        string gallery = Source("GalleryPage.xaml.cs");

        Assert.Contains("AutomationId=\"LapsedBuy\" IsVisible=\"{Binding ShowBuy}\"", Source("GalleryPage.xaml"));
        Assert.Contains("public bool ShowBuy => !IsOnlyInPlus;", Source("StoryTile.cs"));
        Assert.Contains("story => IsLockedOnlyInPlus(sales, story))", gallery);
        Assert.Contains("(story.Id, LockedPillState(sales, story))", gallery);
        Assert.Contains("IsLockedOnlyInPlus(sales, story) ? nameof(ShelfBuyEnd.OnlyInPlus)", gallery);
    }

    [Fact]
    public void The_read_after_a_redeem_is_not_one_that_ends_at_the_prices()
    {
        int redeem = Store.IndexOf("Task<LookupResult> RefreshAfterRedeemAsync()", StringComparison.Ordinal);

        Assert.True(redeem > 0);
        InOrder(Store[redeem..], "ReadExclusiveAsync(() => _client.Sales.Purchases.RefreshAsync(items, CancellationToken.None))");
    }
}
