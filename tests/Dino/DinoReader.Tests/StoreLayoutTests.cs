using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 648 part F2: the store's shape per window (phone, tablet, Windows, fold-out phone) and the numbers of each, and the corner's bottom bar on a tablet.
public class StoreLayoutTests
{
    private static readonly FoldScreen Duo = new(FoldDevice.Duo, true);
    private static readonly FoldScreen DuoOuter = new(FoldDevice.Duo, false);
    private static readonly FoldScreen FoldInner = new(FoldDevice.Fold8, true);

    [Theory]
    [InlineData(393, 852, StoreShape.Phone)] // iPhone 15 Pro
    [InlineData(375, 667, StoreShape.Phone)]
    [InlineData(440, 956, StoreShape.Phone)]
    [InlineData(599, 900, StoreShape.Phone)] // 600 is the line
    [InlineData(852, 393, StoreShape.Phone)] // a phone held sideways keeps the phone's store
    [InlineData(568, 320, StoreShape.Phone)]
    [InlineData(600, 900, StoreShape.Tablet)] // where the rail started
    [InlineData(800, 1280, StoreShape.Tablet)] // Android tablet upright
    [InlineData(834, 1194, StoreShape.Tablet)] // iPad Pro 11 upright (the Pad boards)
    [InlineData(1194, 834, StoreShape.Tablet)]
    [InlineData(1280, 800, StoreShape.Tablet)] // Android tablet sideways
    [InlineData(1024, 1366, StoreShape.Tablet)] // iPad Pro 12.9 upright
    [InlineData(1366, 1024, StoreShape.Tablet)]
    [InlineData(1000, 600, StoreShape.Tablet)] // the shorter side is 600: a tablet
    [InlineData(1000, 599, StoreShape.Phone)]
    public void The_shape_follows_the_window(double w, double h, StoreShape expected)
    {
        Assert.Equal(expected, StoreLayout.ShapeOf(w, h, windows: false, FoldScreen.None));
    }

    [Theory]
    [InlineData(1280, 800)]
    [InlineData(1100, 760)]
    [InlineData(834, 1194)]
    public void Windows_keeps_the_phones_numbers_until_its_own_part(double w, double h)
    {
        StoreSizes sizes = StoreLayout.SizesOf(w, h, windows: true, FoldScreen.None);

        Assert.Equal(StoreShape.Windows, sizes.Shape);
        Assert.Equal(PhoneNumbers(StoreShape.Windows), sizes);
    }

    [Theory]
    [InlineData(867, 613)] // the iPhone Duo and the Fold8's inner screen
    [InlineData(700, 800)]
    public void An_unfolded_fold_out_phone_keeps_the_phones_numbers_until_its_own_part(double w, double h)
    {
        foreach (FoldScreen screen in new[] { Duo, FoldInner })
        {
            StoreSizes sizes = StoreLayout.SizesOf(w, h, windows: false, screen);

            Assert.Equal(StoreShape.TwoPane, sizes.Shape);
            Assert.Equal(PhoneNumbers(StoreShape.TwoPane), sizes);
        }
    }

    [Fact]
    public void A_folded_fold_out_phone_is_a_phone()
    {
        Assert.Equal(StoreShape.Phone, StoreLayout.ShapeOf(393, 852, windows: false, DuoOuter));
        Assert.Equal(StoreShape.Phone, StoreLayout.ShapeOf(500, 800, windows: false, Duo)); // an inner screen's half-width window is the outer result
    }

    [Theory]
    [InlineData(393, 852)]
    [InlineData(375, 667)]
    [InlineData(852, 393)]
    public void The_phone_keeps_every_number_it_had(double w, double h)
    {
        StoreSizes sizes = StoreLayout.SizesOf(w, h, windows: false, FoldScreen.None);

        Assert.Equal(PhoneNumbers(StoreShape.Phone), sizes);
        Assert.Equal(18, sizes.SidePad);
        Assert.Equal(118, sizes.CardWidth);
        Assert.Equal(12, sizes.CardGap);
        Assert.Equal(19, sizes.RowTitle);
        Assert.Equal(2, sizes.ThemeColumns);
        Assert.Equal(2, sizes.AllBooksColumns);
        Assert.Equal(720, sizes.AllBooksMaxWidth);
        Assert.Equal(560, sizes.BookMaxWidth);
        Assert.Equal(138, sizes.BookCover);
        Assert.Equal(96, sizes.InsideTileWidth);
        Assert.Equal(476, sizes.PlusColumn);
        Assert.False(sizes.PopupSheets);
        Assert.False(sizes.ButtonsBesideCover);
    }

    [Theory]
    [InlineData(600, 900, 4)]
    [InlineData(800, 1280, 4)]
    [InlineData(834, 1194, 4)] // the board
    [InlineData(1194, 834, 4)]
    [InlineData(1024, 768, 4)]
    [InlineData(1280, 800, 5)] // a cover would grow past 1.5 times the board's at 4
    [InlineData(1024, 1366, 4)]
    [InlineData(1366, 1024, 5)]
    [InlineData(1920, 1200, 7)]
    public void All_books_has_4_columns_and_another_only_when_a_cover_would_grow_past_one_and_a_half_times_the_boards(double w, double h, int columns)
    {
        StoreSizes sizes = StoreLayout.SizesOf(w, h, windows: false, FoldScreen.None);

        Assert.Equal(columns, sizes.AllBooksColumns);
        double room = w - (2 * 28);
        double boardCover = (834 - 56 - (3 * 16)) / 4.0;
        Assert.True(columns == 4 || StoreLayout.CoverWidth(room, columns - 1) > boardCover * 1.5, "a column is added only when the cover at one fewer would be too big");
        Assert.True(StoreLayout.CoverWidth(room, columns) <= boardCover * 1.5 || columns == 8);
    }

    [Fact]
    public void The_tablet_takes_the_Pad_boards_numbers()
    {
        StoreSizes sizes = StoreLayout.SizesOf(834, 1194, windows: false, FoldScreen.None);

        Assert.Equal(StoreShape.Tablet, sizes.Shape);
        Assert.Equal(28, sizes.SidePad);
        Assert.Equal(140, sizes.CardWidth);
        Assert.Equal(14, sizes.CardGap);
        Assert.Equal(20, sizes.RowTitle);
        Assert.Equal(3, sizes.ThemeColumns);
        Assert.Equal(4, sizes.AllBooksColumns);
        Assert.Equal(16, sizes.AllBooksGapX);
        Assert.Equal(18, sizes.AllBooksGapY);
        Assert.Equal(14, sizes.GridCoverRadius);
        Assert.Equal(250, sizes.BookCover);
        Assert.Equal(18, sizes.BookCoverRadius);
        Assert.Equal(30, sizes.BookTitle);
        Assert.Equal(14, sizes.BookInfo);
        Assert.Equal(17, sizes.BookBlurb);
        Assert.Equal(160, sizes.InsideTileWidth);
        Assert.Equal(214, sizes.InsideTileHeight);
        Assert.Equal(140, sizes.BookRowCard);
        Assert.Equal(500, sizes.PlusColumn);
        Assert.Equal(520, sizes.FilterPopupWidth);
        Assert.Equal(460, sizes.EndPopupWidth);
        Assert.Equal(520, sizes.MemberPopupWidth);
        Assert.True(sizes.PopupSheets);
        Assert.True(sizes.ButtonsBesideCover);
    }

    [Fact]
    public void A_rows_covers_show_about_five_on_the_board_width()
    {
        StoreSizes sizes = StoreLayout.SizesOf(834, 1194, windows: false, FoldScreen.None);

        double room = 834 - (2 * sizes.SidePad);
        Assert.Equal(5, (int)Math.Floor((room + sizes.CardGap) / (sizes.CardWidth + sizes.CardGap)));
    }

    [Theory]
    [InlineData(StoreShape.Phone, 393, false, 600, true)] // the old rule: a content column of 600 or more
    [InlineData(StoreShape.Phone, 393, false, 599, false)]
    [InlineData(StoreShape.Phone, 852, false, 602, true)] // a phone held sideways keeps the pop-up it has had from a 600 wide content column
    [InlineData(StoreShape.Windows, 1280, false, 1010, true)]
    [InlineData(StoreShape.TwoPane, 867, false, 637, true)]
    [InlineData(StoreShape.Tablet, 834, true, 834, true)]
    [InlineData(StoreShape.Tablet, 600, true, 600, true)]
    public void The_filter_is_a_pop_up_on_a_tablet_and_keeps_its_old_rule_elsewhere(StoreShape shape, double width, bool tablet, double content, bool popup)
    {
        StoreSizes sizes = StoreLayout.SizesOf(shape, width);

        Assert.Equal(tablet, sizes.PopupSheets);
        Assert.Equal(popup, StoreLayout.FilterIsPopup(sizes, content));
    }

    [Fact]
    public void A_pop_up_has_four_round_corners_and_a_bottom_sheet_two()
    {
        Assert.Equal((28.0, 28.0, 28.0, 28.0), StoreLayout.SheetRadii(true, 28));
        Assert.Equal((28.0, 28.0, 0.0, 0.0), StoreLayout.SheetRadii(false, 28));
    }

    [Theory]
    [InlineData(834, 460, 460)]
    [InlineData(400, 460, 400)] // never wider than the window
    [InlineData(0, 460, 460)]
    public void A_sheet_is_never_wider_than_the_window(double available, double popup, double expected)
    {
        Assert.Equal(expected, StoreLayout.SheetWidth(available, popup));
    }

    [Theory]
    [InlineData(800, 0.55, 160, 440)]
    [InlineData(200, 0.55, 160, 160)] // a short window keeps the floor
    public void A_pop_ups_scrolling_part_is_a_share_of_the_window_with_a_floor(double height, double share, double floor, double expected)
    {
        Assert.Equal(expected, StoreLayout.SheetScrollMax(height, share, floor), 6);
    }

    // The corner's bottom bar on a tablet (Slice 648 F2, settled point 3).
    [Theory]
    [InlineData(600, 900, ChromeFamily.TabletPortrait)]
    [InlineData(800, 1280, ChromeFamily.TabletPortrait)]
    [InlineData(834, 1194, ChromeFamily.TabletPortrait)]
    [InlineData(1194, 834, ChromeFamily.TabletLandscape)]
    [InlineData(1280, 800, ChromeFamily.TabletLandscape)]
    [InlineData(1024, 1366, ChromeFamily.TabletPortrait)]
    public void The_corners_menu_is_the_bottom_bar_on_a_tablet_and_keeps_the_tablet_family(double w, double h, ChromeFamily family)
    {
        ChromeShape corner = CornerLayout.CornerChromeOf(w, h, windows: false, FoldScreen.None);

        Assert.Equal(ChromeKind.Bar, corner.Kind);
        Assert.Equal(family, corner.Family);
        Assert.Equal(0, corner.RailWidth);
        Assert.True(corner.IsTablet);
        Assert.Equal(0, CornerLayout.TabHostSide(corner, CornerTab.Store, 28)); // the store draws its own sides under a bar
        Assert.Equal(28, CornerLayout.TabHostSide(corner, CornerTab.Settings, 28));
    }

    [Theory]
    [InlineData(834, 1194, ChromeFamily.TabletPortrait, 260)]
    [InlineData(1194, 834, ChromeFamily.TabletLandscape, 290)]
    public void The_kids_shelf_keeps_its_tablet_rail(double w, double h, ChromeFamily family, double rail)
    {
        ChromeShape shape = CornerLayout.ChromeOf(w, h, windows: false, FoldScreen.None);

        Assert.Equal(ChromeKind.Rail, shape.Kind);
        Assert.Equal(family, shape.Family);
        Assert.Equal(rail, shape.RailWidth);
    }

    [Theory]
    [InlineData(393, 852)]
    [InlineData(375, 667)]
    [InlineData(852, 393)] // a phone held sideways keeps its rail
    [InlineData(568, 320)]
    public void A_phone_has_the_chrome_it_had(double w, double h)
    {
        Assert.Equal(CornerLayout.ChromeOf(w, h, windows: false), CornerLayout.CornerChromeOf(w, h, windows: false, FoldScreen.None));
    }

    [Theory]
    [InlineData(1280, 800)]
    [InlineData(1100, 760)]
    [InlineData(834, 1194)]
    public void Windows_keeps_its_270_rail(double w, double h)
    {
        ChromeShape corner = CornerLayout.CornerChromeOf(w, h, windows: true, FoldScreen.None);

        Assert.Equal(ChromeKind.Rail, corner.Kind);
        Assert.Equal(ChromeFamily.Windows, corner.Family);
        Assert.Equal(270, corner.RailWidth);
    }

    [Fact]
    public void Each_fold_state_keeps_the_chrome_it_had()
    {
        foreach (FoldScreen screen in new[] { Duo, DuoOuter, FoldInner, new FoldScreen(FoldDevice.Fold8Ultra, true), new FoldScreen(FoldDevice.Fold8, false) })
        {
            foreach ((double w, double h) in new[] { (867.0, 613.0), (393.0, 852.0), (500.0, 800.0), (700.0, 800.0) })
            {
                Assert.Equal(CornerLayout.ChromeOf(w, h, windows: false, screen), CornerLayout.CornerChromeOf(w, h, windows: false, screen));
            }
        }
    }

    [Theory]
    [InlineData(834, 1194, 3)]
    [InlineData(1194, 834, 4)]
    [InlineData(600, 900, 3)]
    public void The_Books_grid_keeps_its_tablet_columns_under_the_bar(double w, double h, int columns)
    {
        ChromeShape corner = CornerLayout.CornerChromeOf(w, h, windows: false, FoldScreen.None);

        Assert.Equal(columns, CornerLayout.BookColumns(corner, w));
        Assert.Equal(columns, ShelfTitleRules.Columns(corner, w));
    }

    [Fact]
    public void A_tablet_bar_has_the_phones_tab_bar_and_the_tablets_book_sizes()
    {
        ChromeShape corner = CornerLayout.CornerChromeOf(834, 1194, windows: false, FoldScreen.None);
        CornerSizes sizes = CornerLayout.SizesOf(corner);
        ShelfSizes shelf = ShelfTitleRules.SizesOf(corner);

        Assert.Equal(56, sizes.TabRow); // the phone's widest bar
        Assert.Equal(0, sizes.RailWidth);
        Assert.Equal(28, sizes.Content.Left);
        Assert.Equal(28, sizes.Content.Right);
        Assert.Equal(16, sizes.GapX);
        Assert.Equal(22, sizes.GapY);
        Assert.Equal(28, shelf.Content.Left);
        Assert.Equal(18, shelf.GapX);
        Assert.Equal(28, shelf.GapY);
        Assert.Equal(18, shelf.CoverRadius);
        Assert.Equal(0, shelf.RailWidth);
    }

    [Fact]
    public void An_open_pop_ups_cap_follows_each_new_window_height_even_when_the_sizes_record_does_not_change()
    {
        // 834x1194 and 1194x834 are the same record (same columns); the cap must still follow the height every time.
        Assert.Equal(StoreLayout.SizesOf(834, 1194, false, FoldScreen.None), StoreLayout.SizesOf(1194, 834, false, FoldScreen.None) with { });
        double upright = StoreLayout.SheetScrollMax(1194, 0.85, 200);
        double sideways = StoreLayout.SheetScrollMax(834, 0.85, 200);
        Assert.True(sideways < upright);
        Assert.True(sideways <= 834);
    }

    private static StoreSizes PhoneNumbers(StoreShape shape) => StoreLayout.SizesOf(StoreShape.Phone, 393) with { Shape = shape };
}
