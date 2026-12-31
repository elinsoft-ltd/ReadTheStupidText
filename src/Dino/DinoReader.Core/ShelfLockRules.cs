namespace DinoReader.Core;

/// <summary>Which short message the shelf shows after it locked (Slice 556): the page picks the string for it.</summary>
public enum ShelfLockMessage
{
    None,

    /// <summary>"Locked." (Slice 774 part A: the one message after any lock; the timers and their "Locked again" messages are gone).</summary>
    Locked,
}

/// <summary>The pure decisions about the shelf's lock that used to sit in the page (Slice 556): the message, a locked book's price and the key that says the locked tiles changed.</summary>
public static class ShelfLockRules
{
    /// <summary>"Locked." after any lock that is told (mock L7); None when nothing is waiting to be told.</summary>
    public static ShelfLockMessage MessageFor(LockCloseDetail? pending) => pending is null ? ShelfLockMessage.None : ShelfLockMessage.Locked;

    /// <summary>
    /// Whether the shelf tells the lock the moment it happens (Slice 774a, batch 3). A story locks just before the reading page covers the shelf, so a message shown then runs out behind the page and is used up:
    /// it stays pending and the shelf's next appearing (the reader went Back) shows it. Every other lock happens with the shelf in front and is told now.
    /// </summary>
    public static bool TellsNow(LockCloseDetail detail) => detail != LockCloseDetail.Story;

    /// <summary>
    /// The store's own price for a locked book's "Buy · price" pill (Slice 398); null for a book that is not locked, has no store id, is not listed, or while the store has not given a price
    /// (the pill then says "Buy this book").
    /// </summary>
    public static string? LockedBookPrice(bool lapsed, string? sourceId, Func<string, StoreItem?> listedItem, IReadOnlyDictionary<string, string> prices)
    {
        if (!lapsed || sourceId is null || listedItem(sourceId) is not { } item)
        {
            return null;
        }

        return BookAccess.PriceOf(item, prices);
    }

    /// <summary>Slice 793: whether a locked book is only in Dino Plus (<see cref="BookAccess.OnlyInPlus"/>), so its tile offers the subscription and no Buy. False while the list does not name the book: nothing is known then.</summary>
    public static bool LockedOnlyInPlus(bool lapsed, string? sourceId, Func<string, StoreItem?> listedItem) =>
        lapsed && sourceId is not null && listedItem(sourceId) is { } item && BookAccess.OnlyInPlus(item);

    /// <summary>Which books are locked and what each one's Buy pill says, as one string: equal while nothing about them changed.</summary>
    public static string LockedKey(IEnumerable<(string Id, string? Price)> lockedBooks) =>
        string.Join('|', lockedBooks.Select(book => $"{book.Id}={book.Price}"));
}

/// <summary>How a press on a locked shelf book's Buy goes on (Slice 754 part D).</summary>
public enum ShelfBuyEnd
{
    /// <summary>The book's own product is known: ask what the account owns, then open the store's sheet.</summary>
    Buy,

    /// <summary>The list could not be had and the phone does not know the book: the store cannot be reached, with Try again.</summary>
    StoreUnreachable,

    /// <summary>The store's list leaves the book out, or names no product for it although it is not a paid book: not for sale now.</summary>
    NotForSale,

    /// <summary>Slice 793: the list has the book and only Dino Plus has it (<see cref="BookAccess.OnlyInPlus"/>): the page says so, and no failed purchase is counted.</summary>
    OnlyInPlus,
}

/// <summary>The choice behind that press: <see cref="Product"/> (only with <see cref="ShelfBuyEnd.Buy"/>) and the list it is bought from.</summary>
public sealed record ShelfBuy(ShelfBuyEnd End, string? Product, IReadOnlyList<StoreItem> Listed)
{
    /// <param name="story">The shelf's book. The store knows it by <see cref="Story.SourceId"/>; its <see cref="Story.Id"/> is new at every import.</param>
    /// <param name="fetched">The list just asked for; empty when that failed.</param>
    /// <param name="saved">The last list kept on the phone, used when <paramref name="fetched"/> is empty.</param>
    /// <param name="known">The entry the phone already knows for a store id (<c>StoreClient.ListedItem</c>).</param>
    public static ShelfBuy Of(Story story, IReadOnlyList<StoreItem> fetched, IReadOnlyList<StoreItem> saved, Func<string, StoreItem?> known)
    {
        string storeId = story.SourceId ?? string.Empty;
        StoreItem? item = fetched.Count > 0 ? Find(fetched, storeId) : known(storeId) ?? Find(saved, storeId);
        if (item is null)
        {
            return new(fetched.Count > 0 ? ShelfBuyEnd.NotForSale : ShelfBuyEnd.StoreUnreachable, null, []);
        }

        IReadOnlyList<StoreItem> listed = fetched.Count > 0 ? fetched : [item, .. saved.Where(other => other.Id != item.Id)];
        string? product = BookAccess.BuyProductOf(item);
        return new(product is not null ? ShelfBuyEnd.Buy : BookAccess.OnlyInPlus(item) ? ShelfBuyEnd.OnlyInPlus : ShelfBuyEnd.NotForSale, product, listed);
    }

    private static StoreItem? Find(IReadOnlyList<StoreItem> items, string storeId) =>
        items.FirstOrDefault(item => string.Equals(item.Id, storeId, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// One locked-shelf rebuild at a time (Slice 556): a check that finds one running marks one more as wanted; the running one repeats once when it ends if the key still differs.
/// Not thread-safe by itself: the page calls it on the UI thread.
/// </summary>
public sealed class LockedRebuildGate
{
    private bool _running;
    private bool _wanted;

    public bool IsRunning => _running;

    /// <summary>False when a rebuild is already running (one more is then wanted); true when the caller may start it.</summary>
    public bool TryBegin()
    {
        if (_running)
        {
            _wanted = true;
            return false;
        }

        _running = true;
        return true;
    }

    /// <summary>Called at the top of each round of the running rebuild.</summary>
    public void StartRound() => _wanted = false;

    /// <summary>Whether the running rebuild goes round again: one more was asked for while it ran and the locked tiles still differ.</summary>
    public bool ShouldRepeat(bool keyStillDiffers) => _wanted && keyStillDiffers;

    public void End() => _running = false;
}
