using DinoReader.Core;

namespace DinoReader.Tests;

public sealed class OwedShelfRebuildTests
{
    [Fact]
    public void AChangeOnAFreeShelfRunsAtOnceAndOwesNothing()
    {
        var owed = new OwedShelfRebuild();

        Assert.True(owed.Request(shelfFree: true));
        Assert.False(owed.IsOwed);
    }

    [Fact]
    public void AChangeWhileASheetIsOpenIsOwedAndRunsOnceWhenTheShelfIsFree()
    {
        var owed = new OwedShelfRebuild();

        Assert.False(owed.Request(shelfFree: false));
        Assert.False(owed.TakeIfFree(shelfFree: false)); // the sheet is still open
        Assert.True(owed.TakeIfFree(shelfFree: true)); // the sheet closed: the rebuild runs now
        Assert.False(owed.TakeIfFree(shelfFree: true)); // and only once
    }

    // The page's one predicate, with the two inputs the Slice 601 reviews added: whether the book list shows and whether a sheet row's action runs.
    private static bool Free(bool listVisible, bool sheetActionRunning) =>
        ShelfPageRules.FreeForSwap(busy: false, sheetVisible: false, reorderVisible: false, modalCount: 0, topPageIsShelf: true, listVisible, sheetActionRunning);

    [Fact]
    public void AChangeWhileTheListIsHiddenIsOwedAndRebuildsOnceWhenBooksIsShown()
    {
        var owed = new OwedShelfRebuild();

        // The change arrives while the Store tab hides the list: owed, nothing runs.
        Assert.Equal(ShelfPurchaseAction.Owed, ShelfPurchaseRefresh.Decide("a", "b", Free(listVisible: false, sheetActionRunning: false)));
        Assert.False(owed.Request(Free(listVisible: false, sheetActionRunning: false)));
        Assert.False(owed.TakeIfFree(Free(listVisible: false, sheetActionRunning: false)));

        // Books is shown (ApplyTab): the key still differs and the shelf is free, so the rebuild runs, once.
        Assert.True(owed.Request(Free(listVisible: true, sheetActionRunning: false)));
        Assert.False(owed.TakeIfFree(Free(listVisible: true, sheetActionRunning: false)));
    }

    [Fact]
    public void AChangeWhileASheetActionRunsRebuildsOnceWhenTheActionEnds()
    {
        var owed = new OwedShelfRebuild();

        // The sheet is hidden, nothing is busy yet, but the row's action runs: not free.
        Assert.Equal(ShelfPurchaseAction.Owed, ShelfPurchaseRefresh.Decide("a", "b", Free(listVisible: true, sheetActionRunning: true)));
        Assert.False(owed.Request(Free(listVisible: true, sheetActionRunning: true)));
        Assert.False(owed.TakeIfFree(Free(listVisible: true, sheetActionRunning: true)));

        // The action ends (the helper's finally asks again): one rebuild.
        Assert.True(owed.TakeIfFree(Free(listVisible: true, sheetActionRunning: false)));
        Assert.False(owed.TakeIfFree(Free(listVisible: true, sheetActionRunning: false)));
    }

    [Fact]
    public void AMinuteTickWhileTheListIsHiddenRunsNothing()
    {
        var owed = new OwedShelfRebuild();

        for (int tick = 0; tick < 3; tick++)
        {
            Assert.False(owed.Request(Free(listVisible: false, sheetActionRunning: false))); // each tick finds the key differing and the list hidden
        }

        Assert.True(owed.IsOwed); // held, not run
        Assert.True(owed.TakeIfFree(Free(listVisible: true, sheetActionRunning: false))); // Books returns: exactly one rebuild
        Assert.False(owed.TakeIfFree(Free(listVisible: true, sheetActionRunning: false)));
    }

    [Fact]
    public void NothingOwedMeansNothingToRun() => Assert.False(new OwedShelfRebuild().TakeIfFree(shelfFree: true));

    [Fact]
    public void ALaterChangeOnAFreeShelfClearsTheDebtBecauseItRebuildsEverything()
    {
        var owed = new OwedShelfRebuild();
        owed.Request(shelfFree: false);

        Assert.True(owed.Request(shelfFree: true));
        Assert.False(owed.TakeIfFree(shelfFree: true));
    }
}
