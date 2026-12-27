namespace DinoReader.Core;

/// <summary>Slice 648 C2: how far the store's price read is. The seam for Slice 647's page-wide price notice (None, Loading, Failed): its state maps onto this input; only <see cref="Loaded"/> lets a price show.</summary>
public enum BookPagePrices
{
    /// <summary>The store has not answered yet: no price is shown.</summary>
    Loading,

    /// <summary>The store answered: a price that is there may show.</summary>
    Loaded,

    /// <summary>The store could not be asked or priced nothing: no price is shown.</summary>
    Failed,
}

/// <summary>Slice 648c: maps Slice 647's page-wide <see cref="PriceNotice"/> and the monthly Dino Plus price onto <see cref="BookPagePrices"/>.</summary>
public static class BookPagePriceState
{
    /// <summary>
    /// A monthly price that is there (live, or kept by 647's PriceMemory when a read failed) always shows: hiding a real price would be wrong. Without one, a price never shows:
    /// Loading while 647's retries run, otherwise Failed (so the Dino Plus button reads without a price and nothing spins for ever).
    /// </summary>
    public static BookPagePrices Of(PriceNotice notice, string? monthlyPrice) =>
        BookAccess.HasPrice(monthlyPrice) ? BookPagePrices.Loaded : notice == PriceNotice.Loading ? BookPagePrices.Loading : BookPagePrices.Failed;
}

/// <summary>The one main button of the book page (boards 2 and 6b), carrying every state the card's pill had.</summary>
public enum BookMain
{
    /// <summary>Nothing to press: a book the store no longer has (a 404 strip says so).</summary>
    None,

    /// <summary>"Get": a free book, or a paid one the account owns, not on the shelf.</summary>
    Get,

    /// <summary>"Get for free" with "Included with your Dino Plus" under it: a paid book the running subscription opens.</summary>
    GetForFree,

    /// <summary>"Buy · price": the store's own price.</summary>
    Buy,

    /// <summary>"Try again": a download failed.</summary>
    TryAgain,

    /// <summary>The progress ring (with Cancel while the download waits for the store).</summary>
    Downloading,

    /// <summary>"On the shelf": in place of every buy button.</summary>
    OnShelf,

    /// <summary>A purchase waits for approval: one calm line.</summary>
    Waiting,

    /// <summary>A paid book with no price because the store did not answer: the sand "connect to the internet" strip.</summary>
    ConnectToBuy,

    /// <summary>A paid book the store answered about without a price: the red "can't be bought right now" strip.</summary>
    NotForSaleNow,

    /// <summary>Slice 647: the price is still being asked for: the sand "Checking prices..." strip with a spinner (the row's own strip), no button.</summary>
    PricesLoading,

    /// <summary>Slice 647: no paid book has a price and the retries are over: the page's own message with Try again (the red note of the single book is replaced by it). Slice 754 part D: which message is <see cref="BookPageInput.Notice"/>'s.</summary>
    PricesFailed,

    /// <summary>Slice 754 part D: just bought (or a plan that includes it was) and not listed by the store yet: one calm line in place of every buy button.</summary>
    Finishing,
}

/// <summary>What the plan needs to know about one book: the card plan (<see cref="BookAccess.Plan"/>) and the row's live state (a download running, a failed download).</summary>
public sealed record BookPageInput(
    StoreCardPlan Card,
    bool Free,
    bool Member,
    bool BoughtOrOwned,
    bool Downloading,
    bool Failed,
    bool Gone,
    string? MonthlyPrice,
    BookPagePrices Prices,
    PriceNotice Notice = PriceNotice.None,
    bool PreviewListed = false,
    bool PreviewReachable = true);

/// <summary>What a press of the main button does (Slice 648c review #2): decided from the same plan that drew the button, never from a row state that may lag behind it.</summary>
public enum BookTap
{
    /// <summary>The button does nothing (a ring, the shelf, a note, a strip).</summary>
    Nothing,

    /// <summary>Opens the store's buy sheet.</summary>
    Buy,

    /// <summary>Downloads the book (Get, Get for free, Try again).</summary>
    Get,
}

/// <summary>Slice 648 C2: what the book page's buttons show. <see cref="PlusMonthlyPrice"/> is the store's own monthly string, or null (the Dino Plus button then reads without a price).</summary>
public sealed record BookPagePlan(BookMain Main, string? BuyPrice, bool IncludedLine, bool DinoPlusButton, string? PlusMonthlyPrice, bool PreviewButton = false)
{
    /// <summary>Slice 754 part D: the free preview's end sheet shows its main button (Buy, or a member's Get for free). Never a Buy where no payment can be taken or while the purchase is being finished.</summary>
    public bool EndSheetMainButton { get; init; }

    /// <summary>Slice 754 part D: the end sheet's Dino Plus button: never for a member, and only where <see cref="EndSheetMainButton"/> would be a Buy.</summary>
    public bool EndSheetPlusButton { get; init; }

    /// <summary>The paid, not-subscribed book that can still be bought: the cases the Dino Plus button is offered in.</summary>
    private static bool Purchasable(BookMain main) => main is BookMain.Buy or BookMain.ConnectToBuy or BookMain.NotForSaleNow or BookMain.PricesLoading or BookMain.PricesFailed;

    /// <summary>What the main button does when pressed: the plan that drew it decides, so a press always matches the label that was on screen.</summary>
    public BookTap Tap => Main switch
    {
        BookMain.Buy => BookTap.Buy,
        BookMain.Get or BookMain.GetForFree or BookMain.TryAgain => BookTap.Get,
        _ => BookTap.Nothing,
    };

    /// <summary>Plans the buttons; pure, so every combination of free or paid, member or not, on the shelf or not and price loaded or not is a test.</summary>
    public static BookPagePlan Choose(BookPageInput input)
    {
        BookMain main = MainOf(input);
        bool included = main == BookMain.GetForFree;
        bool offered = !input.Free && !input.Member && Purchasable(main);
        bool plus = offered && !NoPayments(input.Notice); // Slice 754 part D: where no payment can be taken, a plan can't be bought either
        string? monthly = input.Prices == BookPagePrices.Loaded && BookAccess.HasPrice(input.MonthlyPrice) ? input.MonthlyPrice : null;
        bool preview = (offered || included) && input.PreviewListed && input.PreviewReachable; // Slice 648 E3 (rule 7): the Dino Plus button's case, a listed preview, and a way to get it (the network, or the copy already kept); Slice 693 B1: a member's "Get for free" case too
        bool sells = !NoPayments(input.Notice) && main != BookMain.Finishing;
        return new BookPagePlan(main, main == BookMain.Buy ? input.Card.Price : null, included, plus, plus ? monthly : null, preview)
        {
            EndSheetMainButton = included || sells,
            EndSheetPlusButton = !included && sells,
        };
    }

    // A book the store answered without a price: when the whole page has no price the page's message with Try again replaces the single red note; one unpriced book among priced ones keeps its own note.
    private static BookMain NotForSale(BookPageInput input) => input.Notice == PriceNotice.Failed || NoPayments(input.Notice) ? BookMain.PricesFailed : BookMain.NotForSaleNow;

    private static bool NoPayments(PriceNotice notice) => notice is PriceNotice.PaymentsBlocked or PriceNotice.PaymentsNotAllowed;

    private static BookMain MainOf(BookPageInput input)
    {
        if (input.Downloading)
        {
            return BookMain.Downloading;
        }

        if (input.Failed)
        {
            return input.Gone ? BookMain.None : BookMain.TryAgain;
        }

        return input.Card.Action switch
        {
            StoreAction.OnShelf => BookMain.OnShelf,
            StoreAction.Buy => BookAccess.HasPrice(input.Card.Price) ? BookMain.Buy : NotForSale(input),
            StoreAction.ConnectToBuy => BookMain.ConnectToBuy,
            StoreAction.NotForSaleNow => NotForSale(input),
            StoreAction.PricesLoading => BookMain.PricesLoading,
            StoreAction.Waiting => BookMain.Waiting,
            StoreAction.Finishing => BookMain.Finishing,
            _ => input.Member && !input.Free && !input.BoughtOrOwned ? BookMain.GetForFree : BookMain.Get,
        };
    }
}

/// <summary>The pill under a book's cover on a card or in a row (boards Main, AllBooksNone, MemberMain).</summary>
public enum StorePill
{
    None,
    Free,
    Price,
    Included,
    OnYourShelf,
}

/// <summary>Slice 648 C: which pill a card shows now that the pill no longer buys (it only says; the card opens the book page).</summary>
public static class StorePills
{
    /// <summary>On the shelf wins, then Free, then Included for a member, then the price; a paid book with no price has none.</summary>
    public static StorePill Of(bool free, bool member, bool onShelf, string? price)
    {
        if (onShelf)
        {
            return StorePill.OnYourShelf;
        }

        if (free)
        {
            return StorePill.Free;
        }

        if (member)
        {
            return StorePill.Included;
        }

        return BookAccess.HasPrice(price) ? StorePill.Price : StorePill.None;
    }
}

/// <summary>Slice 648 C1: the two rows under a book page, worked out from the listing alone (so they work offline from the cached list).</summary>
public static class BookPageRows
{
    /// <summary>The most books "If you like this one" shows.</summary>
    public const int MostLikeThis = 6;

    /// <summary>"From the same author": the other books that share at least one original writer with this one (case and edge spaces ignored; a book with two authors is found under each), in list order; empty (the row is hidden) when there are none or the book has no known writer. A book marked traditional has no known writer (Decision 179), also when a second name stands beside the marker: that name is a retelling credit, and a retelling credit does not group books.</summary>
    public static IReadOnlyList<StoreItem> SameAuthor(StoreItem book, IEnumerable<StoreItem> all)
    {
        IReadOnlyList<string> authors = Writers(book);
        if (authors.Count == 0)
        {
            return [];
        }

        return [.. all.Where(other => other.Id != book.Id && Writers(other).Any(name => authors.Contains(name, StringComparer.OrdinalIgnoreCase)))];
    }

    private static IReadOnlyList<string> Writers(StoreItem book)
    {
        return book.AuthorNames.Any(BackCover.IsTraditional) ? [] : book.AuthorNames;
    }

    /// <summary>"If you like this one": up to <see cref="MostLikeThis"/> other books that share a theme with it, then (to fill the row) books of the same age range; never the book itself or a book already in <paramref name="above"/> (the author row); empty (hidden) when none.</summary>
    public static IReadOnlyList<StoreItem> IfYouLike(StoreItem book, IEnumerable<StoreItem> all, IReadOnlyList<StoreItem> above)
    {
        HashSet<string> taken = [book.Id, .. above.Select(a => a.Id)];
        List<StoreItem> candidates = all.Where(other => !taken.Contains(other.Id)).ToList();
        IEnumerable<StoreItem> sharedTheme = candidates.Where(other => other.ThemeList.Intersect(book.ThemeList).Any());
        IEnumerable<StoreItem> sameAges = candidates.Where(other => book.AgeMin is not null && other.AgeMin == book.AgeMin && other.AgeMax == book.AgeMax);
        return [.. sharedTheme.Concat(sameAges).DistinctBy(item => item.Id).Take(MostLikeThis)];
    }
}
