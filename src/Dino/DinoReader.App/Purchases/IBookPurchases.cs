using DinoReader.Core;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>How a Buy ended (Slice 346). Nothing changes on <see cref="Cancelled"/> and <see cref="Failed"/>; <see cref="Pending"/> is shown as waiting and re-read on the next open.</summary>
public enum BuyOutcome
{
    Bought,
    Cancelled,
    Pending,
    Failed,

    /// <summary>Slice 647a: the store could not be asked for the book's own product, so no purchase sheet opened; the page says so and offers Try again.</summary>
    StoreUnreachable,

    /// <summary>Slice 647a: the store answered and does not have the book's product; the page says the book cannot be bought right now, with no Try again.</summary>
    NotForSale,

    /// <summary>Slice 754 part D: Google Play said it cannot take payments on this phone, before any sheet opened (<see cref="BuyTimeAsk.Verdict"/>); the page says why, with Try again.</summary>
    PaymentsBlocked,

    /// <summary>Slice 754 part D: Google's sheet was open and the payment was not accepted; the page says to check the card or payment method, with Try again.</summary>
    PaymentNotAccepted,

    /// <summary>Slice 754 part D: the device forbids purchases (iOS Screen Time); the page says where to allow them.</summary>
    PaymentsNotAllowed,

    /// <summary>Slice 754 part D: the store said "bought" and has not listed it yet: the page says the purchase is being finished and offers no Buy. Never a failure.</summary>
    Finishing,
}

/// <summary>
/// Slice 455: what a platform knows about the Buy that just ended, beyond its <see cref="BuyOutcome"/>, for the purchase usage count only. <paramref name="Offer"/> is a <see cref="PurchaseDetail"/> offer
/// (<c>trial</c>, <c>paid</c> or <c>code</c>) when the store says which one applied, else null (the caller then uses what the card promised); <paramref name="AlreadyOwned"/> is true when the store said the account already owns it;
/// <paramref name="Test"/> (Slice 502) is true when the store itself marked the buy as a test one (iOS: StoreKit 2 <c>Transaction.environment</c> is sandbox or xcode); Android cannot know and the Worker is asked instead.
/// <paramref name="StoreCode"/> (Slice 721) is the number of a failed Buy (<see cref="StoreCodes"/>, the store's own code or one of the app's), null when it did not fail;
/// <paramref name="Unanswered"/> (Slice 721) is true when the store's sheet went away and the store never said how the Buy ended, so the caller asks the store what the account owns instead.
/// <paramref name="Late"/> (Slice 721) then completes with the store's own answer if it still comes.
/// <paramref name="SheetOpened"/> (Slice 754 part D) is true when the store's own sheet was open before the Buy ended (Android), so a refusal is about the payment and not about the phone.
/// </summary>
public sealed record BuyNote(string? Offer = null, bool AlreadyOwned = false, bool Test = false, int? StoreCode = null, bool Unanswered = false, Task<BuyAnswer>? Late = null, bool SheetOpened = false)
{
    public static BuyNote None { get; } = new();
}

/// <summary>
/// What the platform store said right now (Slice 346): the store's own formatted price per product, the products the signed-in store account owns, the ones waiting for approval, and a
/// purchase proof per owned product (the token the Worker checks with the store). The prices of the subscription plans are under <see cref="SubscriptionProducts.Monthly"/> and <see cref="SubscriptionProducts.Yearly"/>; while the subscription runs
/// its product is in <c>Owned</c> with its proof, and <c>Subscription</c> is the store's answer about it (null when this read did not ask, so nothing is concluded from silence; a store that knows none answers <see cref="SubscriptionStatus.None"/>). Held in memory only; <see cref="Reachable"/> is false when the store could not be asked; <see cref="PricesFailed"/> is true when it was asked but its price query ended in an error (Slice 358: a non-OK Play response code, a StoreKit request failure or timeout, a Windows Store error), as opposed to answering with no price; <see cref="Restricted"/> is true when the device forbids purchases (iOS Screen Time), which is an answer and not a fault; <see cref="TrialAvailable"/> (Slice 397) is the store's answer about the free trial for this account (Play lists the trial offer only for an eligible account), null when the store cannot say (Windows, whose HasTrialPeriod is not eligibility; iOS when StoreKit 2 gives no eligibility answer; a read that did not ask), which keeps "Try free". <see cref="Failure"/> (Slice 460) is why this read could not ask the store when the platform knows (Windows: no window yet, not associated), carried with the read so overlapping reads never share it; null otherwise. <see cref="StoreCode"/> (Slice 565) is the store's own error number of a failed price query (<see cref="StoreCodes"/>), null when it had none. <see cref="Currency"/> (Slice 647 part B) is the ISO 4217 code of the prices of this read (Play <c>getPriceCurrencyCode</c>, StoreKit 2 <c>priceFormatStyle.currencyCode</c>, Microsoft <c>StorePrice.CurrencyCode</c>), null when the store gave none: such a read's prices are never saved.
/// <see cref="Details"/> (Slice 775 part A) is what the store said beside each shown price, by product id: the amount, the currency and the normal price when it gives one (<see cref="BookPrice"/>); null from a platform that gives none. The text in <see cref="Prices"/> stays the price the buyer pays.
/// </summary>
public sealed record PurchaseSnapshot(
    IReadOnlyDictionary<string, string> Prices,
    IReadOnlySet<string> Owned,
    IReadOnlySet<string> Pending,
    IReadOnlyDictionary<string, string> Proofs,
    bool Reachable,
    bool PricesFailed = false,
    bool Restricted = false,
    SubscriptionStatus? Subscription = null,
    IReadOnlyDictionary<string, DateTimeOffset>? PurchasedAt = null,
    bool Incomplete = false,
    bool? TrialAvailable = null,
    StoreCause? Failure = null,
    int? StoreCode = null,
    bool Retryable = false,
    string? Currency = null,
    IReadOnlySet<string>? TestOwned = null,
    IReadOnlyDictionary<string, BookPrice>? Details = null)
{
    public static PurchaseSnapshot Empty { get; } = new(
        new Dictionary<string, string>(), new HashSet<string>(), new HashSet<string>(), new Dictionary<string, string>(), false);
}

/// <summary>
/// The platform store behind paid books (Slice 346): Google Play Billing on Android, StoreKit on iOS, <c>Windows.Services.Store</c> on Windows. The store is the one owner of the purchase
/// state; an implementation keeps no purchase database. Every method returns instead of throwing for a store that cannot be reached.
/// </summary>
public interface IBookPurchases
{
    /// <summary>The store name the Worker expects in a purchase proof: <c>android</c>, <c>ios</c> or <c>windows</c> (<see cref="DinoReader.Core.PurchaseProofs"/>).</summary>
    string StoreName { get; }

    /// <summary>
    /// Asks the store for the prices of <paramref name="productIds"/> and for everything the account owns. <paramref name="interactive"/> is true when a grown-up opened the store page or pressed a
    /// button. No platform may prompt for a password here: iOS reads Apple's own entitlements silently (StoreKit 2, nothing is kept on the device) and only <see cref="RestoreAsync"/> asks Apple to sync, which may prompt.
    /// </summary>
    Task<PurchaseSnapshot> RefreshAsync(IReadOnlyCollection<string> productIds, bool interactive, CancellationToken cancel);

    /// <summary>
    /// Slice 460 (review 2 #1): a wait a launch read may need before it can ask the store (Windows: the app's window is not there yet). It runs BEFORE the read takes its gate, so a Restore press or the Store tab is never queued behind
    /// it. A platform with nothing to wait for does nothing; it never throws except for Cancel.
    /// </summary>
    Task PrepareAsync(CancellationToken cancel) => Task.CompletedTask;

    /// <summary>Opens the store's own purchase sheet for the product. The caller re-reads with <see cref="RefreshAsync"/> afterwards.</summary>
    Task<BuyOutcome> BuyAsync(string productId, CancellationToken cancel);

    /// <summary>
    /// As above for a subscription plan, saying whether the card promised the free trial. <paramref name="withTrial"/> false must not start one (Android buys the base plan); a store with no such choice ignores it (slice 397 review 4).
    /// </summary>
    Task<BuyOutcome> BuyAsync(string productId, bool withTrial, CancellationToken cancel) => BuyAsync(productId, cancel);

    /// <summary>Slice 455: the note of the last <see cref="BuyAsync(string, bool, CancellationToken)"/> (a Buy runs one at a time); <see cref="BuyNote.None"/> for a store that says nothing more.</summary>
    BuyNote LastBuyNote => BuyNote.None;

    /// <summary>Slice 721: true while the store's own sheet for <paramref name="productId"/> may still be open although the Buy already returned (iOS: the wait ran out before the grown-up finished), so a read must not decide how it ended yet.</summary>
    bool BuyStillOpen(string productId) => false;

    /// <summary>Slice 455: the ids of the subscriptions the last read found were started with an offer code (iOS only: Apple's redeem sheet answers nothing, so the next read is where a redemption shows); empty elsewhere.</summary>
    IReadOnlyList<string> CodeRedemptions => [];

    /// <summary>Brings back what the store account owns (iOS asks Apple to restore; Android and Windows re-read): same answer as <see cref="RefreshAsync"/>.</summary>
    Task<PurchaseSnapshot> RestoreAsync(IReadOnlyCollection<string> productIds, CancellationToken cancel);

    /// <summary>Opens the store's own "redeem a code" screen; false when the platform has none to open.</summary>
    Task<bool> RedeemCodeAsync();

    /// <summary>Slice 384: opens the store's own subscription page (cancel and change plan happen there, never in the app); false when it could not be opened.</summary>
    Task<bool> ManageSubscriptionAsync();
}
