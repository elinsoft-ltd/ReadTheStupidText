using DinoReader.Core;

namespace DinoReader.Tests;

public class ShelfLockRulesTests
{
    [Theory]
    [InlineData(LockReason.Timer, ShelfLockMessage.LockedAgain)]
    [InlineData(LockReason.ByHand, ShelfLockMessage.LockedByHand)]
    [InlineData(null, ShelfLockMessage.None)]
    public void The_message_follows_why_it_locked(LockReason? reason, ShelfLockMessage expected) =>
        Assert.Equal(expected, ShelfLockRules.MessageFor(reason));

    [Theory]
    [InlineData(LockReason.Timer, LockArea.Store, ShelfLockMessage.LockedAgainStore)]
    [InlineData(LockReason.Timer, LockArea.GrownUp, ShelfLockMessage.LockedAgain)]
    [InlineData(LockReason.Timer, LockArea.None, ShelfLockMessage.LockedAgain)]
    [InlineData(LockReason.ByHand, LockArea.Store, ShelfLockMessage.LockedByHand)]
    [InlineData(null, LockArea.Store, ShelfLockMessage.None)]
    public void The_timers_message_says_two_minutes_after_the_store(LockReason? reason, LockArea area, ShelfLockMessage expected) =>
        Assert.Equal(expected, ShelfLockRules.MessageFor(reason, area));

    [Fact]
    public void A_reason_the_shelf_does_not_know_yet_still_says_locked() =>
        Assert.Equal(ShelfLockMessage.LockedByHand, ShelfLockRules.MessageFor((LockReason)99));

    [Fact]
    public void A_book_that_is_not_locked_has_no_price_and_asks_nothing()
    {
        bool asked = false;
        string? price = ShelfLockRules.LockedBookPrice(false, "id", _ => { asked = true; return null; }, new Dictionary<string, string>());

        Assert.Null(price);
        Assert.False(asked);
    }

    [Fact]
    public void A_locked_book_without_a_store_id_has_no_price() =>
        Assert.Null(ShelfLockRules.LockedBookPrice(true, null, _ => null, new Dictionary<string, string>()));

    [Fact]
    public void A_locked_book_the_store_does_not_list_has_no_price() =>
        Assert.Null(ShelfLockRules.LockedBookPrice(true, "id", _ => null, new Dictionary<string, string>()));

    [Fact]
    public void The_key_is_equal_until_a_lock_or_a_price_changes()
    {
        string a = ShelfLockRules.LockedKey([("x", "1.99"), ("y", null)]);

        Assert.Equal(a, ShelfLockRules.LockedKey([("x", "1.99"), ("y", null)]));
        Assert.NotEqual(a, ShelfLockRules.LockedKey([("x", "2.99"), ("y", null)]));
        Assert.NotEqual(a, ShelfLockRules.LockedKey([("x", "1.99")]));
        Assert.Equal(string.Empty, ShelfLockRules.LockedKey([]));
    }

    [Fact]
    public void A_second_start_while_running_is_refused_and_wants_one_more()
    {
        var gate = new LockedRebuildGate();

        Assert.True(gate.TryBegin());
        Assert.False(gate.TryBegin());

        gate.StartRound(); // the wanted mark is cleared at the top of a round, so ask again
        Assert.False(gate.TryBegin());
        Assert.True(gate.ShouldRepeat(keyStillDiffers: true));
        Assert.False(gate.ShouldRepeat(keyStillDiffers: false));
    }

    [Fact]
    public void Without_a_second_request_the_rebuild_does_not_repeat()
    {
        var gate = new LockedRebuildGate();
        gate.TryBegin();
        gate.StartRound();

        Assert.False(gate.ShouldRepeat(keyStillDiffers: true));
    }

    [Fact]
    public void After_the_end_a_new_rebuild_may_start()
    {
        var gate = new LockedRebuildGate();
        gate.TryBegin();
        gate.End();

        Assert.False(gate.IsRunning);
        Assert.True(gate.TryBegin());
    }

    // Slice 754 part D: Buy on a locked book. A downloaded book has its own new id; the store knows it by its source id.
    private const string StoreId = "store-id";
    private const string OwnProduct = "book.store-id";

    private static Story ShelfStory() => new(
        "shelf-id", "T", "en", DateTimeOffset.UnixEpoch, [new StoryPage("Hi")], [], CoverStyle.Picture, 0, "", SourceId: StoreId);

    private static StoreItem Sold(string id, params string[] products) =>
        new(id, "T", "en", 1, 1, 1, 1, null, "url", Sale: BookSale.Paid, UnlockedBy: products);

    private static StoreItem Listed() => Sold(StoreId, OwnProduct, SubscriptionProducts.Yearly);

    private static StoreItem Other() => Sold("other", "book.other");

    private static StoreItem? Unknown(string id) => null;

    [Theory]
    [InlineData(BookUnlock.Subscription, ShelfAccess.LockedByLapse)]
    [InlineData(BookUnlock.FromBefore, ShelfAccess.LockedUnbought)]
    [InlineData(BookUnlock.Free, ShelfAccess.LockedUnbought)]
    public void A_locked_book_is_found_by_its_store_id_bought_and_opens_on_the_shelf(BookUnlock record, ShelfAccess locked)
    {
        Story story = ShelfStory();
        ShelfAccess Access(bool boughtNow) => BookAccess.ShelfAccessOf(true, true, record, boughtNow, subscriptionGrants: false, readCompleted: true);
        Assert.Equal(locked, Access(false));

        ShelfBuy buy = ShelfBuy.Of(story, [Other(), Listed()], [], Unknown);

        Assert.Equal(ShelfBuyEnd.Buy, buy.End);
        Assert.Equal(OwnProduct, buy.Product);
        Assert.Contains(buy.Listed, item => item.Id == StoreId);

        // What the shelf does once the account owns that product: readable, so the locked tiles' key changes and the rebuild a running Buy owes happens when it ends.
        bool boughtNow = BookAccess.BoughtProduct(Listed(), new HashSet<string> { buy.Product! }) is not null;
        Assert.Equal(ShelfAccess.Readable, Access(boughtNow));
        var owed = new OwedShelfRebuild();
        ShelfPurchaseAction action = ShelfPurchaseRefresh.Decide(ShelfLockRules.LockedKey([(story.Id, null)]), ShelfLockRules.LockedKey([]), shelfFree: false);
        Assert.Equal(ShelfPurchaseAction.Owed, action);
        Assert.False(owed.Request(action == ShelfPurchaseAction.Rebuild));
        Assert.True(owed.TakeIfFree(true));
    }

    [Fact]
    public void A_failed_list_sells_the_book_the_phone_already_knows()
    {
        ShelfBuy buy = ShelfBuy.Of(ShelfStory(), [], [], id => id == StoreId ? Listed() : null);

        Assert.Equal((ShelfBuyEnd.Buy, OwnProduct), (buy.End, buy.Product));
        Assert.Equal(StoreId, Assert.Single(buy.Listed).Id);
    }

    [Fact]
    public void A_failed_list_sells_the_book_from_the_saved_list()
    {
        ShelfBuy buy = ShelfBuy.Of(ShelfStory(), [], [Other(), Listed()], Unknown);

        Assert.Equal((ShelfBuyEnd.Buy, OwnProduct), (buy.End, buy.Product));
        Assert.Equal([StoreId, "other"], buy.Listed.Select(item => item.Id));
    }

    [Fact]
    public void A_failed_list_and_a_book_nobody_knows_is_a_store_that_cannot_be_reached()
    {
        ShelfBuy buy = ShelfBuy.Of(ShelfStory(), [], [Other()], Unknown);

        Assert.Equal((ShelfBuyEnd.StoreUnreachable, null), (buy.End, buy.Product));
    }

    [Fact]
    public void A_book_the_stores_list_leaves_out_is_not_for_sale_even_when_the_phone_remembers_it()
    {
        ShelfBuy buy = ShelfBuy.Of(ShelfStory(), [Other()], [Listed()], _ => Listed());

        Assert.Equal((ShelfBuyEnd.NotForSale, null), (buy.End, buy.Product));
    }

    [Fact]
    public void A_listed_book_with_no_product_of_its_own_is_not_for_sale()
    {
        ShelfBuy buy = ShelfBuy.Of(ShelfStory(), [Sold(StoreId, SubscriptionProducts.Yearly)], [], Unknown);

        Assert.Equal((ShelfBuyEnd.NotForSale, null), (buy.End, buy.Product));
    }
}
