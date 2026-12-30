using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 701 part E (E2, E4): the tour on Windows (boards win_T1 and win_T2) and on an open foldable (duo_T1 and duo_T2). Part of TourLayoutTests, so the same test group runs it.</summary>
public partial class TourLayoutTests
{
    private const double WindowsWidth = 1280;
    private const double WindowsHeight = 800;
    private const double Rail = CornerLayout.NarrowRail;

    // Every open foldable the tests know, and one with a hinge that has a width.
    public static TheoryData<FoldDevice, double, double, double, double> OpenFoldables() => new()
    {
        { FoldDevice.Duo, 867, 613, 433.5, 0 },
        { FoldDevice.Duo, 900, 613, 450, 34 },
        { FoldDevice.Fold8, 857, 643, 428.5, 0 },
        { FoldDevice.Fold8Ultra, 800, 800, 400, 0 },
    };

    private static TourStage Windows(TourStep step, double width = WindowsWidth, double height = WindowsHeight) =>
        TourWideLayout.StageOf(step, windows: true, FoldScreen.None, width, height, null, 0);

    private static TourStage Open(TourStep step, FoldDevice device = FoldDevice.Duo, double width = 867, double height = 613, double fold = 433.5, double hinge = 0) =>
        TourWideLayout.StageOf(step, windows: false, new FoldScreen(device, true), width, height, new FoldGutter(fold, hinge), Rail);

    private static TourRect Item(double x, double y, double width, double height) => new(x, y, width, height);

    [Fact]
    public void On_windows_the_free_rows_pop_up_stands_under_its_start()
    {
        TourStage stage = Windows(TourStep.FreeBook);
        TourRect row = Item(210, 97, 1070, 269);
        TourLayout layout = TourWideLayout.Layout(stage, row, 90)!;

        Assert.Equal(400, TourWideLayout.CardWidth(stage, row));
        Assert.Equal(218, layout.Hole.X, 6); // the board's ring: 218 to 1272
        Assert.Equal(1272, layout.Hole.Right, 6);
        Assert.Equal(TourSide.Below, layout.Side);
        Assert.Equal(230, layout.Card.X, 6);
        Assert.Equal(layout.Hole.Bottom + 14, layout.Card.Y, 6);
        Assert.Equal(299, layout.PointerX, 6);
    }

    [Fact]
    public void On_windows_the_menu_buttons_pop_up_points_at_its_centre()
    {
        TourLayout layout = TourWideLayout.Layout(Windows(TourStep.BookMenu), Item(378, 98, 46, 46), 90)!;

        Assert.Equal(new TourRect(375, 95, 52, 52), layout.Hole);
        Assert.Equal(26, layout.HoleRadius); // round
        Assert.Equal(341, layout.Card.X, 6);
        Assert.Equal(163, layout.Card.Y, 6);
        Assert.Equal(401, layout.PointerX, 6);
    }

    [Theory]
    [InlineData(800, 560)] // the smallest Dino window
    [InlineData(1100, 760)]
    [InlineData(1280, 800)]
    [InlineData(1920, 1080)]
    public void On_windows_no_pop_up_covers_its_target_or_leaves_the_window(double width, double height)
    {
        (TourStep Step, TourRect Target)[] targets =
        [
            (TourStep.FreeBook, Item(210, 97, width - 210, 269)), (TourStep.BookMenu, Item(width - 90, 98, 46, 46)), (TourStep.BookMenu, Item(378, height - 60, 46, 46)),
        ];
        foreach ((TourStep step, TourRect target) in targets)
        {
            TourLayout layout = TourWideLayout.Layout(Windows(step, width, height), target, 170)!;

            Assert.True(layout.CardClearOfHole, $"{step}");
            Assert.True(layout.Card.X >= 0 && layout.Card.Right <= width && layout.Card.Y >= 0 && layout.Card.Bottom <= height, $"{step}");
            Assert.Equal(TourWideLayout.CardWidth(Windows(step, width, height), target), layout.Card.Width, 6);
        }
    }

    // The phone, the iPhone 8 and the iPad keep part D's picture, step by step; so does a closed foldable, and an open one with no fold or no room for two screens.
    [Theory]
    [MemberData(nameof(Layers))]
    public void A_phone_and_a_tablet_keep_their_layout(double width, double height)
    {
        foreach (TourStep step in TourSteps.Order)
        {
            TourStage stage = TourWideLayout.StageOf(step, windows: false, FoldScreen.None, width, height, null, Rail);
            var target = new TourRect(width / 3, height / 3, 68, 64);

            Assert.Equal(TourLook.Phone, stage.Look);
            Assert.Equal(TourGeometry.Layout(target, width, height, Card, circular: step == TourStep.BookMenu), TourWideLayout.Layout(stage, target, Card));
            Assert.Equal(Math.Min(width - (2 * TourGeometry.CardMargin), TourGeometry.CardMaxWidth), TourWideLayout.CardWidth(stage, target), 6);
        }
    }

    [Fact]
    public void Only_an_open_foldable_with_room_for_two_screens_uses_both()
    {
        var fold = new FoldGutter(433.5, 0);

        Assert.NotNull(TourWideLayout.PagesOf(new FoldScreen(FoldDevice.Duo, true), 867, 613, fold));
        Assert.Null(TourWideLayout.PagesOf(new FoldScreen(FoldDevice.Duo, false), 433, 613, null));
        Assert.Null(TourWideLayout.PagesOf(new FoldScreen(FoldDevice.Duo, true), 867, 613, null));
        Assert.Null(TourWideLayout.PagesOf(new FoldScreen(FoldDevice.Duo, true), 613, 867, new FoldGutter(306, 0)));
        Assert.Null(TourWideLayout.PagesOf(FoldScreen.None, 1194, 834, null));
    }

    [Fact]
    public void On_the_duo_the_card_stands_in_the_middle_of_the_other_screen()
    {
        TourStage stage = Open(TourStep.BookMenu);
        TourLayout layout = TourWideLayout.Layout(stage, Item(202, 70, 46, 46), 330)!;

        Assert.Equal(TourLook.Paired, stage.Look);
        Assert.Equal(new TourRect(199, 67, 52, 52), layout.Hole); // the ⋮'s ring
        Assert.Equal(26, layout.HoleRadius); // round
        Assert.Equal(TourSide.Across, layout.Side);
        Assert.Equal(385, layout.Card.Width, 6);
        Assert.Equal(457.75, layout.Card.X, 6); // 457 on the board
        Assert.Equal((613 - 330) / 2.0, layout.Card.Y, 6);
    }

    [Fact]
    public void On_the_duo_the_free_rows_ring_stays_clear_of_the_rail_and_the_fold()
    {
        TourLayout layout = TourWideLayout.Layout(Open(TourStep.FreeBook), Item(84, 65, 349.5, 232), 150)!;

        Assert.Equal(90, layout.Hole.X, 6);
        Assert.Equal(427.5, layout.Hole.Right, 6);
    }

    [Theory]
    [MemberData(nameof(OpenFoldables))]
    public void On_an_open_foldable_neither_the_ring_nor_the_card_lies_on_the_fold(FoldDevice device, double width, double height, double fold, double hinge)
    {
        double left = fold - (hinge / 2);
        double right = fold + (hinge / 2);
        (TourStep Step, TourRect Target)[] targets =
        [
            (TourStep.FreeBook, Item(Rail, 65, left - Rail, 232)), (TourStep.BookMenu, Item(202, 70, 46, 46)),
            (TourStep.BookMenu, Item(right + 100, 70, 46, 46)), (TourStep.FreeBook, Item(right, 65, width - right, 232)),
        ];
        foreach ((TourStep step, TourRect target) in targets)
        {
            TourStage stage = Open(step, device, width, height, fold, hinge);
            TourLayout layout = TourWideLayout.Layout(stage, target, 5000)!;
            bool ringLeft = layout.Hole.Right <= left;

            Assert.True(ringLeft || layout.Hole.X >= right, $"{step}: the ring is on one screen");
            Assert.True(ringLeft ? layout.Card.X >= right : layout.Card.Right <= left, $"{step}: the card is on the other");
            Assert.True(layout.Card.Width > 0 && layout.Card.Y >= 0 && layout.Card.Bottom <= height, $"{step}: the card is inside, however long its words");
            Assert.Equal(TourWideLayout.PairedRoom(stage), layout.Card.Height, 6);
        }
    }

    [Theory]
    [InlineData(double.NaN, 0, 10, 10)]
    [InlineData(0, 0, 0, 10)]
    [InlineData(5000, 0, 10, 10)]
    public void A_target_that_cannot_be_measured_gives_no_layout_on_any_look(double x, double y, double width, double height)
    {
        Assert.Null(TourWideLayout.Layout(Windows(TourStep.BookMenu), new TourRect(x, y, width, height), Card));
        Assert.Null(TourWideLayout.Layout(Open(TourStep.BookMenu), new TourRect(x, y, width, height), Card));
    }

    [Fact]
    public void The_duos_shelf_starts_where_the_board_draws_it_with_covers_of_148()
    {
        WindowShapeSeam.ShelfGeometry shelf = TourWideLayout.Shelf(Open(TourStep.BookMenu).Pages!.Value, 867, Rail, 0);
        double cover = (867 - Rail - shelf.Left - shelf.Right - (3 * shelf.GapX)) / 4;

        Assert.Equal(104, Rail + shelf.Left, 6);
        Assert.Equal(4, shelf.Columns);
        Assert.Equal(148, cover, 0);
    }

    [Fact]
    public void The_duos_four_covers_stand_where_board_duo_T3_draws_them()
    {
        TourShelfCovers covers = TourWideLayout.ShelfCovers(Open(TourStep.BookMenu).Pages!.Value, 867, Rail, 0);

        Assert.Equal(148, covers.Cover, 1.0);
        Assert.Equal(104, covers.First, 1.0); // board: 104, 266, 496, 658 (148 wide)
        Assert.Equal(266, covers.Second, 1.0);
        Assert.Equal(496, covers.Third, 1.0);
        Assert.Equal(658, covers.Fourth, 1.0);
        Assert.Equal(14, covers.PairGap, 6);
        Assert.Equal(82, covers.FoldGap, 1.0);
    }

    [Fact]
    public void A_shelf_with_no_fold_gap_is_the_even_grid_it_was()
    {
        WindowShapeSeam.ShelfGeometry shelf = new(16, 0, 18, 3, 14, 16);

        Assert.Equal(0, shelf.FoldGap);
        Assert.Equal(0, shelf.FoldPad);
        Assert.Equal((16.0, 18.0), shelf.ListSides);
        Assert.All(Enumerable.Range(0, 6), index => Assert.Equal((0.0, 0.0), shelf.PadOf(index)));
    }

    // The list draws even cells with GapX between them inside ListSides, and each tile keeps its PadOf free: that must put every cover where ShelfCovers (the board) says.
    [Theory]
    [MemberData(nameof(OpenFoldables))]
    public void The_lists_own_grid_puts_the_covers_where_the_boards_draw_them(FoldDevice device, double width, double height, double fold, double hinge)
    {
        foreach (double inset in new double[] { 0, 40 })
        {
            BookPages pages = Open(TourStep.BookMenu, device, width, height, fold, hinge).Pages!.Value;
            TourShelfCovers covers = TourWideLayout.ShelfCovers(pages, width, Rail, inset);
            WindowShapeSeam.ShelfGeometry shelf = TourWideLayout.PairedShelf(pages, width, Rail, inset);
            double start = Rail + shelf.ListSides.Left;
            double cell = (width - inset - shelf.ListSides.Right - start - ((shelf.Columns - 1) * shelf.GapX)) / shelf.Columns;
            double[] expected = [covers.First, covers.Second, covers.Third, covers.Fourth];

            Assert.Equal(4, shelf.Columns);
            for (int index = 0; index < 8; index++) // two rows
            {
                (double left, double right) = shelf.PadOf(index);
                Assert.Equal(expected[index % 4], start + ((index % 4) * (cell + shelf.GapX)) + left, 6);
                Assert.Equal(covers.Cover, cell - left - right, 6);
            }
        }
    }

    [Theory]
    [MemberData(nameof(OpenFoldables))]
    public void Each_screens_pair_is_tight_and_centred_in_its_screen_whatever_the_foldable(FoldDevice device, double width, double height, double fold, double hinge)
    {
        foreach (double inset in new double[] { 0, 40 })
        {
            BookPages pages = Open(TourStep.BookMenu, device, width, height, fold, hinge).Pages!.Value;
            TourShelfCovers covers = TourWideLayout.ShelfCovers(pages, width, Rail, inset);
            double foldLeft = pages.Left.X + pages.Left.Width;
            double leftRest = covers.First - Rail;
            double rightRest = covers.Third - pages.Right.X;

            Assert.Equal(TourWideLayout.ShelfPairGap, covers.PairGap, 6);
            Assert.True(covers.FoldGap > covers.PairGap, "the fold gap is wider than the gap in a screen");
            Assert.Equal(leftRest, foldLeft - (covers.Second + covers.Cover), 6); // the left pair is centred in its screen
            Assert.Equal(rightRest, (width - inset) - (covers.Fourth + covers.Cover), 6); // so is the right one
            Assert.True(leftRest >= TourWideLayout.ShelfSide - 0.001 && rightRest >= TourWideLayout.ShelfSide - 0.001);
            Assert.True(covers.Second + covers.Cover <= foldLeft - FoldLayout.CreaseMargin + 0.001 && covers.Third >= pages.Right.X + FoldLayout.CreaseMargin - 0.001);
        }
    }

    [Theory]
    [MemberData(nameof(OpenFoldables))]
    public void The_shelf_has_two_covers_on_each_screen_and_none_on_the_fold(FoldDevice device, double width, double height, double fold, double hinge)
    {
        foreach (double inset in new double[] { 0, 40, 84 })
        {
            BookPages pages = Open(TourStep.BookMenu, device, width, height, fold, hinge).Pages!.Value;
            WindowShapeSeam.ShelfGeometry shelf = TourWideLayout.Shelf(pages, width, Rail, inset);
            double cover = (width - Rail - inset - shelf.Left - shelf.Right - (3 * shelf.GapX)) / 4;
            double second = Rail + shelf.Left + cover + shelf.GapX;
            double third = second + cover + shelf.GapX;

            Assert.True(cover > 90, $"a cover is {cover} wide");
            Assert.True(shelf.Left >= TourWideLayout.ShelfSide && shelf.Right >= TourWideLayout.ShelfSide - 0.001);
            Assert.True(second + cover <= fold - (hinge / 2) - FoldLayout.CreaseMargin + 0.001, "the second cover ends before the fold");
            Assert.True(third >= fold + (hinge / 2) + FoldLayout.CreaseMargin - 0.001, "the third starts after it");
        }
    }

    [Fact]
    public void The_store_shows_two_rows_of_books_on_each_screen()
    {
        (int, int)[] expected = [(0, 0), (0, 1), (1, 0), (1, 1), (0, 2), (0, 3)];

        Assert.Equal(expected, Enumerable.Range(0, expected.Length).Select(i => ((int, int))TourWideLayout.StoreCell(i)).ToArray());
        (double left, double fold) = TourWideLayout.StoreColumns(Open(TourStep.FreeBook).Pages!.Value, Rail);
        Assert.Equal(349.5, left, 6);
        Assert.Equal(16, fold, 6);
        StoreSizes sizes = TourWideLayout.StoreSizesOf(867, Rail);
        Assert.Equal((16.0, 92.0, 12.0, 19.0), (sizes.SidePad, sizes.CardWidth, sizes.CardGap, sizes.RowTitle));
        Assert.False(sizes.IsTwoPane);
        Assert.True((3 * sizes.CardWidth) + (2 * sizes.CardGap) + (2 * sizes.SidePad) <= left, "three covers fit a screen's rest");
    }

    [Fact]
    public void The_narrow_rail_is_the_duo_boards_and_only_the_tour_gets_it()
    {
        ChromeShape narrow = CornerLayout.NarrowRailOf(867, 0);
        CornerSizes sizes = CornerLayout.SizesOf(narrow, 867, new FoldScreen(FoldDevice.Duo, true));

        Assert.True(narrow.IsRail && narrow.Narrow);
        Assert.Equal(84, narrow.RailWidth);
        Assert.Equal(124, CornerLayout.NarrowRailOf(867, 40).RailWidth); // the items keep their 72 beside a camera strip
        Assert.True(sizes.TabStacked);
        Assert.Equal((64.0, 16.0, 24.0, 11.5, 28.0),(sizes.TabHeight, sizes.TabRadius, sizes.TabIcon, sizes.TabLabelSize, sizes.RailLockGlyph));
        Assert.Equal(72, sizes.RailWidth - sizes.RailPadding.Left - sizes.RailPadding.Right);
        Assert.Equal(0, CornerLayout.TabHostSide(narrow, CornerTab.Store, 20)); // the Store draws its own sides
        Assert.Equal(20, CornerLayout.TabHostSide(narrow, CornerTab.Playlists, 20));
        Assert.False(CornerLayout.CornerChromeOf(867, 613, windows: false, new FoldScreen(FoldDevice.Duo, true)).IsRail); // the corner after the tour: the bottom bar
        Assert.False(CornerLayout.ChromeOf(867, 613, windows: false, new FoldScreen(FoldDevice.Duo, true)).Narrow);
    }

    [Theory]
    [InlineData(349.5, 316)] // board duo_T1: three whole covers, the fourth does not peek in
    [InlineData(420, 420)] // four covers fit exactly
    [InlineData(450, 420)]
    [InlineData(300, 212)] // two
    [InlineData(100, 100)] // under one cover and its side pad: the room as it is
    public void A_rows_scroll_view_shows_whole_covers_only(double room, double expected)
    {
        Assert.Equal(expected, TourWideLayout.WholeCoversWidth(room, 16, 92, 12), 6);
    }

    [Fact]
    public void The_whole_covers_end_before_the_ring_on_the_boards()
    {
        (double left, _) = TourWideLayout.StoreColumns(Open(TourStep.FreeBook).Pages!.Value, Rail);
        double width = TourWideLayout.WholeCoversWidth(left, 16, 92, 12);

        Assert.True(width < 343, "the ring's right edge lies outside the scroll view");
    }
    // Slice 750 part Q: the Reorder layer's grid, fitted to the paired shelf, puts its cells on the covers. The grid floors its tile to whole dp (under 1 lost per tile, shared out as
    // the spare's half on the left), so the width is within 1 dp and a left edge within 3 dp (the fourth column adds three lost tiles); the old even grid was about 23 dp off.
    [Theory]
    [InlineData(867)]
    [InlineData(1000)]
    public void The_reorder_cells_stand_on_the_covers(double width)
    {
        BookPages pages = Open(TourStep.BookMenu, FoldDevice.Duo, width, 613, width / 2, 0).Pages!.Value;
        TourShelfCovers covers = TourWideLayout.ShelfCovers(pages, width, Rail, 0);
        WindowShapeSeam.ShelfGeometry shelf = TourWideLayout.PairedShelf(pages, width, Rail, 0).BesideRail(Rail); // as the page hands it to the layer
        ShelfOrderGrid grid = ShelfOrderGrid.Fit(width, shelf.Columns, shelf.Left, shelf.Right, shelf.Top, shelf.GapX, shelf.GapY, 14, 6, shelf.FoldGap);
        double[] expected = [covers.First, covers.Second, covers.Third, covers.Fourth];

        Assert.True(Math.Abs(grid.TileWidth - covers.Cover) <= 1, $"tile {grid.TileWidth} against cover {covers.Cover}");
        for (int index = 0; index < 4; index++)
        {
            Assert.True(Math.Abs(grid.Origin(index).X - expected[index]) <= 3, $"cell {index} at {grid.Origin(index).X} against cover at {expected[index]}");
        }
    }
}
