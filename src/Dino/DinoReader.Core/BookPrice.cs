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
