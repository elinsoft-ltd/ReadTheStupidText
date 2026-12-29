using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 666 (Decision 177): while paid books are on, a sold shelf book opens only when bought or while the subscription runs.</summary>
public class PaidShelfAccessTests
{
    private const string BookId = "0123456789abcdef0123456789abcdef";
    private const string Own = "uk.sirous.dinoreader.book.goldilocks";
    private static readonly HashSet<string> None = [];

    private static StoreItem Paid() =>
        new(BookId, "Goldilocks", "en", 1, 1, 5, 3, null, "/d", Sale: BookSale.Paid, ProductId: Own, UnlockedBy: [Own, .. SubscriptionProducts.All]);

    private static ShelfAccess Access(bool on = true, bool sold = true, BookUnlock? recorded = null, bool boughtNow = false, bool grants = false, bool read = true) =>
        BookAccess.ShelfAccessOf(on, sold, recorded, boughtNow, grants, read);

    [Theory]
    [InlineData(BookUnlock.FromBefore)]
    [InlineData(BookUnlock.Free)]
    [InlineData(null)]
    public void ASoldUnboughtShelfBook_IsLocked_AsNeverSubscribed(BookUnlock? recorded)
    {
        Assert.Equal(ShelfAccess.LockedUnbought, Access(recorded: recorded));
    }

    [Fact]
    public void ASubscriptionRecord_IsStillLockedByLapse_WhenItEnds()
    {
        Assert.Equal(ShelfAccess.LockedByLapse, Access(recorded: BookUnlock.Subscription));
    }

    [Fact]
    public void ABookNotSold_IsAlwaysReadable()
    {
        Assert.Equal(ShelfAccess.Readable, Access(sold: false, recorded: BookUnlock.FromBefore)); // free listing, or no listing at all (an imported or own book)
        Assert.Equal(ShelfAccess.Readable, Access(sold: false, recorded: null));
    }

    [Fact]
    public void ASwitchOffOrUnknown_OpensEveryBook()
    {
        Assert.Equal(ShelfAccess.Readable, Access(on: false, recorded: BookUnlock.FromBefore));
        Assert.Equal(ShelfAccess.Readable, Access(on: false, recorded: null));
    }

    [Theory]
    [InlineData(BookUnlock.FromBefore)]
    [InlineData(BookUnlock.Free)]
    [InlineData(BookUnlock.Subscription)]
    [InlineData(null)]
    public void ABuyer_IsNeverLocked(BookUnlock? recorded)
    {
        Assert.Equal(ShelfAccess.Readable, Access(recorded: recorded, boughtNow: true)); // owned by its own product now, whatever the record says
    }

    [Fact]
    public void ABoughtRecord_StaysReadable_OfflineAndWithNothingOwnedNow()
    {
        Assert.Equal(ShelfAccess.Readable, Access(recorded: BookUnlock.Bought, boughtNow: false));
    }

    [Theory]
    [InlineData(BookUnlock.FromBefore)]
    [InlineData(BookUnlock.Free)]
    [InlineData(BookUnlock.Subscription)]
    [InlineData(null)]
    public void ARunningSubscription_OpensEveryShelfBook_AndLocksAgainWhenItEnds(BookUnlock? recorded)
    {
        Assert.Equal(ShelfAccess.Readable, Access(recorded: recorded, grants: true));
        Assert.NotEqual(ShelfAccess.Readable, Access(recorded: recorded, grants: false));
    }

    [Fact]
    public void ASoldBookWithNoRecord_IsReadableUntilAStoreReadHasCompleted_ThenLocked()
    {
        Assert.Equal(ShelfAccess.Readable, Access(recorded: null, read: false)); // updated and started offline: not locked by a read that never ran
        Assert.Equal(ShelfAccess.LockedUnbought, Access(recorded: null, read: true));
        Assert.Equal(ShelfAccess.Readable, Access(recorded: BookUnlock.FromBefore, read: false)); // an older build's buyer holds this record: open until a completed read stamps Bought (finding 1)
        Assert.Equal(ShelfAccess.LockedUnbought, Access(recorded: BookUnlock.FromBefore, read: true));
    }

    [Fact]
    public void LockedCount_CountsBothReasons()
    {
        Assert.Equal(2, BookAccess.LockedCount([ShelfAccess.LockedByLapse, ShelfAccess.LockedUnbought, ShelfAccess.Readable]));
    }

    [Fact]
    public void ALockedUnownedShelfBook_ShowsBuy_NeverDownloaded()
    {
        StoreCardPlan plan = BookAccess.Plan(true, Paid(), onShelf: true, None, None, "£0.89", StoreAnswer.Answered, lapsed: true);
        Assert.Equal((BookState.LockedByLapse, StoreAction.Buy, "£0.89"), (plan.State, plan.Action, plan.Price));
    }

    [Fact]
    public void BuyingALockedBook_OpensItAtOnce_WithNoNewDownload()
    {
        // Same shelf book, same record: only the owned set changes, so no file is fetched to unlock it.
        Assert.Equal(ShelfAccess.LockedUnbought, Access(recorded: BookUnlock.FromBefore, boughtNow: BookAccess.BoughtProduct(Paid(), None) is not null));
        var afterBuy = new HashSet<string> { Own };
        Assert.Equal(ShelfAccess.Readable, Access(recorded: BookUnlock.FromBefore, boughtNow: BookAccess.BoughtProduct(Paid(), afterBuy) is not null));
    }

    [Fact]
    public void RestorePurchases_StampsARealBuyerBought_AndNeverAnOthersBook()
    {
        var held = new Dictionary<string, BookUnlock> { ["fromBefore"] = BookUnlock.FromBefore, ["free"] = BookUnlock.Free, ["sub"] = BookUnlock.Subscription, ["bought"] = BookUnlock.Bought };
        string[] shelf = ["fromBefore", "free", "sub", "bought", "noRecordOwned", "noRecordNotOwned"];
        Dictionary<string, BookUnlock> changes = BookUnlockRecords.Stamp(held, shelf, new HashSet<string> { "fromBefore", "free", "sub", "bought", "noRecordOwned" }, readCompleted: true);
        Assert.Equal(BookUnlock.Bought, changes["fromBefore"]);
        Assert.Equal(BookUnlock.Bought, changes["free"]);
        Assert.Equal(BookUnlock.Bought, changes["sub"]);
        Assert.Equal(BookUnlock.Bought, changes["noRecordOwned"]); // a buyer with no record is stamped, so they stay open offline
        Assert.Equal(BookUnlock.FromBefore, changes["noRecordNotOwned"]);
        Assert.DoesNotContain("bought", changes.Keys); // already Bought: nothing to write
    }

    [Theory]
    [InlineData(BookUnlock.FromBefore)]
    [InlineData(BookUnlock.Free)]
    public void ABuyerFromAnOlderBuild_IsNotLockedBeforeTheFirstCompletedRead(BookUnlock recorded)
    {
        Assert.Equal(ShelfAccess.Readable, Access(recorded: recorded, read: false)); // cold start, offline: the owned set is unknown, the record is not proof of "not owned"
        Assert.Equal(ShelfAccess.LockedUnbought, Access(recorded: recorded, read: true)); // after a completed read an owner is already Bought
    }

    [Fact]
    public void StampFromRead_WritesNothing_FromASnapshotNoCompletedReadMade()
    {
        var held = new Dictionary<string, BookUnlock> { ["fromBefore"] = BookUnlock.FromBefore };
        string[] shelf = ["fromBefore", "noRecord"];
        Assert.Empty(BookUnlockRecords.StampFromRead(held, shelf, new HashSet<string>(), snapshotFromCompletedRead: false)); // empty cold-start snapshot, or an incomplete read after a good one: no FromBefore for an owner without a record
        Dictionary<string, BookUnlock> proven = BookUnlockRecords.StampFromRead(held, shelf, new HashSet<string> { "noRecord" }, snapshotFromCompletedRead: false);
        Assert.Equal(BookUnlock.Bought, proven["noRecord"]); // proven-owned data may still stamp Bought
        Assert.Single(proven);
        Assert.False(BookAccess.IsCompleteRead(reachable: true, incomplete: true, hasInternet: true, plansAnswered: true)); // the latest read decides: an incomplete one switches the FromBefore stamp off
        Assert.False(BookAccess.IsCompleteRead(reachable: false, incomplete: false, hasInternet: true, plansAnswered: true));
        Assert.False(BookAccess.IsCompleteRead(reachable: true, incomplete: false, hasInternet: false, plansAnswered: true)); // Slice 667: an offline empty read never locks, stamps or saves
        Assert.False(BookAccess.IsCompleteRead(reachable: true, incomplete: false, hasInternet: true, plansAnswered: false)); // Slice 754: silent about the plans: a subscriber's books must not lock as unbought
        Assert.True(BookAccess.IsCompleteRead(reachable: true, incomplete: false, hasInternet: true, plansAnswered: true));
        Dictionary<string, BookUnlock> done = BookUnlockRecords.StampFromRead(held, shelf, new HashSet<string> { "noRecord" }, snapshotFromCompletedRead: true);
        Assert.Equal(BookUnlock.Bought, done["noRecord"]);
        Assert.DoesNotContain("fromBefore", done.Keys);
    }

    [Fact]
    public void AfterAStampedRead_TheBuyerIsOpenAtAColdStart_WithTheFlagSetAndAnEmptySnapshot()
    {
        var held = new Dictionary<string, BookUnlock> { ["old"] = BookUnlock.FromBefore, ["none"] = BookUnlock.Free };
        Dictionary<string, BookUnlock> stamped = BookUnlockRecords.StampFromRead(held, ["old", "none", "noRecord"], new HashSet<string> { "old", "none", "noRecord" }, snapshotFromCompletedRead: true);
        foreach (string id in new[] { "old", "none", "noRecord" })
        {
            Assert.Equal(ShelfAccess.Readable, Access(recorded: stamped[id], boughtNow: false, read: true)); // next launch, offline: no snapshot, the persisted Bought record opens it
        }
    }

    [Fact]
    public void TheStamp_OnlyCoversBooksOnTheShelf_AndWaitsForTheFirstCompletedRead()
    {
        var held = new Dictionary<string, BookUnlock>();
        Assert.Empty(BookUnlockRecords.Stamp(held, ["a"], new HashSet<string>(), readCompleted: false)); // not owned, no read yet: stays open
        Assert.Equal(BookUnlock.Bought, BookUnlockRecords.Stamp(held, ["a"], new HashSet<string> { "a" }, readCompleted: false)["a"]);
        Assert.Empty(BookUnlockRecords.Stamp(held, [], new HashSet<string> { "off-shelf" }, readCompleted: true)); // an owned book that is not on the shelf gets no record
    }
}
