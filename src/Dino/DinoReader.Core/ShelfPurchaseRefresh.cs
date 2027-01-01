namespace DinoReader.Core;

/// <summary>What the shelf does when the store said something new (Slice 601).</summary>
public enum ShelfPurchaseAction
{
    /// <summary>Nothing about the locked books or their prices changed: the tiles stay as they are.</summary>
    Keep,

    /// <summary>The lock state changed and the shelf is free (<see cref="ShelfPageRules.FreeForSwap"/>): rebuild it now.</summary>
    Rebuild,

    /// <summary>The lock state changed while the shelf is not free (the Store or Settings tab on top, a sheet or its action, the reorder mode, a buy, another page): the rebuild is owed and runs when the shelf is free again.</summary>
    Owed,
}

/// <summary>
/// Slice 601: a full shelf rebuild lays out every tile again, and the phone's watchdog killed the app when one ran while the buying tab sat on top. The rebuild now runs only for a real change of
/// the locked books (<see cref="ShelfLockRules.LockedKey"/>) and only while the shelf is free, which includes the list showing.
/// </summary>
public static class ShelfPurchaseRefresh
{
    /// <param name="shelfFree">The page's one predicate (<see cref="ShelfPageRules.FreeForSwap"/>), which already knows whether the list shows.</param>
    public static ShelfPurchaseAction Decide(string builtLockedKey, string currentLockedKey, bool shelfFree)
    {
        if (builtLockedKey == currentLockedKey)
        {
            return ShelfPurchaseAction.Keep;
        }

        return shelfFree ? ShelfPurchaseAction.Rebuild : ShelfPurchaseAction.Owed;
    }
}

/// <summary>
/// Slice 601: whether a Worker or device answer changes what the app shows about the subscription, so the store raises <c>Changed</c> once per real change and never for an answer that repeats the record.
/// Slice 777 part B: a cancelled (or resumed) renewal is a change, and so is a trial becoming confirmed, since the day-5 reminder is set only then. Every device read makes the record unconfirmed, so that is once per read while the trial
/// runs; it cannot loop, because nobody who hears <c>Changed</c> reads the store. A paid plan becoming confirmed is no change.
/// </summary>
public static class SubscriptionChangeRule
{
    public static bool Differs(bool grantedBefore, bool grantedAfter, SubscriptionRecord? before, SubscriptionRecord? after) =>
        grantedBefore != grantedAfter || before?.State != after?.State || before?.EndsAt != after?.EndsAt
        || (before?.AutoRenewOff ?? false) != (after?.AutoRenewOff ?? false) || TrialGotConfirmed(before, after);

    private static bool TrialGotConfirmed(SubscriptionRecord? before, SubscriptionRecord? after) =>
        after is { State: SubscriptionState.Trial, Confirmed: true } && before is not { Confirmed: true };
}

/// <summary>
/// Slice 601: a store change that arrives while the shelf is not free to be rebuilt (a book sheet, the reorder mode, a buy in flight or another page on top) is not lost: the rebuild is owed, and runs the next time the shelf is free
/// (the sheet or reorder closing, the running action ending), not only at the minute tick. Not thread-safe: the page calls it on the UI thread.
/// </summary>
public sealed class OwedShelfRebuild
{
    private bool _owed;

    public bool IsOwed => _owed;

    /// <summary>A store change needs a rebuild: true when it can run now; false when it is owed until the shelf is free.</summary>
    public bool Request(bool shelfFree)
    {
        _owed = !shelfFree;
        return shelfFree;
    }

    /// <summary>The shelf may have become free: true once when a rebuild is owed and the shelf is free now.</summary>
    public bool TakeIfFree(bool shelfFree)
    {
        if (!_owed || !shelfFree)
        {
            return false;
        }

        _owed = false;
        return true;
    }
}
