using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 618: the first-unlock tip shows once, only with a book on the shelf, and also to someone who already uses the app (no key yet).
public class ShelfMenuTipRuleTests
{
    [Fact]
    public void FirstUnlock_WithBooks_Shows() =>
        Assert.True(ShelfMenuTipRule.ShouldShow(justUnlocked: true, bookCount: 3, alreadyShown: false));

    [Fact]
    public void SecondUnlock_DoesNotShow() =>
        Assert.False(ShelfMenuTipRule.ShouldShow(justUnlocked: true, bookCount: 3, alreadyShown: true));

    [Fact]
    public void EmptyShelf_Waits() =>
        Assert.False(ShelfMenuTipRule.ShouldShow(justUnlocked: true, bookCount: 0, alreadyShown: false));

    [Fact]
    public void ExistingUserWithNoKey_SeesItOnce()
    {
        var keys = new HashSet<string>();
        bool first = ShelfMenuTipRule.ShouldShow(true, 5, keys.Contains(ShelfMenuTipRule.ShownKey));
        keys.Add(ShelfMenuTipRule.ShownKey); // closing the tip sets the key
        bool second = ShelfMenuTipRule.ShouldShow(true, 5, keys.Contains(ShelfMenuTipRule.ShownKey));

        Assert.True(first);
        Assert.False(second);
    }

    [Fact]
    public void NotJustUnlocked_DoesNotShow() =>
        Assert.False(ShelfMenuTipRule.ShouldShow(justUnlocked: false, bookCount: 3, alreadyShown: false));

    [Theory]
    [InlineData(120, true)]   // well inside the band 80..680
    [InlineData(40, false)]   // above the fold or under the header
    [InlineData(95, false)]   // the ring would cross the top edge
    [InlineData(670, false)]  // the ring would cross the bottom edge
    [InlineData(900, false)]  // below the fold
    public void ButtonInViewport_NeedsTheWholeRingInsideTheBand(double centerY, bool expected) =>
        Assert.Equal(expected, ShelfMenuTipRule.ButtonInViewport(centerY, radius: 22, viewportTop: 80, viewportHeight: 600));

    [Fact]
    public void TheKeyIsTheOneTheSlicePins() =>
        Assert.Equal("dino.shelf.menu-tip.shown.v1", ShelfMenuTipRule.ShownKey);
}
