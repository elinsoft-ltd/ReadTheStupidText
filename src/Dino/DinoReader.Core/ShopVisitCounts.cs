using Sirous.Reading.Application.Usage;

namespace DinoReader.Core;

/// <summary>
/// Slice 754 E3: the closed values of the shop's counts. The Worker holds the same lists (<c>worker/events/lists.ts</c>: <c>STORE_LIST_SOURCES</c>, <c>STORE_OFFER_STATES</c>, <c>PURCHASE_FINISHING_STATES</c>,
/// <c>PURCHASE_FINISHING_KINDS</c>); <c>StoreUsageVisitTests</c> compares them.
/// </summary>
public static class ShopUsage
{
    /// <summary>The visit showed the server's own list first.</summary>
    public const string ListLive = "live";

    /// <summary>The visit showed the list saved on the phone first.</summary>
    public const string ListSaved = "saved";

    /// <summary>The visit ended, or the app went away, before any list was on screen.</summary>
    public const string ListNone = "none";

    /// <summary>At least one book showed a price with a Buy button.</summary>
    public const string OfferBuy = "buy";

    /// <summary>Nothing better than waiting: no list yet, or the prices were still being asked for.</summary>
    public const string OfferLoading = "loading";

    /// <summary>Books are sold, and none had a price.</summary>
    public const string OfferUnpriced = "unpriced";

    /// <summary>The store takes no payments on this phone, or purchases are turned off on it.</summary>
    public const string OfferBlocked = "blocked";

    /// <summary>Nothing on the list was for sale to this family: every book is free, owned, included in the plan or already being bought.</summary>
    public const string OfferNotSold = "not_sold";

    public const string FinishingShown = "shown";
    public const string FinishingListed = "listed";
    public const string FinishingRuledOut = "ruled_out";
    public const string FinishingBook = "book";
    public const string FinishingPlan = "plan";

    public static IReadOnlyList<string> ListSources { get; } = [ListLive, ListSaved, ListNone];

    /// <summary>In the Worker's order. Which one is the better of two is <see cref="Best"/>.</summary>
    public static IReadOnlyList<string> OfferStates { get; } = [OfferBuy, OfferLoading, OfferUnpriced, OfferBlocked, OfferNotSold];
    public static IReadOnlyList<string> FinishingStates { get; } = [FinishingShown, FinishingListed, FinishingRuledOut];
    public static IReadOnlyList<string> FinishingKinds { get; } = [FinishingBook, FinishingPlan];

    private const char Separator = ':';
    private static readonly string[] WorstFirst = [OfferLoading, OfferUnpriced, OfferBlocked, OfferNotSold, OfferBuy];

    public static string ListDetail(string source, TimeSpan waited) => string.Concat(source, Separator, UsageBuckets.Duration(waited));

    public static string FinishingDetail(string state, string product) => string.Concat(state, Separator, SubscriptionProducts.Is(product) ? FinishingPlan : FinishingBook);

    /// <summary>The better of two offers: Buy, then nothing for sale, then the store's "no payments", then books without a price, then waiting.</summary>
    public static string Best(string one, string other) => Array.IndexOf(WorstFirst, one) >= Array.IndexOf(WorstFirst, other) ? one : other;

    /// <summary>What a drawn list offers, from what each book's card shows and how the store answered.</summary>
    public static string OfferOf(IReadOnlyCollection<StoreAction> cards, StoreAnswer answer)
    {
        if (cards.Contains(StoreAction.Buy))
        {
            return OfferBuy;
        }

        if (!cards.Any(c => c is StoreAction.PricesLoading or StoreAction.ConnectToBuy or StoreAction.NotForSaleNow))
        {
            return OfferNotSold;
        }

        if (answer is StoreAnswer.PaymentsBlocked or StoreAnswer.Restricted)
        {
            return OfferBlocked;
        }

        return cards.Contains(StoreAction.PricesLoading) ? OfferLoading : OfferUnpriced;
    }
}

/// <summary>
/// Slice 754 E3: the two counts of one shop visit, each sent once however often the page redraws, asks again or is covered by its own pages: <c>store_list</c> when the first list is on screen, and <c>store_offer</c> at the best the visit
/// offered: at once when that is Buy, else when the visit ends. A visit that ends before any answer sends both (<c>none</c>, <c>loading</c>).
/// The app going to the background sends what is known by then, because a phone may end the app there without a word; the visit goes on when the app comes back, and what it already sent is not sent again.
/// Pure: the clock and the counter come in as functions. Called from the page's own thread only.
/// </summary>
/// <param name="count">Sends a count by name and detail; it never waits.</param>
/// <param name="now">A clock that only goes forward.</param>
public sealed class ShopVisitCounts(Action<string, string> count, Func<TimeSpan> now)
{
    private bool _open;
    private TimeSpan _began;
    private bool _listShown;
    private bool _listSent;
    private bool _offerSent;
    private string _offer = ShopUsage.OfferLoading;
    private readonly HashSet<string> _rowsShown = [];

    /// <summary>Slice 776 part C: a top row of the home is in front of the person (<see cref="StoreHome.RowOpenedDetail"/>): <c>store_row_shown</c>, once per row per visit.</summary>
    public void RowShown(string row)
    {
        if (_open && _rowsShown.Add(row))
        {
            count(UsageEventName.StoreRowShown, row);
        }
    }

    /// <summary>The shop came on screen. Does nothing while a visit is open already.</summary>
    public void Begin()
    {
        if (_open)
        {
            return;
        }

        (_open, _began, _listShown, _listSent, _offerSent, _offer) = (true, now(), false, false, false, ShopUsage.OfferLoading);
        _rowsShown.Clear();
    }

    /// <summary>A list is on screen: <see cref="ShopUsage.ListLive"/> or <see cref="ShopUsage.ListSaved"/>. Only the visit's first one counts.</summary>
    public void ListShown(string source)
    {
        if (!_open)
        {
            return;
        }

        _listShown = true;
        SendList(source);
    }

    /// <summary>What the list on screen offers now (<see cref="ShopUsage.OfferOf"/>); nothing before a list is on screen, or once the visit is over.</summary>
    public void Offer(string state)
    {
        if (!_open || !_listShown)
        {
            return;
        }

        _offer = ShopUsage.Best(_offer, state);
        if (_offer == ShopUsage.OfferBuy)
        {
            SendOffer();
        }
    }

    /// <summary>The app went to the background with the shop on screen.</summary>
    public void Background()
    {
        if (_open)
        {
            SendList(ShopUsage.ListNone);
            SendOffer();
        }
    }

    /// <summary>The shop was left.</summary>
    public void End()
    {
        Background();
        _open = false;
    }

    private void SendList(string source)
    {
        if (!_listSent)
        {
            _listSent = true;
            count(UsageEventName.StoreList, ShopUsage.ListDetail(source, now() - _began));
        }
    }

    private void SendOffer()
    {
        if (!_offerSent)
        {
            _offerSent = true;
            count(UsageEventName.StoreOffer, _offer);
        }
    }
}

/// <summary>Slice 754 E3: <c>payments_blocked</c>, once per run of the app, whichever page or dialog said it first. Safe from any thread.</summary>
/// <param name="count">Sends the count with the platform as its detail.</param>
public sealed class PaymentsBlockedOnce(Action<string> count)
{
    private int _told;

    /// <summary>The text "this phone can't take payments" or "purchases are turned off" is on screen.</summary>
    public void Shown(AppPlatform platform)
    {
        if (Interlocked.Exchange(ref _told, 1) == 0)
        {
            count(platform.ToString().ToLowerInvariant());
        }
    }
}
