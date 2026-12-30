using DinoReader.Core;

namespace DinoReader;

/// <summary>What one StoreKit products answer means for the price read (Slice 590).</summary>
public enum PriceVerdict
{
    /// <summary>Every asked product came back with a price (or nothing was asked).</summary>
    AllKnown,

    /// <summary>Some products came back, others are unknown to the store (not approved, not for sale in this storefront): their books are prices_missing.</summary>
    SomeUnknown,

    /// <summary>The request succeeded, not one asked product came back and the answer names no invalid id (the wrapper never sends this for a non-empty ask: it lists every missing id). A failed query, retried once, then billing_error with the last prices kept.</summary>
    NoneKnown,

    /// <summary>The request succeeded, not one asked product came back and the wrapper named the asked ids invalid. That is how StoreKit's empty list (store not reached yet, no error) arrives, and also how genuinely unknown ids arrive, so it is retried once; if still empty it stays prices_missing.</summary>
    NonePriced,

    /// <summary>No answer, an error answer or one that cannot be read.</summary>
    Failed,
}

/// <summary>
/// Reads the wrapper's products answer into a verdict (Slice 590). Pure, so it is tested on any OS. Production 2026-11-15..12-06: 86 iOS <c>store:prices_missing</c> rows with every asked product Approved and cleared in 175 territories
/// in App Store Connect; the likely cause (unproven until the trace lines are read) is an empty answer from StoreKit (no error) counted as "books have no price". A zero-priced answer is now retried once; if it is still zero-priced it stays prices_missing when invalid names ids, and is a failed query (billing_error) when it names none. A partial answer is prices_missing without a retry.
/// </summary>
public static class PriceAnswerJudge
{
    public static (PriceVerdict Verdict, Dictionary<string, string> Prices, IReadOnlyList<string> Invalid) Judge(string? answer, int asked)
    {
        if (answer is null)
        {
            return (PriceVerdict.Failed, [], []);
        }

        (Dictionary<string, string> Prices, IReadOnlyList<string> Invalid)? read = StoreKit2Answers.Prices(answer);
        if (read is null)
        {
            return (PriceVerdict.Failed, [], []);
        }

        (Dictionary<string, string> raw, IReadOnlyList<string> named) = read.Value;
        Dictionary<string, string> prices = raw.Where(p => !string.IsNullOrWhiteSpace(p.Value)).ToDictionary(p => p.Key, p => p.Value); // a blank price is not a price
        IReadOnlyList<string> invalid = [.. named, .. raw.Where(p => string.IsNullOrWhiteSpace(p.Value)).Select(p => p.Key)];
        return (Classify(asked, prices.Count, invalid.Count), prices, invalid);
    }

    /// <summary>Slice 647 part B: the ISO 4217 currency code the wrapper put on the first product with one (<c>priceFormatStyle.currencyCode</c>); null for an answer without it (an older wrapper, no product), so those prices are never saved.</summary>
    public static string? CurrencyOf(string? answer)
    {
        if (answer is null)
        {
            return null;
        }

        try
        {
            using System.Text.Json.JsonDocument doc = System.Text.Json.JsonDocument.Parse(answer);
            if (!doc.RootElement.TryGetProperty("products", out System.Text.Json.JsonElement products) || products.ValueKind != System.Text.Json.JsonValueKind.Array)
            {
                return null;
            }

            foreach (System.Text.Json.JsonElement product in products.EnumerateArray())
            {
                if (product.TryGetProperty("currency", out System.Text.Json.JsonElement code) && code.ValueKind == System.Text.Json.JsonValueKind.String && code.GetString() is { Length: 3 } text && IsRealCurrency(text))
                {
                    return text.ToUpperInvariant();
                }
            }
        }
        catch (System.Text.Json.JsonException)
        {
            // no-fallback: an answer that does not parse has no currency; Judge already calls it a failed read
            return null;
        }

        return null;
    }

    /// <summary>
    /// Slice 775 part A: what the wrapper said beside each product's shown price: the plain amount (text with a dot, parsed with the invariant culture) and the product's own currency. Apple's normal price is empty here (part B fills it);
    /// an older wrapper with no <c>amount</c> gives the shown text and the currency only. A blank price, an unreal currency or a product with no id gives nothing for that product; an answer that does not parse gives none.
    /// </summary>
    public static Dictionary<string, BookPrice> DetailsOf(string? answer)
    {
        var details = new Dictionary<string, BookPrice>(StringComparer.Ordinal);
        if (answer is null)
        {
            return details;
        }

        try
        {
            using System.Text.Json.JsonDocument doc = System.Text.Json.JsonDocument.Parse(answer);
            if (!doc.RootElement.TryGetProperty("products", out System.Text.Json.JsonElement products) || products.ValueKind != System.Text.Json.JsonValueKind.Array)
            {
                return details;
            }

            foreach (System.Text.Json.JsonElement product in products.EnumerateArray())
            {
                string? id = TextOf(product, "id");
                string? currency = TextOf(product, "currency") is { Length: 3 } code && IsRealCurrency(code) ? code : null;
                decimal? amount = decimal.TryParse(TextOf(product, "amount"), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out decimal parsed) ? parsed : null;
                if (!string.IsNullOrEmpty(id) && BookPrice.From(TextOf(product, "price"), amount, currency) is { } price)
                {
                    details[id] = price;
                }
            }
        }
        catch (System.Text.Json.JsonException)
        {
            // no-fallback: an answer that does not parse has no details; Judge already calls it a failed read
            return [];
        }

        return details;
    }

    private static string? TextOf(System.Text.Json.JsonElement product, string name) =>
        product.TryGetProperty(name, out System.Text.Json.JsonElement value) && value.ValueKind == System.Text.Json.JsonValueKind.String ? value.GetString() : null;

    // Review 647bcd 8: three ASCII letters, and never ISO's "no currency" code XXX (what a placeholder style could carry on iOS 15): such a code is no currency, so those prices are never saved.
    private static bool IsRealCurrency(string code) => code.All(char.IsAsciiLetter) && !string.Equals(code, "XXX", StringComparison.OrdinalIgnoreCase);

    private static PriceVerdict Classify(int asked, int priced, int invalid)
    {
        if (asked > 0 && priced == 0)
        {
            return invalid == 0 ? PriceVerdict.NoneKnown : PriceVerdict.NonePriced;
        }

        return invalid > 0 || priced < asked ? PriceVerdict.SomeUnknown : PriceVerdict.AllKnown;
    }

    /// <summary>An answer worth asking again on the shared schedule (Slice 647a, <c>PriceReadRetry</c>): the store may simply not have been reached yet (zero priced products, or no usable answer, a timeout included). A partial answer is not retried.</summary>
    public static bool ShouldRetry(PriceVerdict verdict) => verdict is PriceVerdict.NoneKnown or PriceVerdict.NonePriced or PriceVerdict.Failed;

    /// <summary>Whether the read counts as a failed price query (billing_error, red strip, last prices kept).</summary>
    public static bool IsFailedQuery(PriceVerdict verdict) => verdict is PriceVerdict.NoneKnown or PriceVerdict.Failed;
}
