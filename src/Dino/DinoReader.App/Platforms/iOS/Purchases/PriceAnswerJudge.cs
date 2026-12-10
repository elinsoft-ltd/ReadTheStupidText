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
    /// <summary>How long to wait before asking once more after an empty or failed answer.</summary>
    public static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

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

    private static PriceVerdict Classify(int asked, int priced, int invalid)
    {
        if (asked > 0 && priced == 0)
        {
            return invalid == 0 ? PriceVerdict.NoneKnown : PriceVerdict.NonePriced;
        }

        return invalid > 0 || priced < asked ? PriceVerdict.SomeUnknown : PriceVerdict.AllKnown;
    }

    /// <summary>An answer worth one more try: the store may simply not have been reached yet (zero priced products, or no usable answer). A timeout is not retried (it already waited the whole time); a permanent error answer is retried too (one extra 2 s before billing_error, accepted). A partial answer is not retried.</summary>
    public static bool ShouldRetry(PriceVerdict verdict, bool timedOut) => !timedOut && verdict is PriceVerdict.NoneKnown or PriceVerdict.NonePriced or PriceVerdict.Failed;

    /// <summary>Whether the read counts as a failed price query (billing_error, red strip, last prices kept).</summary>
    public static bool IsFailedQuery(PriceVerdict verdict) => verdict is PriceVerdict.NoneKnown or PriceVerdict.Failed;
}
