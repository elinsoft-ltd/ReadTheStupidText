namespace DinoReader.Core;

/// <summary>Whether the store sells a book (Slice 346): the listing's <c>access</c>. A list without the field (an older Worker) is all free.</summary>
public enum BookSale
{
    Free,
    Paid,
}

/// <summary>Where a listed book stands for this phone (Slice 346).</summary>
public enum BookState
{
    /// <summary>Not sold: a free book, or the paid-books switch is off.</summary>
    Free,

    /// <summary>Sold, and the store account that is signed in owns a product that unlocks it.</summary>
    Owned,

    /// <summary>Sold, not owned, not on the shelf: it can be bought.</summary>
    Buyable,

    /// <summary>Sold, a purchase is waiting for approval (Android pending purchase, iOS Ask to Buy).</summary>
    Pending,

    /// <summary>Sold, not owned, but already on the shelf from before the sale began: it stays readable, gets no updates.</summary>
    KeptFromBefore,

    /// <summary>Slice 384, widened by Slice 666: sold, not owned, on the shelf and not opened by a running subscription (it was opened by a subscription that ended, or it was on the shelf from before the sale): it is locked (greyed for parents, hidden from the child) and can be bought or subscribed to.</summary>
    LockedByLapse,

    /// <summary>Slice 666: sold, on the shelf, not bought and no subscription running (a book from before the sale, or one downloaded while it was free): locked like <see cref="LockedByLapse"/>, never as "kept from before".</summary>
    LockedUnbought,

    /// <summary>Slice 754 part D: the store said the book (or a plan that includes it) was bought and has not listed it yet: never Buy again, whatever else is known.</summary>
    Finishing,
}

/// <summary>What opened a book on this device, written once when it is downloaded and never downgraded (Slice 384, Decided by Claude).</summary>
public enum BookUnlock
{
    /// <summary>A free book (or the paid-books switch was off): never affected by a subscription.</summary>
    Free,

    /// <summary>Bought: kept for good, whatever the subscription does.</summary>
    Bought,

    /// <summary>Downloaded only because the subscription was running: locked when it ends, until it is renewed or the book is bought.</summary>
    Subscription,

    /// <summary>Already on the device before the sale began (Slice 346). Slice 666 (Decision 177): locked while it is not bought and no subscription runs; a store read that finds it bought makes it <see cref="Bought"/>.</summary>
    FromBefore,
}

/// <summary>Whether a book on the shelf may be opened (Slice 384).</summary>
public enum ShelfAccess
{
    Readable,

    /// <summary>The subscription that opened it has ended: greyed out on the parents' screen, gone from the child's shelf, files kept.</summary>
    LockedByLapse,

    /// <summary>Slice 666 (Decision 177): a sold book on the shelf that was never opened by a subscription and is not bought (from before the sale, or downloaded while it was free) while no subscription runs: locked like <see cref="LockedByLapse"/>, files kept, but its words never say a subscription ended.</summary>
    LockedUnbought,
}

/// <summary>The subscription products the stores carry (Slice 384); every one unlocks every paid book. Mirrors <c>worker/products.ts</c>.</summary>
public static class SubscriptionProducts
{
    /// <summary>Google Play's one subscription, with the two base plans below; also the proof's product for Android.</summary>
    public const string Subscription = "uk.sirous.dinoreader.sub";

    /// <summary>App Store Connect and Microsoft Store: the monthly and the yearly product.</summary>
    public const string Monthly = Subscription + ".monthly";

    public const string Yearly = Subscription + ".yearly";

    /// <summary>The Play base plan ids of <see cref="Subscription"/>.</summary>
    public const string MonthlyBasePlan = "monthly";

    public const string YearlyBasePlan = "yearly";

    /// <summary>The 7-day free trial's offer id on the Play base plans.</summary>
    public const string TrialOffer = "trial";

    public static IReadOnlyList<string> All { get; } = [Subscription, Monthly, Yearly];

    public static bool Is(string productId) => productId is Subscription or Monthly or Yearly;
}

/// <summary>Where a book of an old (schema 1) backup is taken from by a restore (Slice 346).</summary>
public enum LegacyBookSource
{
    /// <summary>Download it from the store (free, or owned).</summary>
    Store,

    /// <summary>Install the book file the backup holds: the store cannot supply it and it is not a sold book the account lacks.</summary>
    File,

    /// <summary>Sold and not owned: list it as a book to get back; the backup's file is never installed.</summary>
    ListOnly,
}

/// <summary>What the store card offers for a book (Slice 346).</summary>
public enum StoreAction
{
    /// <summary>The usual Get button: download it.</summary>
    Get,

    /// <summary>The "Downloaded" mark: it is on the shelf.</summary>
    OnShelf,

    /// <summary>The Buy button with the store's own price.</summary>
    Buy,

    /// <summary>A paid book whose price is not known because the platform store has not answered (offline, no store, a timeout): a calm "connect to buy" note, no button.</summary>
    ConnectToBuy,

    /// <summary>Slice 358: a paid book with no price although the platform store did answer. With <see cref="StoreCardPlan.PlusOnly"/> it is Plus only (Slice 775 part D: the page shows Preview and the Dino Plus card, no single price and no strip); without it the price read is not over or the store takes no payments, and the page shows its own loading or failure line. No button either way.</summary>
    NotForSaleNow,

    /// <summary>The purchase is waiting; shown as waiting, re-read on the next open.</summary>
    Waiting,

    /// <summary>Slice 647: a paid book with no price while the store's price read is being asked again on its quiet schedule: a calm "checking prices" line with a spinner, never the red note and never the failure message.</summary>
    PricesLoading,

    /// <summary>Slice 754 part D: just bought and not listed by the store yet: a calm "your purchase is being finished" line, no button.</summary>
    Finishing,
}

/// <summary>How the latest read of the platform store went (Slice 358); the one input that decides between the "connect to the internet" strip and the "can't be bought right now" strip.</summary>
public enum StoreAnswer
{
    /// <summary>The store could not be reached (offline, no store, a timeout): the sand "connect to the internet" strip.</summary>
    NotReached,

    /// <summary>The store was reached but its price query ended in an error: the red strip, and a billing_error event.</summary>
    PriceQueryFailed,

    /// <summary>The device forbids purchases (iOS Screen Time): the red strip, no event.</summary>
    Restricted,

    /// <summary>The store answered the price query; a book with no price is not for sale now (red strip, prices_missing event).</summary>
    Answered,

    /// <summary>Slice 647: the price read has not given a price yet and the retry schedule (2, 5, 15 s) is still running: a book with no price waits, with no note and no event.</summary>
    PricesLoading,

    /// <summary>Slice 754 part D: Google Play said it cannot take payments on this phone (code 3 on connecting or on a price read; <see cref="PaymentsBlock"/>): no price and no Buy, and the page says why.</summary>
    PaymentsBlocked,
}

/// <summary>
/// Slice 754 part D: the one rule for "the store cannot take payments here". Play's BILLING_UNAVAILABLE on connecting or on a price read sets it, a good price read clears it, and nothing else touches it: being offline, a time-out or any other
/// code says nothing about payments. The same code after Google's sheet was open means something else (<c>BuyTimeAsk.Verdict</c>).
/// </summary>
public static class PaymentsBlock
{
    /// <summary>Play's BILLING_UNAVAILABLE: an unsupported country, a Play account that may not buy, or an old Play Store.</summary>
    public const int PlayBillingUnavailable = 3;

    /// <summary>True when <paramref name="code"/> is that answer of Google Play. Only Play numbers it so: StoreKit's and the Microsoft Store's 3 are other things.</summary>
    public static bool IsRefusal(string? store, int? code) => store == PurchaseProofs.AndroidStore && code == PlayBillingUnavailable;

    /// <summary>Whether payments are blocked after a price read. <paramref name="answered"/> is <see cref="BookAccess.PricesAnswered"/>; <paramref name="code"/> is the failed read's own code.</summary>
    public static bool After(bool before, string? store, bool hasInternet, bool answered, int? code)
    {
        if (!hasInternet)
        {
            return before;
        }

        return answered ? false : before || IsRefusal(store, code);
    }
}

/// <summary>Slice 647 part C: what the whole store page says about prices, from the plans of its rows.</summary>
public enum PriceNotice
{
    /// <summary>Nothing page-wide: prices are shown, or the books are free, or the store was not reached (the calm offline look), or one book has its own note.</summary>
    None,

    /// <summary>No paid book has a price yet and the retries run: the rows wait.</summary>
    Loading,

    /// <summary>The store was asked, the retries ended (or BILLING_UNAVAILABLE needs none) and no paid book has a live or saved price: "Prices couldn't load. Check your internet and try again." with Try again.</summary>
    Failed,

    /// <summary>Slice 754 part D: Google Play cannot take payments on this phone: the page says so with the likely reasons and Try again, never "check your internet".</summary>
    PaymentsBlocked,

    /// <summary>Slice 754 part D: the device forbids purchases (iOS Screen Time): the page says where to allow them, with Try again.</summary>
    PaymentsNotAllowed,
}

/// <summary>A listed book's state and the card it gets; <see cref="Price"/> is the store's own localised string, only for <see cref="StoreAction.Buy"/>.</summary>
public sealed record StoreCardPlan(BookState State, StoreAction Action, string? Price, bool PlusOnly = false, BookPrice? Detail = null);

/// <summary>
/// The pure rules for selling books (Slice 346, Decision 4): which listed books are sold, what the store page shows for one, and when a book on the shelf may be updated or
/// asked for with a purchase proof. Nothing is sold while the remote switch <c>paidBooks.enabled</c> is off, so every book is then <see cref="BookState.Free"/>. The store
/// owns the purchase state: <c>owned</c> and <c>pending</c> are product ids read from the platform store in memory, never kept.
/// </summary>
public static class BookAccess
{
    /// <summary>True when the book is sold right now: the switch is on and the listing says paid.</summary>
    public static bool IsSold(bool paidBooksOn, StoreItem item) => paidBooksOn && item.Sale == BookSale.Paid;

    /// <summary>The owned product that unlocks the book (the proof to send), or null when none does.</summary>
    public static string? OwnedProduct(StoreItem item, IReadOnlySet<string> owned) =>
        item.Products.FirstOrDefault(owned.Contains);

    /// <summary>Slice 384: the book's own (or a bundle's) product the account bought, not the subscription; null when the book is only open through the subscription.</summary>
    public static string? BoughtProduct(StoreItem item, IReadOnlySet<string> owned) =>
        item.Products.FirstOrDefault(p => !SubscriptionProducts.Is(p) && owned.Contains(p));

    /// <summary>What opens a book at the moment it is downloaded (Slice 384): free when it is not sold, bought when a product of its own is owned, else the subscription; "from before" for a sold book that is neither (it was already on the device).</summary>
    public static BookUnlock UnlockAtDownload(bool paidBooksOn, StoreItem item, IReadOnlySet<string> owned)
    {
        if (!IsSold(paidBooksOn, item))
        {
            return BookUnlock.Free;
        }

        if (BoughtProduct(item, owned) is not null)
        {
            return BookUnlock.Bought;
        }

        return OwnedProduct(item, owned) is not null ? BookUnlock.Subscription : BookUnlock.FromBefore;
    }

    /// <summary>The record to keep for a book after a store read: a book the account has now bought becomes bought, whatever opened it before (a subscription, "from before", a free download; Slice 666); nothing is ever downgraded.</summary>
    public static BookUnlock? UpgradeUnlock(BookUnlock? recorded, bool boughtNow) =>
        recorded is BookUnlock.Subscription or BookUnlock.FromBefore or BookUnlock.Free && boughtNow ? BookUnlock.Bought : recorded;

    /// <summary>Slice 666/667: a books read the device can trust to say "not owned": the store was reached, nothing was left out and the device had internet (a cold offline Play answer can be reachable, complete and empty, and must neither lock, stamp nor replace the kept set).</summary>
    /// <remarks>Slice 754: the plans must have answered too (<paramref name="plansAnswered"/>): a plan opens every sold book, so a read that heard nothing about it cannot say what is locked.</remarks>
    public static bool IsCompleteRead(bool reachable, bool incomplete, bool hasInternet, bool plansAnswered) => reachable && !incomplete && hasInternet && plansAnswered;

    /// <summary>Slice 754: whether a read failed to say what the account owns although the store did answer something: the plans are missing beside the bought books (<paramref name="reachable"/>), or the bought books are missing beside the prices.</summary>
    public static bool OwnershipFailed(bool reachable, bool plansAnswered, bool pricesAnswered) => reachable ? !plansAnswered : pricesAnswered;

    /// <summary>Slice 754: whether a Restore got its answer: both halves (books and plans) answered, or whatever did answer already brought something back.</summary>
    public static bool RestoreAnswered(bool booksAnswered, bool plansAnswered, bool foundAny) => foundAny || (booksAnswered && plansAnswered);

    /// <summary>
    /// Whether a book on the shelf may be opened (Slice 666, Decision 177, replacing Slice 384's Decisions 4 and 5). While the paid-books switch is on, a book the listing sells (<paramref name="sold"/>) opens only
    /// when it is bought (a <see cref="BookUnlock.Bought"/> record, or its own product owned now: <paramref name="boughtNow"/>) or the subscription runs. Everything else is readable: a book that is not sold (free, or
    /// no listing, so an imported or own book), and every book while the switch is off or unknown. A sold book opened by a subscription that has ended is <see cref="ShelfAccess.LockedByLapse"/>; one from before, a free download
    /// or one with no record is <see cref="ShelfAccess.LockedUnbought"/>, except that a book with no record stays readable until a store read has completed once on the device (<paramref name="readCompleted"/>), so a family
    /// that updates and starts offline is not locked by a read that never ran.
    /// </summary>
    public static ShelfAccess ShelfAccessOf(bool paidBooksOn, bool sold, BookUnlock? recorded, bool boughtNow, bool subscriptionGrants, bool readCompleted, bool kept = false)
    {
        if (!paidBooksOn || !sold || boughtNow || subscriptionGrants || recorded == BookUnlock.Bought || kept) // Slice 773: a kept free book (KeptFreeBooks) is owned by the phone's own record
        {
            return ShelfAccess.Readable;
        }

        return recorded switch
        {
            BookUnlock.Subscription => ShelfAccess.LockedByLapse,
            null or BookUnlock.FromBefore or BookUnlock.Free => readCompleted ? ShelfAccess.LockedUnbought : ShelfAccess.Readable, // no completed read yet: a buyer from an older build may still hold a FromBefore/Free record, so it stays open until that read stamps Bought
            _ => ShelfAccess.LockedUnbought,
        };
    }

    /// <summary>Slice 398 (mock SB6), Slice 666: how many of the shelf's books are locked (for either reason); the Books tab's "why" banner says it once for all of them and shows only when this is above zero.</summary>
    public static int LockedCount(IEnumerable<ShelfAccess> shelf) => shelf.Count(access => access != ShelfAccess.Readable);

    /// <summary>Whether a request for the book's files must carry a purchase proof.</summary>
    public static bool NeedsProof(bool paidBooksOn, StoreItem item) => IsSold(paidBooksOn, item);

    /// <summary>The state of a listed book. A book on the shelf is never taken away: sold, not owned and on the shelf is <see cref="BookState.KeptFromBefore"/>.</summary>
    /// <remarks>Slice 754 part D: <paramref name="finishing"/> (<see cref="IsFinishing"/>) wins over everything but owned and a shelf book that still opens.</remarks>
    public static BookState StateOf(bool paidBooksOn, StoreItem item, bool onShelf, IReadOnlySet<string> owned, IReadOnlySet<string> pending, bool lapsed = false, bool finishing = false)
    {
        if (!IsSold(paidBooksOn, item))
        {
            return BookState.Free;
        }

        if (OwnedProduct(item, owned) is not null)
        {
            return BookState.Owned;
        }

        if (finishing && (!onShelf || lapsed))
        {
            return BookState.Finishing;
        }

        if (onShelf)
        {
            return lapsed ? BookState.LockedByLapse : BookState.KeptFromBefore; // Slice 384, 666: a locked shelf book (lapsed subscription, or sold and unbought) offers Buy and Subscribe, never "Downloaded"; KeptFromBefore is only a sold book still readable before the first store read
        }

        return item.Products.Any(p => !SubscriptionProducts.Is(p) && pending.Contains(p)) ? BookState.Pending : BookState.Buyable; // a pending subscription never makes a book "waiting": the parent can still buy it
    }

    /// <summary>What the store card shows for the book; <paramref name="price"/> is the store's formatted price for the book's product, or null when not known; <paramref name="answer"/> is how the latest store read went (Slice 358): only a store that was not reached makes a missing price "connect to buy", every other way of having no price is "not for sale now".</summary>
    public static StoreCardPlan Plan(bool paidBooksOn, StoreItem item, bool onShelf, IReadOnlySet<string> owned, IReadOnlySet<string> pending, string? price, StoreAnswer answer = StoreAnswer.NotReached, bool lapsed = false, bool finishing = false, BookPrice? detail = null, bool priceRead = true)
    {
        BookState state = StateOf(paidBooksOn, item, onShelf, owned, pending, lapsed, finishing);
        StoreAction action = state switch
        {
            BookState.Free or BookState.Owned => onShelf ? StoreAction.OnShelf : StoreAction.Get,
            BookState.KeptFromBefore => StoreAction.OnShelf,
            BookState.Pending => StoreAction.Waiting,
            BookState.Finishing => StoreAction.Finishing,
            _ => BuyableAction(price, answer),
        };
        if (action == StoreAction.NotForSaleNow && answer == StoreAnswer.Answered && !priceRead)
        {
            action = StoreAction.PricesLoading; // Slice 775 part D (review 1 #1): answered, but this session's price read has not ended: the book's own "Checking prices..." strip says so, never Plus only and never a bare page
        }

        return new StoreCardPlan(state, action, action == StoreAction.Buy ? price : null, IsPlusOnly(state, action, answer, priceRead), action == StoreAction.Buy && detail?.Shown == price ? detail : null);
    }

    /// <summary>
    /// Slice 775 part A: the state <b>Plus only</b>: a paid book the store was asked about in full (<see cref="StoreAnswer.Answered"/>) and has no product for, and only once a price read of this session really ended (<c>priceRead</c>: at a cold start the answer says Answered before the first read has ended). Prices still loading, a failed or partly failed read, a store that was not reached,
    /// purchases forbidden and payments blocked are never Plus only (the answer says so); a book that is owned, waiting, finishing or on the shelf is not buyable and so never Plus only. Its action stays
    /// <see cref="StoreAction.NotForSaleNow"/> (no price, no Buy); part D draws it as Plus only (<see cref="BookMain.PlusOnly"/>).
    /// </summary>
    public static bool IsPlusOnly(BookState state, StoreAction action, StoreAnswer answer, bool priceRead = true) =>
        priceRead && state == BookState.Buyable && action == StoreAction.NotForSaleNow && answer == StoreAnswer.Answered;

    /// <summary>Slice 775 part A: whether two kept price-detail sets are the same by value (offer, full price, currency and amount of every product), so a change of the details alone redraws a card.</summary>
    public static bool SameDetails(IReadOnlyDictionary<string, BookPrice> left, IReadOnlyDictionary<string, BookPrice> right) =>
        left.Count == right.Count && left.All(pair => right.TryGetValue(pair.Key, out BookPrice? other) && pair.Value == other);

    /// <summary>
    /// Slice 775 part A: the product the Buy button buys for a book: its first product that is not a subscription plan. <c>StorePage.BuyAsync</c> picks it the same way (<c>row.Item.Products.FirstOrDefault(p => !SubscriptionProducts.Is(p))</c>);
    /// the price shown is the price of this very product, so the price and the charge always belong to one product.
    /// </summary>
    public static string? BuyProductOf(StoreItem item) => item.Products.FirstOrDefault(product => !SubscriptionProducts.Is(product));

    /// <summary>Slice 793: a paid book the store list gives no product of its own (<see cref="BuyProductOf"/>): only Dino Plus has it, so it never has a price and never a Buy.</summary>
    public static bool OnlyInPlus(StoreItem item) => item.Sale == BookSale.Paid && BuyProductOf(item) is null;

    /// <summary>Slice 793: the paid books that have a product of their own, the only ones a price can be missing for: a book that is <see cref="OnlyInPlus"/> is never waited for, asked again or counted as unpriced.</summary>
    public static StoreItem[] SoldAlone(IEnumerable<StoreItem> items) => [.. items.Where(item => item.Sale == BookSale.Paid && !OnlyInPlus(item))];

    /// <summary>
    /// Slice 793: the book the counts of a Dino Plus opening, and of a plan bought from it, name: the open book page's, when the Plus page was opened from it or from the end of its preview; null from every other place.
    /// The Worker accepts a book for exactly these two places (<c>PLUS_OPENED_FROM_BOOK</c> in <c>worker/events/dino.ts</c>).
    /// </summary>
    public static string? PlanBookOf(string openedFrom, string? pageBookId) => openedFrom is StoreUsage.FromBookPage or StoreUsage.FromPreviewEnd ? pageBookId : null;

    /// <summary>Slice 775 part A: what the store said about the book's own product (<see cref="BuyProductOf"/>), or null: never another book's product or a group's.</summary>
    public static BookPrice? DetailOf(StoreItem item, IReadOnlyDictionary<string, BookPrice>? details) =>
        BuyProductOf(item) is { } product && details is not null && details.TryGetValue(product, out BookPrice? detail) ? detail : null;

    /// <summary>Slice 754 part D: whether the store said this book, or a plan that includes it, was bought and has not listed it yet (<see cref="OwnershipLedger.Finishing"/>).</summary>
    public static bool IsFinishing(StoreItem item, IReadOnlySet<string> finishing) =>
        item.Products.Any(p => !SubscriptionProducts.Is(p) && finishing.Contains(p)) || (finishing.Any(SubscriptionProducts.Is) && item.Products.Any(SubscriptionProducts.Is));

    // A device or a store that takes no payments never shows Buy, whatever price an older read left; otherwise a price means Buy, and no price depends on whether the store was reached.
    private static StoreAction BuyableAction(string? price, StoreAnswer answer)
    {
        if (answer is StoreAnswer.Restricted or StoreAnswer.PaymentsBlocked)
        {
            return StoreAction.NotForSaleNow;
        }

        if (HasPrice(price))
        {
            return StoreAction.Buy;
        }

        return answer switch
        {
            StoreAnswer.NotReached => StoreAction.ConnectToBuy,
            StoreAnswer.PricesLoading => StoreAction.PricesLoading,
            _ => StoreAction.NotForSaleNow,
        };
    }

    /// <summary>
    /// Slice 647 part C: the one page-wide price message, from the plans of the rows. A paid book that needs a price is one whose action is Buy, PricesLoading or NotForSaleNow (a store that was not reached is the calm offline look, no message).
    /// Any Buy means prices are there: no page message (a book the store answered without a price keeps its own red note, because "check your internet" would be untrue for it). With no Buy, a waiting row means Loading;
    /// otherwise the rows the store answered without a price mean Failed, and the page shows the message once with Try again instead of a red note on every book.
    /// </summary>
    /// <remarks>Slice 754 part D: a store or a device that takes no payments has its own message, never the one about the internet.</remarks>
    public static PriceNotice NoticeOf(IEnumerable<StoreCardPlan> plans, StoreAnswer answer)
    {
        bool anyLoading = false;
        bool anyFailed = false;
        foreach (StoreCardPlan plan in plans)
        {
            switch (plan.Action)
            {
                case StoreAction.Buy:
                    return PriceNotice.None;
                case StoreAction.PricesLoading:
                    anyLoading = true;
                    break;
                case StoreAction.NotForSaleNow when plan.PlusOnly:
                    break; // Slice 775 part D: a book only Dino Plus has is an answer, not a failure: no page message for it
                case StoreAction.NotForSaleNow when answer == StoreAnswer.Answered:
                    anyLoading = true; // answered in full, but this session's price read has not ended: still loading, never a failure
                    break;
                case StoreAction.NotForSaleNow:
                    anyFailed = true;
                    break;
            }
        }

        return anyLoading ? PriceNotice.Loading : anyFailed ? FailedNotice(answer) : PriceNotice.None;
    }

    /// <summary>Slice 754 part D: which message says that no price can show, from the store's answer alone (the Dino Plus page has no rows to plan).</summary>
    public static PriceNotice FailedNotice(StoreAnswer answer) => answer switch
    {
        StoreAnswer.PaymentsBlocked => PriceNotice.PaymentsBlocked,
        StoreAnswer.Restricted => PriceNotice.PaymentsNotAllowed,
        _ => PriceNotice.Failed,
    };

    /// <summary>The one definition of "has a price" (Slice 358): a blank or whitespace-only price is no price.</summary>
    public static bool HasPrice(string? price) => !string.IsNullOrWhiteSpace(price);

    /// <summary>Slice 775 part A: the price the card shows for a book is the store's price of the book's own product, the one Buy buys (<see cref="BuyProductOf"/>); a price group's product, a bundle's or another book's is never shown for it. Null when that product has no (non-blank) price.</summary>
    public static string? PriceOf(StoreItem item, IReadOnlyDictionary<string, string> prices) =>
        BuyProductOf(item) is { } product && HasPrice(prices.GetValueOrDefault(product)) ? prices[product] : null;

    /// <summary>
    /// Slice 775 part A: the products a price read asks the store about: the own product of every paid book (what Buy buys), with the subscription plans that unlock it, so every book is priced by its own product
    /// (the price group of Slice 647a is no longer asked: it showed one book's price on another). Ownership is read separately and does not depend on this list.
    /// </summary>
    public static string[] PriceProductsOf(IEnumerable<StoreItem> items) =>
        [.. items.Where(item => item.Sale == BookSale.Paid).SelectMany(AskedFor).Distinct()];

    private static IEnumerable<string> AskedFor(StoreItem item) =>
        item.Products.Where(SubscriptionProducts.Is).Concat(BuyProductOf(item) is { } own ? [own] : []);

    /// <summary>
    /// Slice 754, changed by Slice 775 part A: the products to ask once more when the first answer left a book without a price. Every book's own product is asked in the first call now (<see cref="PriceProductsOf"/>),
    /// and a bundle's price is never shown for a book, so there is nothing more to ask: always empty. Kept so <see cref="PriceAsk.CompleteAsync"/> and its callers stay as they were.
    /// </summary>
    public static string[] OwnProductsToAsk(IReadOnlyCollection<StoreItem> items, IReadOnlyDictionary<string, string> prices) => [];

    /// <summary>Slice 754: the shown prices without a saved price of a group's product when the store itself priced the group's books one by one: each card then shows its own live price, never yesterday's price of another book.</summary>
    public static IReadOnlyDictionary<string, string> PreferOwnPrices(IReadOnlyDictionary<string, string> shown, IReadOnlyDictionary<string, string> live, IEnumerable<StoreItem> items)
    {
        HashSet<string> replaced = [.. items
            .Where(item => item.Sale == BookSale.Paid && item.PriceProductId is { } group && !HasPrice(live.GetValueOrDefault(group)) && PriceOf(item, live) is not null)
            .Select(item => item.PriceProductId!)];
        return replaced.Count == 0 ? shown : shown.Where(p => !replaced.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value);
    }

    /// <summary>Slice 754: whether a read's prices are the store's answer: it answered in full, or only what the account owns could not be read (<paramref name="reachable"/> false) and prices did come.</summary>
    public static bool PricesAnswered(bool reachable, bool pricesFailed, IReadOnlyDictionary<string, string> prices) =>
        !pricesFailed && (reachable || prices.Values.Any(HasPrice));

    /// <summary>Slice 754: the products after a new read. The store answers for the bought books and for the plans on their own: the half that answered replaces what was known, the silent half keeps it, so silence never takes away a running plan or a bought book.</summary>
    public static IReadOnlySet<string> MergeAnswered(IReadOnlySet<string> before, IReadOnlySet<string> read, bool booksAnswered, bool plansAnswered) =>
        booksAnswered && plansAnswered ? read : new HashSet<string>(read.Concat(before.Where(product => !Answered(product, booksAnswered, plansAnswered))));

    /// <summary>As <see cref="MergeAnswered(IReadOnlySet{string}, IReadOnlySet{string}, bool, bool)"/>, for what is kept per product (the proofs, the times).</summary>
    public static IReadOnlyDictionary<string, T> MergeAnswered<T>(IReadOnlyDictionary<string, T> before, IReadOnlyDictionary<string, T> read, bool booksAnswered, bool plansAnswered) =>
        booksAnswered && plansAnswered
            ? read
            : read.Concat(before.Where(p => !Answered(p.Key, booksAnswered, plansAnswered) && !read.ContainsKey(p.Key))).ToDictionary(p => p.Key, p => p.Value);

    private static bool Answered(string product, bool booksAnswered, bool plansAnswered) => SubscriptionProducts.Is(product) ? plansAnswered : booksAnswered;

    /// <summary>Whether a book already on the shelf may be updated from the store: not sold, or owned. A kept old copy gets no updates (and no request that would be refused).</summary>
    public static bool MayUpdate(bool paidBooksOn, StoreItem item, IReadOnlySet<string> owned, bool kept = false) =>
        kept || !IsSold(paidBooksOn, item) || OwnedProduct(item, owned) is not null; // Slice 773: a kept free book updates too

    /// <summary>The store's order (Slice 461): the books that are not sold first, then the sold ones, each group in the order it came in (the listing's tagged-first order is kept inside both). Never drops or adds a row.</summary>
    public static IReadOnlyList<T> FreeFirst<T>(bool paidBooksOn, IEnumerable<T> rows, Func<T, StoreItem> itemOf)
    {
        List<T> all = [.. rows];
        return [.. all.Where(row => !IsSold(paidBooksOn, itemOf(row))), .. all.Where(row => IsSold(paidBooksOn, itemOf(row)))];
    }

    /// <summary>The book the shelf offers to play first after the intro (Slice 461): the first one in shelf order that can be read now (a book a lapsed subscription locked is skipped), or null on an empty shelf.</summary>
    public static T? FirstPlayable<T>(IEnumerable<T> shelf, Func<T, bool> readable)
        where T : class =>
        shelf.FirstOrDefault(readable);

    /// <summary>
    /// Whether the sale rules should assume books are sold: while no remote config has been read at all (a fresh install, offline) the switch is unknown, and the first-run picker and a restore
    /// then offer or fetch only books whose listing says free rather than guess "off" and ask for paid ones.
    /// </summary>
    public static bool AssumeSold(bool configKnown, bool paidBooksOn) => !configKnown || paidBooksOn;

    /// <summary>How a restore treats a schema 1 backup's book files: the store first only when the switch is known to be on; off or unknown is origin/main's behaviour, the files are imported.</summary>
    public static LegacyBookFiles LegacyFilesMode(bool configKnown, bool paidBooksOn) => configKnown && paidBooksOn ? LegacyBookFiles.StoreFirst : LegacyBookFiles.Restore;

    /// <summary>
    /// Where a book that a schema 1 backup holds comes from when the paid-books switch is on or unknown (Slice 346). A sold book the account does not own is only listed (its file is never installed);
    /// otherwise the store supplies it when it can, else the backup's own file does. <paramref name="access"/> comes from <see cref="LegacyAccess"/> (a book the
    /// listing does not name counts as free, so its file restores it). The restore asks once with <paramref name="storeCanSupply"/> true and again with false after a failed download.
    /// </summary>
    public static LegacyBookSource LegacyBookChoice(BookSale access, bool owned, bool storeCanSupply)
    {
        if (access == BookSale.Paid && !owned)
        {
            return LegacyBookSource.ListOnly;
        }

        return storeCanSupply ? LegacyBookSource.Store : LegacyBookSource.File;
    }

    /// <summary>
    /// What a restore treats a backed-up book as (check7 #6, decided in review): a book the listing names is sold or free as the listing says; a book it does not name (delisted, or the listing could not be
    /// read) counts as free, so the backup's own files restore it and a family never loses a book it holds (the same as with the switch off). A sold book the account does not own is a listed one, and is only listed.
    /// </summary>
    public static BookSale LegacyAccess(bool listed, bool soldPerListing) => listed && soldPerListing ? BookSale.Paid : BookSale.Free;

    /// <summary>How the latest store read counts as an answer (Slice 358), by one rule on every platform: a device with no internet has not reached the store; with internet a failed price query is a failure, then a restricted device, else answered.</summary>
    /// <remarks>Slice 754 part D: while payments are <paramref name="blocked"/> (<see cref="PaymentsBlock"/>) that is the answer, except offline and while the store is being asked again.</remarks>
    public static StoreAnswer AnswerOf(bool hasInternet, bool pricesFailed, bool restricted, bool retrying = false, bool blocked = false) =>
        !hasInternet ? StoreAnswer.NotReached : blocked ? (retrying ? StoreAnswer.PricesLoading : StoreAnswer.PaymentsBlocked) : pricesFailed ? (retrying ? StoreAnswer.PricesLoading : StoreAnswer.PriceQueryFailed) : restricted ? StoreAnswer.Restricted : (retrying ? StoreAnswer.PricesLoading : StoreAnswer.Answered); // Slice 647: while the retries run, a price still missing is "loading", not a failure

    /// <summary>The ids of the sold books none of whose products has a (non-blank) price in a reachable store's answer (Slice 358); each one's card says "can't be bought right now". A book with one priced product (its own or a bundle) is not listed, since its card shows Buy.</summary>
    public static string[] UnpricedBooks(IEnumerable<StoreItem> items, IReadOnlyDictionary<string, string> prices) =>
        [.. SoldAlone(items).Where(item => PriceOf(item, prices) is null).Select(item => item.Id)];

    /// <summary>The prices to show after a store read: the last known ones, overlaid with what the store just answered, so a failed or timed-out price query never blanks a card.</summary>
    public static IReadOnlyDictionary<string, string> KeepPrices(IReadOnlyDictionary<string, string> previous, IReadOnlyDictionary<string, string> fresh)
    {
        var merged = previous.Where(p => HasPrice(p.Value)).ToDictionary(p => p.Key, p => p.Value); // a blank price is no price: it neither is kept nor replaces a real one
        foreach ((string product, string price) in fresh.Where(p => HasPrice(p.Value)))
        {
            merged[product] = price;
        }

        return merged;
    }

    /// <summary>
    /// Slice 775 part A: the kept price details after a read, by the same rule as <see cref="KeepPrices"/>: a product this read priced takes this read's details (or none, when the store gave none beside it, so an old offer never
    /// outlives its price); a product the read did not price keeps what it had.
    /// </summary>
    public static IReadOnlyDictionary<string, BookPrice> KeepDetails(IReadOnlyDictionary<string, BookPrice> previous, IReadOnlyDictionary<string, string> prices, IReadOnlyDictionary<string, BookPrice>? fresh)
    {
        var merged = new Dictionary<string, BookPrice>(previous, StringComparer.Ordinal);
        foreach (string product in prices.Where(p => HasPrice(p.Value)).Select(p => p.Key))
        {
            if (fresh is not null && fresh.TryGetValue(product, out BookPrice? detail) && detail.Shown == prices[product])
            {
                merged[product] = detail;
            }
            else
            {
                merged.Remove(product);
            }
        }

        return merged;
    }

    /// <summary>The header value for a request about a sold book: <c>&lt;store&gt;:&lt;productId&gt;:&lt;token&gt;</c>, or null when the book is not sold or no proof is held.</summary>
    public static string? ProofHeader(bool paidBooksOn, StoreItem item, IReadOnlyDictionary<string, string> proofs, string store)
    {
        if (!NeedsProof(paidBooksOn, item))
        {
            return null;
        }

        string? product = item.Products.FirstOrDefault(proofs.ContainsKey);
        return product is null ? null : $"{store}:{PurchaseProofs.ProductPart(store, product)}:{proofs[product]}";
    }
}

/// <summary>
/// Slice 754: what the store said about prices. <paramref name="Failed"/> with its <paramref name="Code"/> is a refusal or an error (Play's 3: the store cannot take payments); not failed with a product absent from
/// <paramref name="Prices"/> is a missing price. <paramref name="TrialAvailable"/> is the store's answer about the free trial, null when it gave none.
/// </summary>
public sealed record PriceAnswer(IReadOnlyDictionary<string, string> Prices, bool Failed = false, int? Code = null, string? Currency = null, bool? TrialAvailable = null, IReadOnlyDictionary<string, BookPrice>? Details = null);

/// <summary>
/// Slice 754: the products of one price read (<see cref="BookAccess.PriceProductsOf"/>), which also knows what to ask next when the group's product has no price, and who wants the prices before what the account owns has been read.
/// A platform that only sees the ids treats it as the plain list it is; the caller then completes the answer itself. What to ask next is decided from this read's answer alone, so a price that changed during the session is asked again.
/// </summary>
public sealed class PriceAsk(IReadOnlyCollection<StoreItem> items, Action<PriceAnswer>? early = null) : IReadOnlyCollection<string>
{
    private readonly string[] _products = BookAccess.PriceProductsOf(items);

    public int Count => _products.Length;

    /// <summary>True once the books' own products were asked in this read: they are asked once.</summary>
    public bool OwnAsked { get; private set; }

    /// <summary>The answer with the books' own prices when the store answered without the group's: <paramref name="query"/> is then asked once more. A failed answer is returned as it is (the retry schedule asks again); a failed second ask keeps the prices of the first and carries its own code.</summary>
    public async Task<PriceAnswer> CompleteAsync(PriceAnswer first, Func<IReadOnlyCollection<string>, Task<PriceAnswer>> query)
    {
        string[] own = OwnAsked || first.Failed ? [] : BookAccess.OwnProductsToAsk(items, first.Prices);
        if (own.Length == 0)
        {
            return first;
        }

        OwnAsked = true;
        PriceAnswer second = await query(own);
        return first with { Prices = BookAccess.KeepPrices(first.Prices, second.Prices), Failed = second.Failed, Code = second.Code, Currency = first.Currency ?? second.Currency };
    }

    /// <summary>Hands the prices over when <paramref name="ownership"/> has not ended within <paramref name="grace"/>. A quick answer (the normal case) tells nothing early, so a book the account owns never flashes a Buy button.</summary>
    public async Task TellUnlessQuickAsync(PriceAnswer answer, Task ownership, TimeSpan grace)
    {
        if (early is null || !BookAccess.PricesAnswered(reachable: false, answer.Failed, answer.Prices))
        {
            return;
        }

        if (await Task.WhenAny(ownership, Task.Delay(grace)) != ownership)
        {
            early(answer);
        }
    }

    public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)_products).GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _products.GetEnumerator();
}

/// <summary>Slice 754: a price group whose own product the store no longer has, although its books were priced one by one: every card has a price, so nothing else says it. Told once per session.</summary>
public sealed class MissingGroupReport
{
    /// <summary>The names of those groups (<see cref="PriceReport.GroupsOf"/>) in this read's <paramref name="prices"/>, the first time there are any, else null.</summary>
    /// <remarks>Slice 775 part A: a group's product is no longer asked (every book is priced by its own product), so a missing group price says nothing and this is always null.</remarks>
    public string? Take(IEnumerable<StoreItem> items, IReadOnlyDictionary<string, string> prices) => null;
}

/// <summary>Slice 754: whether the store's purchase sheet may open for a product.</summary>
public enum SheetStep
{
    /// <summary>What the account owns has not been read and the press may still wait for it: no sheet yet.</summary>
    Unknown,

    /// <summary>Nothing speaks against it: the sheet opens.</summary>
    Open,

    /// <summary>Owned, or included in a running plan: never a sheet.</summary>
    Owned,

    /// <summary>Bought and waiting for approval: never a second sheet.</summary>
    Waiting,

    /// <summary>The phone holds a sign that the account may have it and the store did not say: no sheet, the page says the store was not reached and offers Try again.</summary>
    Unreachable,

    /// <summary>Part D: the store itself said it was bought and has not listed it yet: never a second sheet, whatever else is unread.</summary>
    Finishing,
}

/// <summary>Slice 754 part D: a purchase the store said yes to and has not listed yet. <paramref name="Told"/> once its page went on without it, so whoever hears it is listed fetches the book.</summary>
public sealed record FinishingPurchase(string Product, DateTimeOffset BoughtAt, bool Told = false);

/// <summary>Slice 754 part D: what one store read listed. <paramref name="Complete"/> is false when the read left something out (iOS: an entry it could not verify), so it cannot say that something is not there.</summary>
public sealed record ListedPurchases(IReadOnlySet<string> Owned, IReadOnlySet<string> Pending, bool Complete = true)
{
    /// <summary>Any plan answers for a plan: Play names its one subscription for both.</summary>
    public bool Holds(string product) => SubscriptionProducts.Is(product)
        ? Owned.Concat(Pending).Any(SubscriptionProducts.Is)
        : Owned.Contains(product) || Pending.Contains(product);
}

/// <summary>Slice 754: what this phone itself knows that may mean the account already has the item. It only counts while the store has not answered about that half (the books, or the plans).</summary>
[Flags]
public enum PurchaseSign
{
    None = 0,

    /// <summary>The book was last known as bought.</summary>
    OwnedBook = 1,

    /// <summary>A purchase of the book waits for approval.</summary>
    PendingBook = 2,

    /// <summary>The kept subscription record still grants access.</summary>
    RunningPlan = 4,

    /// <summary>The kept subscription record is of a plan that ended (it may have been renewed elsewhere).</summary>
    EndedPlan = 8,

    /// <summary>A purchase of a plan waits for approval.</summary>
    PendingPlan = 16,

    /// <summary>A redeemed code was reported by the store in this session and no read has answered since: it may have been for a book or for a plan.</summary>
    RedeemedCode = 32,

    /// <summary>The store's redeem screen was opened in this session and no read has answered since. Nobody says whether a code was entered, so it is worth the wait but never a refusal.</summary>
    RedeemScreen = 64,
}

/// <summary>Slice 754: what the store said this session about one half (the bought books, or the plans) of what the account owns.</summary>
public enum HalfAnswer
{
    None,
    NotOwned,
    Owned,
}

/// <summary>Slice 754: how long a press on Buy or Subscribe has waited for what the account owns.</summary>
public enum AskStage
{
    /// <summary>Within the short limit, the read still runs.</summary>
    Waiting,

    /// <summary>The short limit passed, the read still runs.</summary>
    ShortLimitPassed,

    /// <summary>The read ended, with an answer or without, or the long limit passed: nothing more to wait for.</summary>
    Over,
}

/// <summary>Slice 754: the one rule of the check before the store's sheet. It refuses only with a reason; a store that says nothing is no reason, so an account with no purchase and no sign of one can always reach the sheet.</summary>
public static class SheetRule
{
    private const PurchaseSign BookSigns = PurchaseSign.OwnedBook | PurchaseSign.PendingBook | PurchaseSign.RedeemedCode | PurchaseSign.RedeemScreen;
    private const PurchaseSign PlanSigns = PurchaseSign.RunningPlan | PurchaseSign.EndedPlan | PurchaseSign.PendingPlan | PurchaseSign.RedeemedCode | PurchaseSign.RedeemScreen;

    /// <summary>What a press may do now. <paramref name="isPlan"/> is a Subscribe press; <paramref name="planMayOpen"/> is a book that a plan includes. Never <see cref="SheetStep.Unknown"/> once <paramref name="stage"/> is <see cref="AskStage.Over"/>.</summary>
    public static SheetStep Decide(PurchaseSign signs, HalfAnswer books, HalfAnswer plans, bool isPlan, bool planMayOpen, AskStage stage)
    {
        bool plansCount = isPlan || planMayOpen;
        if ((!isPlan && books == HalfAnswer.Owned) || (plansCount && plans == HalfAnswer.Owned))
        {
            return SheetStep.Owned;
        }

        bool booksOpen = !isPlan && books == HalfAnswer.None;
        bool plansOpen = plansCount && plans == HalfAnswer.None;
        PurchaseSign unconfirmed = signs & ((booksOpen ? BookSigns : PurchaseSign.None) | (plansOpen ? PlanSigns : PurchaseSign.None));
        if ((booksOpen || plansOpen) && MustWait(unconfirmed, stage))
        {
            return SheetStep.Unknown;
        }

        PurchaseSign refusing = unconfirmed & ~PurchaseSign.RedeemScreen; // an opened redeem screen was worth the wait and no more
        bool endedPlanOnly = refusing == PurchaseSign.EndedPlan && books != HalfAnswer.None; // the store does answer and only its plans query failed: an old plan alone never keeps a shopper out
        if (refusing != PurchaseSign.None && !endedPlanOnly)
        {
            return SheetStep.Unreachable;
        }

        bool waits = isPlan ? !plansOpen && signs.HasFlag(PurchaseSign.PendingPlan) : !booksOpen && signs.HasFlag(PurchaseSign.PendingBook);
        return waits ? SheetStep.Waiting : SheetStep.Open;
    }

    /// <summary>
    /// Whether a kept record is of a plan that ended. A store that knows no plan at all also leaves an Expired record, with no product and no end date: that is the store's own "never had one", so it is no sign (else every returning Android
    /// shopper would carry one).
    /// </summary>
    public static bool IsEndedPlan(SubscriptionRecord? record, bool grants) =>
        record is not null && !grants && (SubscriptionAccess.IsEntitled(record.State) || record.ProductId is not null || record.EndsAt is not null);

    private static bool MustWait(PurchaseSign unconfirmed, AskStage stage) => unconfirmed == PurchaseSign.None ? stage == AskStage.Waiting : stage != AskStage.Over;
}

/// <summary>
/// Slice 754: the one owner of "has the store said what this account owns", for the bought books and for the plans on their own (Play answers them separately). Prices may be on screen before it has; a press on Buy then waits for it a
/// moment (<see cref="AskAsync"/>) and <see cref="SheetRule"/> decides. Until the store has answered the last known purchases count as owned and a kept subscription that still grants counts as running (<see cref="Shown"/>), so an owned or
/// included book never shows Buy.
/// Part D: it also holds what the store said was just bought and has not listed yet (<see cref="NoteBought"/>). That ends in a read only: one that lists it, or one that is certain and still does not list it
/// <see cref="RuleOutAfter"/> after the purchase. The list is saved (<paramref name="save"/>), so a restart does not bring the Buy back; it holds product ids and times, never an account or a token.
/// </summary>
public sealed class OwnershipLedger(Func<string>? load = null, Action<string>? save = null, Func<DateTimeOffset>? now = null)
{
    /// <summary>How long after the store said "bought" its silence starts to count. Longer than the stores take to list a purchase (<see cref="PurchaseLagRetry"/> waits 84 s for that) with the 20 s one read may last.</summary>
    public static readonly TimeSpan RuleOutAfter = TimeSpan.FromMinutes(2);

    private const char EntryEnd = ';';
    private const char PartEnd = '|';
    private readonly Func<DateTimeOffset> _now = now ?? (() => DateTimeOffset.UtcNow);
    private List<FinishingPurchase>? _finishing;
    private readonly object _lock = new();
    private bool _books;
    private bool _plans;
    private int _redeems;
    private bool _redeemed; // the store reported a purchase after the redeem screen opened, and no read has answered since
    private bool _redeemScreen; // the redeem screen opened, and no read has answered since
    private bool _awaitsRedeemUpdate; // a redeem screen was opened this session, and the store has reported nothing since
    private TaskCompletionSource _noted = NewSignal();

    /// <summary>To be taken right before the store is asked, and given to <see cref="Note"/> with the answer.</summary>
    public int ReadStarting()
    {
        lock (_lock)
        {
            return _redeems;
        }
    }

    /// <summary>The store's redeem screen is about to open: an update the store reports from now on is the code being redeemed (<see cref="NoteStoreUpdate"/>), also while the screen is still open.</summary>
    public void RedeemOpening()
    {
        lock (_lock)
        {
            _awaitsRedeemUpdate = true;
        }
    }

    /// <summary>The store's redeem screen opened: what the account owns may have changed, so it is unread until a read that starts after this answers.</summary>
    public void NoteRedeemScreen()
    {
        lock (_lock)
        {
            _redeemScreen = true;
            Unread();
        }
    }

    /// <summary>The store reported by itself that the account's purchases changed. The first time after the redeem screen opened, that is the code being redeemed: a full sign, until a read that starts after this answers. True when it was.</summary>
    public bool NoteStoreUpdate()
    {
        lock (_lock)
        {
            if (!_awaitsRedeemUpdate)
            {
                return false;
            }

            _awaitsRedeemUpdate = false;
            _redeemed = true;
            Unread();
            return true;
        }
    }

    // The caller holds the lock. A read that is already under way asked the store too early to count.
    private void Unread()
    {
        _redeems++;
        _books = false;
        _plans = false;
    }

    /// <summary>
    /// Notes a read's answer. An answer without internet is the phone's own cache and says nothing certain, so that half is unread again, and so is one of a read that started (<paramref name="started"/>) before a code was redeemed; a half that
    /// did not answer stays as it was. Part D: <paramref name="listed"/> is what the read listed; it ends the purchases that were being finished, and those that are listed now after their page went on without them come back for their books
    /// to be fetched.
    /// </summary>
    public IReadOnlyList<string> Note(bool booksAnswered, bool plansAnswered, bool hasInternet, int started, ListedPurchases? listed = null)
    {
        TaskCompletionSource noted;
        IReadOnlyList<string> arrived = [];
        lock (_lock)
        {
            bool certain = hasInternet && started == _redeems;
            if (listed is not null)
            {
                arrived = EndFinishing(listed, product => certain && listed.Complete && (SubscriptionProducts.Is(product) ? plansAnswered : booksAnswered));
            }

            _books = booksAnswered ? certain : _books;
            _plans = plansAnswered ? certain : _plans;
            _redeemed &= !(_books && _plans);
            _redeemScreen &= !(_books && _plans);
            noted = _noted;
            _noted = NewSignal();
        }

        noted.TrySetResult();
        return arrived;
    }

    /// <summary>Part D: the store said the product was bought: from now on no Buy for it (for a plan: for no plan and no book a plan includes) until a read that starts after this ends it. A read already under way asked too early to count.</summary>
    public void NoteBought(string product)
    {
        lock (_lock)
        {
            _redeems++;
            List<FinishingPurchase> finishing = Kept();
            finishing.RemoveAll(p => p.Product == product);
            finishing.Add(new FinishingPurchase(product, _now()));
            Save(finishing);
        }
    }

    /// <summary>Part D: the page that bought the product goes on without the store's list. True when the purchase is still being finished; false when a read listed it meanwhile, so the page fetches the book itself.</summary>
    public bool LeaveFinishing(string product)
    {
        lock (_lock)
        {
            List<FinishingPurchase> finishing = Kept();
            int at = finishing.FindIndex(p => p.Product == product);
            if (at < 0)
            {
                return false;
            }

            finishing[at] = finishing[at] with { Told = true };
            Save(finishing);
            return true;
        }
    }

    /// <summary>Part D: the products that were bought and are not listed yet.</summary>
    public IReadOnlySet<string> Finishing
    {
        get
        {
            lock (_lock)
            {
                return Kept().Select(p => p.Product).ToHashSet(StringComparer.Ordinal);
            }
        }
    }

    // The caller holds the lock. Listed ends it whoever says so, also the phone's own copy with no internet; "not there" counts only from a certain answer, late enough (a clock set far back counts as late, or it would never end).
    private IReadOnlyList<string> EndFinishing(ListedPurchases listed, Func<string, bool> certain)
    {
        List<FinishingPurchase> finishing = Kept();
        List<FinishingPurchase> found = [.. finishing.Where(p => listed.Holds(p.Product))];
        DateTimeOffset time = _now();
        int ended = finishing.RemoveAll(p => found.Contains(p) || (certain(p.Product) && (time - p.BoughtAt).Duration() >= RuleOutAfter));
        if (ended > 0)
        {
            Save(finishing);
        }

        return [.. found.Where(p => p.Told).Select(p => p.Product)];
    }

    // The caller holds the lock. A purchase kept from an earlier run has no page waiting for it any more.
    private List<FinishingPurchase> Kept() => _finishing ??= Read(load);

    private static List<FinishingPurchase> Read(Func<string>? load)
    {
        try
        {
            return [.. (load?.Invoke() ?? string.Empty).Split(EntryEnd, StringSplitOptions.RemoveEmptyEntries).Select(entry => entry.Split(PartEnd)).Where(parts => parts.Length == 2 && parts[0].Length > 0)
                .Select(parts => long.TryParse(parts[1], out long seconds) ? new FinishingPurchase(parts[0], DateTimeOffset.FromUnixTimeSeconds(seconds), Told: true) : null).OfType<FinishingPurchase>()];
        }
        catch (Exception)
        {
            // no-fallback: a damaged note only forgets that a purchase was being finished; the next store read lists it as any other
            return [];
        }
    }

    private void Save(List<FinishingPurchase> finishing)
    {
        try
        {
            save?.Invoke(string.Join(EntryEnd, finishing.Select(p => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{p.Product}{PartEnd}{p.BoughtAt.ToUnixTimeSeconds()}"))));
        }
        catch (Exception)
        {
            // no-fallback: the list holds for this run; only a restart before the store lists the purchase would forget it
        }
    }

    /// <summary>What the cards count as owned: the store's answer (<paramref name="held"/>), with the kept books while the books are unread and the plans while they are unread and the kept record <paramref name="grants"/>.</summary>
    public IReadOnlySet<string> Shown(IReadOnlySet<string> held, IReadOnlySet<string> kept, bool grants)
    {
        (bool books, bool plans) = Read();
        IReadOnlySet<string> known = books ? held : KeptOwned.Union(held, kept);
        return plans || !grants ? known : new HashSet<string>(known.Concat(SubscriptionProducts.All), StringComparer.Ordinal);
    }

    /// <summary>
    /// What a press on Buy or Subscribe may do now (<see cref="SheetRule"/>). <paramref name="book"/> is the listed book the product belongs to (null: not listed, so any plan might include it); <paramref name="shown"/> is <see cref="Shown"/>;
    /// <paramref name="endedPlan"/> is <see cref="SheetRule.IsEndedPlan"/>.
    /// </summary>
    public SheetStep StepFor(string product, StoreItem? book, IReadOnlySet<string> shown, IReadOnlySet<string> pending, bool endedPlan, AskStage stage)
    {
        bool isPlan = SubscriptionProducts.Is(product);
        bool planMayOpen = book is null || book.Products.Any(SubscriptionProducts.Is);
        string[] own = isPlan ? [] : [product, .. (book?.Products ?? []).Where(p => !SubscriptionProducts.Is(p))];
        (bool books, bool plans) = Read();
        bool bookKnown = own.Any(shown.Contains);
        bool planKnown = SubscriptionProducts.All.Any(shown.Contains);
        PurchaseSign signs = (bookKnown ? PurchaseSign.OwnedBook : PurchaseSign.None)
            | (own.Any(pending.Contains) ? PurchaseSign.PendingBook : PurchaseSign.None)
            | (planKnown ? PurchaseSign.RunningPlan : PurchaseSign.None)
            | (endedPlan ? PurchaseSign.EndedPlan : PurchaseSign.None)
            | (pending.Any(SubscriptionProducts.Is) ? PurchaseSign.PendingPlan : PurchaseSign.None)
            | RedeemSigns();
        SheetStep step = SheetRule.Decide(signs, Said(books, bookKnown), Said(plans, planKnown), isPlan, planMayOpen, stage);
        IReadOnlySet<string> finishing = Finishing;
        bool isFinishing = ((isPlan || planMayOpen) && finishing.Any(SubscriptionProducts.Is)) || own.Any(finishing.Contains);
        return isFinishing && step != SheetStep.Owned ? SheetStep.Finishing : step; // part D: the store may have charged: nothing else that is known or unread opens a sheet
    }

    private static HalfAnswer Said(bool answered, bool owned) => !answered ? HalfAnswer.None : owned ? HalfAnswer.Owned : HalfAnswer.NotOwned;

    /// <summary>
    /// Asks what the account owns (<paramref name="read"/>) until <paramref name="decide"/> has an answer: from that read, or sooner from any read that notes one here (the one it is queued behind), or because <paramref name="shortLimit"/>
    /// passed and nothing speaks against the sheet, or because the read ended or <paramref name="longLimit"/> passed; the read itself goes on. Throws on <paramref name="cancel"/>, never opening a sheet after it.
    /// </summary>
    public async Task<SheetStep> AskAsync(Func<AskStage, SheetStep> decide, Func<Task> read, TimeSpan shortLimit, TimeSpan longLimit, CancellationToken cancel)
    {
        using var timer = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        Task shortUp = Task.Delay(shortLimit, timer.Token);
        Task longUp = Task.Delay(longLimit, timer.Token);
        Task ended = read();
        _ = ended.ContinueWith(late => late.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default); // seen here: a read that throws after the wait ended is no unobserved exception
        while (true)
        {
            cancel.ThrowIfCancellationRequested();
            AskStage stage = ended.IsCompleted || longUp.IsCompleted ? AskStage.Over : shortUp.IsCompleted ? AskStage.ShortLimitPassed : AskStage.Waiting; // read before the decision, so an answer that lands in between is asked about once more, never missed
            Task noted = Signal();
            SheetStep step = decide(stage);
            if (step != SheetStep.Unknown || stage == AskStage.Over)
            {
                timer.Cancel();
                return step;
            }

            await Task.WhenAny(ended, noted, stage == AskStage.Waiting ? shortUp : longUp);
        }
    }

    private PurchaseSign RedeemSigns()
    {
        lock (_lock)
        {
            return (_redeemed ? PurchaseSign.RedeemedCode : PurchaseSign.None) | (_redeemScreen ? PurchaseSign.RedeemScreen : PurchaseSign.None);
        }
    }

    private (bool Books, bool Plans) Read()
    {
        lock (_lock)
        {
            return (_books, _plans);
        }
    }

    private Task Signal()
    {
        lock (_lock)
        {
            return _noted.Task;
        }
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}

/// <summary>
/// Slice 754: one store read at a time, and the prices of whichever read is running let every page go on: a page that waits for its own read, queued behind one whose owned purchases never come, would else show "checking prices" for that
/// read's whole time limit. The read after a purchase does not queue behind another one: it ends it (<see cref="RunAsync"/>).
/// </summary>
/// <typeparam name="T">What a whole read answers.</typeparam>
public sealed class StoreReadGate<T>
{
    /// <summary>One read's place at this gate.</summary>
    public sealed class Turn
    {
        internal TaskCompletionSource Entered { get; } = NewSignal();

        internal TaskCompletionSource<Task<T>> Answer { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously); // the read's own answer, or that of the read that ended it

        internal bool Answered { get; set; }
    }

    private readonly object _lock = new();
    private readonly LinkedList<Turn> _waiting = new();
    private Turn? _running;
    private TaskCompletionSource _told = NewSignal();

    /// <summary>
    /// Runs <paramref name="read"/> when no other read runs, and returns its answer. <paramref name="endsRunning"/> (the read after a purchase) does not wait for one the store has not answered: that one is over at once, the store's late
    /// answer to it is not kept (<see cref="TryKeep"/>), and whoever waits for it gets this read's answer.
    /// </summary>
    public async Task<T> RunAsync(Func<Turn, Task<T>> read, bool endsRunning, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        var turn = new Turn();
        Enter(turn, endsRunning);
        using (cancel.Register(() => StopWaiting(turn, cancel)))
        {
            await turn.Entered.Task;
        }

        await Task.WhenAny(LeaveAfterAsync(turn, read(turn)), turn.Answer.Task); // the second alone: a purchase ended the read, which goes on by itself and is not waited for
        return await await turn.Answer.Task;
    }

    /// <summary>The store answered: true when the read may keep what it said, and from here on nothing ends it; false when a purchase ended the read meanwhile, so the answer is thrown away.</summary>
    public bool TryKeep(Turn turn)
    {
        lock (_lock)
        {
            return turn.Answered = _running == turn;
        }
    }

    /// <summary>False once a purchase ended the read.</summary>
    public bool IsRunning(Turn turn)
    {
        lock (_lock)
        {
            return _running == turn;
        }
    }

    /// <summary>The running read has its prices and still waits for what the account owns.</summary>
    public void TellPrices(Turn turn)
    {
        lock (_lock)
        {
            if (_running == turn)
            {
                _told.TrySetResult();
            }
        }
    }

    private void Enter(Turn turn, bool endsRunning)
    {
        lock (_lock)
        {
            if (_running is null)
            {
                Start(turn);
            }
            else if (!endsRunning)
            {
                _waiting.AddLast(turn);
            }
            else if (_running.Answered)
            {
                _waiting.AddFirst(turn); // it only writes down its answer now
            }
            else
            {
                Turn ended = _running;
                Start(turn);
                ended.Answer.SetResult(turn.Answer.Task.Unwrap());
            }
        }
    }

    // The caller holds the lock. The prices told so far were the last read's: this one tells its own.
    private void Start(Turn? turn)
    {
        _told = _told.Task.IsCompleted ? NewSignal() : _told;
        _running = turn;
        turn?.Entered.SetResult();
    }

    private void StopWaiting(Turn turn, CancellationToken cancel)
    {
        lock (_lock)
        {
            if (_waiting.Remove(turn))
            {
                turn.Entered.SetCanceled(cancel);
            }
        }
    }

    private async Task LeaveAfterAsync(Turn turn, Task<T> read)
    {
        await Task.WhenAny(read);
        lock (_lock)
        {
            if (_running != turn)
            {
                return; // ended by a purchase: the gate is not this read's any more
            }

            Turn? next = _waiting.First?.Value;
            if (next is not null)
            {
                _waiting.RemoveFirst();
            }

            Start(next);
            turn.Answer.SetResult(read);
        }
    }

    /// <summary>
    /// Runs <paramref name="read"/> (which goes through <see cref="RunAsync"/>). A page that only needs prices (<paramref name="pageWaits"/>) gets <paramref name="soFar"/> as soon as any read has told them, its own read going on; every other caller
    /// (a download that needs its proof, the read after a redeemed code) gets the whole answer.
    /// </summary>
    public async Task<TPage> ReadAsync<TPage>(Func<Task<TPage>> read, bool pageWaits, Func<TPage> soFar)
    {
        Task told = Told();
        Task<TPage> running = read();
        if (pageWaits)
        {
            await Task.WhenAny(running, told);
        }

        return pageWaits && !running.IsCompleted ? soFar() : await running;
    }

    private Task Told()
    {
        lock (_lock)
        {
            return _told.Task;
        }
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}

/// <summary>Slice 754: a time limit for a store call that has none of its own.</summary>
public static class StoreTimeLimit
{
    /// <summary>The answer, or null when it did not come within <paramref name="limit"/>; the late answer is dropped (the next read asks again). A call that throws in time throws here.</summary>
    public static async Task<T?> AnswerAsync<T>(Task<T> query, TimeSpan limit)
        where T : class
    {
        using var timer = new CancellationTokenSource();
        Task first = await Task.WhenAny(query, Task.Delay(limit, timer.Token));
        timer.Cancel();
        if (first == query)
        {
            return await query;
        }

        _ = query.ContinueWith(late => late.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default); // a late throw is seen here, so it never surfaces as an unobserved exception
        return null;
    }
}

/// <summary>
/// Slice 667 (Decision 177): the books' own products the account was last seen to own, kept on the device so a book with no unlock record (restored from a backup) stays open on an offline cold start, when the live set is empty.
/// The subscription's products never count here. The set is replaced by every complete books read that had internet (never by an incomplete, unreachable or subscription-only one), so a refund or another account follows the next complete read.
/// </summary>
public static class KeptOwned
{
    /// <summary>The kept set as JSON (the books' own products only, sorted so the text is stable).</summary>
    public static string ToJson(IEnumerable<string> owned) =>
        System.Text.Json.JsonSerializer.Serialize(owned.Where(p => !SubscriptionProducts.Is(p)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray());

    /// <summary>Reads a kept set; anything unreadable or empty is the empty set (a buyer is then opened by the live read, never locked by a guess).</summary>
    public static IReadOnlySet<string> FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        try
        {
            string?[] items = System.Text.Json.JsonSerializer.Deserialize<string?[]>(json) ?? [];
            return new HashSet<string>(items.OfType<string>().Where(p => p.Length > 0 && !SubscriptionProducts.Is(p)), StringComparer.Ordinal);
        }
        catch (System.Text.Json.JsonException)
        {
            // no-fallback: an unreadable kept set is no kept set; the live read still opens a buyer's books and the next complete read writes a new one
            return new HashSet<string>(StringComparer.Ordinal);
        }
    }

    /// <summary>Whether a read replaces the kept set: only a complete read that also had internet (a cold offline Play answer can be reachable, complete and empty, and must not wipe a buyer's set).</summary>
    public static bool ShouldReplace(bool complete, bool hasInternet) => complete && hasInternet;

    /// <summary>The live owned set together with the kept one (the subscription's products are left out of the kept part).</summary>
    public static IReadOnlySet<string> Union(IReadOnlySet<string> live, IReadOnlySet<string> kept)
    {
        var all = new HashSet<string>(live, StringComparer.Ordinal);
        all.UnionWith(kept.Where(p => !SubscriptionProducts.Is(p)));
        return all;
    }
}

/// <summary>The header every request for a sold book's files carries (Slice 346). The Worker reads it as <c>&lt;store&gt;:&lt;productId&gt;:&lt;token&gt;</c>.</summary>
public static class PurchaseProofs
{
    public const string HeaderName = "X-Purchase-Proof";
    public const string AndroidStore = "android";
    public const string IosStore = "ios";
    public const string WindowsStore = "windows";

    /// <summary>Windows' Store ID key covers every product, so its proof names none; the others name the product the token was issued for.</summary>
    public static string ProductPart(string store, string productId) => store == WindowsStore ? string.Empty : productId;

    /// <summary>Slice 721: the header value for a bought <paramref name="productId"/>, or null when the store's proofs hold none for it. Play has one subscription for both plans and keeps the proof under it.</summary>
    public static string? HeaderValue(string store, string productId, IReadOnlyDictionary<string, string> proofs)
    {
        string key = store == AndroidStore && SubscriptionProducts.Is(productId) ? SubscriptionProducts.Subscription : productId;
        return proofs.TryGetValue(key, out string? token) ? $"{store}:{ProductPart(store, key)}:{token}" : null;
    }
}

/// <summary>Joins two separately translated sentences (Slice 461): a space between them, except for the languages written without word spaces (Japanese, Chinese), where the full stop already ends the sentence.</summary>
public static class SentenceJoin
{
    private static readonly string[] NoSpaceLanguages = ["ja", "zh"];

    public static string Join(string first, string second, string language) =>
        string.Concat(first, NoSpaceLanguages.Contains(language) ? string.Empty : " ", second);
}
