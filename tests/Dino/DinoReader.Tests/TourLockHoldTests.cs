using DinoReader.BookBuilder;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>
/// Slice 701 part D4, the owner's hard rule: the grown-up lock is never left open. The hold is a function of which tour surfaces are on screen (<see cref="TourLockHold"/>); every way out leaves it, so no flag can be forgotten.
/// </summary>
public class TourLockHoldTests
{
    [Fact]
    public void NothingOnScreenHoldsNothing()
    {
        Assert.False(new TourLockHold().Held);
    }

    [Fact]
    public void TheClockIsHeldThroughSetupAndTheLayerWithNoGapBetweenThem()
    {
        var hold = new TourLockHold();

        Assert.True(hold.Enter(TourSurface.Setup)); // the first setup page
        Assert.False(hold.Enter(TourSurface.Overlay)); // the layer comes up while setup is still held
        Assert.False(hold.Leave(TourSurface.Setup)); // setup is let go of: the layer still holds
        Assert.True(hold.Held);
        Assert.True(hold.Leave(TourSurface.Overlay)); // the only surface left: released
        Assert.False(hold.Held);
    }

    [Fact]
    public void AStepsOwnSurfaceHoldsWhileTheLayerIsNotUp()
    {
        var hold = new TourLockHold();
        hold.Enter(TourSurface.Overlay);

        hold.Enter(TourSurface.StepSurface); // T2 opened the menu
        hold.Leave(TourSurface.Overlay); // the layer went (the menu is in the way)

        Assert.True(hold.Held);
        Assert.True(hold.Leave(TourSurface.StepSurface)); // the menu closed
        Assert.False(hold.Held);
    }

    [Theory]
    [InlineData(TourSurface.Setup)]
    [InlineData(TourSurface.Overlay)]
    [InlineData(TourSurface.StepSurface)]
    [InlineData(TourSurface.BookOnItsWay)]
    public void EverySurfaceLeavesByItself_AndTwiceIsOnceNotNegative(TourSurface surface)
    {
        var hold = new TourLockHold();
        hold.Enter(surface);
        hold.Enter(surface); // a surface entered twice is one surface

        Assert.True(hold.Leave(surface));
        Assert.False(hold.Leave(surface));
        Assert.False(hold.Held);
    }

    [Fact]
    public void ClearLeavesEverySurfaceAtOnce_AppKilledPageGoneLockedErrorAndNavigationAllEndHere()
    {
        var hold = new TourLockHold();
        hold.Enter(TourSurface.Setup);
        hold.Enter(TourSurface.Overlay);
        hold.Enter(TourSurface.StepSurface);

        Assert.True(hold.Clear());
        Assert.False(hold.Held);
        Assert.False(hold.IsOn(TourSurface.Overlay));
        Assert.False(hold.Clear()); // nothing left to let go of
    }

    // The ways out the owner named, each as the state change the app makes for it; after every one the hold is gone and nothing else is needed to lock normally again.
    public static TheoryData<string> WaysOut() => new() { "book opened", "notification tap", "page disappears", "exception in the layer", "target not measurable", "shelf locked", "tour done" };

    [Theory]
    [MemberData(nameof(WaysOut))]
    public void EveryWayOutReleasesTheHold(string way)
    {
        var hold = new TourLockHold();
        hold.Enter(TourSurface.Overlay);
        hold.Enter(TourSurface.StepSurface);

        if (way == "target not measurable")
        {
            hold.Leave(TourSurface.Overlay); // the layer is taken down; the step surface is not open in this case
            hold.Leave(TourSurface.StepSurface);
        }
        else
        {
            hold.Clear();
        }

        Assert.False(hold.Held);
    }

    [Fact]
    public void TheAppHasOneHoldAndOneReleasePlace_SoNoTokenCanLeak()
    {
        string root = StarterBuilder.RepoRoot();
        string source = File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "Tour", "TourLock.cs"));
        string[] others = [.. Directory.GetFiles(Path.Combine(root, "src", "Dino", "DinoReader.App", "Tour"), "*.cs").Where(f => !f.EndsWith("TourLock.cs", StringComparison.Ordinal))];

        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(source, @"LockHolds\.Begin\(").Count);
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(source, @"State\.Held && unlocked && _token is null").Count); // taken in one place
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(source, @"!State\.Held && _token is not null").Count); // let go of in one place
        foreach (string file in others)
        {
            Assert.DoesNotContain("LockHolds.", File.ReadAllText(file)); // no other file of the tour takes a hold of its own
        }
    }
}
