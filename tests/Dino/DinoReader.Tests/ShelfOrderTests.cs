using DinoReader.Core;

namespace DinoReader.Tests;

public sealed class ShelfOrderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "dino-order-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static Story Make(string id, int day) => new(
        id, id, "en", new DateTimeOffset(2026, 10, day, 0, 0, 0, TimeSpan.Zero),
        [new StoryPage("Text.")], [], CoverStyle.Colour, 0, "F1", SourceId: StoryIds.New()); // a store book: the library never lists an own one (Slice 278 A3)

    [Fact]
    public void NewBooksComeFirstThenStoredOrderAndGoneIdsAreDropped()
    {
        string[] shelf = ["new1", "b", "new2", "a"];

        List<string> ordered = ShelfOrder.Apply(shelf, id => id, ["a", "gone", "b"]);

        Assert.Equal(["new1", "new2", "a", "b"], ordered);
    }

    [Fact]
    public void NoStoredOrderKeepsTodaysOrder() =>
        Assert.Equal(["x", "y"], ShelfOrder.Apply(["x", "y"], id => id, []));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void NoTextIsAnEmptyOrder(string? json) =>
        Assert.Empty(ShelfOrder.Parse(json));

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"a\":1}")]
    public void CorruptTextSignalsAnUnreadableFile(string json) =>
        Assert.Throws<ShelfOrderUnreadableException>(() => ShelfOrder.Parse(json));

    [Fact]
    public void SerializeThenParseRoundTrips() =>
        Assert.Equal(["a", "b"], ShelfOrder.Parse(ShelfOrder.Serialize(["a", "b"])));

    [Fact]
    public async Task TheLibraryListsInTheSavedOrderAndALaterBookGoesFirst()
    {
        var library = new FileStoryLibrary(_root);
        string a = StoryIds.New();
        string b = StoryIds.New();
        string c = StoryIds.New();
        await library.AddAsync(Make(a, 1));
        await library.AddAsync(Make(b, 2));
        await library.AddAsync(Make(c, 3));
        Assert.Equal([c, b, a], (await library.ListAsync()).Select(s => s.Id));

        await library.SaveOrderAsync([a, c, b]);
        Assert.Equal([a, c, b], (await library.ListAsync()).Select(s => s.Id));

        await Assert.ThrowsAsync<ArgumentException>(() => library.SaveOrderAsync([c, "../evil", a]));
        Assert.Equal([a, c, b], (await library.ListAsync()).Select(s => s.Id)); // the refused save wrote nothing

        string d = StoryIds.New();
        await library.AddAsync(Make(d, 4));
        Assert.Equal([d, a, c, b], (await library.ListAsync()).Select(s => s.Id));
    }

    [Fact]
    public void MoveToSlotPutsTheBookAtTheSlotAmongTheOthers()
    {
        Assert.Equal(["b", "c", "d", "a"], ShelfOrder.MoveToSlot(["a", "b", "c", "d"], "a", 3));
        Assert.Equal(["b", "a", "c", "d"], ShelfOrder.MoveToSlot(["a", "b", "c", "d"], "a", 1));
        Assert.Equal(["d", "a", "b", "c"], ShelfOrder.MoveToSlot(["a", "b", "c", "d"], "d", -5));
    }

    [Fact]
    public async Task ARemovedBookThatComesBackGoesFirstNotToItsOldSlot()
    {
        var library = new FileStoryLibrary(_root);
        string a = StoryIds.New();
        string b = StoryIds.New();
        string c = StoryIds.New();
        await library.AddAsync(Make(a, 1));
        await library.AddAsync(Make(b, 2));
        await library.AddAsync(Make(c, 3));
        await library.SaveOrderAsync([a, b, c]);

        await library.DeleteAsync(a);
        await library.AddAsync(Make(a, 1));

        Assert.Equal([a, b, c], (await library.ListAsync()).Select(s => s.Id));
        await library.SaveOrderAsync([b, c, a]);
        await library.DeleteAsync(c);
        await library.AddAsync(Make(c, 3));
        Assert.Equal([c, b, a], (await library.ListAsync()).Select(s => s.Id));
    }

    [Fact]
    public async Task ANewCopyOfABookKeepsTheOldOnesPlaceInTheSavedOrder()
    {
        var library = new FileStoryLibrary(_root);
        string a = StoryIds.New();
        string b = StoryIds.New();
        string c = StoryIds.New();
        await library.AddAsync(Make(a, 1));
        await library.AddAsync(Make(b, 2));
        await library.AddAsync(Make(c, 3));
        await library.SaveOrderAsync([a, b, c]);

        string copy = StoryIds.New(); // the swap: the new copy is imported, takes the place, then the old one goes
        await library.AddAsync(Make(copy, 2));
        await library.ReplaceInOrderAsync(b, copy);
        await library.DeleteAsync(b);

        Assert.Equal([a, copy, c], (await library.ListAsync()).Select(s => s.Id));
    }

    [Fact]
    public void ReplaceLeavesTheOrderAloneWhenTheOldBookIsNotListedOrTheNewOneAlreadyHasAPlace()
    {
        Assert.Equal(["a", "b"], ShelfOrder.Replace(["a", "b"], "gone", "new"));
        Assert.Equal(["new", "old"], ShelfOrder.Replace(["new", "old"], "old", "new"));
    }

    [Fact]
    public async Task ACorruptOrderFileLeavesTodaysOrder()
    {
        var library = new FileStoryLibrary(_root);
        string a = StoryIds.New();
        string b = StoryIds.New();
        await library.AddAsync(Make(a, 1));
        await library.AddAsync(Make(b, 2));
        await File.WriteAllTextAsync(Path.Combine(_root, ShelfOrder.FileName), "}{", TestContext.Current.CancellationToken);

        Assert.Equal([b, a], (await library.ListAsync()).Select(s => s.Id));
    }
}

public class ShelfOrderGridTests
{
    private static readonly ShelfOrderGrid Grid = new(3, 100, 150, 10, 20, 5, 7);

    [Theory]
    [InlineData(0, 5, 7)]
    [InlineData(2, 225, 7)]
    [InlineData(3, 5, 177)]
    [InlineData(4, 115, 177)]
    public void OriginIsRowAndColumnFromTheTopLeft(int index, double x, double y) =>
        Assert.Equal((x, y), Grid.Origin(index));

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(120, 20, 1)]
    [InlineData(300, 20, 2)]
    [InlineData(60, 200, 3)]
    [InlineData(900, 900, 4)]
    [InlineData(-50, -50, 0)]
    public void SlotAtFindsTheSpotUnderAPointAndClampsToTheLastBook(double x, double y, int slot) =>
        Assert.Equal(slot, Grid.SlotAt(x, y, 5));

    [Fact]
    public void MergeShownKeepsBooksNotOnScreenAfterTheirOldNeighbour() =>
        Assert.Equal(["h0", "c", "a", "h1", "b"], ShelfOrder.MergeShown(["h0", "a", "h1", "b", "c"], ["c", "a", "b"]));

    [Fact]
    public void MergeShownDropsARepeatedShownId() =>
        Assert.Equal(["b", "c", "a"], ShelfOrder.MergeShown(["a", "b", "c"], ["b", "a", "b"]));

    [Fact]
    public void MergeShownDropsARepeatedStoredId() =>
        Assert.Equal(["b", "a", "x"], ShelfOrder.MergeShown(["a", "x", "x"], ["b", "a"]));

    [Fact]
    public void MergeShownWithNothingStoredIsTheShownOrder() =>
        Assert.Equal(["b", "a"], ShelfOrder.MergeShown([], ["b", "a"]));

    [Fact]
    public void FitSplitsTheWidthIntoEqualWholeDpTiles()
    {
        ShelfOrderGrid fit = ShelfOrderGrid.Fit(360, 3, 14, 12, 12, 36, 7);

        Assert.Equal(102, fit.TileWidth); // 102.67 floored to whole dp
        Assert.Equal((15, 17), fit.Origin(0)); // the 2 dp left over by flooring is shared: 1 dp more on the left; the row starts 17 down, the room a lifted cover needs (Slice 746 b)
    }

    [Theory]
    [InlineData(300, 300, 100)]
    [InlineData(300, 400, 100)]
    [InlineData(1, 14, 14)]
    public void FitGivesAtLeastAMinimalTileWhenTheMarginsLeaveNoRoom(double width, double side, double right)
    {
        ShelfOrderGrid fit = ShelfOrderGrid.Fit(width, 3, side, right, 12, 12, 36, 7);

        Assert.Equal(ShelfOrderGrid.MinTileWidth, fit.TileWidth);
        Assert.True(fit.TileHeight > 0);
    }

    [Fact]
    public void FitWithDifferentSidesKeepsTheLeftAndRightMarginsApart()
    {
        ShelfOrderGrid fit = ShelfOrderGrid.Fit(362, 3, 16, 26, 12, 12, 36, 7);

        Assert.Equal(98, fit.TileWidth); // (362 - 16 - 26 - 24) / 3 = 98.67 floored
        Assert.Equal((17, 17), fit.Origin(0)); // 2 dp spare after flooring: 1 more on the left; 17 down for a lifted cover (Slice 746 b)
    }

    [Fact]
    public void FitWithATopInsetStartsTheFirstRowThere()
    {
        ShelfOrderGrid fit = ShelfOrderGrid.Fit(362, 3, 16, 26, 30, 12, 12, 36, 7);

        Assert.Equal((17, 30), fit.Origin(0)); // a top inset above the lift room is kept as it is (the rail's 14 is below it since Slice 746 b: 17)
    }

    // Slice 746 b: a lifted cover grows 10% about its centre and rises 10 dp, so the first row keeps that much room above it or the scroll area's top edge cuts the book.
    [Theory]
    [InlineData(360, 0)]
    [InlineData(1000, 0)]
    [InlineData(362, 14)]
    public void FitKeepsRoomAboveTheFirstRowForALiftedCover(double width, double top)
    {
        ShelfOrderGrid fit = ShelfOrderGrid.Fit(width, 3, 16, 26, top, 12, 12, 36, 7);
        double cover = fit.TileHeight - 7 - 36;

        Assert.True(fit.Origin(0).Y >= ShelfOrderGrid.LiftOverhang(cover));
        double liftedTop = fit.Origin(0).Y + (cover / 2) - (cover * ShelfOrderGrid.LiftScale / 2) - ShelfOrderGrid.LiftRise;
        Assert.True(liftedTop >= 0, $"the lifted cover starts at {liftedTop}, above the scroll area");
    }

    [Fact]
    public void ATallerTopInsetThanTheLiftNeedsIsKept() =>
        Assert.Equal(60, ShelfOrderGrid.Fit(360, 3, 16, 16, 60, 12, 12, 36, 7).Origin(0).Y);

    [Fact]
    public void TheSlotMathsFollowTheRoomAboveTheFirstRow()
    {
        ShelfOrderGrid fit = ShelfOrderGrid.Fit(360, 3, 16, 16, 0, 12, 12, 36, 7);
        (double x, double y) = fit.Origin(4);

        Assert.Equal(4, fit.SlotAt(x + 1, y + 1, 6));
        Assert.Equal(0, fit.SlotAt(fit.Origin(0).X + 1, 0, 6)); // above the first row: still the first slot
        Assert.Equal(fit.Origin(0).Y + (2 * (fit.TileHeight + 12)) - 12, fit.ContentHeight(6));
    }

    [Fact]
    public void ContentHeightEndsAtTheLastRow() =>
        Assert.Equal(7 + (2 * 170) - 20, Grid.ContentHeight(5));
}

public class ShelfOrderKeysTests
{
    [Theory]
    [InlineData(DinoKey.Escape, DinoKeyAction.ReorderCancel)]
    [InlineData(DinoKey.Enter, DinoKeyAction.ReorderDone)]
    [InlineData(DinoKey.Space, DinoKeyAction.ReorderToggle)]
    [InlineData(DinoKey.Left, DinoKeyAction.ReorderLeft)]
    [InlineData(DinoKey.Right, DinoKeyAction.ReorderRight)]
    [InlineData(DinoKey.Up, DinoKeyAction.ReorderUp)]
    [InlineData(DinoKey.Down, DinoKeyAction.ReorderDown)]
    [InlineData(DinoKey.Digit1, DinoKeyAction.None)]
    public void ReorderScreenKeys(DinoKey key, DinoKeyAction expected) =>
        Assert.Equal(expected, DinoKeyMap.Resolve(key, DinoScreen.Reorder, textFieldFocused: false, keyDown: true));

    [Theory]
    [InlineData(4, DinoKeyAction.ReorderLeft, 3)]
    [InlineData(0, DinoKeyAction.ReorderLeft, 0)]
    [InlineData(4, DinoKeyAction.ReorderRight, 5)]
    [InlineData(5, DinoKeyAction.ReorderRight, 5)]
    [InlineData(4, DinoKeyAction.ReorderUp, 1)]
    [InlineData(1, DinoKeyAction.ReorderUp, 1)]
    [InlineData(2, DinoKeyAction.ReorderDown, 5)]
    [InlineData(4, DinoKeyAction.ReorderDown, 4)]
    [InlineData(4, DinoKeyAction.ReorderToggle, 4)]
    public void ArrowsStepOneSpotOrOneRowAndStayOnTheGrid(int index, DinoKeyAction arrow, int expected) =>
        Assert.Equal(expected, ShelfOrderKeys.Target(index, 6, 3, arrow));
}

public class ShelfOrderLayoutRulesTests
{
    [Theory]
    [InlineData(189.6, 189)]
    [InlineData(189, 189)]
    [InlineData(0.2, 1)]
    public void TileWidthIsWholeDp(double width, double expected) =>
        Assert.Equal(expected, ShelfOrderLayoutRules.WholeDp(width));

    [Fact]
    public void FitGivesWholeDpTiles()
    {
        ShelfOrderGrid grid = ShelfOrderGrid.Fit(613.3, 3, 16, 12, 12, 40, 6);
        Assert.Equal(Math.Floor(grid.TileWidth), grid.TileWidth);
    }

    [Theory]
    [InlineData(190, 189, false)]
    [InlineData(189, 190, false)]
    [InlineData(190.01, 189, true)]
    [InlineData(200, 189, true)]
    [InlineData(189.4, 189, false)]
    public void WindowsRemeasuresOnlyAboveLayoutRounding(double arranged, double measured, bool expected) =>
        Assert.Equal(expected, ShelfOrderLayoutRules.NeedsRemeasure(arranged, measured, isWindows: true));

    [Theory]
    [InlineData(189.4, 189, false)]
    [InlineData(189.6, 189, true)]
    [InlineData(190, 189, true)]
    [InlineData(189, 189, false)]
    public void PhonesKeepTheHalfDpThreshold(double arranged, double measured, bool expected) =>
        Assert.Equal(expected, ShelfOrderLayoutRules.NeedsRemeasure(arranged, measured, isWindows: false));

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(12, -12, false)]
    [InlineData(12.5, 0, true)]
    [InlineData(0, -20, true)]
    public void HoldSurvivesDriftUpToTheSlop(double dx, double dy, bool cancels) =>
        Assert.Equal(cancels, ShelfOrderLayoutRules.MovedPastHoldSlop(dx, dy));
    // Slice 750 part Q: a fold gap replaces GapX between the two middle columns. Four columns of 100 wide, gap 14, fold gap 82, left 10, rows 150 + 8.
    private static ShelfOrderGrid FoldGrid(double foldGap) => new(4, 100, 150, 14, 8, 10, 0, foldGap);

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 124)]
    [InlineData(2, 306)] // 10 + 2 x 114 + (82 - 14): the fold gap sits between columns 1 and 2
    [InlineData(3, 420)]
    [InlineData(4, 10)] // second row, first column
    [InlineData(6, 306)]
    public void AFoldGapReplacesTheMiddleGapInOrigin(int index, double x)
    {
        (double ox, double oy) = FoldGrid(82).Origin(index);

        Assert.Equal(x, ox, 6);
        Assert.Equal(index / 4 * 158, oy, 6);
    }

    [Fact]
    public void WithoutAFoldGapEveryResultIsTheEvenGrid()
    {
        ShelfOrderGrid none = FoldGrid(0);
        ShelfOrderGrid even = new(4, 100, 150, 14, 8, 10, 0);

        Assert.Equal(even, none);
        for (int i = 0; i < 8; i++)
        {
            Assert.Equal(10 + ((i % 4) * 114), none.Origin(i).X, 6);
        }

        Assert.Equal(2, none.SlotAt(250, 5, 8));
        Assert.Equal(4, none.SlotAt(5, 160, 8));
    }

    [Theory]
    [InlineData(20, 0, 8, 0)]
    [InlineData(130, 0, 8, 1)] // left of the fold
    [InlineData(300, 0, 8, 2)] // right of the fold
    [InlineData(500, 0, 8, 3)]
    [InlineData(112, 0, 8, 0)] // in the ordinary gap: the column to its left, as without a fold gap
    [InlineData(230, 0, 8, 1)] // inside the fold gap, nearer the left side
    [InlineData(270, 0, 8, 2)] // inside the fold gap, nearer the right side
    [InlineData(300, 160, 8, 6)] // second row
    [InlineData(500, 160, 8, 7)] // last book
    [InlineData(500, 160, 7, 6)] // clamped to the last of 7 books
    public void SlotAtKnowsTheFoldGap(double x, double y, int count, int expected) =>
        Assert.Equal(expected, FoldGrid(82).SlotAt(x, y, count));

    [Fact]
    public void FitWithAFoldGapKeepsWholeDpTilesAndSplitsTheSpare()
    {
        // 867 wide, 24 at each side, pair gap 14, fold 82: (867 - 48 - 3 x 14 - 68) / 4 = 177.25, floored to 177, spare 1 gives 0 to the left.
        ShelfOrderGrid grid = ShelfOrderGrid.Fit(867, 4, 24, 24, 0, 14, 8, 20, 6, 82);

        Assert.Equal(177, grid.TileWidth);
        Assert.Equal(24, grid.Left);
        Assert.Equal(82, grid.FoldGap);
        Assert.Equal(24 + 177 + 14 + 177 + 82, grid.Origin(2).X, 6);
        Assert.Equal(ShelfOrderGrid.Fit(867, 4, 24, 24, 0, 14, 8, 20, 6), ShelfOrderGrid.Fit(867, 4, 24, 24, 0, 14, 8, 20, 6, 0));
        Assert.Equal(0, ShelfOrderGrid.Fit(867, 3, 24, 24, 0, 14, 8, 20, 6, 82).FoldGap); // an odd column count has no middle
    }
}
