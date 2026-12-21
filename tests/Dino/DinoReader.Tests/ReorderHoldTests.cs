using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 665: a press held still for 500 ms is a drag; a touch that moves first is a swipe.
public sealed class ReorderHoldTests
{
    [Fact]
    public void Holding_is_half_a_second() => Assert.Equal(500, ReorderHold.HoldMs);

    [Fact]
    public void Hold_in_seconds_matches_milliseconds() => Assert.Equal(0.5, ReorderHold.HoldSeconds);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(200, 3)]
    [InlineData(499, 7.9)]
    public void Still_and_too_early_is_waiting(long heldMs, double movedDp) =>
        Assert.Equal(ReorderHoldVerdict.Waiting, ReorderHold.Decide(heldMs, movedDp));

    [Theory]
    [InlineData(100, 8)]
    [InlineData(499, 40)]
    [InlineData(0, 8.1)]
    public void Moved_before_the_hold_is_a_swipe(long heldMs, double movedDp) =>
        Assert.Equal(ReorderHoldVerdict.Swipe, ReorderHold.Decide(heldMs, movedDp));

    [Theory]
    [InlineData(500, 0)]
    [InlineData(600, 4)]
    [InlineData(500, 7.9)]
    public void Still_for_the_hold_is_a_drag(long heldMs, double movedDp) =>
        Assert.Equal(ReorderHoldVerdict.Drag, ReorderHold.Decide(heldMs, movedDp));

    [Fact]
    public void A_bigger_platform_slop_is_honoured() =>
        Assert.Equal(ReorderHoldVerdict.Drag, ReorderHold.Decide(500, 9, slopDp: 12));

    [Fact]
    public void Space_released_is_the_reorder_hold_end_and_only_there()
    {
        Assert.Equal(DinoKeyAction.ReorderHoldEnd, DinoKeyMap.Resolve(DinoKey.Space, DinoScreen.Reorder, false, keyDown: false));
        Assert.Equal(DinoKeyAction.None, DinoKeyMap.Resolve(DinoKey.Space, DinoScreen.Corner, false, keyDown: false));
    }
}
