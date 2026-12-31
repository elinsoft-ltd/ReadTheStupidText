namespace DinoReader.Core;

/// <summary>
/// Slice 775 part A: what a store said about one book's own product. <paramref name="Shown"/> is the store's own text of the price the buyer pays (always the one Buy charges);
/// <paramref name="Amount"/> and <paramref name="Currency"/> are the plain number and ISO 4217 code when the store gives them; <paramref name="Normal"/> and <paramref name="NormalAmount"/> are the normal (not offer) price
/// when the store gives one (Google Play: <c>fullPriceMicros</c>, only for a discounted product; Microsoft: <c>FormattedBasePrice</c>; Apple: empty until part B fills it from our server).
/// <paramref name="StoreSaysOnSale"/> is the store's own sale flag (Microsoft <c>IsOnSale</c>), used only when the amounts cannot be compared.
/// </summary>
public sealed record BookPrice(
    string Shown,
    decimal? Amount = null,
    string? Currency = null,
    string? Normal = null,
    decimal? NormalAmount = null,
    bool StoreSaysOnSale = false)
{
    private const decimal MicrosPerUnit = 1_000_000m;

    /// <summary>
    /// An offer shows as an offer only when the normal price is higher than the current one (Decision, every store). With both amounts the normal one must be higher; with text only (Microsoft) the store must say it is on sale
    /// and the two texts must differ. A normal price with no currency, or a blank one, is never an offer.
    /// </summary>
    public bool IsOffer
    {
        get
        {
            if (!BookAccess.HasPrice(Shown))
            {
                return false;
            }

            if (Amount is { } now && NormalAmount is { } normal)
            {
                return !string.IsNullOrWhiteSpace(Currency) && normal > now; // Google Play gives the normal price as an amount only: part D writes it in the buyer's own format from NormalAmount and Currency
            }

            return StoreSaysOnSale && BookAccess.HasPrice(Normal) && !string.Equals(Shown.Trim(), Normal!.Trim(), StringComparison.Ordinal);
        }
    }

    /// <summary>The normal price's own text to cross out: set only for a real offer that the store wrote as text (Microsoft), else null (Google Play gives an amount: use <see cref="NormalAmount"/> with <see cref="Currency"/>; no offer: <see cref="Shown"/> alone).</summary>
    public string? CrossedOut => IsOffer ? Normal : null;

    /// <summary>A store's amount in micro-units (Google Play) as a plain number; null for a missing or negative one.</summary>
    public static decimal? FromMicros(long? micros) => micros is >= 0 ? micros.Value / MicrosPerUnit : null;

    /// <summary>
    /// The price of a store read, or null when the store gave no shown price. A normal price that is not higher than the shown one is dropped here, so a stored <see cref="BookPrice"/> never carries a false "normal price".
    /// </summary>
    public static BookPrice? From(string? shown, decimal? amount, string? currency, string? normal = null, decimal? normalAmount = null, bool onSale = false)
    {
        if (!BookAccess.HasPrice(shown))
        {
            return null;
        }

        string? code = string.IsNullOrWhiteSpace(currency) ? null : currency.Trim().ToUpperInvariant();
        var price = new BookPrice(shown!, amount, code, BookAccess.HasPrice(normal) ? normal : null, normalAmount, onSale);
        return price.IsOffer ? price : price with { Normal = null, NormalAmount = null, StoreSaysOnSale = false };
    }
}

/// <summary>Slice 775 part A: how many products one price call asks a store about. A bigger list is split into calls of at most this many, so one list never meets a store's own limit.</summary>
public static class PriceBatches
{
    /// <summary>
    /// The most products asked in one call. The vendors' reference pages (Google Play Billing 9.1 <c>QueryProductDetailsParams.Builder.setProductList</c>, read 2026-12-30) name no limit and the Microsoft reference
    /// could not be read from the cloud session, so this is a cautious size, not a documented one: it keeps the first call small and still needs one call for today's shelf (see <c>docs/plan/slices/775-dino-shelf-preview-book-page.md</c>, A2).
    /// </summary>
    public const int MaxProducts = 100;

    /// <summary>The ids in order, in lists of at most <paramref name="size"/> (blank and repeated ids are left out); empty for none.</summary>
    public static IReadOnlyList<string[]> Split(IEnumerable<string> ids, int size = MaxProducts)
    {
        string[] clean = [.. ids.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal)];
        int each = Math.Max(1, size);
        return [.. Enumerable.Range(0, (clean.Length + each - 1) / each).Select(i => clean.Skip(i * each).Take(each).ToArray())];
    }
}

/// <summary>Slice 775 part B: one book's offer for a store country, as our server's <c>/api/stories/apple-prices</c> answers it. Amounts are micro-units, dates are UTC; <see cref="ValidTo"/> is exclusive and null means no end.</summary>
public sealed record AppleOffer(string ProductId, string Currency, long OfferMicros, DateTimeOffset ValidFrom, DateTimeOffset? ValidTo, long NormalMicros);

/// <summary>
/// Slice 775 part B: the iPhone's three-way check. StoreKit's price is always the one the buyer pays; our server's offer shows as an offer only when it is running now, its price equals StoreKit's price exactly
/// (micro-units against StoreKit's decimal) and the currencies match, and its normal price is higher. Anything else leaves StoreKit's price as it is. Pure: the clock is passed in.
/// </summary>
public static class AppleOffers
{
    /// <summary>The offers of an answer body <c>{"offers":[...]}</c>; null when the body is not that (no answer). A malformed offer is skipped, never the others.</summary>
    public static IReadOnlyList<AppleOffer>? Parse(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            using System.Text.Json.JsonDocument doc = System.Text.Json.JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object || !doc.RootElement.TryGetProperty("offers", out System.Text.Json.JsonElement list) || list.ValueKind != System.Text.Json.JsonValueKind.Array)
            {
                return null;
            }

            return [.. list.EnumerateArray().Select(ReadOffer).OfType<AppleOffer>()];
        }
        catch (System.Text.Json.JsonException)
        {
            // no-fallback: a body that does not parse is no answer; StoreKit's price shows alone
            return null;
        }
    }

    private static AppleOffer? ReadOffer(System.Text.Json.JsonElement item)
    {
        if (item.ValueKind != System.Text.Json.JsonValueKind.Object)
        {
            return null;
        }

        string? id = TextOf(item, "productId");
        string? currency = TextOf(item, "currency");
        DateTimeOffset? from = DateOf(item, "validFrom");
        bool hasEnd = item.TryGetProperty("validTo", out System.Text.Json.JsonElement endElement) && endElement.ValueKind != System.Text.Json.JsonValueKind.Null;
        DateTimeOffset? to = hasEnd ? DateOf(item, "validTo") : null;
        if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(currency) || from is null || (hasEnd && to is null) || MicrosOf(item, "offerMicros") is not { } offer || MicrosOf(item, "normalMicros") is not { } normal)
        {
            return null;
        }

        return new AppleOffer(id, currency, offer, from.Value, to, normal);
    }

    private static string? TextOf(System.Text.Json.JsonElement item, string name) =>
        item.TryGetProperty(name, out System.Text.Json.JsonElement value) && value.ValueKind == System.Text.Json.JsonValueKind.String ? value.GetString() : null;

    private static long? MicrosOf(System.Text.Json.JsonElement item, string name) =>
        item.TryGetProperty(name, out System.Text.Json.JsonElement value) && value.ValueKind == System.Text.Json.JsonValueKind.Number && value.TryGetInt64(out long micros) && micros >= 0 ? micros : null;

    private static DateTimeOffset? DateOf(System.Text.Json.JsonElement item, string name) =>
        TextOf(item, name) is { } text && DateTimeOffset.TryParse(text, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out DateTimeOffset parsed) ? parsed : null;

    /// <summary>True when the offer is running at <paramref name="now"/>: began (inclusive) and not ended (exclusive).</summary>
    public static bool IsRunning(AppleOffer offer, DateTimeOffset now) => offer.ValidFrom <= now && (offer.ValidTo is null || now < offer.ValidTo);

    /// <summary>StoreKit's price with the offer's normal price added when the three-way check passes; the same price when it does not.</summary>
    public static BookPrice Judge(BookPrice storeKit, AppleOffer? offer, DateTimeOffset now)
    {
        bool agrees = offer is not null && IsRunning(offer, now) && offer.NormalMicros > offer.OfferMicros
            && storeKit.Amount is { } paid && paid == BookPrice.FromMicros(offer.OfferMicros)
            && !string.IsNullOrWhiteSpace(storeKit.Currency) && string.Equals(storeKit.Currency, offer.Currency, StringComparison.OrdinalIgnoreCase);
        return agrees ? storeKit with { NormalAmount = BookPrice.FromMicros(offer!.NormalMicros), Normal = null } : storeKit; // part D writes the crossed-out text from NormalAmount and Currency
    }

    /// <summary>Every book's StoreKit price judged against that product's offer; a product with no offer, and every price when there are no offers, stays as StoreKit gave it.</summary>
    public static Dictionary<string, BookPrice> JudgeAll(IReadOnlyDictionary<string, BookPrice> details, IReadOnlyList<AppleOffer>? offers, DateTimeOffset now)
    {
        var judged = new Dictionary<string, BookPrice>(details, StringComparer.Ordinal);
        foreach (AppleOffer offer in offers ?? [])
        {
            if (judged.TryGetValue(offer.ProductId, out BookPrice? price))
            {
                judged[offer.ProductId] = Judge(price, offer, now);
            }
        }

        return judged;
    }

    /// <summary>The storefront's three letters from a StoreKit products answer (<c>"storefront"</c>), upper case; null when missing or not three letters.</summary>
    public static string? StorefrontOf(string? answer)
    {
        try
        {
            using System.Text.Json.JsonDocument doc = System.Text.Json.JsonDocument.Parse(answer ?? string.Empty);
            return doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object && TextOf(doc.RootElement, "storefront") is { Length: 3 } code && code.All(char.IsAsciiLetter) ? code.ToUpperInvariant() : null;
        }
        catch (System.Text.Json.JsonException)
        {
            // no-fallback: an answer that does not parse has no storefront; Judge already calls it a failed read
            return null;
        }
    }

    /// <summary>True when two lists hold the same offers in the same order.</summary>
    public static bool Same(IReadOnlyList<AppleOffer>? a, IReadOnlyList<AppleOffer>? b) => (a ?? []).SequenceEqual(b ?? []);
}

/// <summary>
/// Slice 775 part B4: the offers per store country, asked beside a price read and never waited for. <see cref="Apply"/> judges StoreKit's current prices against what is kept (so an answer that comes after the price or the
/// storefront changed is judged against the current one); <see cref="Ask"/> starts one background ask per country at a time and not again within <see cref="Fresh"/>, and tells <c>changed</c> only when the kept offers differ.
/// A failed or late ask leaves what is kept. The pure part: the fetch and the clock are passed in.
/// </summary>
public sealed class AppleOfferFeed(Func<string, CancellationToken, Task<IReadOnlyList<AppleOffer>?>> fetch, Func<DateTimeOffset> clock, Action changed)
{
    /// <summary>How long an ask (answered or not) is not repeated for the same country.</summary>
    public static readonly TimeSpan Fresh = TimeSpan.FromMinutes(5);

    /// <summary>The request's own bound: a slow server never holds anything, only its own background task.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly object _lock = new();
    private readonly Dictionary<string, IReadOnlyList<AppleOffer>> _kept = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTimeOffset> _askedAt = new(StringComparer.Ordinal);
    private readonly HashSet<string> _asking = new(StringComparer.Ordinal);

    /// <summary>StoreKit's prices with what is kept for <paramref name="storefront"/> applied now; the same prices for an unknown storefront or nothing kept.</summary>
    public Dictionary<string, BookPrice> Apply(IReadOnlyDictionary<string, BookPrice> details, string? storefront)
    {
        IReadOnlyList<AppleOffer>? offers = null;
        if (storefront is not null)
        {
            lock (_lock)
            {
                _kept.TryGetValue(storefront, out offers);
            }
        }

        return AppleOffers.JudgeAll(details, offers, clock());
    }

    /// <summary>Starts the ask for <paramref name="storefront"/> in the background and returns at once; the returned task ends with the ask (tests wait on it), nobody else does.</summary>
    public Task Ask(string? storefront)
    {
        if (storefront is null || !TryBegin(storefront))
        {
            return Task.CompletedTask;
        }

        return Task.Run(() => AskAsync(storefront));
    }

    private bool TryBegin(string storefront)
    {
        lock (_lock)
        {
            if (_asking.Contains(storefront) || (_askedAt.TryGetValue(storefront, out DateTimeOffset at) && clock() - at < Fresh))
            {
                return false;
            }

            _asking.Add(storefront);
            _askedAt[storefront] = clock();
            return true;
        }
    }

    private async Task AskAsync(string storefront)
    {
        IReadOnlyList<AppleOffer>? answer = null;
        try
        {
            using var limit = new CancellationTokenSource(Timeout);
            answer = await fetch(storefront, limit.Token);
        }
        catch (Exception ex) when (ex is OperationCanceledException or HttpRequestException or IOException or TimeoutException)
        {
            // no-fallback: no answer keeps what is kept; StoreKit's price shows alone
        }

        bool differs = false;
        lock (_lock)
        {
            _asking.Remove(storefront);
            if (answer is not null)
            {
                differs = !AppleOffers.Same(_kept.GetValueOrDefault(storefront), answer);
                _kept[storefront] = answer;
            }
        }

        if (differs)
        {
            changed();
        }
    }
}
