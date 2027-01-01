using System.Diagnostics;
using Android.BillingClient.Api;
using DinoReader.Core;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>
/// Google Play Billing behind <see cref="IBookPurchases"/> (Slice 346). One <see cref="BillingClient"/> is opened on first use and reconnects by itself; every call is bridged to a task. A purchase is
/// acknowledged as soon as it is seen (Play refunds one that is not acknowledged within three days). The proof for a product is its purchase token; the Worker asks Google whether it is a purchase.
/// Nothing is kept on disk: prices, ownership and tokens are read from Play each time and held by <see cref="BookPurchases"/> in memory.
/// </summary>
public sealed class AndroidPurchases : IBookPurchases
{
    private const string RedeemAddress = "https://play.google.com/redeem";
    private const string ManageAddress = "https://play.google.com/store/account/subscriptions?sku=" + DinoReader.Core.SubscriptionProducts.Subscription + "&package=uk.sirous.dinoreader";
    private static readonly TimeSpan SetupTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan OwnershipGrace = TimeSpan.FromSeconds(1); // Slice 754: Play answers what the account owns from the device in well under this

    private readonly PurchasesUpdates _updates = new();
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, ProductDetails> _details = new(); // Slice 647a: a background read and Buy both write it
    private readonly SharedAttempt<(BillingClient? Client, int? Refused)> _connecting = new();
    // Slice 397 review: one immutable map per read, swapped in whole, so a purchase that starts during a refresh reads either the old map or the new one, never a half-cleared one.
    // OfferTokens: the app's plan product (monthly or yearly) to the Play offer token to buy (the trial offer when Play lists it, else the base plan). BaseTokens: the base plan's token, bought when the card does not promise a trial (an Ended card).
    // TrialPlans: the plans for which Play listed the trial offer (it lists it only for an account that may still use it).
    private sealed record PlanTokens(IReadOnlyDictionary<string, string> OfferTokens, IReadOnlyDictionary<string, string> BaseTokens, IReadOnlySet<string> TrialPlans);

    private volatile PlanTokens _plans = new(new Dictionary<string, string>(), new Dictionary<string, string>(), new HashSet<string>());
    private BillingClient? _client;

    public string StoreName => DinoReader.Core.PurchaseProofs.AndroidStore;

    public async Task<PurchaseSnapshot> RefreshAsync(IReadOnlyCollection<string> productIds, bool interactive, CancellationToken cancel)
    {
        (BillingClient? client, int? refused) = await ConnectAsync(); // the refusal code travels with this read, never in a field another read could overwrite (Slice 460)
        if (client is null)
        {
            bool retry = PriceReadRetry.RetriesPlay(StoreCodes.OfPlay(refused)); // Slice 647a: a setup timeout (no code) and Play's transient errors are asked again, BILLING_UNAVAILABLE never
            return refused is { } code ? PurchaseSnapshot.Empty with { PricesFailed = true, StoreCode = StoreCodes.OfPlay(code), Retryable = retry } : PurchaseSnapshot.Empty with { Retryable = retry }; // unreachable (the last snapshot stays), but a Play refusal is a billing_error with its code
        }

        string[] bookProducts = [.. productIds.Where(id => !SubscriptionProducts.Is(id))];
        var ask = productIds as PriceAsk;
        PriceAnswer books = await QueryBookPricesAsync(client, bookProducts); // any non-OK code is a failed query; whether the store was reached is BookPurchases' call (the device's internet), never a code table
        books = ask is null ? books : await ask.CompleteAsync(books, own => QueryBookPricesAsync(client, own)); // Slice 754: no price for the group's product, so the books' own products are asked in this same read
        var prices = new Dictionary<string, string>(books.Prices);
        IReadOnlyDictionary<string, BookPrice>? details = books.Details; // Slice 775 part A
        (bool pricesFailed, int? storeCode, string? currency) = (books.Failed, books.Code, books.Currency);
        bool? trialAvailable = null;
        if (productIds.Any(SubscriptionProducts.Is))
        {
            var planDetails = new Dictionary<string, BookPrice>(); // Slice 777 part A: the plans' prices as numbers, for the Dino Plus page's worked-out lines
            (Dictionary<string, string> planPrices, _, _, string? planCurrency) = await QueryPricesAsync(client, [SubscriptionProducts.Subscription], BillingClient.ProductType.Subs, bookDetails: planDetails);
            details = new Dictionary<string, BookPrice>(details ?? new Dictionary<string, BookPrice>()).Concat(planDetails).ToDictionary(d => d.Key, d => d.Value); // the plans' numbers join the books' (never the same product id) // a failed subscription query only means no subscription card, never a red strip for the books
            currency ??= planCurrency; // Slice 647 part B: the books' currency, else the plans' (one store account has one currency)
            foreach ((string plan, string price) in planPrices)
            {
                prices[plan] = price;
            }

            trialAvailable = planPrices.Count > 0 ? _plans.TrialPlans.Count > 0 : null; // no plan listed: Play did not answer, so nothing is concluded about the trial
            PurchaseTrace.Line($"subscription trial available={(trialAvailable?.ToString() ?? "unknown")}"); // Slice 397: which card branch the next read shows (offer with the trial, or the plain price)
        }

        var ownership = QueryOwnedAsync(client);
        if (ask is not null)
        {
            await ask.TellUnlessQuickAsync(new PriceAnswer(prices, pricesFailed, storeCode, currency, trialAvailable, details), ownership, OwnershipGrace); // Slice 754: prices already read never wait for a slow ownership query
        }

        (HashSet<string> owned, HashSet<string> pending, Dictionary<string, string> proofs, int? ownedFailure, int? planFailure, SubscriptionStatus? subscription, Dictionary<string, DateTimeOffset> purchasedAt) = await ownership;
        bool retryRead = PriceReadRetry.RetriesPlayRead(pricesFailed ? storeCode ?? StoreCodes.None : null, ownedFailure) || PriceReadRetry.RetriesPlayRead(null, planFailure); // Slice 647a: a failed ownership query is asked again; Slice 754: the plans' one too
        return new PurchaseSnapshot(prices, owned, pending, proofs, ownedFailure is null, pricesFailed, Subscription: subscription, PurchasedAt: purchasedAt, TrialAvailable: trialAvailable, StoreCode: pricesFailed ? storeCode : null, Retryable: retryRead, Currency: currency, Details: details);
    }

    // Play has no separate restore: what the account owns is read again.
    public Task<PurchaseSnapshot> RestoreAsync(IReadOnlyCollection<string> productIds, CancellationToken cancel) => RefreshAsync(productIds, interactive: true, cancel);

    /// <summary>Slice 455: the offer the last Buy asked for and whether Play said the account already owns it, for the purchase usage count.</summary>
    public BuyNote LastBuyNote { get; private set; } = BuyNote.None;

    public Task<BuyOutcome> BuyAsync(string productId, CancellationToken cancel) => BuyAsync(productId, withTrial: true, cancel);

    // withTrial false buys the base plan even when Play lists the trial offer: the card (an Ended one) showed the plain price with no trial, so the sheet must not start one.
    public async Task<BuyOutcome> BuyAsync(string productId, bool withTrial, CancellationToken cancel)
    {
        LastBuyNote = BuyNote.None; // first: an early Failed below must not leave the previous buy's note (an already-owned one) to be read
        (BillingClient? client, int? refused) = await ConnectAsync();
        bool isPlan = SubscriptionProducts.Is(productId);
        if (client is null)
        {
            return NoStoreAnswer(isPlan, refused);
        }

        if (Platform.CurrentActivity is not { } activity)
        {
            PurchaseTrace.Line("buy: no page to open the sheet from");
            LastBuyNote = new BuyNote(null, StoreCode: StoreCodes.PurchaseNoWindow);
            return BuyOutcome.Failed;
        }

        string detailsId = isPlan ? SubscriptionProducts.Subscription : productId; // both plans are base plans of Play's one subscription
        (ProductAsk asked, int? askCode) = await AskProductAsync(client, detailsId, productId, isPlan);
        PlanTokens plans = _plans; // one read: a refresh that swaps the map meanwhile cannot change what this purchase sees
        if (!_details.TryGetValue(detailsId, out ProductDetails? details) || (isPlan && !plans.OfferTokens.ContainsKey(productId)))
        {
            return NoProductToBuy(asked, askCode, isPlan);
        }

        using var sheet = new PlaySheet(activity); // Slice 721: from before the sheet opens, so its first cover is seen
        BuyAttempt attempt = _updates.Buys.Next(detailsId);
        BillingResult launched = client.LaunchBillingFlow(activity, SheetParams(details, plans, productId, isPlan, withTrial));
        if (launched.ResponseCode != BillingResponseCode.Ok)
        {
            return SheetDidNotOpen(attempt, launched, isPlan ? PurchaseDetail.OfferOf(withTrial && plans.TrialPlans.Contains(productId)) : null);
        }

        return await WaitForAnswerAsync(attempt, sheet, isPlan ? PurchaseDetail.OfferOf(withTrial && plans.TrialPlans.Contains(productId)) : null);
    }

    private BuyOutcome NoStoreAnswer(bool isPlan, int? refused)
    {
        PurchaseTrace.Line("buy: the store could not be asked"); // Slice 647a
        LastBuyNote = new BuyNote(null, StoreCode: refused is { } code ? StoreCodes.OfPlay(code) : StoreCodes.PurchaseUnreachable); // Slice 721: Play's own refusal, or no answer at all
        return isPlan ? BuyOutcome.Failed : BuyOutcome.StoreUnreachable; // Slice 754: a plan's code decides (BuyTimeAsk.Verdict)
    }

    // The product ask at Buy time; the code is Play's own when the ask failed (Slice 721).
    private async Task<(ProductAsk Asked, int? AskCode)> AskProductAsync(BillingClient client, string detailsId, string productId, bool isPlan)
    {
        int? askCode = null;
        ProductAsk asked = await BuyTimeAsk.AskAsync(
            () => _details.ContainsKey(detailsId) && (!isPlan || _plans.OfferTokens.ContainsKey(productId)),
            async () =>
            {
                (_, bool failed, int? queryCode, _) = await QueryPricesAsync(client, [detailsId], isPlan ? BillingClient.ProductType.Subs : BillingClient.ProductType.Inapp);
                askCode = failed ? queryCode : null;
                return !failed;
            });
        return (asked, askCode);
    }

    private BuyOutcome NoProductToBuy(ProductAsk asked, int? askCode, bool isPlan)
    {
        PurchaseTrace.Line($"buy: the product ask gave no product plan={isPlan}"); // Slice 647a: a book's own product is asked at Buy time
        int noProduct = asked == ProductAsk.NotSold ? StoreCodes.PurchaseNotForSale : isPlan ? StoreCodes.PurchaseNoProduct : StoreCodes.PurchaseUnreachable;
        LastBuyNote = new BuyNote(null, StoreCode: StoreCodes.IsCode(askCode) ? askCode : noProduct);
        return BuyTimeAsk.WithoutProduct(asked, isPlan, mayPass: askCode is { } failure && PriceReadRetry.RetriesPlay(failure));
    }

    private static BillingFlowParams SheetParams(ProductDetails details, PlanTokens plans, string productId, bool isPlan, bool withTrial)
    {
        BillingFlowParams.ProductDetailsParams.Builder builder = BillingFlowParams.ProductDetailsParams.NewBuilder().SetProductDetails(details);
        if (isPlan)
        {
            // the trial offer when asked for and Play showed it (new subscribers only), else the base plan; a missing base token falls back to the offer token
            builder.SetOfferToken(!withTrial && plans.BaseTokens.TryGetValue(productId, out string? baseToken) ? baseToken : plans.OfferTokens[productId]);
        }

        BillingFlowParams.ProductDetailsParams item = builder.Build();
        return BillingFlowParams.NewBuilder().SetProductDetailsParamsList([item]).Build();
    }

    private BuyOutcome SheetDidNotOpen(BuyAttempt attempt, BillingResult launched, string? launchOffer)
    {
        _updates.Buys.Abandon(attempt);
        PurchaseTrace.Line($"buy: the sheet did not open code={launched.ResponseCode} debug='{OneLine(launched.DebugMessage)}'");
        LastBuyNote = new BuyNote(launchOffer, AlreadyOwned: launched.ResponseCode == BillingResponseCode.ItemAlreadyOwned, StoreCode: StoreCodes.OfPlay((int)launched.ResponseCode)); // Slice 455: Play refuses to launch the sheet for an owned item, and says so here
        return launched.ResponseCode switch
        {
            BillingResponseCode.UserCancelled => BuyOutcome.Cancelled,
            BillingResponseCode.ItemAlreadyOwned => BuyOutcome.Bought, // Slice 754: no sheet and no charge; Play's cache may be stale, so BookPurchases reads the account once more before the page is told it is owned
            _ => BuyOutcome.Failed,
        };
    }

    // Slice 455: offer is the one asked for (the trial only when Play listed it for this account); Play's client cannot confirm a trial was granted, so Slice 458's server notifications are the source of truth for trials.
    private async Task<BuyOutcome> WaitForAnswerAsync(BuyAttempt attempt, PlaySheet sheet, string? offer)
    {
        if (await Task.WhenAny(attempt.Answer, sheet.Closed) != attempt.Answer)
        {
            PurchaseTrace.Line("buy: the sheet went away and Play said nothing"); // Slice 721: the app was sent away with the sheet open and came back without it; BookPurchases asks the store instead
            _updates.Buys.GiveUp(attempt);
        }

        (BuyOutcome ended, bool alreadyOwned, int? storeCode, bool unanswered) = await attempt.Answer; // alreadyOwned is this buy's own completion, never an earlier or unrelated Play callback's
        LastBuyNote = new BuyNote(offer, alreadyOwned, StoreCode: storeCode, Unanswered: unanswered, Late: unanswered ? attempt.Late : null, SheetOpened: sheet.WasOpen);
        return ended; // the purchase is acknowledged in the updates listener, and any other one wherever the account's purchases are read
    }

    public async Task<bool> RedeemCodeAsync() => await Launcher.Default.OpenAsync(new Uri(RedeemAddress));

    public async Task<bool> ManageSubscriptionAsync() => await Launcher.Default.OpenAsync(new Uri(ManageAddress));

    // The client when ready; else null, with the response code Play refused setup with (null for a timeout or a throw).
    private Task<(BillingClient? Client, int? Refused)> ConnectAsync() => _connecting.JoinOrStart(ConnectNowAsync); // Slice 647a: a Buy and a background read share one connect

    private async Task<(BillingClient? Client, int? Refused)> ConnectNowAsync()
    {
        if (_client is { IsReady: true })
        {
            return (_client, null);
        }

        EndClient(); // one client at a time: a client that is not ready is ended, not left reconnecting beside the new one
        try
        {
            PendingPurchasesParams pending = PendingPurchasesParams.NewBuilder().EnableOneTimeProducts().Build();
            BillingClient client = BillingClient.NewBuilder(Platform.AppContext).SetListener(_updates).EnablePendingPurchases(pending).EnableAutoServiceReconnection().Build();
            _client = client;
            _updates.Client = client;
            var ready = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            client.StartConnection(new SetupListener(ready));
            Task finished = await Task.WhenAny(ready.Task, Task.Delay(SetupTimeout));
            if (finished == ready.Task && ready.Task.Result == (int)BillingResponseCode.Ok)
            {
                return (client, null);
            }

            int? refused = finished == ready.Task ? ready.Task.Result : null; // Play answered with a refusal (BILLING_UNAVAILABLE, no account): its code rides on this read; a timeout has none
            EndClient(); // setup timed out or Play refused: the next call starts again from nothing
            return (null, refused);
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or InvalidOperationException)
        {
            // no-fallback: BookPurchases reports the empty snapshot (store_unreachable) that follows; the Play store simply is not there (no Play, or a robot)
            Debug.WriteLine($"Dino Reader could not connect to Google Play Billing: {ex.Message}");
            EndClient();
            return (null, null);
        }
    }

    private void EndClient()
    {
        BillingClient? old = _client;
        _client = null;
        _updates.Client = null;
        old?.EndConnection();
    }

    // Slice 775 part A: one call for all the books' products (never one per book); a longer list is split into calls of PriceBatches.MaxProducts. A failed batch fails the answer (so nothing is "Plus only"), and the prices of the
    // batches that worked are kept.
    private async Task<PriceAnswer> QueryBookPricesAsync(BillingClient client, IReadOnlyCollection<string> productIds)
    {
        var prices = new Dictionary<string, string>();
        var details = new Dictionary<string, BookPrice>();
        (bool failed, int? code, string? currency) = (false, null, null);
        foreach (string[] batch in PriceBatches.Split(productIds))
        {
            (Dictionary<string, string> batchPrices, bool batchFailed, int? batchCode, string? batchCurrency) = await QueryPricesAsync(client, batch, bookDetails: details);
            foreach ((string product, string price) in batchPrices)
            {
                prices[product] = price;
            }

            (failed, code, currency) = (failed || batchFailed, batchFailed ? batchCode : code, currency ?? batchCurrency);
        }

        TraceFields(productIds, prices, details);
        return new PriceAnswer(prices, failed, code, currency, Details: details);
    }

    // Slice 775 part A (the A1 probe): which fields Play gave for each book's product and which asked ids came back with no product. Field names and ids only, no price text, no personal data; the Release log, one line per read.
    private static void TraceFields(IReadOnlyCollection<string> asked, Dictionary<string, string> prices, Dictionary<string, BookPrice> details)
    {
        string fields = string.Join(" ", details.Select(d => $"{d.Key}[amount={d.Value.Amount is not null} currency={d.Value.Currency is not null} normal={d.Value.Normal is not null}]"));
        string none = string.Join(",", asked.Where(id => !prices.ContainsKey(id)));
        PurchaseTrace.Line($"price fields: priced={prices.Count} of={asked.Count} no_product=[{none}] {fields}");
    }

    private async Task<(Dictionary<string, string> Prices, bool Failed, int? Code, string? Currency)> QueryPricesAsync(BillingClient client, IReadOnlyCollection<string> productIds, string productType = BillingClient.ProductType.Inapp, Dictionary<string, BookPrice>? bookDetails = null)
    {
        var prices = new Dictionary<string, string>();
        string? currency = null; // Slice 647 part B: Play's ISO 4217 code of the prices (getPriceCurrencyCode), for the saved prices
        if (productIds.Count == 0)
        {
            return (prices, false, null, null);
        }

        var products = productIds.Select(id => QueryProductDetailsParams.Product.NewBuilder().SetProductId(id).SetProductType(productType).Build()).ToList();
        QueryProductDetailsParams query = QueryProductDetailsParams.NewBuilder().SetProductList(products).Build();
        // Never client.QueryProductDetailsAsync: the binding's async wrapper returns Ok with an empty ProductDetailsList while the listener overload returns the products
        // (dotnet/android-libraries #1396, open; seen on the S21 in Slice 358). Check that issue before a binding upgrade (Slice 379) puts the wrapper back.
        DetailsAnswer? answer = await QueryViaListenerAsync(client, query, productIds.Count);
        if (answer is null)
        {
            return (prices, true, StoreCodes.None, null); // no answer or a throw: a failed query (BookPurchases reports billing_error); the trace line says which
        }

        TraceDetails(productIds.Count, answer);
        foreach (ProductDetails details in answer.Details.ProductDetailsList ?? [])
        {
            _details[details.ProductId] = details;
            if (productType == BillingClient.ProductType.Subs)
            {
                currency ??= ReadPlans(details, prices, bookDetails);
            }
            else if (details.GetOneTimePurchaseOfferDetails() is { FormattedPrice: { } price } offer)
            {
                prices[details.ProductId] = price;
                currency ??= offer.PriceCurrencyCode;
                if (bookDetails is not null && BookPrice.From(price, BookPrice.FromMicros(offer.PriceAmountMicros), offer.PriceCurrencyCode, normal: null, normalAmount: BookPrice.FromMicros(offer.FullPriceMicros?.LongValue())) is { } read)
                {
                    bookDetails[details.ProductId] = read;
                }
            }
        }

        return (prices, !IsOk(answer.Result), StoreCodes.OfPlay((int?)answer.Result?.ResponseCode), currency); // any non-OK code is a failed query (BookPurchases reports billing_error when the device has internet, with the code as the row's store code, Slice 565); OK with no price is prices_missing
    }

    // Slice 384: Play's one subscription has two base plans (monthly, yearly), each with an optional 7-day trial offer that Play lists only for an account that may still use it. The price is the recurring one (the last pricing phase of the
    // offer); the offer token to buy is the trial offer's when listed, else the base plan's. Product ids are the app's plan products, never Play's base plan ids.
    // Returns the ISO 4217 currency code of the plan prices it read (Slice 647 part B), null when none was read.
    // Slice 777 part A: the plan's recurring price also goes into <paramref name="planDetails"/> as a number with its currency (the page's worked-out lines read it); not built here.
    private string? ReadPlans(ProductDetails details, Dictionary<string, string> prices, Dictionary<string, BookPrice>? planDetails)
    {
        string? currency = null;
        var trialPlans = new HashSet<string>(); // built on the side and swapped in at the end: a trial offer Play no longer lists (the account used it) must not be bought from an old token, and a purchase must never see a half-built map
        var baseTokens = new Dictionary<string, string>();
        var offerTokens = new Dictionary<string, string>();
        foreach (ProductDetails.SubscriptionOfferDetails offer in details.GetSubscriptionOfferDetails() ?? [])
        {
            string? plan = PlanProductOf(offer.BasePlanId);
            if (plan is null)
            {
                continue;
            }

            bool isTrial = offer.OfferId == SubscriptionProducts.TrialOffer;
            if (offer.OfferId is null || isTrial)
            {
                ProductDetails.PricingPhase? phase = offer.PricingPhases.PricingPhaseList.LastOrDefault();
                string? price = phase?.FormattedPrice;
                if (price is not null && (offer.OfferId is null || !prices.ContainsKey(plan)))
                {
                    prices[plan] = price;
                    currency ??= phase?.PriceCurrencyCode;
                    if (planDetails is not null && BookPrice.From(price, BookPrice.FromMicros(phase?.PriceAmountMicros), phase?.PriceCurrencyCode) is { } read)
                    {
                        planDetails[plan] = read;
                    }
                }

                if (isTrial)
                {
                    trialPlans.Add(plan);
                }
                else
                {
                    baseTokens[plan] = offer.OfferToken;
                }

                if (isTrial || !offerTokens.ContainsKey(plan))
                {
                    offerTokens[plan] = offer.OfferToken;
                }
            }
        }

        _plans = new PlanTokens(offerTokens, baseTokens, trialPlans);
        return currency;
    }

    private static string? PlanProductOf(string? basePlanId) => basePlanId switch
    {
        SubscriptionProducts.MonthlyBasePlan => SubscriptionProducts.Monthly,
        SubscriptionProducts.YearlyBasePlan => SubscriptionProducts.Yearly,
        _ => null,
    };

    // Slice 358: Play's answer, so a run can tell "not ok", "ok but empty" and "no price in the details" apart (BookPurchases reports prices_missing for the products left without a price). Codes, counts and product ids only. The Release log, not Debug only. One line per refresh (Slice 380).
    private static void TraceDetails(int asked, DetailsAnswer answer)
    {
        QueryProductDetailsResult details = answer.Details;
        string unfetched = string.Join(",", (details.UnfetchedProductList ?? []).Select(u => $"{u.ProductId}:{u.StatusCodeValue}"));
        string code = answer.Result?.ResponseCode.ToString() ?? NoResultCode;
        PurchaseTrace.Line($"product details: code={code} debug='{OneLine(answer.Result?.DebugMessage)}' asked={asked} got={details.ProductDetailsList?.Count ?? 0} unfetched={details.UnfetchedProductList?.Count ?? 0} [{unfetched}]");
    }

    private const string NoResultCode = "none";

    // Slice 358: the listener overload hands its BillingResult to the callback, and the details object's own Result is null there
    // (reading it threw and silently ended the refresh on 1.128.1-1.128.2). So every answer carries the BillingResult it really came with.
    private sealed record DetailsAnswer(QueryProductDetailsResult Details, BillingResult? Result);

    // A missing result is not ok: only a real Ok code is.
    private static bool IsOk(BillingResult? result) => result?.ResponseCode == BillingResponseCode.Ok;

    private const int TraceMessageMax = 200;

    // One line, capped, so a multi-line Play message cannot split the [Purchases] log line.
    private static string OneLine(string? text)
    {
        string flat = string.Join(' ', (text ?? string.Empty).Split(['\r', '\n', '\'', '\t'], StringSplitOptions.RemoveEmptyEntries));
        return flat.Length > TraceMessageMax ? flat[..TraceMessageMax] : flat;
    }

    // The product-details query, through the listener overload; null (a failed query) when Play does not answer in time, answers with no details, or the call throws.
    private static async Task<DetailsAnswer?> QueryViaListenerAsync(BillingClient client, QueryProductDetailsParams query, int asked)
    {
        var done = new TaskCompletionSource<DetailsAnswer?>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            client.QueryProductDetails(query, new DetailsListener(done));
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or InvalidOperationException)
        {
            // no-fallback: RefreshAsync returns Failed=true and BookPurchases reports billing_error; the trace line names the exception type
            PurchaseTrace.Line($"product details: query threw {ex.GetType().Name} asked={asked}");
            return null;
        }

        if (await Task.WhenAny(done.Task, Task.Delay(SetupTimeout)) != done.Task)
        {
            PurchaseTrace.Line($"product details: no answer within the timeout asked={asked}");
            return null;
        }

        DetailsAnswer? answer = await done.Task;
        if (answer is null)
        {
            PurchaseTrace.Line($"product details: the answer had no details asked={asked}");
        }

        return answer;
    }

    // BooksFailure and PlansFailure are each query's own wire code (StoreCodes.OfPlay) when it did not answer OK, else null: the two answer separately (Slice 754).
    private static async Task<(HashSet<string> Owned, HashSet<string> Pending, Dictionary<string, string> Proofs, int? BooksFailure, int? PlansFailure, SubscriptionStatus? Subscription, Dictionary<string, DateTimeOffset> PurchasedAt)> QueryOwnedAsync(BillingClient client)
    {
        var owned = new HashSet<string>();
        var pending = new HashSet<string>();
        var proofs = new Dictionary<string, string>();
        var times = new Dictionary<string, DateTimeOffset>();
        QueryPurchasesParams query = QueryPurchasesParams.NewBuilder().SetProductType(BillingClient.ProductType.Inapp).Build();
        QueryPurchasesParams planQuery = QueryPurchasesParams.NewBuilder().SetProductType(BillingClient.ProductType.Subs).Build();
        var bookAnswer = OwnedPurchasesAsync(client, query);
        var planAnswer = OwnedPurchasesAsync(client, planQuery); // Slice 754: asked side by side, so a Play that never answers costs one time limit, not two
        await Task.WhenAll(bookAnswer, planAnswer);
        (IList<Purchase>? purchases, int code) = await bookAnswer;
        Collect(client, purchases, owned, pending, proofs, times);
        (IList<Purchase>? plans, int planCode) = await planAnswer;
        SubscriptionStatus? subscription = SubscriptionOf(client, plans, owned, pending, proofs, times);
        return (owned, pending, proofs, purchases is null ? code : null, plans is null ? planCode : null, subscription, times);
    }

    // Slice 384: Play lists a subscription purchase while it is active, in its trial, in grace or cancelled but not yet ended, and no longer once it has ended. The on-device purchase carries no end date, so the answer has none; BookPurchases then asks the Worker
    // (Play subscriptionsv2) for the real end date after each read and keeps that (until its first answer the record counts from this read). A query that fails is no answer (null), never "no subscription".
    private static SubscriptionStatus? SubscriptionOf(BillingClient client, IList<Purchase>? purchases, HashSet<string> owned, HashSet<string> pending, Dictionary<string, string> proofs, Dictionary<string, DateTimeOffset> times)
    {
        if (purchases is null)
        {
            PurchaseTrace.Line("subscription purchases: the query did not answer");
            return null;
        }

        Collect(client, purchases, owned, pending, proofs, times);
        bool running = purchases.Any(p => p.PurchaseState == PurchaseState.Purchased && p.Products.Any(SubscriptionProducts.Is));
        return running ? new SubscriptionStatus(SubscriptionState.Active, null, SubscriptionProducts.Subscription) : SubscriptionStatus.None;
    }

    private static void Collect(BillingClient client, IList<Purchase>? purchases, HashSet<string> owned, HashSet<string> pending, Dictionary<string, string> proofs, Dictionary<string, DateTimeOffset> times)
    {
        foreach (Purchase purchase in purchases ?? [])
        {
            AcknowledgeIfNeeded(client, purchase); // seen here (start-up, store page, Restore), so a purchase approved later or bought on another phone is acknowledged too
            foreach (string product in purchase.Products)
            {
                (purchase.PurchaseState == PurchaseState.Purchased ? owned : pending).Add(product);
                DateTimeOffset at = DateTimeOffset.FromUnixTimeMilliseconds(purchase.PurchaseTime);
                if (purchase.PurchaseState == PurchaseState.Purchased && (!times.TryGetValue(product, out DateTimeOffset held) || at >= held))
                {
                    proofs[product] = purchase.PurchaseToken; // the newest purchase of a product gives its proof
                    times[product] = at;
                }
            }
        }
    }

    // Play refunds a purchase that is not acknowledged within three days; only a Purchased one can be (a pending one is acknowledged once it is approved and seen here).
    private static void AcknowledgeIfNeeded(BillingClient client, Purchase purchase)
    {
        if (purchase.PurchaseState == PurchaseState.Purchased && !purchase.IsAcknowledged)
        {
            AcknowledgePurchaseParams ack = AcknowledgePurchaseParams.NewBuilder().SetPurchaseToken(purchase.PurchaseToken).Build();
            client.AcknowledgePurchase(ack, new AcknowledgeListener());
        }
    }

    private sealed class SetupListener(TaskCompletionSource<int> ready) : Java.Lang.Object, IBillingClientStateListener
    {
        public void OnBillingSetupFinished(BillingResult result)
        {
            if (!IsOk(result))
            {
                PurchaseTrace.Line($"billing setup refused code={result.ResponseCode} debug='{OneLine(result.DebugMessage)}'"); // Slice 721
            }

            ready.TrySetResult((int)result.ResponseCode);
        }

        public void OnBillingServiceDisconnected()
        {
            // The client reconnects by itself (auto service reconnection); the next call checks IsReady again.
        }
    }

    // Null when Play could not answer, or not within the limit every other Play call has (so the snapshot says the store was not reachable, and BookPurchases keeps what is owned).
    private static async Task<(IList<Purchase>? Purchases, int Code)> OwnedPurchasesAsync(BillingClient client, QueryPurchasesParams query)
    {
        var answer = await StoreTimeLimit.AnswerAsync(client.QueryPurchasesAsync(query), SetupTimeout);
        if (answer is null)
        {
            PurchaseTrace.Line("owned purchases: no answer within the timeout"); // Slice 754
            return (null, StoreCodes.None);
        }

        return (answer.Result.ResponseCode == BillingResponseCode.Ok ? answer.Purchases : null, StoreCodes.OfPlay((int)answer.Result.ResponseCode));
    }

    private sealed class DetailsListener(TaskCompletionSource<DetailsAnswer?> done) : Java.Lang.Object, IProductDetailsResponseListener
    {
        public void OnProductDetailsResponse(BillingResult result, QueryProductDetailsResult details)
        {
            try
            {
                if (details is null)
                {
                    PurchaseTrace.Line($"product details: null details code={result?.ResponseCode.ToString() ?? NoResultCode} debug='{OneLine(result?.DebugMessage)}'"); // the code that says why Play sent no details
                }
            }
            catch (Exception)
            {
                // no-fallback: the trace is diagnostics only; the finally below still completes the query, so a throwing trace never reaches Play's callback thread
            }
            finally
            {
                done.TrySetResult(details is null ? null : new DetailsAnswer(details, result));
            }
        }
    }

    private sealed class AcknowledgeListener : Java.Lang.Object, IAcknowledgePurchaseResponseListener
    {
        public void OnAcknowledgePurchaseResponse(BillingResult result)
        {
            Debug.WriteLine($"Dino Reader acknowledged a purchase: {result.ResponseCode}");
            if (!IsOk(result))
            {
                PurchaseTrace.Line($"acknowledge failed code={result.ResponseCode} debug='{OneLine(result.DebugMessage)}', asked again at the next store read"); // Slice 721: every read acknowledges what Play still lists as not acknowledged
                PurchaseUpdates.RaiseAcknowledgeFailed(StoreCodes.OfPlay((int)result.ResponseCode));
            }
        }
    }

    // Slice 721: Play's sheet over the app's page. The page's activity is paused while the sheet is open and resumed once it is gone; Play normally answers at that moment, but says nothing when Android dropped the sheet itself (the app was
    // opened again from its icon). The activity is known by its type: Android may have made a new one meanwhile.
    private sealed class PlaySheet : IDisposable
    {
        private static readonly TimeSpan AnswerGrace = TimeSpan.FromSeconds(3);
        private readonly SheetWatch _watch = new(AnswerGrace);
        private readonly Type _page;

        public PlaySheet(Android.App.Activity page)
        {
            _page = page.GetType();
            Platform.ActivityStateChanged += OnActivityStateChanged;
        }

        public Task Closed => _watch.Closed;

        public bool WasOpen => _watch.WasCovered; // Slice 754 part D

        public void Dispose() => Platform.ActivityStateChanged -= OnActivityStateChanged;

        private void OnActivityStateChanged(object? sender, ActivityStateChangedEventArgs e)
        {
            if (e.Activity.GetType() != _page)
            {
                return;
            }

            if (e.State == ActivityState.Paused)
            {
                _watch.PageCovered();
            }
            else if (e.State == ActivityState.Resumed)
            {
                _watch.PageInFront();
            }
        }
    }

    // Play reports the result of the purchase sheet here; BuyAsync waits for its attempt's answer.
    private sealed class PurchasesUpdates : Java.Lang.Object, IPurchasesUpdatedListener
    {
        /// <summary>Slice 721: which Buy an answer belongs to, also a late one.</summary>
        public BuyAnswers Buys { get; } = new();

        /// <summary>The client the updates arrive from, so a purchase reported here (also one nobody is waiting for) is acknowledged.</summary>
        public BillingClient? Client { get; set; }

        public void OnPurchasesUpdated(BillingResult result, IList<Purchase>? purchases)
        {
            if (result.ResponseCode == BillingResponseCode.Ok && Client is { } client)
            {
                foreach (Purchase purchase in purchases ?? [])
                {
                    AcknowledgeIfNeeded(client, purchase);
                }
            }

            if (result.ResponseCode != BillingResponseCode.Ok)
            {
                PurchaseTrace.Line($"buy answer code={result.ResponseCode} debug='{OneLine(result.DebugMessage)}'"); // Slice 721: Play's message stays on the device
            }

            string[] products = [.. (purchases ?? []).SelectMany(p => p.Products)]; // empty on a cancel or a failure: Play names no product there
            bool heard = Buys.Take(products, new BuyAnswer(OutcomeOf(result, purchases), result.ResponseCode == BillingResponseCode.ItemAlreadyOwned, StoreCodes.OfPlay((int)result.ResponseCode)));
            if (!heard && result.ResponseCode == BillingResponseCode.Ok)
            {
                PurchaseTrace.Line("a purchase nobody was waiting for: the store is read again"); // Slice 721: a late answer, or one bought outside the app
                Task.Run(PurchaseUpdates.Raise);
            }
        }

        private static BuyOutcome OutcomeOf(BillingResult result, IList<Purchase>? purchases)
        {
            if (result.ResponseCode == BillingResponseCode.UserCancelled)
            {
                return BuyOutcome.Cancelled;
            }

            if (result.ResponseCode == BillingResponseCode.ItemAlreadyOwned)
            {
                return BuyOutcome.Bought;
            }

            if (result.ResponseCode != BillingResponseCode.Ok)
            {
                return BuyOutcome.Failed;
            }

            return (purchases ?? []).Any(p => p.PurchaseState == PurchaseState.Pending) ? BuyOutcome.Pending : BuyOutcome.Bought;
        }
    }
}

public static partial class PlatformPurchases
{
    public static partial IBookPurchases Create() => new AndroidPurchases();
}
