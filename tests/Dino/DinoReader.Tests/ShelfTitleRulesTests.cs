using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 325 part C: the kids' shelf of the 2026-11-08 mock (frames K1-K5, KL1, KT1, KT2, KW1): title give-way, columns and sizes.
public class ShelfTitleRulesTests
{
    [Theory]
    [InlineData(200, 120, 70, ShelfTitle.Full)]
    [InlineData(120, 120, 70, ShelfTitle.Full)]
    [InlineData(119, 120, 70, ShelfTitle.Short)]
    [InlineData(70, 120, 70, ShelfTitle.Short)]
    [InlineData(69, 120, 70, ShelfTitle.Hidden)]
    [InlineData(0, 120, 70, ShelfTitle.Hidden)]
    public void The_title_gives_way_full_then_short_then_hidden(double available, double full, double shortWidth, ShelfTitle expected) =>
        Assert.Equal(expected, ShelfTitleRules.Fit(available, full, shortWidth));

    [Fact]
    public void At_375_with_the_flag_English_Stories_fits_but_My_stories_does_not()
    {
        ShelfSizes k1 = ShelfTitleRules.SizesOf(CornerLayout.ChromeOf(375, 667, false));
        double pill = 130; // lock, "Grown-ups", padding
        double room = ShelfTitleRules.AvailableForTitle(375, k1.Header.Left + k1.Header.Right, k1.Icon, k1.FlagButton, pill, k1.HeaderGap);

        Assert.Equal(ShelfTitle.Short, ShelfTitleRules.Fit(room, 110, 70)); // "My stories" ~110, "Stories" ~70 in 22 pt
    }

    [Fact]
    public void At_375_with_the_flag_German_Fur_Erwachsene_hides_the_title()
    {
        ShelfSizes k1 = ShelfTitleRules.SizesOf(CornerLayout.ChromeOf(375, 667, false));
        double pill = 170; // lock, "Für Erwachsene", padding
        double room = ShelfTitleRules.AvailableForTitle(375, k1.Header.Left + k1.Header.Right, k1.Icon, k1.FlagButton, pill, k1.HeaderGap);

        Assert.Equal(ShelfTitle.Hidden, ShelfTitleRules.Fit(room, 160, 120)); // "Meine Geschichten", "Geschichten"
    }

    [Theory]
    [InlineData(393)]
    [InlineData(440)]
    [InlineData(412)]
    public void Wider_phones_leave_more_room_for_the_title(double width)
    {
        ShelfSizes narrow = ShelfTitleRules.SizesOf(CornerLayout.ChromeOf(375, 667, false));
        ShelfSizes wide = ShelfTitleRules.SizesOf(CornerLayout.ChromeOf(width, 900, false));
        double narrowRoom = ShelfTitleRules.AvailableForTitle(375, narrow.Header.Left + narrow.Header.Right, narrow.Icon, narrow.FlagButton, 130, narrow.HeaderGap);
        double wideRoom = ShelfTitleRules.AvailableForTitle(width, wide.Header.Left + wide.Header.Right, wide.Icon, wide.FlagButton, 130, wide.HeaderGap);

        Assert.True(wideRoom > narrowRoom);
    }

    [Fact]
    public void The_title_slack_decides_a_title_exactly_as_wide_as_its_room()
    {
        Assert.Equal(ShelfTitle.Full, ShelfTitleRules.Fit(100, 100, 60));
        Assert.Equal(ShelfTitle.Short, ShelfTitleRules.Fit(100, 100 + ShelfTitleRules.TitleSlack, 60));
    }

    [Fact]
    public void Without_a_flag_the_title_has_the_flags_room()
    {
        double with = ShelfTitleRules.AvailableForTitle(375, 28, 40, 44, 130, 10);
        double without = ShelfTitleRules.AvailableForTitle(375, 28, 40, 0, 130, 10);

        Assert.Equal(44 + 10, without - with);
    }

    [Theory]
    [InlineData(375, 667, 2)] // K1
    [InlineData(393, 852, 2)] // K2
    [InlineData(440, 956, 2)] // K3
    [InlineData(412, 915, 2)] // K4
    [InlineData(360, 800, 2)] // the S21 (Slice 465: the subscription flow expected 3 columns on a phone; phone portrait is always 2)
    [InlineData(852, 393, 4)] // KL1
    [InlineData(640, 360, 2)]
    [InlineData(820, 1180, 3)] // KT1
    [InlineData(1180, 820, 4)] // KT2
    public void The_shelf_has_the_columns_each_frame_draws(double w, double h, int columns)
    {
        ChromeShape shape = CornerLayout.ChromeOf(w, h, windows: false);

        Assert.Equal(columns, ShelfTitleRules.Columns(shape, w));
    }

    [Theory]
    [InlineData(1100, 4)] // KW1
    [InlineData(800, 4)]
    [InlineData(1920, 6)]
    public void The_Windows_shelf_is_four_columns_and_more_on_a_wide_window(double w, int columns)
    {
        ChromeShape shape = CornerLayout.ChromeOf(w, 760, windows: true);

        Assert.Equal(columns, ShelfTitleRules.Columns(shape, w));
    }

    [Theory] // Slice 714: covers three abreast on a phone-width screen
    [InlineData(FoldDevice.Fold8, false, 411, 658, true)] // the closed Fold8
    [InlineData(FoldDevice.Fold8, true, 428, 643, true)] // half an inner screen
    [InlineData(FoldDevice.Duo, false, 475, 669, false)] // a Split View half of the inner Duo: iOS reports it as the outer screen
    public void Narrow_covers_have_three_title_lines_and_a_small_menu_circle(FoldDevice device, bool inner, double w, double h, bool fillsDisplay)
    {
        FoldScreen screen = new(device, inner);
        ChromeShape shape = CornerLayout.ChromeOf(w, h, false, screen);
        int columns = FoldLayout.GalleryColumns(FoldLayout.EffectiveScreen(screen, w), grownUp: false)!.Value;

        ShelfTileSizes sizes = ShelfTitleRules.TileSizesOf(shape, columns, screen, fillsDisplay);

        Assert.Equal(3, columns);
        Assert.Equal((3, 13d), (sizes.TitleLines, sizes.TitleSize));
        Assert.Equal((26d, 4d, 14d), (sizes.MenuCircle, sizes.MenuInset, sizes.MenuGlyph));
        Assert.Equal(sizes, ShelfTitleRules.TileSizesOf(shape, 4, screen, fillsDisplay));
    }

    private static readonly FoldScreen OuterDuo = new(FoldDevice.Duo, false);

    [Theory] // Slice 714 decision 5, mock F; locked and unlocked draw the same grid
    [InlineData(false)]
    [InlineData(true)]
    public void The_outer_Duo_draws_mock_F_with_the_normal_title_and_menu_circle(bool grownUp)
    {
        ChromeShape shape = grownUp ? CornerLayout.CornerChromeOf(466, 678, false, OuterDuo) : CornerLayout.ChromeOf(466, 678, false, OuterDuo);
        int columns = FoldLayout.GalleryColumns(OuterDuo, grownUp)!.Value;

        WindowShapeSeam.ShelfGeometry grid = ShelfTitleRules.Geometry(shape, columns, OuterDuo, fillsDisplay: true);
        ShelfTileSizes tile = ShelfTitleRules.TileSizesOf(shape, columns, OuterDuo, fillsDisplay: true);

        Assert.Equal(new WindowShapeSeam.ShelfGeometry(16, 0, 16, 3, 14, 16), grid);
        Assert.InRange((466 - grid.Left - grid.Right - (2 * grid.GapX)) / columns, 134, 136); // the board draws 134 and leaves 4 over at the right; the app's columns share it (135.3)
        Assert.Equal((2, 14d), (tile.TitleLines, tile.TitleSize));
        Assert.Equal((34d, 8d, 18d), (tile.MenuCircle, tile.MenuInset, tile.MenuGlyph));
    }

    [Theory] // Slice 714, mock F's header: padding 14, 84 (the system's own), 10, 16; icon 36; title 21; a flag pill 44 tall
    [InlineData(false)]
    [InlineData(true)]
    public void The_outer_Duos_Books_header_is_mock_Fs(bool grownUp)
    {
        ChromeShape shape = grownUp ? CornerLayout.CornerChromeOf(466, 678, false, OuterDuo) : CornerLayout.ChromeOf(466, 678, false, OuterDuo);

        ShelfSizes header = ShelfTitleRules.HeaderSizesOf(shape, OuterDuo, fillsDisplay: true, CornerTab.Books);

        Assert.Equal(new Edges(16, 14, 0, 10), header.Header);
        Assert.Equal((10d, 36d, 10d, 21d), (header.HeaderGap, header.Icon, header.IconRadius, header.Title));
        Assert.Equal((44d, 30d, 66d, 66d), (header.FlagButton, header.Flag, header.FlagButtonWidth, header.FlagWidth));
    }

    [Theory]
    [InlineData(CornerTab.Playlists)]
    [InlineData(CornerTab.Store)]
    [InlineData(CornerTab.Settings)]
    public void The_outer_Duos_other_tabs_keep_the_phones_header(CornerTab tab)
    {
        ChromeShape shape = CornerLayout.ChromeOf(466, 678, false, OuterDuo);

        ShelfSizes header = ShelfTitleRules.HeaderSizesOf(shape, OuterDuo, fillsDisplay: true, tab);

        Assert.Equal(ShelfTitleRules.SizesOf(shape), header);
        Assert.Equal(header.FlagButton, header.FlagWidth); // a round button
    }

    [Theory]
    [InlineData(FoldDevice.Duo, true, 951, 674, false)]
    [InlineData(FoldDevice.Duo, false, 475, 669, false, false)] // a Split View half of the inner Duo: its window does not fill the display
    [InlineData(FoldDevice.Fold8, false, 411, 658, false)]
    [InlineData(FoldDevice.Fold8, true, 857, 643, false)]
    [InlineData(FoldDevice.Fold8Ultra, false, 411, 960, false)]
    [InlineData(FoldDevice.Fold8Ultra, true, 800, 800, false)]
    [InlineData(FoldDevice.None, false, 393, 852, false)]
    [InlineData(FoldDevice.None, false, 440, 956, false)]
    [InlineData(FoldDevice.None, false, 820, 1180, false)]
    [InlineData(FoldDevice.None, false, 1100, 760, true)]
    public void Every_other_screen_keeps_its_shelf_sizes(FoldDevice device, bool inner, double w, double h, bool windows, bool fillsDisplay = true)
    {
        FoldScreen screen = new(device, inner);
        ChromeShape shape = CornerLayout.ChromeOf(w, h, windows, screen);

        Assert.Equal(ShelfTitleRules.SizesOf(shape), ShelfTitleRules.SizesOf(shape, screen, fillsDisplay));
        Assert.Equal(ShelfTitleRules.SizesOf(shape), ShelfTitleRules.HeaderSizesOf(shape, screen, fillsDisplay, CornerTab.Books));
        Assert.Equal(ShelfTitleRules.Geometry(shape, 3), ShelfTitleRules.Geometry(shape, 3, screen, fillsDisplay));
        Assert.Equal(ShelfTitleRules.TileSizesOf(shape, 3), ShelfTitleRules.TileSizesOf(shape, 3, screen, fillsDisplay));
    }

    [Theory] // Slice 618's tile everywhere else, with the shelf's own title size
    [InlineData(375, 667, false, 2)]
    [InlineData(393, 852, false, 2)]
    [InlineData(440, 956, false, 2)]
    [InlineData(852, 393, false, 4)]
    [InlineData(820, 1180, false, 3)] // three columns on a tablet are wide covers
    [InlineData(1180, 820, false, 4)]
    [InlineData(1100, 760, true, 4)]
    public void Every_other_shelf_keeps_two_title_lines_and_the_34_circle(double w, double h, bool windows, int columns)
    {
        ChromeShape shape = CornerLayout.ChromeOf(w, h, windows);

        ShelfTileSizes sizes = ShelfTitleRules.TileSizesOf(shape, columns);

        Assert.Equal((2, ShelfTitleRules.SizesOf(shape).TileTitle), (sizes.TitleLines, sizes.TitleSize));
        Assert.Equal((34d, 8d, 18d), (sizes.MenuCircle, sizes.MenuInset, sizes.MenuGlyph));
    }

    // Slice 830 A1: a large system text size gives the titles more lines, so words wrap whole instead of ending in dots.
    [Theory]
    [InlineData(1.0, 0)]
    [InlineData(1.3, 0)]
    [InlineData(1.31, 1)]
    [InlineData(1.75, 1)]
    [InlineData(1.76, 2)]
    [InlineData(2.25, 2)]
    public void A_larger_text_size_adds_title_lines(double scale, int extra) => Assert.Equal(extra, ShelfTitleRules.ExtraTitleLines(scale));

    [Theory]
    [InlineData(1100, 760, true, 4)]
    [InlineData(393, 852, false, 3)]
    public void The_title_lines_grow_with_the_text_size_and_the_rest_stays(double w, double h, bool windows, int columns)
    {
        ChromeShape shape = CornerLayout.ChromeOf(w, h, windows);
        ShelfTileSizes normal = ShelfTitleRules.TileSizesOf(shape, columns);
        ShelfTileSizes large = ShelfTitleRules.TileSizesOf(shape, columns, textScale: 2.25);

        Assert.Equal(normal.TitleLines + 2, large.TitleLines);
        Assert.Equal(normal with { TitleLines = large.TitleLines }, large);
    }

    // Slice 830 F1/F2: a title that fits keeps its size with the system's text size; one that does not is drawn at the largest size, without the scale, at which it fits.
    [Fact]
    public void A_title_that_fits_keeps_its_full_size_and_follows_the_system()
    {
        ShelfTitleRules.TitleSize size = ShelfTitleRules.TitleSizeFor(16, 2.25, (_, _) => true);

        Assert.Equal(new ShelfTitleRules.TitleSize(16, true), size);
    }

    [Fact]
    public void A_title_with_a_long_word_gets_the_largest_size_that_fits_without_the_scale()
    {
        var asked = new List<(double Size, bool Follow)>();

        ShelfTitleRules.TitleSize size = ShelfTitleRules.TitleSizeFor(16, 2.25, (s, follow) => { asked.Add((s, follow)); return !follow && s <= 20; });

        Assert.Equal(new ShelfTitleRules.TitleSize(20, false), size);
        Assert.Equal((16d, true), asked[0]);
        Assert.Equal((36d, false), asked[1]); // what the system would have drawn, then one step down each time
    }

    [Fact]
    public void A_title_no_size_fits_is_drawn_at_the_floor()
    {
        ShelfTitleRules.TitleSize size = ShelfTitleRules.TitleSizeFor(16, 1, (_, _) => false);

        Assert.Equal(new ShelfTitleRules.TitleSize(9.6, false), size);
    }

    [Theory]
    [InlineData("The Gingerbread Man", "Gingerbread")]
    [InlineData("Goldilocks and the Three Bears", "Goldilocks")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void The_longest_word_is_the_one_checked_for_a_cut(string? title, string expected) => Assert.Equal(expected, ShelfTitleRules.LongestWord(title));

    [Fact]
    public void The_header_sizes_follow_frames_K1_to_K4()
    {
        ShelfSizes k1 = ShelfTitleRules.SizesOf(CornerLayout.ChromeOf(375, 667, false));
        ShelfSizes k2 = ShelfTitleRules.SizesOf(CornerLayout.ChromeOf(393, 852, false));
        ShelfSizes k3 = ShelfTitleRules.SizesOf(CornerLayout.ChromeOf(440, 956, false));
        ShelfSizes k4 = ShelfTitleRules.SizesOf(CornerLayout.ChromeOf(412, 915, false));

        Assert.Equal([40d, 44d, 48d, 44d], [k1.Icon, k2.Icon, k3.Icon, k4.Icon]);
        Assert.Equal([22d, 22d, 24d, 22d], [k1.Title, k2.Title, k3.Title, k4.Title]);
        Assert.Equal([44d, 44d, 48d, 48d], [k1.FlagButton, k2.FlagButton, k3.FlagButton, k4.FlagButton]);
        Assert.Equal([26d, 26d, 30d, 30d], [k1.Flag, k2.Flag, k3.Flag, k4.Flag]);
        Assert.Equal([44d, 44d, 48d, 48d], [k1.PillHeight, k2.PillHeight, k3.PillHeight, k4.PillHeight]);
    }

    [Fact]
    public void The_pill_is_as_tall_in_the_shelf_as_the_coral_pill_is_in_the_corner_so_going_in_and_coming_out_is_the_same_tap()
    {
        foreach ((double w, double h, bool windows) in new[] { (375d, 667d, false), (393d, 852d, false), (440d, 956d, false), (412d, 915d, false), (852d, 393d, false), (820d, 1180d, false), (1180d, 820d, false), (1100d, 760d, true) })
        {
            ChromeShape shape = CornerLayout.ChromeOf(w, h, windows);

            Assert.Equal(CornerLayout.SizesOf(shape).PillHeight, ShelfTitleRules.SizesOf(shape).PillHeight);
            Assert.Equal(CornerLayout.SizesOf(shape).RailWidth, ShelfTitleRules.SizesOf(shape).RailWidth);
        }
    }

    [Fact]
    public void Covers_are_round_16_and_18_on_a_tablet_held_upright()
    {
        Assert.Equal(16, ShelfTitleRules.SizesOf(CornerLayout.ChromeOf(375, 667, false)).CoverRadius);
        Assert.Equal(18, ShelfTitleRules.SizesOf(CornerLayout.ChromeOf(820, 1180, false)).CoverRadius);
        Assert.Equal(5, ShelfTitleRules.SizesOf(CornerLayout.ChromeOf(820, 1180, false)).ShadowOffset);
    }

    [Theory]
    [InlineData(14, 2, 35)]
    [InlineData(16, 2, 40)]
    [InlineData(14, 4, 70)]
    [InlineData(16, 3, 60)]
    [InlineData(16, 4, 80)]
    [InlineData(13, 3, 49)] // 48.75 rounds up
    public void A_title_box_is_never_lower_than_its_lines_times_size_times_1_25(double size, int lines, double expected)
    {
        Assert.Equal(expected, ShelfTitleRules.MinTitleBox(size, lines));
    }

    [Fact]
    public void The_shelf_geometry_beside_a_rail_has_the_content_padding()
    {
        ChromeShape kt1 = CornerLayout.ChromeOf(820, 1180, false);

        WindowShapeSeam.ShelfGeometry geometry = ShelfTitleRules.Geometry(kt1, 3);

        Assert.Equal((28d, 40d, 32d, 3), (geometry.Left, geometry.Top, geometry.Right, geometry.Columns));
        Assert.Equal((18d, 28d), (geometry.GapX, geometry.GapY));
    }
}
