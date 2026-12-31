using DinoReader.Core;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>
/// StoreKit 2 behind <see cref="IBookPurchases"/> (Slice 390, replacing the StoreKit 1 code of Slice 346). StoreKit 2 is Swift-only, so the calls go to our own wrapper, <c>DinoStoreKit.xcframework</c>
/// (<c>Platforms/iOS/StoreKit2</c>), through <see cref="StoreKit2Bridge"/>. The proof for a product is Apple's signed transaction (JWS) of its newest transaction; the Worker verifies the signature chain to Apple's root and
/// then asks the App Store Server API (transaction ids from a build before this one are still accepted). The Apple ID's entitlements are read silently from Apple's own list on every refresh, so nothing is kept on the device and
/// a new device sees its purchases at once; only the Restore purchases button asks Apple to sync (it can ask for the Apple ID password).
/// </summary>
public sealed class IosPurchases : IBookPurchases, IDisposable
{
    private static readonly TimeSpan LateAnswerTimeout = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ManageTimeout = TimeSpan.FromMinutes(10);
    private int _manageOpen;
    private readonly CancellationTokenSource _closing = new();

    private const string RedeemAddress = "https://apps.apple.com/redeem";
    private const string ManageAddress = "https://apps.apple.com/account/subscriptions";
    private static readonly TimeSpan QueryTimeout = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan OwnershipGrace = TimeSpan.FromSeconds(1); // Slice 754: as Android's; a quick entitlements read tells no prices early, so an owned book never flashes Buy
    private static readonly TimeSpan RestoreTimeout = TimeSpan.FromSeconds(60);
    private static readonly string[] PlanIds = [SubscriptionProducts.Monthly, SubscriptionProducts.Yearly];

    private readonly object _pendingLock = new();
    private readonly HashSet<string> _pending = [];
    private readonly HashSet<string> _lateBuys = []; // Slice 721: products whose Apple sheet is still out although the page stopped waiting
    private readonly AskedProducts _asked = new(); // Slice 647a: products StoreKit answered for this session

    public IosPurchases() => StoreKit2Bridge.ProductUpdated += OnProductUpdated;

    /// <summary>Unsubscribes from the static StoreKit update event and ends any late-answer wait, so this instance is not kept alive.</summary>
    public void Dispose()
    {
        StoreKit2Bridge.ProductUpdated -= OnProductUpdated;
        _closing.Cancel();
        _closing.Dispose();
    }

    public string StoreName => PurchaseProofs.IosStore;

    /// <summary>Slice 455: how the last Buy was bought (Apple's own word: trial, paid or code).</summary>
    public BuyNote LastBuyNote { get; private set; } = BuyNote.None;

    /// <summary>Slice 455: the subscriptions the last read found an offer code started.</summary>
    public IReadOnlyList<string> CodeRedemptions { get; private set; } = [];

    public async Task<PurchaseSnapshot> RefreshAsync(IReadOnlyCollection<string> productIds, bool interactive, CancellationToken cancel)
    {
        StoreKit2Bridge? bridge = StoreKit2Bridge.Load();
        if (bridge is null)
        {
            PurchaseTrace.Line("storekit2 unavailable");
            return PurchaseSnapshot.Empty; // unreachable: Keep treats it as failed, and the report stays store_failed (Slice 565 review: no billing_error with no code)
        }

        bool restricted = !bridge.CanMakePayments;
        if (restricted)
        {
            PurchaseTrace.Line("purchases restricted on this device"); // no prices, so no Buy and no fallback event (BookPurchases); what the account already owns still shows
        }

        var ask = productIds as PriceAsk;
        (PriceAnswer answer, bool retry) = restricted ? (new PriceAnswer(new Dictionary<string, string>()), false) : await ReadPricesAsync(bridge, productIds, ask, cancel); // a failed or timed-out request is a failed query; whether the store was reached is BookPurchases' call (the device's internet)
        Task<StoreKitEntitlements?> entitlements = ReadEntitlementsAsync(bridge, cancel); // once per read; an unverified entry is left out (Apple's rule): the verified ones are the whole truth of this read
        if (ask is not null)
        {
            await ask.TellUnlessQuickAsync(answer, entitlements, OwnershipGrace); // Slice 754: prices already read never wait for a slow entitlements read, as on Android
        }

        StoreKitEntitlements? owned = await entitlements;
        return Snapshot(new Dictionary<string, string>(answer.Prices), owned) with { PricesFailed = answer.Failed, Restricted = restricted, TrialAvailable = answer.TrialAvailable, StoreCode = answer.Failed ? answer.Code : null, Retryable = retry || owned is null, Currency = answer.Currency, Details = answer.Details }; // Slice 647a: a failed entitlements read is asked again too
    }

    // Slice 754: the prices of one read: the asked products, and in the same read the books' own products when the group's has no price.
    private static async Task<(PriceAnswer Answer, bool Retry)> ReadPricesAsync(StoreKit2Bridge bridge, IReadOnlyCollection<string> productIds, PriceAsk? ask, CancellationToken cancel)
    {
        bool retry = false;
        async Task<PriceAnswer> QueryAsync(IReadOnlyCollection<string> ids)
        {
            (Dictionary<string, string> prices, bool failed, bool? trialAvailable, int? code, bool again, string? currency, Dictionary<string, BookPrice> details) = await QueryPricesAsync(bridge, ids, cancel);
            retry |= again;
            return new PriceAnswer(prices, failed, code, currency, trialAvailable, details);
        }

        PriceAnswer answer = await QueryAsync(productIds);
        answer = ask is null ? answer : await ask.CompleteAsync(answer, own =>
        {
            PurchaseTrace.Line($"no price for the group's product: asking {own.Count} books' own products");
            return QueryAsync(own);
        });
        return (answer, retry);
    }

    // The Restore purchases button: Apple syncs the account's purchases (and may ask for the password), then the list is read again.
    public async Task<PurchaseSnapshot> RestoreAsync(IReadOnlyCollection<string> productIds, CancellationToken cancel)
    {
        StoreKit2Bridge? bridge = StoreKit2Bridge.Load();
        if (bridge is not null)
        {
            string? synced = await AskAsync(bridge.SyncAsync(), RestoreTimeout, cancel);
            PurchaseTrace.Line(synced is not null && StoreKit2Answers.IsOk(synced) ? "restore synced" : "restore sync failed or timed out"); // a cancelled sync leaves what was known; the read below still runs
        }

        return await RefreshAsync(productIds, interactive: false, cancel);
    }

    public async Task<BuyOutcome> BuyAsync(string productId, CancellationToken cancel)
    {
        LastBuyNote = BuyNote.None;
        StoreKit2Bridge? bridge = StoreKit2Bridge.Load();
        if (bridge is null)
        {
            LastBuyNote = new BuyNote(StoreCode: StoreCodes.PurchaseNoWindow); // Slice 721
            return BuyOutcome.Failed;
        }

        ProductAsk asked = SubscriptionProducts.Is(productId) ? ProductAsk.Found : await _asked.AskAsync(productId, id => AskOneProductAsync(bridge, id, cancel));
        if (asked != ProductAsk.Found)
        {
            LastBuyNote = new BuyNote(StoreCode: asked == ProductAsk.NotSold ? StoreCodes.PurchaseNotForSale : StoreCodes.PurchaseUnreachable); // Slice 721; the store's own error of the ask is on the "product ask" line
            return asked == ProductAsk.NotSold ? BuyOutcome.NotForSale : BuyOutcome.StoreUnreachable;
        }

        Task<string> request = bridge.BuyAsync(productId);
        string answer;
        try
        {
            answer = await request.WaitAsync(cancel); // no timeout: Apple's purchase sheet waits for the person
        }
        catch (OperationCanceledException)
        {
            _ = DeliverLateAnswerAsync(productId, request); // the page closed while Apple's sheet was open: a purchase that still completes unlocks the book through a re-read; the bridge drops the waiting entry when the answer arrives
            throw;
        }

        StoreKitBuyAnswer? bought = StoreKit2Answers.Buy(answer);
        BuyOutcome outcome = bought is null ? BuyOutcome.Failed : OutcomeOf(productId, bought.Outcome);
        int? storeCode = outcome == BuyOutcome.Failed ? FailureCodeOf(answer, bought) : null;
        string why = storeCode is null ? string.Empty : $" error={StoreKit2Answers.Error(answer) ?? "none"} kind={StoreKit2Answers.Kind(answer) ?? "none"} message='{StoreKit2Answers.Message(answer) ?? "none"}'"; // Slice 721: Apple's error kind and message, in this trace only
        PurchaseTrace.Line($"buy answer outcome={bought?.Outcome ?? "unreadable"}{why}");
        LastBuyNote = new BuyNote(bought?.Transaction?.Offer, Test: bought?.Transaction?.Test == true, StoreCode: storeCode); // Slice 502: a sandbox or Xcode buy is a test one; Slice 455: the offer Apple says applied (null from an older wrapper or a buy with no transaction)
        return outcome;
    }

    // Slice 721: the number of a failed buy: the error kind the wrapper named, else that the answer could not be read.
    private static int FailureCodeOf(string answer, StoreKitBuyAnswer? bought)
    {
        int code = StoreCodes.OfStoreKitError(StoreKit2Answers.Error(answer));
        return StoreCodes.IsCode(code) ? code : bought is null ? StoreCodes.PurchaseUnreadable : StoreCodes.PurchaseNoCode;
    }

    /// <summary>Slice 721: true while Apple's sheet may still be open for a buy the page stopped waiting for; a store read must not say yet how it ended.</summary>
    public bool BuyStillOpen(string productId)
    {
        lock (_pendingLock)
        {
            return _lateBuys.Contains(productId);
        }
    }

    private void LateBuyEnded(string productId)
    {
        lock (_pendingLock)
        {
            _lateBuys.Remove(productId);
        }
    }

    // Slice 647a: a book's own product is asked for at Buy time (the price read asks only one product per price group); _asked keeps it for the session.
    private static async Task<ProductAsk> AskOneProductAsync(StoreKit2Bridge bridge, string productId, CancellationToken cancel)
    {
        (_, PriceVerdict verdict, Dictionary<string, string> prices, _) = await AskProductsAsync(bridge, [productId, SubscriptionProducts.Monthly, SubscriptionProducts.Yearly], cancel); // the plans tell an empty "not reached" answer from a book the store does not have
        ProductAsk result = BuyTimeAsk.FromPrices(productId, prices);
        PurchaseTrace.Line($"buy: product ask result={result} verdict={verdict}");
        return result;
    }

    // Apple's own "Redeem Code" sheet (iOS 16 and newer); the web address is the fallback and also what a TestFlight tester reaches.
    public async Task<bool> RedeemCodeAsync()
    {
        StoreKit2Bridge? bridge = StoreKit2Bridge.Load();
        string? answer = bridge is null ? null : await bridge.RedeemAsync(); // no timeout: the sheet waits for the person, and the web address must never open on top of it
        if (answer is not null && StoreKit2Answers.IsOk(answer))
        {
            return true;
        }

        bool sheetUnavailable = answer is null || StoreKit2Answers.Error(answer) == StoreKit2Answers.Unsupported;
        if (!sheetUnavailable)
        {
            PurchaseTrace.Line($"redeem sheet failed error={StoreKit2Answers.Error(answer!)}"); // a StoreKit error is the sheet failing, not the sheet being unavailable: the page says it did not work, the web page stays closed
            return false;
        }

        return await Launcher.Default.OpenAsync(new Uri(RedeemAddress)); // the sheet could not be shown (no framework, iOS before 16, no scene)
    }

    // A purchase is never lost: whatever the late answer is (or when none comes in time), Apple's list is read again.
    private async Task DeliverLateAnswerAsync(string productId, Task<string> request)
    {
        lock (_pendingLock)
        {
            _lateBuys.Add(productId); // before the caller hears of the cancel, so no read settles this buy while the sheet is open (Slice 721)
        }

        try
        {
            string answer = await request.WaitAsync(LateAnswerTimeout, _closing.Token);
            string? outcome = StoreKit2Answers.Buy(answer)?.Outcome;
            PurchaseTrace.Line($"buy answered after the page closed outcome={outcome ?? "unreadable"}");
            if (outcome == StoreKit2Answers.Pending)
            {
                OutcomeOf(productId, outcome); // Slice 721: Ask to Buy shows as waiting, and the read below counts it as pending, not as abandoned
            }

            LateBuyEnded(productId); // before the read it asks for, which settles the purchase
            PurchaseUpdates.Raise();
        }
        catch (TimeoutException)
        {
            // no-fallback: giving up a wait for a purchase that never answered is not a store fault; the re-read below shows what Apple holds
            StoreKit2Bridge.Abandon(request); // the waiting entry goes, so nothing is left waiting
            PurchaseTrace.Line("late buy answer given up, reading Apple's list");
            LateBuyEnded(productId);
            PurchaseUpdates.Raise();
        }
        catch (OperationCanceledException)
        {
            // no-fallback: the app is closing; the next launch reads Apple's list
            StoreKit2Bridge.Abandon(request);
        }
        catch (Exception ex)
        {
            // no-fallback: a late answer that cannot be read only means the next refresh reads Apple's list instead
            PurchaseTrace.Line($"late buy answer failed: {ex.GetType().Name}");
        }
        finally
        {
            LateBuyEnded(productId);
        }
    }

    // Slice 384: Apple's own Manage Subscriptions sheet, where a subscription is cancelled or its plan changed. The web page is the fallback only, because it never lists a sandbox (TestFlight) subscription.
    // Returns true when the sheet was shown (or a second tap came while one is open, which does nothing), false when it failed (the page says so).
    public async Task<bool> ManageSubscriptionAsync()
    {
        if (Interlocked.Exchange(ref _manageOpen, 1) == 1)
        {
            return true; // a sheet is already open: a second tap must not call the native export again
        }

        try
        {
            return await ShowManageSheetAsync();
        }
        finally
        {
            Volatile.Write(ref _manageOpen, 0);
        }
    }

    private async Task<bool> ShowManageSheetAsync()
    {
        StoreKit2Bridge? bridge = StoreKit2Bridge.Load();
        string? answer = null;
        if (bridge is not null)
        {
            answer = await AskAsync(bridge.ManageSubscriptionsAsync(), ManageTimeout, CancellationToken.None); // long, because the sheet waits for the person; the web address must never open on top of it
            if (answer is null)
            {
                PurchaseTrace.Line("manage sheet gave no answer in time, giving up the wait"); // no-fallback: a sheet left open this long is the person's, not a store fault; the waiting entry went (Abandon) so the external-activity guard ends
                PurchaseUpdates.Raise();
                return true;
            }
        }

        if (answer is not null && StoreKit2Answers.IsOk(answer))
        {
            PurchaseTrace.Line("manage sheet shown, re-reading the subscription");
            PurchaseUpdates.Raise(); // the status is read again (Apple's list keeps a cancelled plan until its end date, so the card only changes when the plan really changes)
            return true;
        }

        string? error = answer is null ? null : StoreKit2Answers.Error(answer);
        bool sheetUnavailable = answer is null || error == StoreKit2Answers.Unsupported || error == StoreKit2Answers.NoScene;
        if (!sheetUnavailable)
        {
            PurchaseTrace.Line($"manage sheet failed error={error}"); // a StoreKit error is the sheet failing: the page says it did not work, the web page stays closed
            return false;
        }

        PurchaseTrace.Line($"manage sheet unavailable error={error ?? "no bridge"}, opening the web page");
        return await Launcher.Default.OpenAsync(new Uri(ManageAddress));
    }

    private BuyOutcome OutcomeOf(string productId, string outcome)
    {
        lock (_pendingLock)
        {
            if (outcome == StoreKit2Answers.Pending)
            {
                _pending.Add(productId); // Ask to Buy: shown as waiting until Apple's approval arrives (the transaction listener clears it)
            }
            else
            {
                _pending.Remove(productId);
            }
        }

        return outcome switch
        {
            StoreKit2Answers.Bought => BuyOutcome.Bought,
            StoreKit2Answers.Cancelled => BuyOutcome.Cancelled,
            StoreKit2Answers.Pending => BuyOutcome.Pending,
            _ => BuyOutcome.Failed,
        };
    }

    private void OnProductUpdated(string productId)
    {
        lock (_pendingLock)
        {
            _pending.Remove(productId);
        }
    }

    private PurchaseSnapshot Snapshot(Dictionary<string, string> prices, StoreKitEntitlements? owned)
    {
        HashSet<string> pending;
        lock (_pendingLock)
        {
            pending = [.. _pending.Where(p => owned is null || !owned.Owned.Contains(p))];
        }

        if (owned is null)
        {
            return new PurchaseSnapshot(prices, new HashSet<string>(), pending, new Dictionary<string, string>(), Reachable: false); // Apple's list could not be read: BookPurchases keeps the last snapshot
        }

        CodeRedemptions = owned.CodeRedemptions; // Slice 455: where Apple's redeem sheet's result shows (it answers nothing itself)
        return new PurchaseSnapshot(prices, owned.Owned, pending, owned.Proofs, Reachable: true, Subscription: owned.Subscription(DateTimeOffset.UtcNow), PurchasedAt: owned.PurchasedAt.ToDictionary(e => e.Key, e => e.Value), Incomplete: owned.Incomplete, TestOwned: owned.TestOwned);
    }

    // Failed is true when the request failed, timed out or came back with no priced product and no invalid id named, after one retry (billing_error when the device has internet); products Apple names as unknown come back as no price (prices_missing).
    // TrialAvailable (Slice 397) is Apple's per-account answer (isEligibleForIntroOffer) for the subscription plans; null when the request failed or the answer has none, which keeps "Try free".
    private static async Task<(Dictionary<string, string> Prices, bool Failed, bool? TrialAvailable, int? Code, bool Retry, string? Currency, Dictionary<string, BookPrice> Details)> QueryPricesAsync(StoreKit2Bridge bridge, IReadOnlyCollection<string> productIds, CancellationToken cancel)
    {
        if (productIds.Count == 0)
        {
            return ([], false, null, null, false, null, []);
        }

        (string? answer, PriceVerdict verdict, Dictionary<string, string> prices, IReadOnlyList<string> invalid) = await AskProductsAsync(bridge, productIds, cancel);
        bool retry = PriceAnswerJudge.ShouldRetry(verdict); // Slice 590, 647a: a zero-priced, failed or timed-out answer may be a store that was not reached yet; the shared schedule (PriceReadRetry) asks again
        if (PriceAnswerJudge.IsFailedQuery(verdict))
        {
            PurchaseTrace.Line($"products request failed verdict={verdict} error={(answer is null ? "timeout" : StoreKit2Answers.Error(answer) ?? "none")} asked={productIds.Count}"); // the domain and code only, never the localized text; "none" with NoneKnown: an ok answer with no product and no invalid id
            return ([], true, null, StoreCodes.OfStoreKitPrices(answer is not null, answer is null ? null : StoreKit2Answers.Error(answer)), retry, null, []); // Slice 565: the StoreKit code after "domain:" travels with the read; an ok-but-empty answer has none; Slice 754 E2: no answer in time has its own
        }

        PurchaseTrace.Line($"products response: verdict={verdict} got={prices.Count} of={productIds.Count} invalid={string.Join(",", invalid)}"); // product ids Apple does not know (not yet approved, not for sale in this storefront, or a wrong id)
        bool? trialAvailable = SubscriptionTrialAnswer.Read(answer!);
        if (productIds.Any(SubscriptionProducts.Is)) // only a read that asked for the plans, as Android does (Slice 397 review #1)
        {
            PurchaseTrace.Line($"subscription trial available={(trialAvailable?.ToString() ?? "unknown")}"); // Slice 397: which card branch the next read shows (offer with the trial, or the plain price); the same line as Android's
        }

        string? storefront = AppleOffers.StorefrontOf(answer); // read with every price read, never kept: the storefront can change at any time
        Dictionary<string, BookPrice> details = AppleOfferClient.Feed.Apply(PriceAnswerJudge.DetailsOf(answer), storefront); // Slice 775 B4: the offers already kept, judged against this read's own prices
        _ = AppleOfferClient.Feed.Ask(storefront); // in the background, never awaited: a slow or failed server changes nothing here; an answer that differs raises a re-read through PurchaseUpdates
        PurchaseTrace.Line($"price fields: priced={prices.Count} of={productIds.Count} no_product=[{string.Join(",", invalid)}] storefront={storefront ?? "none"} " + string.Join(" ", details.Select(d => $"{d.Key}[amount={d.Value.Amount is not null} currency={d.Value.Currency is not null} normal={d.Value.NormalAmount is not null}]"))); // Slice 775 part A1 probe, part B: normal=True only when the three-way check passed
        return (prices, false, trialAvailable, null, retry, PriceAnswerJudge.CurrencyOf(answer), details);
    }

    private static async Task<(string? Answer, PriceVerdict Verdict, Dictionary<string, string> Prices, IReadOnlyList<string> Invalid)> AskProductsAsync(StoreKit2Bridge bridge, IReadOnlyCollection<string> productIds, CancellationToken cancel)
    {
        string? answer = await AskAsync(bridge.ProductsAsync(productIds), QueryTimeout, cancel);
        (PriceVerdict verdict, Dictionary<string, string> prices, IReadOnlyList<string> invalid) = PriceAnswerJudge.Judge(answer, productIds.Count);
        return (answer, verdict, prices, invalid);
    }

    private static async Task<StoreKitEntitlements?> ReadEntitlementsAsync(StoreKit2Bridge bridge, CancellationToken cancel)
    {
        string? answer = await AskAsync(bridge.EntitlementsAsync(PlanIds), QueryTimeout, cancel);
        StoreKitEntitlements? owned = answer is null ? null : StoreKit2Answers.Entitlements(answer);
        PurchaseTrace.Line(owned is null ? "entitlements read failed or timed out" : $"entitlements: owned={owned.Current.Count} latestPlans={owned.Latest.Count}");
        return owned;
    }

    // The answer text, or null when it did not come within the time (or the caller cancelled).
    // The timer is cancelled on every path, and a request the caller gave up on is dropped from the bridge's waiting list.
    private static async Task<string?> AskAsync(Task<string> request, TimeSpan timeout, CancellationToken cancel)
    {
        using var timer = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        Task finished = await Task.WhenAny(request, Task.Delay(timeout, timer.Token));
        timer.Cancel();
        if (finished == request)
        {
            return await request;
        }

        StoreKit2Bridge.Abandon(request);
        return null;
    }
}

public static partial class PlatformPurchases
{
    public static partial IBookPurchases Create() => new IosPurchases();
}
