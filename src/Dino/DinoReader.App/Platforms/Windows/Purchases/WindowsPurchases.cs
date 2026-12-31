using System.Diagnostics;
using System.Net.Http.Json;
using DinoReader.Core;
using Sirous.Reading.Application.Usage;
using Windows.Services.Store;

namespace DinoReader;

/// <summary>
/// The Microsoft Store behind <see cref="IBookPurchases"/> (Slice 346): <c>Windows.Services.Store</c> durable add-ons. Each book's product id is the add-on's developer-chosen product id in Partner Center
/// (<c>StoreProduct.InAppOfferToken</c>). The proof for every owned product is one Store ID key, made by the store from a short-lived ticket the Worker issues (Microsoft's documented flow); the Worker reads
/// the key with the Store collections API. Nothing is kept on disk. An unpackaged run, or an app not associated with the Store, cannot ask (0x803F6107), which is an unreachable store here.
/// </summary>
public sealed class WindowsPurchases : IBookPurchases
{
    private static readonly TimeSpan QueryTimeout = TimeSpan.FromSeconds(15); // Slice 754: as Android's; the Store's calls have no limit of their own, and the page waits for the read after a purchase
    private const string DurableKind = "Durable";
    private const string TicketPath = "/api/stories/windows-ticket";
    private const string RedeemAddress = "https://account.microsoft.com/billing/redeem";
    private const string ManageAddress = "https://account.microsoft.com/services"; // the Microsoft account's own subscriptions page
    private const string PublisherUserId = "dino"; // names no person: the Store ID key needs some value, and this one is the same for everybody
    private static readonly HttpClient Http = new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20) };

    private StoreContext? _context;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, StoreProduct> _products = new(); // Slice 647a: a background read and Buy both write it

    public string StoreName => DinoReader.Core.PurchaseProofs.WindowsStore;

    public async Task<PurchaseSnapshot> RefreshAsync(IReadOnlyCollection<string> productIds, bool interactive, CancellationToken cancel)
    {
        // Slice 460: the launch read waits for the window in PrepareAsync, before it takes the read gate; here (and for a press: Restore, the Store tab) the window is asked for once and the answer is final.
        (StoreContext? context, StoreCause? failure) = OpenContext();
        if (context is null)
        {
            return PurchaseSnapshot.Empty with { Failure = failure, Retryable = failure != StoreCause.NotAssociated }; // the cause travels with this read, never in a field another read could overwrite (Slice 460)
        }

        (Dictionary<string, string> prices, bool pricesFailed, int? storeCode, bool retry, string? currency, Dictionary<string, BookPrice> details) = await QueryPricesAsync(context, productIds);
        (HashSet<string> owned, bool ok, SubscriptionStatus? subscription, bool retryOwned) = await QueryOwnedAsync(context);
        Dictionary<string, string> proofs = await ProofsAsync(context, owned);
        // Slice 397: TrialAvailable stays null. StoreSubscriptionInfo.HasTrialPeriod says the SKU has a trial configured, not that this account may still use it, so Windows shows no trial text and the button says "Start Dino Plus" (Slice 777, replacing Decision 4) until the Store answers eligibility is proven (777 A1, left for a PC with a store account).
        return new PurchaseSnapshot(prices, owned, new HashSet<string>(), proofs, ok, pricesFailed, Subscription: subscription, StoreCode: pricesFailed ? storeCode : null, Retryable: retry || retryOwned, Currency: currency, Details: details);
    }

    // The Store has no separate restore: the account's add-ons are read again.
    public Task<PurchaseSnapshot> RestoreAsync(IReadOnlyCollection<string> productIds, CancellationToken cancel) => RefreshAsync(productIds, interactive: true, cancel);

    /// <summary>Slice 455: the paid offer and whether the Store said the account already owns it, for the purchase usage count.</summary>
    public BuyNote LastBuyNote { get; private set; } = BuyNote.None;

    public async Task<BuyOutcome> BuyAsync(string productId, CancellationToken cancel)
    {
        LastBuyNote = BuyNote.None;
        StoreContext? context = OpenContext().Context; // a purchase is a press: no waiting for the window
        if (context is null)
        {
            PurchaseTrace.Line("buy: no store context"); // Slice 647a
            LastBuyNote = new BuyNote(StoreCode: StoreCodes.PurchaseNoWindow); // Slice 721
            return SubscriptionProducts.Is(productId) ? BuyOutcome.Failed : BuyOutcome.StoreUnreachable;
        }

        bool isPlan = SubscriptionProducts.Is(productId);
        int? askCode = null; // Slice 721: the Store's code when the Buy-time ask failed
        bool mayPass = false;
        ProductAsk asked = await BuyTimeAsk.AskAsync(() => _products.ContainsKey(productId), async () =>
        {
            (_, bool failed, int? queryCode, bool retry, _, _) = await QueryPricesAsync(context);
            askCode = failed ? queryCode : null;
            mayPass = retry;
            return !failed;
        });
        if (!_products.TryGetValue(productId, out StoreProduct? product))
        {
            PurchaseTrace.Line("buy: the product ask gave no product"); // Slice 647a
            LastBuyNote = new BuyNote(StoreCode: StoreCodes.IsCode(askCode) ? askCode : asked == ProductAsk.NotSold ? StoreCodes.PurchaseNotForSale : StoreCodes.PurchaseNoProduct);
            return BuyTimeAsk.WithoutProduct(asked, isPlan, mayPass);
        }

        StorePurchaseResult result = await product.RequestPurchaseAsync();
        int? storeCode = null; // Slice 721
        if (result.Status is not (StorePurchaseStatus.Succeeded or StorePurchaseStatus.AlreadyPurchased or StorePurchaseStatus.NotPurchased))
        {
            storeCode = StoreCodes.OfWindowsPurchase((int)result.Status, result.ExtendedError?.HResult ?? 0);
            PurchaseTrace.Line($"buy failed status={result.Status} error=0x{result.ExtendedError?.HResult ?? 0:X8} message='{OneLine(result.ExtendedError?.Message)}'"); // the Store's message stays on the device
        }

        LastBuyNote = new BuyNote(Offer: null, AlreadyOwned: result.Status == StorePurchaseStatus.AlreadyPurchased, StoreCode: storeCode); // Slice 455: no offer from the buy itself; BookPurchases reads the subscription's trial state (collection data) after the buy
        return result.Status switch
        {
            StorePurchaseStatus.Succeeded or StorePurchaseStatus.AlreadyPurchased => BuyOutcome.Bought,
            StorePurchaseStatus.NotPurchased => BuyOutcome.Cancelled,
            _ => BuyTimeAsk.OfFailedWindowsPurchase((int)result.Status, isPlan),
        };
    }

    private const int MaxMessageLength = 160;

    private static string OneLine(string? text)
    {
        string line = (text ?? string.Empty).ReplaceLineEndings(" ");
        return line.Length <= MaxMessageLength ? line : line[..MaxMessageLength];
    }

    public async Task<bool> RedeemCodeAsync() => await Launcher.Default.OpenAsync(new Uri(RedeemAddress));

    // Slice 460: the first read after launch may come before the app's window exists. The context is asked for again after 1 s, 3 s and 7 s (the one retry schedule) only while the window is missing; any other failure
    // (not associated with the Store, an unpackaged run) is final for that read and not waited through. The cause is returned with the result, never kept in a field. The read's Cancel ends the wait.
    // Review 2 #6: concurrent launch reads share one window wait (one cached Task), and each caller's Cancel ends only its own await. The wait is cleared when it ends, so a later read can wait again.
    public Task PrepareAsync(CancellationToken cancel)
    {
        if (_context is not null)
        {
            return Task.CompletedTask;
        }

        Task wait;
        lock (_windowWaitLock)
        {
            wait = _windowWait ??= Task.Run(WaitForWindowAsync);
        }

        return wait.WaitAsync(cancel);
    }

    private readonly object _windowWaitLock = new();
    private Task? _windowWait;

    private async Task WaitForWindowAsync()
    {
        try
        {
            await ContextWithRetryAsync(); // sets _context when the window shows up; a miss is answered by the read's own OpenContext
        }
        finally
        {
            lock (_windowWaitLock)
            {
                _windowWait = null;
            }
        }
    }

    // The wait is cut at WindowWaitBudget, so it plus the price, owned and proof queries stays well inside the 25 s the downloads wait for this read (review 2 #2). The window is polled evenly (review 2 #5), so one that
    // appears at any moment inside the cap is found within WindowPoll of showing up.
    private static readonly TimeSpan WindowWaitBudget = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan WindowPoll = TimeSpan.FromMilliseconds(500);

    private async Task ContextWithRetryAsync()
    {
        using CancellationTokenSource limit = new(WindowWaitBudget);
        (StoreContext? Context, StoreCause? Failure) opened = OpenContext();
        try
        {
            for (int polls = 1; opened.Context is null && opened.Failure == StoreCause.NoWindow; polls++)
            {
                await Task.Delay(WindowPoll, limit.Token);
                PurchaseTrace.Line($"store context retry: poll {polls} after {StoreCause.NoWindow}");
                opened = OpenContext();
            }
        }
        catch (OperationCanceledException)
        {
            // no-fallback: the window wait ran out; the read's own OpenContext then answers NoWindow and BookPurchases reports it
            PurchaseTrace.Line("store context: the window wait ran out");
        }

        PurchaseTrace.Line($"store context: {(opened.Context is null ? $"none ({opened.Failure?.ToString() ?? "other"})" : "ready")}");
    }

    // The window is looked for first: the Store context is not made before the window handler exists, and it needs that window to show its purchase sheet over (Slice 460).
    private (StoreContext? Context, StoreCause? Failure) OpenContext()
    {
        if (_context is not null)
        {
            return (_context, null);
        }

        try
        {
            if (Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView is not Microsoft.UI.Xaml.Window window)
            {
                return (null, StoreCause.NoWindow);
            }

            StoreContext context = StoreContext.GetDefault();
            WinRT.Interop.InitializeWithWindow.Initialize(context, WinRT.Interop.WindowNative.GetWindowHandle(window));
            return (_context = context, null);
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException)
        {
            // no-fallback: the caller returns the empty (unreachable) snapshot, which BookPurchases reports with the cause carried in it (not_associated, else store_failed); an unpackaged run has no Store to ask
            Debug.WriteLine($"Dino Reader could not open the Microsoft Store context: {ex.Message}");
            PurchaseTrace.Line($"store context failed: hresult=0x{ex.HResult:X8} {ex.GetType().Name}"); // the HRESULT only, never the message; the retry is unchanged (Slice 460 review)
            return (null, StoreCauses.OfStoreHResult(ex.HResult) is StoreCause.NotAssociated ? StoreCause.NotAssociated : null);
        }
    }

    // Slice 775 part A: the Store answers for every add-on of the app in this one call (never one per book), so there is nothing to split. The price details: the shown text, the currency, and the base (normal) text with the Store's own
    // IsOnSale flag; Windows gives no plain number (FormattedPrice and FormattedBasePrice are text), so an offer is judged by the flag and by the two texts differing (BookPrice.IsOffer).
    private async Task<(Dictionary<string, string> Prices, bool Failed, int? Code, bool Retry, string? Currency, Dictionary<string, BookPrice> Details)> QueryPricesAsync(StoreContext context, IReadOnlyCollection<string>? asked = null)
    {
        asked ??= [];
        var prices = new Dictionary<string, string>();
        var details = new Dictionary<string, BookPrice>();
        string? currency = null; // Slice 647 part B: StorePrice.CurrencyCode (ISO 4217) of the add-on prices
        if (await StoreTimeLimit.AnswerAsync(context.GetAssociatedStoreProductsAsync([DurableKind]).AsTask(), QueryTimeout) is not { } result)
        {
            PurchaseTrace.Line($"product details: no answer in {QueryTimeout.TotalSeconds:0} s");
            return (prices, true, StoreCodes.None, true, null, details); // as Android's: a failed query, asked again
        }

        foreach (StoreProduct product in result.Products.Values)
        {
            if (!string.IsNullOrEmpty(product.InAppOfferToken))
            {
                _products[product.InAppOfferToken] = product;
                prices[product.InAppOfferToken] = product.Price.FormattedPrice;
                currency ??= product.Price.CurrencyCode;
                if (BookPrice.From(product.Price.FormattedPrice, null, product.Price.CurrencyCode, product.Price.FormattedBasePrice, null, product.Price.IsOnSale) is { } read)
                {
                    details[product.InAppOfferToken] = read;
                }
            }
        }

        string none = string.Join(",", _products.Keys.Concat(asked).Distinct(StringComparer.Ordinal).Where(id => !prices.ContainsKey(id))); // the asked ids the Store returned no add-on for are named too, like the Android line's no_product
        PurchaseTrace.Line($"price fields: priced={prices.Count} no_price=[{none}] " + string.Join(" ", details.Select(d => $"{d.Key}[currency={d.Value.Currency is not null} normal={d.Value.Normal is not null} sale={d.Value.StoreSaysOnSale}]"))); // Slice 775 part A1 probe: which fields the Store gave; ids and field names only

        int hresult = result.ExtendedError?.HResult ?? 0;
        bool failed = hresult != 0; // a Store error is billing_error; an answer with no priced add-on is prices_missing
        PurchaseTrace.Line($"product details: hresult=0x{hresult:X8} got={result.Products.Count} priced={prices.Count}");
        return (prices, failed, StoreCodes.OfHResult(hresult), PriceReadRetry.RetriesWindows(hresult), currency, details); // Slice 565: the HRESULT's low 16 bits are the row's store code
    }

    private static async Task<(HashSet<string> Owned, bool Ok, SubscriptionStatus? Subscription, bool Retry)> QueryOwnedAsync(StoreContext context)
    {
        if (await StoreTimeLimit.AnswerAsync(context.GetUserCollectionAsync([DurableKind]).AsTask(), QueryTimeout) is not { } result)
        {
            PurchaseTrace.Line($"owned products: no answer in {QueryTimeout.TotalSeconds:0} s"); // Slice 754: the late answer is dropped and the read is asked again
            return ([], false, null, true);
        }

        int hresult = result.ExtendedError?.HResult ?? 0;
        bool ok = hresult == 0;
        HashSet<string> owned = [.. result.Products.Values.Select(p => p.InAppOfferToken).Where(token => !string.IsNullOrEmpty(token))];
        return (owned, ok, ok ? SubscriptionOf(result.Products.Values) : null, PriceReadRetry.RetriesWindows(hresult));
    }

    // Slice 384: a subscription add-on is a durable add-on whose collection data carries its end date and whether it is a trial (Windows.Services.Store StoreCollectionData); the newest end among the plans decides, and an end in
    // the past is no subscription. A failed read is no answer (null), never "no subscription".
    private static SubscriptionStatus SubscriptionOf(IEnumerable<StoreProduct> products)
    {
        SubscriptionStatus? best = null;
        foreach (StoreProduct product in products.Where(p => SubscriptionProducts.Is(p.InAppOfferToken)))
        {
            StoreCollectionData? data = product.Skus.Select(sku => sku.CollectionData).FirstOrDefault(d => d is not null);
            DateTimeOffset? ends = data is null ? null : data.EndDate;
            if (ends is { } end && end <= DateTimeOffset.UtcNow)
            {
                continue;
            }

            if (best?.EndsAt is null || (ends is { } later && later > best.EndsAt))
            {
                best = new SubscriptionStatus(data?.IsTrial == true ? SubscriptionState.Trial : SubscriptionState.Active, ends, product.InAppOfferToken);
            }
        }

        return best ?? SubscriptionStatus.None;
    }

    public async Task<bool> ManageSubscriptionAsync() => await Launcher.Default.OpenAsync(new Uri(ManageAddress));

    // One Store ID key covers every product of the account; the Worker reads the whole list with it.
    private static async Task<Dictionary<string, string>> ProofsAsync(StoreContext context, HashSet<string> owned)
    {
        var proofs = new Dictionary<string, string>();
        if (owned.Count == 0)
        {
            return proofs;
        }

        try
        {
            string? ticket = await TicketAsync();
            string key = ticket is null ? string.Empty : await StoreTimeLimit.AnswerAsync(context.GetCustomerCollectionsIdAsync(ticket, PublisherUserId).AsTask(), QueryTimeout) ?? string.Empty; // no key in time: as no ticket
            if (key.Length > 0)
            {
                foreach (string product in owned)
                {
                    proofs[product] = key;
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Runtime.InteropServices.COMException)
        {
            // no-fallback: the snapshot then holds an owned book without a proof, which BookPurchases reports as a store fallback; the book is not asked for and the next open tries again
            Debug.WriteLine($"Dino Reader could not make a Store ID key: {ex.Message}");
        }

        return proofs;
    }

    private static async Task<string?> TicketAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, StoreClient.Resolve(TicketPath));
        StoreClient.Label.Apply(request); // Slice 786 F
        using HttpResponseMessage response = await Http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            // Slice 357: background proof work, so the person is told nothing here; the kind is only logged. A Worker answer is a status with no body.
            Debug.WriteLine($"Dino Reader: the Worker gave no Store ticket ({(int)response.StatusCode}, {Sirous.Reading.Application.Net.HttpErrorClassifier.Classify((int)response.StatusCode)})");
            return null; // the Worker has no ticket to give (books are not sold yet, or its Microsoft keys are missing)
        }

        TicketBody? body = await response.Content.ReadFromJsonAsync<TicketBody>();
        return string.IsNullOrWhiteSpace(body?.Ticket) ? null : body.Ticket;
    }

    private sealed record TicketBody(string? Ticket);
}

public static partial class PlatformPurchases
{
    public static partial IBookPurchases Create() => new WindowsPurchases();
}
