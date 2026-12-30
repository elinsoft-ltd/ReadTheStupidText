#if DINO_TEST_BOOKS
using DinoReader.Core;

namespace DinoReader.Testing;

/// <summary>
/// A pretend store for scripted device flows (Slice 346): which test books are sold, which the account owns, what a Buy does, so Buy, Restore, the wait overlay and the picker can be checked with no money
/// and no real store. Switched on by the Debug <c>fake-purchases</c> hook (<see cref="SwitchablePurchases.Override"/> and <see cref="BookSales.ForcedEnabled"/>); it lives only in a Debug build (or the
/// Windows VM test package, which writes no [Purchases] markers) and in this process. The Worker is never asked: the test store's books come from the app's own assets.
/// <paramref name="storeName"/> is the store it says it is (<see cref="StoreName"/>): the platform's own, unless the hook says <c>store=google</c>. Only Google Play numbers "cannot take payments" as 3, so a flow that needs that answer on
/// an iPhone has to say so.
/// </summary>
internal sealed partial class FakePurchases(string storeName) : IBookPurchases
{
    internal const string ProductPrefix = "uk.sirous.dinoreader.book.test-";
    private const string Marker = "[Purchases]";

    // Stems or book ids exactly as the hook was given them, swapped whole (set before any await in the hook, so the next hook always sees them).
    private static volatile HashSet<string> _paidNames = new(StringComparer.OrdinalIgnoreCase);

    public HashSet<string> OwnedProducts { get; } = new(StringComparer.Ordinal);

    public HashSet<string> PendingProducts { get; } = new(StringComparer.Ordinal);

    public string Price { get; set; } = "$0.99";

    public BuyOutcome NextBuy { get; set; } = BuyOutcome.Bought;

    public bool Offline { get; set; }

    /// <summary>Slice 721: the store's number a failed Buy ends with (Play's ERROR when the hook names none). The <c>buycode=&lt;n&gt;</c> hook sets it.</summary>
    public int FailCode { get; set; } = DefaultFailCode;

    public const int DefaultFailCode = 6;

    /// <summary>Slice 721: the pretend sheet opens and never answers (<c>buy=leave</c>): the Buy ends, unanswered, only once the app was sent away and is back in front, as a real Android sheet that went away.</summary>
    public bool LeavesSheet { get; set; }

    /// <summary>The marker a flow waits for before it sends the app away.</summary>
    public const string SheetOpenMarker = "fake sheet open";

    private static readonly TimeSpan SheetGrace = TimeSpan.FromSeconds(3); // as AndroidPurchases

    public BuyNote LastBuyNote { get; private set; } = BuyNote.None;

    /// <summary>Slice 648 F1: the pretend store counts as reached whatever the machine's network says. The Windows test machine has no network, and a subscription read is kept only when the store was reached; the <c>store-fake</c> request sets it.</summary>
    public bool ReachedWithoutNetwork { get; set; }

    /// <summary>Slice 647: how many more price reads fail with a store error the shared schedule asks again (a Play service-unavailable); each failed read writes a marker. The <c>failprices=&lt;n&gt;</c> hook sets it; 0 = every read answers.</summary>
    public int FailPriceReads { get; set; }

    /// <summary>Slice 754 part D: the store's number those failed price reads carry (<c>failcode=&lt;n&gt;</c>).</summary>
    public int FailPriceCode { get; init; } = PurchasesHookPlan.DefaultFailCode;

    /// <summary>Slice 754 part D: a Buy cannot reach the store (<c>buy=unreachable</c>, with <see cref="FailCode"/>): no sheet opens, as when Play refuses the connection.</summary>
    public bool RefusesConnection { get; init; }

    /// <summary>Slice 647: store products the pretend store answers WITHOUT a price (the store answered, this product has none), while its other products keep <see cref="Price"/>. The <c>unpriced=&lt;stem|id&gt;,...</c> hook fills it.</summary>
    public HashSet<string> UnpricedProducts { get; } = new(StringComparer.Ordinal);

    /// <summary>Slice 775 part A: the plain number of <see cref="Price"/> the pretend store gives beside the text, in <see cref="PriceCurrency"/>.</summary>
    public decimal PriceAmount { get; set; } = 0.99m;

    /// <summary>Slice 775 part A: the currency code the pretend store gives with the amount.</summary>
    public string PriceCurrency { get; set; } = "USD";

    /// <summary>Slice 775 part A: store products on offer in the pretend store: each one's normal price (as an amount in <see cref="PriceCurrency"/>) is this much higher than <see cref="PriceAmount"/>. A test fills it; no hook word yet (part D's flows add one).</summary>
    public Dictionary<string, decimal> OfferProducts { get; } = new(StringComparer.Ordinal);

    // The details the pretend store gives beside each book's price: the same product, the amount, the currency, and the normal price for a product on offer. Plans have none.
    private Dictionary<string, BookPrice> BookDetails(Dictionary<string, string> prices)
    {
        var details = new Dictionary<string, BookPrice>(StringComparer.Ordinal);
        foreach ((string product, string shown) in prices.Where(p => !SubscriptionProducts.Is(p.Key)))
        {
            decimal? normal = OfferProducts.TryGetValue(product, out decimal higher) ? PriceAmount + higher : null;
            if (BookPrice.From(shown, PriceAmount, PriceCurrency, normalAmount: normal) is { } price)
            {
                details[product] = price;
            }
        }

        return details;
    }

    private const int PretendStoreCode = 2; // Play's SERVICE_UNAVAILABLE: a code PriceReadRetry asks again

    /// <summary>Slice 397: whether the pretend store allows the free trial (false = the account used it: the plain-price card). The <c>trial=used</c> hook switches it off.</summary>
    public bool TrialAvailable { get; set; } = true;

    public string StoreName { get; } = storeName;

    public static string ProductOf(string bookId) => ProductPrefix + bookId;

    /// <summary>Replaces the set of sold test books (stems or book ids; no asset is read, so it is instant).</summary>
    public static void SetPaid(IEnumerable<string> stemsOrIds, bool groupUnpriced = false)
    {
        _groupUnpriced = groupUnpriced;
        _paidNames = new HashSet<string>(stemsOrIds, StringComparer.OrdinalIgnoreCase);
    }

    // Slice 754: the sold books are listed in a price group whose own product has no price (group=unpriced); without the word they are in no group.
    private static volatile bool _groupUnpriced;

    /// <summary>The test store's line for a book, sold with its fake product when the hook said so (by its stem or its id).</summary>
    public static StoreItem Marked(StoreItem item, string stem)
    {
        if (!_paidNames.Contains(item.Id) && !_paidNames.Contains(stem))
        {
            return item;
        }

        StoreItem sold = item with { Sale = BookSale.Paid, ProductId = ProductOf(item.Id), UnlockedBy = [ProductOf(item.Id), .. SubscriptionProducts.All] }; // like the Worker's list: the subscription products unlock every paid book (Slice 384)
        return _groupUnpriced ? sold with { PriceGroup = GroupProduct, PriceProductId = GroupProduct } : sold;
    }

    public Task<PurchaseSnapshot> RefreshAsync(IReadOnlyCollection<string> productIds, bool interactive, CancellationToken cancel) => ReadAsync(productIds);

    public Task<PurchaseSnapshot> RestoreAsync(IReadOnlyCollection<string> productIds, CancellationToken cancel) => ReadAsync(productIds);

    /// <summary>Slice 384: the pretend subscription (set by a Buy of a plan, or the <c>fake-subscription</c> hook); null = the store knows none. The plan products' prices are fixed.</summary>
    public SubscriptionStatus? Subscription { get; set; }

    private const string MonthlyPrice = "£1.99";
    private const string YearlyPrice = "£14.99";

    public Task<bool> ManageSubscriptionAsync()
    {
        WriteMarker($"{Marker} manage subscription opened");
        return Task.FromResult(true);
    }

    public Task<BuyOutcome> BuyAsync(string productId, CancellationToken cancel) => BuyAsync(productId, withTrial: true, cancel);

    // Slice 397 item 7: like Android, withTrial false buys the plain plan (no trial), and the marker says which one ran, so a flow catches an Ended card that starts a trial.
    public async Task<BuyOutcome> BuyAsync(string productId, bool withTrial, CancellationToken cancel)
    {
        LastBuyNote = BuyNote.None;
        await Task.Delay(800, cancel); // long enough for the wait overlay (it appears after 500 ms)
        if (Offline)
        {
            LastBuyNote = new BuyNote(StoreCode: PretendStoreCode);
            // Slice 647: like a real platform with no network: Android's connect fails (AndroidPurchases.BuyAsync, "the store could not be asked") and iOS's product ask fails (IosPurchases.BuyAsync); no sheet opens, a plan buy is a plain failure.
            BuyOutcome unreachable = SubscriptionProducts.Is(productId) ? BuyOutcome.Failed : BuyOutcome.StoreUnreachable;
            WriteMarker($"{Marker} buy product={productId} outcome={unreachable} offline");
            return unreachable;
        }

        if (RefusesConnection)
        {
            LastBuyNote = new BuyNote(StoreCode: FailCode);
            BuyOutcome refused = SubscriptionProducts.Is(productId) ? BuyOutcome.Failed : BuyOutcome.StoreUnreachable; // as AndroidPurchases.BuyAsync when the connection is refused
            WriteMarker($"{Marker} buy product={productId} outcome={refused} connection refused code={FailCode}");
            return refused;
        }

        NoteSheet(productId);
        if (LeavesSheet)
        {
            await SheetLeftAsync(productId, cancel);
            LastBuyNote = new BuyNote(Unanswered: true);
            WriteMarker($"{Marker} buy product={productId} outcome=none (the sheet went away)");
            return BuyOutcome.Cancelled;
        }

        LastBuyNote = NextBuy == BuyOutcome.Failed ? new BuyNote(StoreCode: FailCode, SheetOpened: true) : BuyNote.None;
        if (NextBuy == BuyOutcome.Bought && SubscriptionProducts.Is(productId))
        {
            Subscription = withTrial
                ? new SubscriptionStatus(SubscriptionState.Trial, DateTimeOffset.UtcNow.AddDays(7), productId)
                : new SubscriptionStatus(SubscriptionState.Active, DateTimeOffset.UtcNow.AddDays(productId == SubscriptionProducts.Yearly ? 365 : 30), productId);
            if (withTrial)
            {
                // Side effect: the account has used its trial now, so the pretend store reports TrialAvailable=false and
                // the card shows TrialUsed (not Offer) until fake-subscription trial= resets it; a flow that expects an Offer card with trial=True after a trial buy must re-run that hook first.
                TrialAvailable = false;
            }

            WriteMarker($"{Marker} subscribe product={productId} withTrial={withTrial}");
        }
        else if (NextBuy == BuyOutcome.Bought)
        {
            OwnedProducts.Add(productId);
        }
        else if (NextBuy == BuyOutcome.Pending)
        {
            PendingProducts.Add(productId);
        }

        _ownership = NextBuy == BuyOutcome.Bought ? OwnershipAnswer.AtOnce : _ownership; // Slice 754: a store that just sold something knows it; a read already waiting stays silent
        StartSilenceAfterBuy();
        WriteMarker($"{Marker} buy product={productId} outcome={NextBuy}");
        return NextBuy;
    }

    // Slice 721: the app's own window stands for the page under the sheet, so the flow drives the same SheetWatch as Android's real sheet.
    private static async Task SheetLeftAsync(string productId, CancellationToken cancel)
    {
        var watch = new SheetWatch(SheetGrace);
        EventHandler covered = (_, _) => watch.PageCovered();
        EventHandler inFront = (_, _) => watch.PageInFront();
        Window window = Microsoft.Maui.Controls.Application.Current!.Windows[0];
        window.Stopped += covered;
        window.Resumed += inFront;
        try
        {
            WriteMarker($"{Marker} {SheetOpenMarker} product={productId}");
            await watch.Closed.WaitAsync(cancel);
        }
        finally
        {
            window.Stopped -= covered;
            window.Resumed -= inFront;
        }
    }

    public Task<bool> RedeemCodeAsync()
    {
        WriteMarker($"{Marker} redeem opened");
        return Task.FromResult(true);
    }

    // Mobile.Shared's TestHookLog is compiled in Debug only (Slice 162), so a Release DINO_TEST_BOOKS package (the Windows VM build, Slice 353) writes no [Purchases] markers; the calls are compiled out there. (Windows has no TestHookLog sink even in Debug.) VM flows must not assert on these lines.
    private static void WriteMarker(string line)
    {
#if DEBUG
        Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(line);
#endif
    }

    private Dictionary<string, string> BookPrices(IEnumerable<string> productIds) =>
        productIds.Where(p => !SubscriptionProducts.Is(p) && !UnpricedProducts.Contains(p) && p != GroupProduct).ToDictionary(p => p, _ => Price);

    private PurchaseSnapshot Snapshot(IReadOnlyCollection<string> productIds)
    {
        if (Offline)
        {
            return PurchaseSnapshot.Empty;
        }

        if (FailPriceReads > 0)
        {
            FailPriceReads--;
            WriteMarker($"{Marker} fake price read failed left={FailPriceReads}"); // one line per failed read: a flow counts the retries (2, 5 and 15 s apart) from these
            return PurchaseSnapshot.Empty with { PricesFailed = true, StoreCode = FailPriceCode, Retryable = FailPriceCode == PurchasesHookPlan.DefaultFailCode };
        }

        Dictionary<string, string> prices = BookPrices(productIds);
        if (productIds.Any(SubscriptionProducts.Is))
        {
            prices[SubscriptionProducts.Monthly] = MonthlyPrice;
            prices[SubscriptionProducts.Yearly] = YearlyPrice;
        }

        var owned = new HashSet<string>(OwnedProducts);
        Dictionary<string, string> proofs = OwnedProducts.ToDictionary(p => p, p => "fake-token-" + p);
        SubscriptionStatus status = Subscription ?? SubscriptionStatus.None;
        if (SubscriptionAccess.IsEntitled(status.State) && status.ProductId is { } plan)
        {
            owned.Add(plan);
            proofs[plan] = "fake-sub-token-" + plan;
        }

        return new PurchaseSnapshot(prices, owned, new HashSet<string>(PendingProducts), proofs, true, Subscription: status, TrialAvailable: productIds.Any(SubscriptionProducts.Is) ? TrialAvailable : null, Currency: PriceCurrency, Details: BookDetails(prices));
    }
}
#endif
