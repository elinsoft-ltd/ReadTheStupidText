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

    [Fact]
    public void Windows_has_the_win_boards_numbers_at_1280()
    {
        StoreSizes s = StoreLayout.SizesOf(1280, 800, windows: true, FoldScreen.None);

        Assert.Equal(StoreShape.Windows, s.Shape);
        Assert.Equal(36, s.SidePad); // W4
        Assert.Equal(150, s.CardWidth);
        Assert.Equal(14, s.CardGap);
        Assert.Equal(20, s.RowTitle);
        Assert.Equal(3, s.ThemeColumns);
        Assert.Equal(5, s.AllBooksColumns); // W5: 5 columns at 1280
        Assert.True(s.FilterPanel);
        Assert.Equal(345, s.FilterPanelWidth); // the board's 300 + 2 x 22 padding + the 1 px line
        Assert.Equal(250, s.BookCover); // W7
        Assert.Equal(18, s.BookCoverRadius);
        Assert.Equal(32, s.BookTitle);
        Assert.Equal(16, s.BookBlurb);
        Assert.Equal(150, s.InsideTileWidth);
        Assert.Equal(200, s.InsideTileHeight);
        Assert.Equal(140, s.BookRowCard);
        Assert.Equal(17, s.BookRowTitle);
        Assert.Equal(36, s.BookHeaderGap);
        Assert.Equal(520, s.DetailsMaxWidth);
        Assert.Equal(420, s.ButtonsMaxWidth);
        Assert.True(s.BlurbBesideCover);
        Assert.True(s.PlusTwoColumns); // W10
        Assert.Equal(56, s.PlusSide);
        Assert.Equal(400, s.PlusPlansColumn);
        Assert.Equal(48, s.PlusColumnGap);
        Assert.True(s.PopupSheets); // W9
        Assert.Equal(440, s.EndPopupWidth);
        Assert.Equal(520, s.FilterPopupWidth);
        Assert.Equal(520, s.MemberPopupWidth);
    }

    [Theory]
    [InlineData(1920, 1080, 7)] // a cover would grow past 1.5 times the board's: a column is added until it does not
    [InlineData(1600, 900, 6)]
    [InlineData(1280, 800, 5)]
    [InlineData(1100, 760, 4)]
    [InlineData(1024, 768, 3)] // a cover would be narrower than 105: a column goes
    [InlineData(900, 700, 2)]
    public void All_books_on_Windows_follows_the_covers_limits(double w, double h, int columns)
    {
        StoreSizes s = StoreLayout.SizesOf(w, h, windows: true, FoldScreen.None);

        Assert.Equal(columns, s.AllBooksColumns);
        double room = w - CornerLayout.WindowsCornerRail - StoreLayout.WindowsPanel - (2 * StoreLayout.WindowsSide);
        double cover = StoreLayout.WindowsCoverWidth(room, s.AllBooksColumns);
        Assert.True(cover >= StoreLayout.WindowsMinCover || s.AllBooksColumns == 2);
        Assert.True(cover <= 190.5 || s.AllBooksColumns == 8); // 1.5 times the board's 126.8
    }

    [Theory]
    [InlineData(853, true)] // the rail 210 and a content column of 643: the 345 panel, the sides and two covers of 105 with their gap just fit
    [InlineData(852, false)] // one dp less: the chips row with "Add filter" and the pop-up
    [InlineData(700, false)]
    public void The_filter_panel_gives_way_under_a_643_content_column(double w, bool panel)
    {
        StoreSizes s = StoreLayout.SizesOf(w, 700, windows: true, FoldScreen.None);

        Assert.Equal(panel, s.FilterPanel);
        Assert.True(s.PopupSheets); // the pop-up is the filter when the panel is not
        Assert.True(StoreLayout.FilterIsPopup(s, w - CornerLayout.WindowsCornerRail));
        Assert.Equal(w - CornerLayout.WindowsCornerRail >= 600 ? 250 : 180, s.BookCover); // W7: the cover is 180 in a column under 600
    }

    [Theory]
    [InlineData(970, true)] // content 760
    [InlineData(969, false)] // under 760: the tablet's one centred 500 column
    public void The_plans_take_two_columns_from_a_760_content_column(double w, bool two)
    {
        StoreSizes s = StoreLayout.SizesOf(w, 800, windows: true, FoldScreen.None);

        Assert.Equal(two, s.PlusTwoColumns);
        Assert.Equal(two ? 56 : 22, s.PlusSide);
        Assert.Equal(500, s.PlusColumn);
    }

    [Theory]
    [InlineData(1280, true)]
    [InlineData(810, true)]
    [InlineData(809, false)] // a content column under 600: the phone's preview
    public void The_preview_is_split_on_Windows_from_a_600_content_column(double w, bool split)
    {
        Assert.Equal(split, StoreLayout.PreviewIsSplit(w, windows: true));
        Assert.False(StoreLayout.PreviewIsSplit(w, windows: false));
    }

    [Fact]
    public void The_split_previews_picture_takes_three_of_five_parts_with_a_20_gap()
    {
        double room = 1070 - (2 * StoreLayout.PreviewSplitSide);

        Assert.Equal((room - 20) * 3 / 5, StoreLayout.PreviewPictureWidth(room), 3);
        Assert.Equal(0, StoreLayout.PreviewPictureWidth(10));
    }

    [Fact]
    public void The_split_previews_picture_is_cropped_to_fill_and_held_38_percent_down()
    {
        // A square picture in a tall box: height bound, 38% of the sideways overflow is not used (centred), the box is covered.
        var tall = StoreLayout.PreviewCoverFrame(300, 600, 1);
        Assert.Equal((-150.0, 0.0, 600.0, 600.0), tall);

        // A square picture in a wide box: width bound, the overflow is vertical and 38% of it is above the box.
        var wide = StoreLayout.PreviewCoverFrame(600, 300, 1);
        Assert.Equal(0, wide.X);
        Assert.Equal(-300 * 0.38, wide.Y, 6);
        Assert.Equal(600, wide.Height);

        Assert.Equal((0.0, 0.0, 300.0, 200.0), StoreLayout.PreviewCoverFrame(300, 200, 0)); // unknown shape: fills
    }

    [Fact]
    public void The_end_pages_picture_is_held_30_percent_down()
    {
        // A 3:4 cover in the board's 390 x 440 frame: width bound, 80 overflows and 30 % of it is above the box.
        var cover = StoreLayout.PreviewCoverFrame(390, 440, 0.75, StoreLayout.EndPagePictureFocusY);
        Assert.Equal((0.0, 390.0, 520.0), (cover.X, cover.Width, cover.Height));
        Assert.Equal(-24, cover.Y, 6);

        // A wider picture is height bound: nothing to crop at the top or bottom, centred sideways.
        var wide = StoreLayout.PreviewCoverFrame(390, 440, 1.5, StoreLayout.EndPagePictureFocusY);
        Assert.Equal((-135.0, 0.0, 660.0, 440.0), wide);

        // A caller that names no focus keeps the split preview's 38 %.
        Assert.Equal(-80 * 0.38, StoreLayout.PreviewCoverFrame(390, 440, 0.75).Y, 6);
    }

    [Fact]
    public void The_phone_tablet_and_fold_out_numbers_do_not_move_for_Windows()
    {
        Assert.Equal(PhoneNumbers(StoreShape.Phone), StoreLayout.SizesOf(393, 852, windows: false, FoldScreen.None));
        Assert.False(StoreLayout.SizesOf(834, 1194, windows: false, FoldScreen.None).FilterPanel);
        Assert.False(StoreLayout.SizesOf(834, 1194, windows: false, FoldScreen.None).PlusTwoColumns);
        Assert.Equal(460, StoreLayout.SizesOf(834, 1194, windows: false, FoldScreen.None).EndPopupWidth);
    }

    private static readonly FoldScreen UltraInner = new(FoldDevice.Fold8Ultra, true);

    [Theory]
    [InlineData(867, 613)] // the iPhone Duo and the Fold8's inner screen
    [InlineData(857, 643)]
    [InlineData(800, 800)] // the Fold8 Ultra's inner screen
    [InlineData(760, 700)] // two panes of 380: the least
    public void An_unfolded_fold_out_phone_is_two_panes_from_760_wide(double w, double h)
    {
        foreach (FoldScreen screen in new[] { Duo, FoldInner, UltraInner })
        {
            Assert.Equal(StoreShape.TwoPane, StoreLayout.ShapeOf(w, h, windows: false, screen));
            Assert.Equal(StoreShape.TwoPane, StoreLayout.SizesOf(w, h, windows: false, screen).Shape);
        }
    }

    [Theory]
    [InlineData(613, 867)] // the Duo's inner screen turned: narrower than two panes of 380, a tablet
    [InlineData(643, 857)]
    [InlineData(759, 900)]
    [InlineData(600, 900)]
    public void An_inner_screen_narrower_than_two_panes_takes_the_tablet_shape(double w, double h)
    {
        foreach (FoldScreen screen in new[] { Duo, FoldInner })
        {
            Assert.Equal(StoreShape.Tablet, StoreLayout.ShapeOf(w, h, windows: false, screen));
        }
    }

    [Fact]
    public void A_half_width_split_window_of_an_inner_screen_is_a_phone()
    {
        Assert.Equal(StoreShape.Phone, StoreLayout.ShapeOf(428, 613, windows: false, Duo));
        Assert.Equal(StoreShape.Phone, StoreLayout.ShapeOf(599, 800, windows: false, FoldInner));
    }

    [Fact]
    public void Two_panes_are_the_sides_of_the_fold_with_a_one_pixel_line_between()
    {
        // the Duo: no fold position known on iOS beyond the middle (a gutter of no width); PanesOf still takes a left inset
        StorePanes duo = StoreLayout.PanesOf(867, 40, new FoldGutter(433.5, 0));

        Assert.Equal(1, duo.Line);
        Assert.Equal(867 - 40, duo.Total, 6);
        Assert.Equal(433.5 - 40 - 0.5, duo.Left, 6);
        Assert.Equal(433.5 - 0.5, duo.Right, 6);

        // a fold with a width: the line is the fold itself
        StorePanes wide = StoreLayout.PanesOf(857, 0, new FoldGutter(400, 12));
        Assert.Equal(394, wide.Left, 6);
        Assert.Equal(12, wide.Line);
        Assert.Equal(857 - 394 - 12, wide.Right, 6);

        // no fold known: two equal halves
        StorePanes halves = StoreLayout.PanesOf(867, 0, null);
        Assert.Equal(halves.Left, halves.Right);
        Assert.Equal(867, halves.Total, 6);

        // a gutter outside the window is no fold
        Assert.Equal(StoreLayout.PanesOf(867, 0, null), StoreLayout.PanesOf(867, 0, new FoldGutter(900, 0)));
    }

    [Fact]
    public void The_two_pane_numbers_are_the_Duo_boards()
    {
        StoreSizes s = StoreLayout.SizesOf(867, 613, windows: false, Duo, new FoldGutter(433.5, 0));

        // D1: the home's rows at the left have covers 92 apart 12, sides 16, row headings 18
        Assert.Equal(16, s.SidePad);
        Assert.Equal(92, s.CardWidth);
        Assert.Equal(12, s.CardGap);
        Assert.Equal(18, s.RowTitle);
        Assert.Equal(2, s.ThemeColumns);

        // D5: the book page's cover 132 (radius 16) beside the title 21 and info 13; the "If you like this one" covers are 88 x 117
        Assert.Equal(132, s.BookCover);
        Assert.Equal(16, s.BookCoverRadius);
        Assert.Equal(21, s.BookTitle);
        Assert.Equal(13, s.BookInfo);
        Assert.Equal(16, s.BookSide);
        Assert.Equal(14, s.BookHeaderGap);
        Assert.Equal((88, 117, 88), (s.InsideTileWidth, s.InsideTileHeight, s.BookRowCard));
        Assert.Equal(6, s.BookBlurbTop); // the gap under the "About this book" heading
        Assert.False(s.ButtonsBesideCover);
        Assert.False(s.BlurbBesideCover);
        Assert.Equal(double.PositiveInfinity, s.BookMaxWidth);

        // D4: the right pane is a 4-across grid, gaps 16 down and 12 across, sides 16; the chips replace the old filter panel
        Assert.Equal(4, s.AllBooksColumns);
        Assert.Equal(12, s.AllBooksGapX);
        Assert.Equal(16, s.AllBooksGapY);
        Assert.Equal(16, s.AllBooksSide);
        Assert.False(s.FilterPanel);

        // DuoPlans: the plans in the right pane from 40 below the top, sides 24
        Assert.True(s.PlusTwoColumns);
        Assert.Equal(24, s.PlusSide);
        Assert.Equal(40, s.PlusPaneTop);

        // no pop-ups and no sheets: the member sheet and the end of preview are the right pane
        Assert.False(s.PopupSheets);
        Assert.True(s.IsTwoPane);
    }

    [Fact]
    public void The_Duo_columns_follow_the_pane_not_the_window()
    {
        StoreSizes wide = StoreLayout.SizesOf(867, 613, windows: false, Duo, new FoldGutter(433.5, 0));
        StoreSizes narrowRight = StoreLayout.SizesOf(867, 613, windows: false, Duo, new FoldGutter(600, 0)); // the right pane is 266 wide: 4 covers of 88 do not fit

        Assert.Equal(4, wide.AllBooksColumns);
        Assert.Equal(2, narrowRight.AllBooksColumns);
        Assert.Equal(3, StoreLayout.TwoPaneColumns(380));
        Assert.Equal(2, StoreLayout.TwoPaneColumns(230)); // a pane too narrow for three covers of 92 keeps two
    }

    [Fact]
    public void The_two_pane_numbers_are_the_same_for_every_fold_out_phone_and_never_leak_into_other_shapes()
    {
        Assert.Equal(StoreLayout.SizesOf(867, 613, windows: false, Duo, new FoldGutter(433.5, 0)).CardWidth, StoreLayout.SizesOf(857, 643, windows: false, FoldInner, new FoldGutter(428.5, 0)).CardWidth);
        Assert.Equal(PhoneNumbers(StoreShape.Phone), StoreLayout.SizesOf(393, 852, windows: false, DuoOuter)); // a folded Duo is the phone
        Assert.Null(StoreLayout.SizesOf(393, 852, windows: false, FoldScreen.None).Panes);
        Assert.Null(StoreLayout.SizesOf(834, 1194, windows: false, FoldScreen.None).Panes);
        Assert.Null(StoreLayout.SizesOf(1280, 800, windows: true, FoldScreen.None).Panes);
        Assert.False(StoreLayout.SizesOf(834, 1194, windows: false, FoldScreen.None).PanelCream);
    }

    [Fact]
    public void The_Windows_panel_keeps_its_own_look_and_the_new_panel_fields_do_not_change_it()
    {
        StoreSizes win = StoreLayout.SizesOf(1280, 800, windows: true, FoldScreen.None);

        Assert.False(win.PanelCream);
        Assert.Equal(22, win.PanelPadX);
        Assert.Equal(22, win.PanelPadTop);
        Assert.Equal(18, win.PanelGroupGap);
        Assert.Equal(345, win.FilterPanelWidth);
    }

    [Fact]
    public void The_preview_is_two_panes_exactly_when_the_store_is()
    {
        Assert.True(StoreLayout.PreviewIsTwoPane(867, 613, Duo));
        Assert.True(StoreLayout.PreviewIsTwoPane(800, 800, UltraInner));
        Assert.False(StoreLayout.PreviewIsTwoPane(613, 867, Duo));
        Assert.False(StoreLayout.PreviewIsTwoPane(393, 852, DuoOuter));
        Assert.False(StoreLayout.PreviewIsTwoPane(1280, 800, FoldScreen.None));
    }

    [Fact]
    public void The_preview_pages_are_the_stores_panes_also_when_no_fold_position_is_known()
    {
        BookPages? halves = StoreLayout.PreviewPagesOf(800, 800, UltraInner, gutter: null); // a horizontal hinge reports no gutter: the Store draws equal halves, so does the preview
        StorePanes panes = StoreLayout.PanesOf(800, 0, null);

        Assert.NotNull(halves);
        Assert.Equal(panes.Left + panes.Line, halves!.Value.Right.X, 3);
        Assert.Equal(panes.Right, halves.Value.Right.Width, 3);
        Assert.Null(StoreLayout.PreviewPagesOf(613, 867, Duo, null));
        Assert.Null(StoreLayout.PreviewPagesOf(1280, 800, FoldScreen.None, null));
    }

    [Fact]
    public void The_Duo_preview_numbers_are_the_boards()
    {
        Assert.Equal(18, StoreLayout.DuoPreviewTitle);
        Assert.Equal(22, StoreLayout.DuoPreviewWords); // C4: no card behind the words, so no panel radius, padding or sides
        Assert.Equal(1.55, StoreLayout.DuoPreviewLineHeight);
        Assert.Equal(1.9, StoreLayout.DuoPreviewLineHeightRtl);
        Assert.Equal((64, 22, 30), (StoreLayout.DuoPreviewHeaderHeight, StoreLayout.DuoPreviewPadX, StoreLayout.DuoPreviewChipHeight));
        Assert.Equal((44, 12), (StoreLayout.DuoPreviewClose, StoreLayout.DuoPreviewCloseInset));
        Assert.Equal((4, 40, 28, 15), (StoreLayout.DuoPreviewSwitchPad, StoreLayout.DuoPreviewSwitchSegment, StoreLayout.DuoPreviewSwitchFlag, StoreLayout.DuoPreviewSwitchText));
        Assert.Equal((60, 80, 28, 26), (StoreLayout.DuoPreviewSideButton, StoreLayout.DuoPreviewPlayButton, StoreLayout.DuoPreviewControlGap, StoreLayout.DuoPreviewControlsBottom));
        Assert.Equal((24, 22, 64, 21), (StoreLayout.DuoEndPadX, StoreLayout.DuoEndPadY, StoreLayout.DuoEndCover, StoreLayout.DuoEndTitle));
        Assert.Equal(0.45, StoreLayout.DuoEndPictureDim); // brightness .55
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
        Assert.Equal(480, sizes.PlusColumn);
        Assert.Equal(20, sizes.PlusSide);
        Assert.Equal(14, sizes.PlusCloseLeft);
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
    [InlineData(StoreShape.Windows, 1280, true, 1010, true)] // Windows: the pop-up is the filter in a window too narrow for the panel (F1, W6)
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
    public void The_Windows_corner_has_the_boards_210_rail_and_the_kids_shelf_keeps_270(double w, double h)
    {
        ChromeShape corner = CornerLayout.CornerChromeOf(w, h, windows: true, FoldScreen.None);

        Assert.Equal(ChromeKind.Rail, corner.Kind);
        Assert.Equal(ChromeFamily.Windows, corner.Family);
        Assert.Equal(210, corner.RailWidth);
        Assert.True(corner.IsWindowsCorner);
        Assert.Equal(270, CornerLayout.ChromeOf(w, h, windows: true, FoldScreen.None).RailWidth); // ShelfTitleRules and the kids' rail
        Assert.False(CornerLayout.ChromeOf(w, h, windows: true, FoldScreen.None).IsWindowsCorner);
    }

    [Fact]
    public void The_Windows_corner_rail_has_the_boards_rows_and_the_shelf_keeps_its_own()
    {
        ChromeShape corner = CornerLayout.CornerChromeOf(1280, 800, windows: true, FoldScreen.None);
        CornerSizes tabs = CornerLayout.SizesOf(corner);
        ShelfSizes name = ShelfTitleRules.SizesOf(corner);
        ShelfSizes kids = ShelfTitleRules.SizesOf(CornerLayout.ChromeOf(1280, 800, windows: true, FoldScreen.None));

        Assert.Equal(210, tabs.RailWidth);
        Assert.Equal(new Edges(12, 16, 12, 16), tabs.RailPadding); // W2: padding 16 and 12
        Assert.Equal(4, tabs.RailGap);
        Assert.Equal(48, tabs.TabHeight);
        Assert.Equal(14, tabs.TabRadius);
        Assert.Equal(16, tabs.TabLabelSize);
        Assert.Equal(22, tabs.TabIcon);
        Assert.Equal(52, tabs.RailLockHeight);
        Assert.Equal(28, tabs.RailLockGlyph);
        Assert.False(tabs.TabHints); // no "Ctrl+1" words: the shortcuts are in the tooltips
        Assert.Equal(36, name.Icon);
        Assert.Equal(18, name.Title);
        Assert.Equal(210, name.RailWidth);
        Assert.Equal(270, kids.RailWidth); // the kids' shelf keeps its rail
        Assert.Equal(40, kids.Icon);
        Assert.Equal(21, kids.Title);
    }

    [Theory]
    [InlineData(1330, 5, 4)] // the freed 60 dp can give the corner's Books grid a column the kids' shelf does not have
    [InlineData(1280, 4, 4)]
    [InlineData(1100, 4, 4)]
    public void The_corners_books_use_the_freed_width(double w, int cornerColumns, int shelfColumns)
    {
        ChromeShape corner = CornerLayout.CornerChromeOf(w, 800, windows: true, FoldScreen.None);
        ChromeShape shelf = CornerLayout.ChromeOf(w, 800, windows: true, FoldScreen.None);

        Assert.Equal(cornerColumns, CornerLayout.BookColumns(corner, w));
        Assert.Equal(shelfColumns, ShelfTitleRules.Columns(shelf, w));
        Assert.Equal(60, CornerLayout.ContentWidth(corner, w) - CornerLayout.ContentWidth(shelf, w));
    }

    [Fact]
    public void Each_fold_state_keeps_the_chrome_it_had_except_that_the_inner_corner_is_a_bar()
    {
        foreach (FoldScreen screen in new[] { Duo, DuoOuter, FoldInner, UltraInner, new FoldScreen(FoldDevice.Fold8, false) })
        {
            foreach ((double w, double h) in new[] { (867.0, 613.0), (393.0, 852.0), (500.0, 800.0), (700.0, 800.0) })
            {
                ChromeShape was = CornerLayout.ChromeOf(w, h, windows: false, screen);
                ChromeShape now = CornerLayout.CornerChromeOf(w, h, windows: false, screen);

                if (FoldLayout.EffectiveScreen(screen, w).IsInner)
                {
                    Assert.Equal(was with { Kind = ChromeKind.Bar, RailWidth = 0 }, now); // Slice 648 F3, D4
                }
                else
                {
                    Assert.Equal(was, now);
                }
            }
        }
    }

    [Theory]
    [InlineData(867, 613, 5, 14)] // the Duo's inner screen: the Books grid keeps its 5 columns and 14 gap under the bar
    [InlineData(857, 643, 5, 12)]
    [InlineData(800, 800, 4, 12)]
    public void The_inner_corners_menu_is_the_bottom_bar_on_every_tab_and_its_books_keep_their_columns(double w, double h, int books, double gap)
    {
        FoldScreen screen = w == 867 ? Duo : w == 857 ? FoldInner : UltraInner;
        ChromeShape corner = CornerLayout.CornerChromeOf(w, h, windows: false, screen);
        CornerSizes sizes = CornerLayout.SizesOf(corner, w, screen);

        Assert.False(corner.IsRail);
        Assert.Equal(0, corner.RailWidth);
        Assert.Equal(0, sizes.RailWidth);
        Assert.Equal(56, sizes.TabRow); // the phone's widest bar, as the iPad's
        Assert.Equal(books, CornerLayout.BookColumns(corner, w, screen));
        Assert.Equal(gap, sizes.GapX);
        Assert.Equal(w, CornerLayout.ContentWidth(corner, w) + (2 * sizes.Content.Left), 6); // the freed rail's width goes to the content
        Assert.True(CornerLayout.ChromeOf(w, h, windows: false, screen).IsRail); // the kids' shelf keeps its rail
    }

    [Fact]
    public void An_inner_screen_narrower_than_600_gets_the_phones_bar_as_before()
    {
        Assert.Equal(CornerLayout.CornerChromeOf(428, 613, windows: false, FoldScreen.None), CornerLayout.CornerChromeOf(428, 613, windows: false, Duo));
        Assert.Equal(CornerLayout.SizesOf(CornerLayout.CornerChromeOf(428, 613, windows: false, FoldScreen.None)), CornerLayout.SizesOf(CornerLayout.CornerChromeOf(428, 613, windows: false, Duo), 428, Duo));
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

    [Theory]
    [InlineData(13, 1.0, 61)]   // "On your shelf": two title lines of 16.8, the gap, a one-line pill
    [InlineData(18, 1.0, 77)]   // a long translation wraps: a two-line pill
    [InlineData(13, 2.0, 149)]  // the system's largest common text size
    public void Every_card_of_the_Windows_grid_keeps_room_for_two_title_lines_and_its_pill(int longestPill, double scale, double expected) =>
        Assert.Equal(expected, StoreLayout.GridWordsHeight(14, longestPill, scale));

    [Fact]
    public void The_two_pane_previews_lines_stand_21_times_1_55_apart_whatever_the_fonts_own_line_height()
    {
        Assert.Equal(34.1, StoreLayout.DuoPreviewLinePitch, 3);
        Assert.Equal(41.8, StoreLayout.DuoPreviewLinePitchRtl, 3); // Farsi: 22 at 1.9
        Assert.Equal(StoreLayout.DuoPreviewLinePitchRtl, StoreLayout.DuoPreviewPitchOf(true));
        // The Fold8 drew lines 1.6 times too far apart at 1.55: the multiplier is the board's pitch over the font's own.
        double drawn = StoreLayout.DuoPreviewLinePitch / 1.55 * 1.6 * 1.55;
        double fitted = StoreLayout.DuoLineHeightFor(drawn, 1.55);
        Assert.Equal(StoreLayout.DuoPreviewLinePitch, drawn / 1.55 * fitted, 3);
        Assert.Equal(1.55, StoreLayout.DuoLineHeightFor(0, 1.55)); // no reading yet: the board's number
        Assert.Equal(1.55, StoreLayout.DuoLineHeightFor(double.NaN, 1.55));
        Assert.Equal(1.9, StoreLayout.DuoLineHeightFor(0, 1.9, rightToLeft: true));
        Assert.Equal(StoreLayout.DuoPreviewLinePitchRtl, 40 / 1.0 * StoreLayout.DuoLineHeightFor(40, 1, rightToLeft: true), 3);
    }

    [Fact]
    public void The_two_pane_previews_read_ink_end_buttons_picture_and_plus_back_row_are_the_boards()
    {
        Assert.Equal("#6f6884", StoreLayout.DuoPreviewReadInk);
        Assert.Equal(0, StoreLayout.DuoPreviewPictureRadius);
        Assert.Equal(72, StoreLayout.DuoPlusBackRow); // 14, the 48 Close button, 10 (Slice 777 part A)
        Assert.Equal(8, StoreLayout.DuoEndButtonPadX);
        Assert.Equal(18, StoreLayout.SheetButtonPadX);
        Assert.Equal(40, StoreLayout.SizesOf(StoreShape.TwoPane, 867).PlusPaneTop); // 40 below the safe top, not below the back button row
    }

    [Theory]
    [InlineData(48, 500, 524, 24)]  // the room ends 24 below the bar's top (the bar's own inset counted twice before): the list is cut at the bar
    [InlineData(48, 500, 548, 0)]   // the room ends at the bar's top: nothing to clear
    [InlineData(48, 500, 560, 0)]   // never negative
    [InlineData(48, 500, 448, 100)] // a bar 100 higher takes 100
    public void The_home_list_is_cut_exactly_at_the_bars_top_with_or_without_a_system_inset(double top, double room, double barTop, double expected) =>
        Assert.Equal(expected, StoreLayout.BarClearance(top, room, barTop));

    private static StoreSizes PhoneNumbers(StoreShape shape) => StoreLayout.SizesOf(StoreShape.Phone, 393) with { Shape = shape };

    // Slice 698 C5: the Duo's 84 rail comes out of the left pane; with no inset (the Folds, and the Duo's callers before) the panes are what they were.
    [Fact]
    public void A_rail_left_of_the_store_narrows_the_left_pane_only()
    {
        var fold = new FoldGutter(433.5, 0);
        StorePanes bare = StoreLayout.SizesOf(867, 613, windows: false, Duo, fold).Panes!.Value;
        StorePanes beside = StoreLayout.SizesOf(867, 613, windows: false, Duo, fold, leftInset: 84).Panes!.Value;

        Assert.Equal(bare.Left - 84, beside.Left, 6);
        Assert.Equal((bare.Line, bare.Right), (beside.Line, beside.Right));
    }
}
