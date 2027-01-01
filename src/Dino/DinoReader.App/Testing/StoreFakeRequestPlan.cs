#if DEBUG || DINO_TEST_BOOKS // Debug app builds and the DinoReader.Tests link (it defines DINO_TEST_BOOKS); never in a Release app
using DinoReader.Core;

namespace DinoReader.Testing;

/// <summary>
/// Slice 648 F1 (W12), the pure part of the Windows <c>store-fake</c> request hook: the text the desktop check writes into <c>store-fake.request</c> is blank-separated <c>key=value</c> pairs, <c>paid=all|&lt;stem&gt;,...</c>
/// (which test books are sold), <c>state=none|trial|active</c> (the pretend subscription), <c>price=&lt;text&gt;</c> (a sold book's price), <c>downloads=ok|stall|retrywait</c> (how the test store answers a book download, Slice 739 part D), <c>books=plain|rich</c> (whether the books are listed with ages, a blurb, an author and themes, <c>TestStore.RichOf</c>, Slice 775 D; rich only with <c>downloads=ok</c>). It is the same pretend store as the Debug <c>fake-purchases</c> and <c>fake-subscription</c> hooks
/// (<c>FakePurchases</c>), set in one request, because a Release test package has no hook dispatcher. Unknown keys and an empty text give the defaults (nothing sold, no subscription).
/// <c>offer=&lt;stem&gt;:&lt;more&gt;,...</c> puts sold books on offer, the same word as <c>fake-purchases</c> (Slice 776 part C).
/// </summary>
internal sealed record StoreFakeRequestPlan(bool PaidAll, IReadOnlyList<string> Paid, string State, string Price, string Downloads, string Books, string Offer)
{
    internal const string OfferKey = PurchasesHookPlan.OfferKey;
    internal const string PaidKey = "paid";
    internal const string StateKey = "state";
    internal const string PriceKey = "price";
    internal const string DownloadsKey = "downloads";
    internal const string DownloadsOk = "ok";
    internal const string DownloadsStall = "stall";
    internal const string DownloadsRetryWait = "retrywait";
    internal const string BooksKey = "books";
    internal const string BooksPlain = "plain";
    internal const string BooksRich = "rich";
    internal const string AllValue = "all";
    internal const string DefaultPrice = "$0.99";
    private const int PeriodDays = 30;

    internal static StoreFakeRequestPlan Parse(string text)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string pair in text.Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            int at = pair.IndexOf('=');
            if (at > 0)
            {
                map[pair[..at]] = pair[(at + 1)..];
            }
        }

        string paid = map.GetValueOrDefault(PaidKey, string.Empty);
        string[] names = paid.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new StoreFakeRequestPlan(
            names.Length == 1 && names[0].Equals(AllValue, StringComparison.OrdinalIgnoreCase),
            names,
            map.GetValueOrDefault(StateKey, "none").ToLowerInvariant(),
            map.GetValueOrDefault(PriceKey, DefaultPrice),
            map.GetValueOrDefault(DownloadsKey, DownloadsOk).ToLowerInvariant(),
            map.GetValueOrDefault(BooksKey, BooksPlain).ToLowerInvariant(),
            map.GetValueOrDefault(OfferKey, string.Empty));
    }

    /// <summary>The books <c>offer=</c> puts on offer; empty for none, null for a word it cannot read.</summary>
    internal IReadOnlyList<(string Book, decimal More)>? Offers() => PurchasesHookPlan.OffersOf(Offer);

    /// <summary>The pretend subscription of <see cref="State"/> (monthly plan), or null for none (the free account).</summary>
    internal SubscriptionStatus? Status(DateTimeOffset now)
    {
        DateTimeOffset ends = now.AddDays(PeriodDays);
        return State switch
        {
            "trial" => new SubscriptionStatus(SubscriptionState.Trial, ends, SubscriptionProducts.Monthly),
            "active" => new SubscriptionStatus(SubscriptionState.Active, ends, SubscriptionProducts.Monthly),
            _ => null,
        };
    }
}
#endif
