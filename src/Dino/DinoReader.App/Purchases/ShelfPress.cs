using DinoReader.Core;

namespace DinoReader;

/// <summary>Slice 754 part D: what one press on a locked shelf book's Buy does once the list and the saved list have been waited for. The page gives the store's parts, so a unit test reaches every end.</summary>
/// <param name="Unlocked">The shelf's grown-up lock is still open.</param>
/// <param name="NoProduct">Counts a press that found no book or no product.</param>
/// <param name="Shown">Counts the buy prompt, once per press.</param>
/// <param name="Check">What the account owns, asked before the sheet; null when the sheet may open.</param>
/// <param name="Buy">Opens the store's sheet and says how it ended.</param>
/// <param name="LeftBeforeSheet">Counts a press that could have had its sheet and was ended first, as cancelled.</param>
public sealed record ShelfPress(
    Func<bool> Unlocked,
    Action<ShelfBuyEnd> NoProduct,
    Action<string, IReadOnlyList<StoreItem>> Shown,
    Func<string, IReadOnlyList<StoreItem>, Task<BuyOutcome?>> Check,
    Func<string, IReadOnlyList<StoreItem>, Task<BuyOutcome>> Buy,
    Action<string, IReadOnlyList<StoreItem>> LeftBeforeSheet)
{
    /// <summary>Runs the press. The store's sheet never opens once the shelf has locked: that is asked after the list waits, and again right before <see cref="Buy"/>.</summary>
    public async Task<BuyOutcome> RunAsync(ShelfBuy buy)
    {
        if (buy.Product is not { } product)
        {
            if (buy.End == ShelfBuyEnd.OnlyInPlus)
            {
                return BuyOutcome.NotForSale; // Slice 793: the page says "only in Dino Plus"; no purchase was started, so none failed
            }

            NoProduct(buy.End);
            return buy.End == ShelfBuyEnd.NotForSale ? BuyOutcome.NotForSale : BuyOutcome.StoreUnreachable;
        }

        if (!Unlocked()) // the lock closed while the list was asked for: no buy prompt either
        {
            return Left(product, buy.Listed);
        }

        Shown(product, buy.Listed); // Slice 455: the buy prompt of a locked book opened (once per press, not per redraw)
        return await Check(product, buy.Listed) // Slice 754: as the shop: what the account owns comes before the sheet
            ?? (Unlocked() ? await Buy(product, buy.Listed) : Left(product, buy.Listed));
    }

    private BuyOutcome Left(string product, IReadOnlyList<StoreItem> listed)
    {
        LeftBeforeSheet(product, listed);
        return BuyOutcome.Cancelled;
    }
}
