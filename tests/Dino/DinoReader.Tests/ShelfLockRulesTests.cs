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
}
