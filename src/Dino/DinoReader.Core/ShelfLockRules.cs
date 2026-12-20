namespace DinoReader.Core;

/// <summary>Which short message the shelf shows after it locked (Slice 556): the page picks the string for it.</summary>
public enum ShelfLockMessage
{
    None,
    LockedAgain,
    LockedByHand,

    /// <summary>The timer ran out in the Store (Slice 691): the same message with "2 minutes".</summary>
    LockedAgainStore,
}

/// <summary>The pure decisions about the shelf's lock that used to sit in the page (Slice 556): the message, a locked book's price and the key that says the locked tiles changed.</summary>
public static class ShelfLockRules
{
    /// <summary>"Locked again" after the timer, "Locked." after a tap on the lock (mock L7); None when nothing is waiting to be told.</summary>
    public static ShelfLockMessage MessageFor(LockReason? pending) => MessageFor(pending, LockArea.GrownUp);

    /// <summary>
    /// <see cref="MessageFor(LockReason?)"/> that also knows where the grown-up was when the lock closed (Slice 691): after the Store the timer's message says "2 minutes". <paramref name="area"/> is taken before
    /// <c>GrownUpMode.Leave</c> resets the tab.
    /// </summary>
    public static ShelfLockMessage MessageFor(LockReason? pending, LockArea area) => pending switch
    {
        LockReason.Timer => area == LockArea.Store ? ShelfLockMessage.LockedAgainStore : ShelfLockMessage.LockedAgain,
        null => ShelfLockMessage.None,
        _ => ShelfLockMessage.LockedByHand, // every other reason, a future one too, says "Locked." as the page always did
    };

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

    /// <summary>Which books are locked and what each one's Buy pill says, as one string: equal while nothing about them changed.</summary>
    public static string LockedKey(IEnumerable<(string Id, string? Price)> lockedBooks) =>
        string.Join('|', lockedBooks.Select(book => $"{book.Id}={book.Price}"));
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
