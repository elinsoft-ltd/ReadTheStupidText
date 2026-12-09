using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 555: the restore-purchases run's decisions, every branch (the arrival count itself is <see cref="StoreRowRestoreTests"/>).</summary>
public class StoreRestoreRulesTests
{
    private static readonly TimeSpan Fresh = TimeSpan.FromSeconds(5);

    [Fact]
    public void NoRequest_IsIgnored() =>
        Assert.Equal(RestoreRequestAction.Ignore, StoreRestoreRules.RequestAction(null, true, true, true, false));

    [Fact]
    public void RequestOffScreen_IsKeptForTheNextAppearing() =>
        Assert.Equal(RestoreRequestAction.Ignore, StoreRestoreRules.RequestAction(Fresh, false, true, true, false));

    [Fact]
    public void RequestOlderThanItsLifetime_IsDroppedSilently()
    {
        Assert.Equal(RestoreRequestAction.Expired, StoreRestoreRules.RequestAction(TimeSpan.FromSeconds(31), true, true, true, false));
        Assert.Equal(RestoreRequestAction.Run, StoreRestoreRules.RequestAction(StoreRestoreRules.RequestLifetime, true, true, true, false)); // exactly 30 s still counts
    }

    [Theory]
    [InlineData(false, true)] // the catalog is not loaded
    [InlineData(true, false)] // the grown-up gate is not met
    [InlineData(false, false)]
    public void RequestThatCannotRun_ShowsTheNotice(bool loaded, bool grownUp) =>
        Assert.Equal(RestoreRequestAction.ShowNotice, StoreRestoreRules.RequestAction(Fresh, true, loaded, grownUp, false));

    [Fact]
    public void RequestWhileARestoreRuns_IsAnsweredByIt() =>
        Assert.Equal(RestoreRequestAction.AlreadyRunning, StoreRestoreRules.RequestAction(Fresh, true, true, true, true));

    [Fact]
    public void RequestThatCanRun_Runs() =>
        Assert.Equal(RestoreRequestAction.Run, StoreRestoreRules.RequestAction(Fresh, true, true, true, false));

    [Fact]
    public void ReadThatFinished_UsesItsSnapshot() =>
        Assert.Equal(RestoreReadStep.UseSnapshot, StoreRestoreRules.ReadStep(true, false, false, true, false)); // done wins whatever else is true

    [Fact]
    public void ReadThatPassedItsCapWithTheCallRunning_WaitsForTheLateAnswer() =>
        Assert.Equal(RestoreReadStep.WaitForLateAnswer, StoreRestoreRules.ReadStep(false, true, true, false, true));

    [Fact]
    public void ReadThatPassedItsCapWithTheCallFinished_IsAFailure() =>
        Assert.Equal(RestoreReadStep.ShowNotice, StoreRestoreRules.ReadStep(false, true, false, false, true));

    [Theory]
    [InlineData(false, true, RestoreReadStep.ShowNotice)]
    [InlineData(true, true, RestoreReadStep.Nothing)] // left the tab
    [InlineData(false, false, RestoreReadStep.Nothing)] // the corner closed
    [InlineData(true, false, RestoreReadStep.Nothing)]
    public void ReadThatFailed_ShowsTheNoticeOnlyToSomeoneWatching(bool cancelled, bool grownUp, RestoreReadStep expected) =>
        Assert.Equal(expected, StoreRestoreRules.ReadStep(false, false, false, cancelled, grownUp));

    [Theory]
    [InlineData(false, true, true, false, RestoreSnapshotStep.Stop)] // no answer
    [InlineData(true, true, false, false, RestoreSnapshotStep.Stop)] // corner closed
    [InlineData(true, true, true, true, RestoreSnapshotStep.Stop)] // tab left
    [InlineData(true, false, true, false, RestoreSnapshotStep.ShowNotice)] // the store could not be reached
    [InlineData(true, true, true, false, RestoreSnapshotStep.PutOnShelf)]
    public void SnapshotStep_FollowsTheAnswerAndWhoIsWatching(bool hasSnapshot, bool reachable, bool grownUp, bool cancelled, RestoreSnapshotStep expected) =>
        Assert.Equal(expected, StoreRestoreRules.SnapshotStep(hasSnapshot, reachable, grownUp, cancelled));

    [Theory]
    [InlineData(true, false, RestoreFailureNotice.Offline)]
    [InlineData(false, false, RestoreFailureNotice.Server)]
    [InlineData(true, true, RestoreFailureNotice.None)]
    [InlineData(false, true, RestoreFailureNotice.None)]
    public void FailureNotice_OnlyANetworkErrorSaysOffline(bool network, bool cancelled, RestoreFailureNotice expected) =>
        Assert.Equal(expected, StoreRestoreRules.FailureNotice(network, cancelled));

    [Theory]
    [InlineData(false, true, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    public void LateFailure_ShowsTheNoticeOnlyWhileTheVisitLasts(bool cancelled, bool grownUp, bool expected) =>
        Assert.Equal(expected, StoreRestoreRules.LateFailureShowsNotice(cancelled, grownUp));

    [Theory]
    [InlineData(0, 2, false, false, 0, 0, 0)] // the catalog is empty but the store owns books: say nothing
    [InlineData(0, 0, true, false, 0, 0, 0)] // ... or a subscription runs
    public void ShelfLine_WithAnEmptyCatalogAndSomethingOwned_SaysNothing(int rows, int owned, bool subscription, bool catalogOwns, int arriving, int downloading, int arrived) =>
        Assert.Equal(RestoreLine.None, StoreRestoreRules.ShelfLine(rows, owned, subscription, catalogOwns, arriving, downloading, arrived));

    [Fact]
    public void ShelfLine_WithAnEmptyCatalogAndNothingOwned_IsNothingFound() =>
        Assert.Equal(RestoreLine.NothingFound, StoreRestoreRules.ShelfLine(0, 0, false, false, 0, 0, 0));

    [Fact]
    public void ShelfLine_OwnedBooksAllOnTheShelf_IsAllOnShelf()
    {
        Assert.Equal(RestoreLine.AllOnShelf, StoreRestoreRules.ShelfLine(3, 2, false, false, 0, 0, 0)); // the store's own list counts
        Assert.Equal(RestoreLine.AllOnShelf, StoreRestoreRules.ShelfLine(3, 0, false, true, 0, 0, 0)); // a book the catalog shows as bought counts
    }

    [Fact]
    public void ShelfLine_CountsArrivalsThroughLineFor()
    {
        Assert.Equal(RestoreLine.RestoredOne, StoreRestoreRules.ShelfLine(3, 1, false, true, 1, 0, 1));
        Assert.Equal(RestoreLine.RestoredMany, StoreRestoreRules.ShelfLine(3, 2, false, true, 3, 1, 2)); // 3 arriving, 1 already downloading: 2 fetched
        Assert.Equal(RestoreLine.None, StoreRestoreRules.ShelfLine(3, 2, false, true, 2, 0, 0)); // every book failed
        Assert.Equal(RestoreLine.SubscriptionBack, StoreRestoreRules.ShelfLine(3, 0, true, false, 0, 0, 0));
    }
}
