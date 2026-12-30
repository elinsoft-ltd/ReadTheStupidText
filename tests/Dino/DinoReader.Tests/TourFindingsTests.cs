using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 701 part D review findings: T1 that cannot be completed (4).</summary>
public class TourFindingsTests
{
    [Fact]
    public void T1IsNotJudgedBeforeTheStoreLoaded()
    {
        Assert.False(new TourFreeBook().Landed(new TourFreeShelf(2, true, false)));
    }

    [Fact]
    public void AFreeBookLandingByAnyRouteCompletesT1()
    {
        var free = new TourFreeBook();

        Assert.False(free.Landed(new TourFreeShelf(0, false, true)));
        Assert.True(free.Landed(new TourFreeShelf(1, false, true)));
    }

    [Fact]
    public void AFreeBookAlreadyThereWithNoFreeRowOnTheFrontStoreCompletesT1()
    {
        Assert.True(new TourFreeBook().Landed(new TourFreeShelf(1, true, true)));
    }

    [Fact]
    public void ARowMissingOnlyBecauseTheStoreTabIsHiddenDoesNotCompleteT1()
    {
        Assert.False(new TourFreeBook().Landed(new TourFreeShelf(1, false, true)));
    }

    [Fact]
    public void AFreeBookAlreadyThereWithARowStillWaitsForTheTap()
    {
        Assert.False(new TourFreeBook().Landed(new TourFreeShelf(1, false, true)));
    }

    [Fact]
    public void TheStoreIsPulledToTheFrontOncePerRun()
    {
        var pull = new TourPullOnce();

        Assert.True(pull.TryPull(TourStep.FreeBook));
        Assert.False(pull.TryPull(TourStep.FreeBook));
        pull.Reset();
        Assert.True(pull.TryPull(TourStep.FreeBook));
    }

    [Fact]
    public void PollingBacksOffAndIsCapped()
    {
        Assert.Equal(TourPoll.BaseMilliseconds, TourPoll.DelayMilliseconds(0));
        Assert.True(TourPoll.DelayMilliseconds(8) > TourPoll.DelayMilliseconds(4));
        Assert.Equal(TourPoll.MaxMilliseconds, TourPoll.DelayMilliseconds(50));
    }
}
