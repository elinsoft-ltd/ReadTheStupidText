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

    /// <summary>Slice 775 part D: a paid book the store answered about in full and has no product for: Preview and the Dino Plus card, no single price and no strip.</summary>
    PlusOnly,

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
    bool PreviewReachable = true,
    bool? TrialAvailable = null,
    bool NeedsNewerApp = false);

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
public sealed record BookPagePlan(BookMain Main, string? BuyPrice, bool IncludedLine, bool DinoPlusButton, string? PlusMonthlyPrice, bool PreviewButton = false, BookPriceLook? BuyLook = null, bool PlusTrialWords = false, bool NeedsNewerApp = false)
{
    /// <summary>Slice 806 D2: a book that is on the phone, or on its way there, never says it needs a newer app here (the shelf's own cover says what it needs).</summary>
    private static bool AsksForNewerApp(BookPageInput input, BookMain main) => input.NeedsNewerApp && main is not (BookMain.OnShelf or BookMain.Downloading or BookMain.None);


    /// <summary>The paid, not-subscribed book that can still be bought, or is Plus only: the cases the Dino Plus button is offered in.</summary>
    private static bool Purchasable(BookMain main) => main is BookMain.Buy or BookMain.ConnectToBuy or BookMain.PlusOnly or BookMain.PricesLoading or BookMain.PricesFailed;

    /// <summary>Slice 775 part D: what a paid book's page shows about buying it, for <c>book_offer_state</c>: the price (<see cref="BookPageUsage.OfferBuy"/>), a price with an offer, Plus only, or the connect note; null for every other state (a free book, a download, a waiting purchase, prices loading).</summary>
    public string? OfferState => Main switch
    {
        BookMain.Buy => BuyLook?.IsOffer == true ? BookPageUsage.OfferOffer : BookPageUsage.OfferBuy,
        BookMain.PlusOnly => BookPageUsage.OfferPlusOnly,
        BookMain.ConnectToBuy => BookPageUsage.OfferConnect,
        _ => null,
    };

    /// <summary>What the main button does when pressed: the plan that drew it decides, so a press always matches the label that was on screen. Slice 806 D2: a book for a newer app is neither bought nor downloaded.</summary>
    public BookTap Tap => NeedsNewerApp ? BookTap.Nothing : Main switch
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
        bool newer = AsksForNewerApp(input, main);
        bool plus = offered && !newer && !NoPayments(input.Notice); // Slice 754 part D: where no payment can be taken, a plan can't be bought either; Slice 831 item 5: nor for a book only a newer app reads
        string? monthly = input.Prices == BookPagePrices.Loaded && BookAccess.HasPrice(input.MonthlyPrice) ? input.MonthlyPrice : null;
        bool preview = (offered || included) && input.PreviewListed && input.PreviewReachable; // Slice 648 E3 (rule 7): the Dino Plus button's case, a listed preview, and a way to get it (the network, or the copy already kept); Slice 693 B1: a member's "Get for free" case too
        BookPriceLook? look = main == BookMain.Buy ? BookPriceLook.Of(input.Card.Price, input.Card.Detail) : null;
        bool trial = plus && input.TrialAvailable == true; // Slice 775 D3: the trial words only when the store says this person can have a trial; no answer (null) and "no" say none
        return new BookPagePlan(main, main == BookMain.Buy ? input.Card.Price : null, included, plus, plus ? monthly : null, preview, look, trial, newer); // Slice 775 C3: the end of a preview has no Buy or plan button any more, so the plan has no end-sheet flags
    }

    // A paid book with no price: a page-wide failure shows the page's message with Try again; a store that answered in full and has no product for the book makes it Plus only (the card plan says so, and only after a price read ended);
    // anything else (an answer before the first read ended) is still loading, never a red note.
    private static BookMain NoPrice(BookPageInput input) =>
        input.Notice == PriceNotice.Failed || NoPayments(input.Notice) ? BookMain.PricesFailed : input.Card.PlusOnly ? BookMain.PlusOnly : BookMain.PricesLoading;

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
            StoreAction.Buy => BookAccess.HasPrice(input.Card.Price) ? BookMain.Buy : NoPrice(input),
            StoreAction.ConnectToBuy => BookMain.ConnectToBuy,
            StoreAction.NotForSaleNow => NoPrice(input),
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

    /// <summary>"More by": the other books of one writer, the one <see cref="MoreByWriter"/> names (case and edge spaces ignored), in list order; empty (the row is hidden) when there is no such writer. A book marked traditional has no known writer (Decision 179), also when a second name stands beside the marker: that name is a retelling credit, and a retelling credit does not group books.</summary>
    public static IReadOnlyList<StoreItem> SameAuthor(StoreItem book, IEnumerable<StoreItem> all)
    {
        List<StoreItem> listed = [.. all];
        return MoreByWriter(book, listed) is { } writer ? OtherBooksBy(writer, book, listed) : [];
    }

    /// <summary>The writer the "More by" row names: the first original writer of this book who has other books in the list; null when none has.</summary>
    public static string? MoreByWriter(StoreItem book, IEnumerable<StoreItem> all)
    {
        List<StoreItem> listed = [.. all];
        return Writers(book).FirstOrDefault(writer => OtherBooksBy(writer, book, listed).Count > 0);
    }

    private static List<StoreItem> OtherBooksBy(string writer, StoreItem book, List<StoreItem> all) =>
        [.. all.Where(other => other.Id != book.Id && Writers(other).Contains(writer, StringComparer.OrdinalIgnoreCase))];

    /// <summary>The original writers of a book (Decision 179): none for a traditional tale, also when a retelling credit stands beside the marker. Each one has an author page.</summary>
    public static IReadOnlyList<string> Writers(StoreItem book)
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

/// <summary>
/// Slice 775 part D: how a paid book's price is drawn on the book page (<c>BookPriceView</c>) and on the store's cards: the price the buyer pays, and, only for a real offer, the normal price to cross out (in red); the book page adds the "Offer" tag.
/// An offer shows only when the normal price is higher than the current one and is known in the buyer's currency; if it is not known, only the current price shows.
/// </summary>
public sealed record BookPriceLook(string Current, string? CrossedOut)
{
    /// <summary>True when the price has a normal price crossed out beside it (and so wears the "Offer" tag).</summary>
    public bool IsOffer => CrossedOut is not null;

    /// <summary>The look of the price <paramref name="shown"/> (the one the buyer pays) with what the store said beside it; null when there is no price. The details count only when they describe this very price.</summary>
    public static BookPriceLook? Of(string? shown, BookPrice? detail)
    {
        if (!BookAccess.HasPrice(shown))
        {
            return null;
        }

        string? crossed = detail is { IsOffer: true } && detail.Shown == shown ? detail.CrossedOut ?? OfferText.Normal(shown!, detail.NormalAmount) : null;
        return new BookPriceLook(shown!, crossed is not null && !string.Equals(crossed, shown, StringComparison.Ordinal) ? crossed : null);
    }
}

/// <summary>Slice 775 part D: writes the normal price an amount-only store (Google Play) gave in the buyer's own format, by taking the shown price's own text (symbol, place, separators, decimals) and putting the normal amount in the place of the number.</summary>
public static partial class OfferText
{
    private const char Dot = '.';
    private const char Comma = ',';
    private const int GroupSize = 3;
    private const int LongestDecimals = 2;
    private static readonly char[] Marks = [Dot, Comma, ' ', '\u00A0', '\u202F', '\''];

    [System.Text.RegularExpressions.GeneratedRegex(@"[0-9](?:[0-9.,\u00A0\u202F' ]*[0-9])?")]
    private static partial System.Text.RegularExpressions.Regex NumberRun();

    /// <summary>The shown price's text with its number replaced by <paramref name="normalAmount"/>; null when the amount is missing or the shown text has no single plain number to follow (other digits, none, or two numbers): then no price is crossed out.</summary>
    public static string? Normal(string shown, decimal? normalAmount)
    {
        if (normalAmount is not { } amount || amount < 0 || NumberRun().Matches(shown) is not { Count: 1 } runs)
        {
            return null;
        }

        System.Text.RegularExpressions.Match run = runs[0];
        (char? mark, int decimals, char? group) = ShapeOf(run.Value);
        return string.Concat(shown.AsSpan(0, run.Index), Format(amount, mark, decimals, group), shown.AsSpan(run.Index + run.Length));
    }

    // The number in the shown text: its decimal mark (the one dot or comma with one or two digits after it, or the last of a dot and a comma together), how many decimals, and the character that groups thousands, if any.
    private static (char? DecimalMark, int Decimals, char? Group) ShapeOf(string number)
    {
        int last = number.LastIndexOfAny([Dot, Comma]);
        bool repeated = last >= 0 && number.IndexOf(number[last]) != last;
        bool both = number.Contains(Dot) && number.Contains(Comma);
        int after = last < 0 ? 0 : number.Length - last - 1;
        bool isDecimal = last >= 0 && !repeated && (both || after <= LongestDecimals);
        char? mark = isDecimal ? number[last] : null;
        char? group = number.Where(c => Marks.Contains(c) && c != mark).Select(c => (char?)c).FirstOrDefault();
        return (mark, isDecimal ? after : 0, group);
    }

    private static string Format(decimal amount, char? mark, int decimals, char? group)
    {
        string plain = Math.Round(amount, decimals, MidpointRounding.AwayFromZero).ToString("F" + decimals, System.Globalization.CultureInfo.InvariantCulture);
        string[] parts = plain.Split(Dot);
        string whole = group is { } space ? Grouped(parts[0], space) : parts[0];
        return mark is { } decimalMark && parts.Length > 1 ? whole + decimalMark + parts[1] : whole;
    }

    private static string Grouped(string whole, char space)
    {
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < whole.Length; i++)
        {
            if (i > 0 && (whole.Length - i) % GroupSize == 0)
            {
                text.Append(space);
            }

            text.Append(whole[i]);
        }

        return text.ToString();
    }
}

/// <summary>Slice 775 part D: the closed words of <c>book_offer_state</c> and <c>after_purchase_choice</c>; <c>worker/events/lists.ts</c> holds the same lists and a test compares them.</summary>
public static class BookPageUsage
{
    public const string OfferBuy = "buy";
    public const string OfferOffer = "offer";
    public const string OfferPlusOnly = "plus_only";
    public const string OfferConnect = "connect";
    public const string AfterShelf = "shelf";
    public const string AfterStore = "store";

    public static IReadOnlyList<string> OfferStates { get; } = [OfferBuy, OfferOffer, OfferPlusOnly, OfferConnect];

    public static IReadOnlyList<string> AfterPurchaseChoices { get; } = [AfterShelf, AfterStore];
}

/// <summary>Slice 775 part D5: counts <c>book_offer_state</c> once for each state a book page visit shows. A new visit (the page opened again) counts its state again; a redraw in the same state counts nothing; a state with no word (loading, free, downloading) counts nothing and does not reset the last one.</summary>
public sealed class BookOfferCounter
{
    private int _visit = -1;
    private string? _last;

    /// <summary>The state to count now, or null when it was counted already in this visit or there is none.</summary>
    public string? Take(int visit, string? state)
    {
        if (visit != _visit)
        {
            _visit = visit;
            _last = null;
        }

        if (state is null || state == _last)
        {
            return null;
        }

        _last = state;
        return state;
    }
}

/// <summary>What a person picks on "Thank you!" after a finished purchase (mock Thanks, ShelfAfter).</summary>
public enum AfterPurchaseChoice
{
    /// <summary>"Back to the shelf": the shelf locks again and shows the bought book first.</summary>
    Shelf,

    /// <summary>"Keep looking in the store": the store stays open and unlocked.</summary>
    Store,
}

/// <summary>Slice 775 part D4: when "Thank you!" shows and what its two choices do; pure.</summary>
public static class ThankYouRules
{
    /// <summary>Only a purchase the store finished (<paramref name="bought"/>) shows it. A purchase waiting for approval or being finished keeps today's screens; so does one that was cancelled or failed.</summary>
    public static bool Shows(bool bought, StoreAction actionAfter) =>
        bought && actionAfter is not (StoreAction.Waiting or StoreAction.Finishing);

    /// <summary>"Back to the shelf" locks Dino; "Keep looking in the store" leaves it unlocked.</summary>
    public static bool Locks(AfterPurchaseChoice choice) => choice == AfterPurchaseChoice.Shelf;

    /// <summary>The detail of <c>after_purchase_choice</c>.</summary>
    public static string DetailOf(AfterPurchaseChoice choice) => choice == AfterPurchaseChoice.Shelf ? BookPageUsage.AfterShelf : BookPageUsage.AfterStore;
}
