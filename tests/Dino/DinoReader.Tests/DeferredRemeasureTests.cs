using DinoReader.Core;

namespace DinoReader.Tests;

public sealed class DeferredRemeasureTests
{
    [Fact]
    public void AnArrangeThatAgreesWithTheMeasureAsksForNothing() =>
        Assert.False(new DeferredRemeasure().ShouldPost(189.2, 189, isWindows: false));

    [Fact]
    public void ADifferentWidthAsksOnce()
    {
        var gate = new DeferredRemeasure();

        Assert.True(gate.ShouldPost(200, 189, isWindows: false));
        Assert.False(gate.ShouldPost(200, 189, isWindows: false)); // still waiting: a second arrange adds no second post
    }

    [Fact]
    public void AfterThePostRanTheSameWidthIsNotAskedForAgain()
    {
        var gate = new DeferredRemeasure();
        Assert.True(gate.ShouldPost(200, 189, isWindows: false));
        gate.Posted();

        Assert.False(gate.ShouldPost(200, 189, isWindows: false)); // the measure did not follow: never a loop
    }

    [Fact]
    public void ANewWidthAfterThePostAsksAgain()
    {
        var gate = new DeferredRemeasure();
        Assert.True(gate.ShouldPost(200, 189, isWindows: false));
        gate.Posted();

        Assert.True(gate.ShouldPost(260, 200, isWindows: false));
    }

    [Fact]
    public void AMeasureAtTheSameWidthKeepsTheLoopGuard()
    {
        var gate = new DeferredRemeasure();
        Assert.True(gate.ShouldPost(180, 179.2, isWindows: false));
        gate.Posted();
        gate.Measured(179.2); // the measure did not follow the arrange

        Assert.False(gate.ShouldPost(180, 179.2, isWindows: false));
    }

    [Fact]
    public void ARecycledCellMeasuredAtAnotherWidthMayAskForTheSameArrangeWidthAgain()
    {
        var gate = new DeferredRemeasure();
        Assert.True(gate.ShouldPost(180, 179.2, isWindows: false));
        gate.Posted();
        gate.Measured(150); // reused at another size

        Assert.True(gate.ShouldPost(180, 150, isWindows: false));
    }

    [Fact]
    public void AResetForgetsAWaitingRequest()
    {
        var gate = new DeferredRemeasure();
        Assert.True(gate.ShouldPost(200, 189, isWindows: false));
        gate.Reset();

        Assert.True(gate.ShouldPost(200, 189, isWindows: false));
    }

    [Fact]
    public void WindowsLayoutRoundingAsksForNothing() =>
        Assert.False(new DeferredRemeasure().ShouldPost(190, 189, isWindows: true));
}

public sealed class ShelfPurchaseRefreshTests
{
    private static readonly DateTimeOffset End = new(2026, 12, 11, 0, 0, 0, TimeSpan.Zero);

    private static SubscriptionRecord Record(SubscriptionState state, DateTimeOffset? ends) =>
        new(state, ends, End, "yearly");

    [Fact]
    public void SameLockedKeyKeepsTheTilesWhateverTabShows()
    {
        Assert.Equal(ShelfPurchaseAction.Keep, ShelfPurchaseRefresh.Decide("a=1", "a=1", shelfFree: true));
        Assert.Equal(ShelfPurchaseAction.Keep, ShelfPurchaseRefresh.Decide("a=1", "a=1", shelfFree: false));
    }

    [Fact]
    public void ChangedKeyWhileTheShelfIsNotFreeIsOwed() =>
        Assert.Equal(ShelfPurchaseAction.Owed, ShelfPurchaseRefresh.Decide("a=1", "", shelfFree: false));

    [Fact]
    public void ChangedKeyOnAFreeShelfRebuilds() =>
        Assert.Equal(ShelfPurchaseAction.Rebuild, ShelfPurchaseRefresh.Decide("", "a=1", shelfFree: true));

    [Fact]
    public void ASecondChangedWhileARebuildRunsStartsNoSecondRebuildAndRepeatsOnce()
    {
        var gate = new LockedRebuildGate();
        Assert.True(gate.TryBegin()); // the first Changed starts the rebuild
        gate.StartRound();

        Assert.False(gate.TryBegin()); // the Worker's answer arrives while it runs: no second direct rebuild

        Assert.True(gate.ShouldRepeat(keyStillDiffers: true)); // the running one goes round once more (latest wins)
        gate.StartRound();
        Assert.False(gate.ShouldRepeat(keyStillDiffers: true)); // and only once
    }

    [Fact]
    public void AnAnswerThatRepeatsTheRecordRaisesNoChange()
    {
        SubscriptionRecord record = Record(SubscriptionState.Active, End);

        Assert.False(SubscriptionChangeRule.Differs(true, true, record, record with { CheckedAt = End.AddMinutes(1) }));
    }

    [Fact]
    public void ARealChangeRaisesOne()
    {
        Assert.True(SubscriptionChangeRule.Differs(false, true, Record(SubscriptionState.Expired, End), Record(SubscriptionState.Active, End)));
        Assert.True(SubscriptionChangeRule.Differs(true, true, Record(SubscriptionState.Active, End), Record(SubscriptionState.Active, End.AddDays(30))));
        Assert.True(SubscriptionChangeRule.Differs(true, true, null, Record(SubscriptionState.Active, End)));
    }

    // Slice 777 part B: the trial's reminder is set, and taken away, by the change that follows the Worker's answer.
    [Fact]
    public void ACancelAndAConfirmedTrialRaiseOne_AndAPaidPlanConfirmedAgainDoesNot()
    {
        SubscriptionRecord trial = Record(SubscriptionState.Trial, End);
        SubscriptionRecord active = Record(SubscriptionState.Active, End);

        Assert.True(SubscriptionChangeRule.Differs(true, true, trial, trial with { Confirmed = true }));
        Assert.True(SubscriptionChangeRule.Differs(true, true, trial with { Confirmed = true }, trial with { Confirmed = true, AutoRenewOff = true }));
        Assert.False(SubscriptionChangeRule.Differs(true, true, trial with { Confirmed = true }, trial with { Confirmed = true }));
        Assert.False(SubscriptionChangeRule.Differs(true, true, trial with { Confirmed = true }, trial)); // the next device read: nothing to tell
        Assert.False(SubscriptionChangeRule.Differs(true, true, active, active with { Confirmed = true })); // every start of a paying reader
    }
}
