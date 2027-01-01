using DinoReader.Core;

namespace DinoReader.Tests;

public class OnboardingLayoutTests
{
    // Slice 363 (mock Missing States G1-G3): one centred card from 600 wide, the bottom sheet under it.
    [Theory]
    [InlineData(1100, 760)] // the Windows window of G1 and G2
    [InlineData(804, 1164)] // a tablet held upright
    [InlineData(1164, 804)] // a tablet held sideways
    [InlineData(600, 900)]
    [InlineData(800, 1280)]
    public void Gate_from_600_wide_and_tall_enough_is_the_440_dp_card(double w, double h)
    {
        GateShape shape = OnboardingLayout.Gate(w, h);
        Assert.Equal(GateMode.Card, shape.Mode);
        Assert.True(shape.Card);
        Assert.False(shape.Short);
        Assert.Equal(440, shape.CardWidth);
    }

    [Theory]
    [InlineData(852, 393)] // G3: a phone held sideways
    [InlineData(760, 360)]
    [InlineData(640, 320)]
    [InlineData(1100, 500)] // a short Windows window
    [InlineData(864, 405)]
    public void Gate_from_600_wide_but_short_is_the_470_dp_short_card(double w, double h)
    {
        GateShape shape = OnboardingLayout.Gate(w, h);
        Assert.Equal(GateMode.ShortCard, shape.Mode);
        Assert.True(shape.Short);
        Assert.Equal(470, shape.CardWidth);
    }

    [Theory]
    [InlineData(360, 760)]
    [InlineData(412, 915)]
    [InlineData(393, 852)]
    [InlineData(599, 1200)]
    public void Gate_under_600_wide_and_540_or_taller_keeps_the_bottom_sheet(double w, double h)
    {
        GateShape shape = OnboardingLayout.Gate(w, h);
        Assert.Equal(GateMode.Sheet, shape.Mode);
        Assert.False(shape.Card);
        Assert.Equal(0, shape.CardWidth);
    }

    [Theory]
    [InlineData(600, 900, 440)] // 600 - 48 = 552, so the drawn 440
    [InlineData(852, 393, 470)]
    [InlineData(500, 450, 452)] // narrow and short: the short card clamped to the window, not the sheet
    public void Gate_card_never_exceeds_the_window_less_48_dp(double w, double h, double expected)
    {
        double width = OnboardingLayout.Gate(w, h).CardWidth;
        Assert.Equal(expected, width);
        Assert.True(width <= w - 48);
    }

    [Fact]
    public void Gate_card_choice_changes_at_the_short_height_only()
    {
        Assert.Equal(GateMode.ShortCard, OnboardingLayout.Gate(1000, OnboardingLayout.GateShortBelowHeight - 1).Mode);
        Assert.Equal(GateMode.Card, OnboardingLayout.Gate(1000, OnboardingLayout.GateShortBelowHeight).Mode);
    }

    [Theory]
    [InlineData(804, TabletCardKind.Gate, 520)]
    [InlineData(804, TabletCardKind.BookSheet, 560)]
    [InlineData(600, TabletCardKind.Gate, 520)]
    [InlineData(600, TabletCardKind.BookSheet, 520)]
    [InlineData(100, TabletCardKind.Gate, 20)]
    [InlineData(50, TabletCardKind.Gate, 0)]
    public void A_card_is_the_window_less_80_dp_never_over_its_drawn_width(double w, TabletCardKind kind, double expected) =>
        Assert.Equal(expected, TabletCardLayout.CardWidth(w, kind));

    // Slice 701 part B (board i8_O3): the listen step's panel is as tall as its words, up to what the picture has left under the tag and the switch.
    [Theory]
    [InlineData(60, 500, 72)] // short words: their own height and the padding, not the cap
    [InlineData(600, 500, 430)] // words over the cap scroll inside it
    [InlineData(200, 100, 72)] // a picture lower than the smallest panel
    [InlineData(30, 100, 42)] // short words on such a picture stay short
    public void The_listen_panel_is_as_tall_as_its_words_up_to_the_room_on_the_picture(double words, double picture, double expected) =>
        Assert.Equal(expected, OnboardingLayout.ListenPanelHeight(words, padding: 12, picture, taken: 70));

    [Theory]
    [InlineData(0, 2, 0, 0)]
    [InlineData(1, 2, 0, 1)]
    [InlineData(2, 2, 1, 0)]
    [InlineData(2, 3, 0, 2)]
    [InlineData(3, 3, 1, 0)]
    [InlineData(13, 3, 4, 1)]
    [InlineData(5, 0, 5, 0)]
    public void Cell_of_fills_row_by_row(int index, int columns, int row, int column) =>
        Assert.Equal(new GridCell(row, column), OnboardingLayout.CellOf(index, columns));

    [Theory]
    [InlineData(14, 2, 7)]
    [InlineData(14, 3, 5)]
    [InlineData(0, 3, 0)]
    [InlineData(6, 3, 2)]
    public void Rows_for_rounds_up(int count, int columns, int rows) =>
        Assert.Equal(rows, OnboardingLayout.RowsFor(count, columns));

    // Each language's own name, in dp at size 16, measured from the bundled fonts at their bold weight (a system bold face where the app bundles none). A new language adds its width here.
    private static readonly Dictionary<string, double> NameWidthsAt16 = new()
    {
        ["English"] = 52.8, ["فارسی"] = 54.9, ["Français"] = 62.7, ["Español"] = 57.5, ["Português"] = 75.0, ["中文"] = 32.0, ["العربية"] = 64.4, ["Русский"] = 62.8,
        ["日本語"] = 48.0, ["Dansk"] = 44.0, ["Suomi"] = 43.4, ["Svenska"] = 59.9, ["Norsk"] = 42.1, ["Nederlands"] = 82.7, ["Deutsch"] = 59.4, ["Italiano"] = 55.5,
        ["Polski"] = 43.0, ["Українська"] = 85.8, ["한국어"] = 44.2, ["Română"] = 57.9, ["Türkçe"] = 50.8, ["हिन्दी"] = 34.2,
    };

    // Slice 701 A review 1: every name is whole in its button on a 360 dp phone and the iPhone 8, picked and ticked or not, also with a larger system font.
    [Theory]
    [InlineData(360, 780, 1.0)]
    [InlineData(360, 640, 1.0)]
    [InlineData(375, 667, 1.0)]
    [InlineData(360, 780, 1.3)]
    [InlineData(375, 667, 2.0)]
    public void Every_language_name_fits_whole_in_its_button(double width, double height, double fontScale)
    {
        OnboardingShape shape = OnboardingLayout.Shape(width, height, windows: false, intro: false);
        int columns = OnboardingLayout.LanguageColumns(shape);
        double side = shape.Compact ? 16 : 20; // the page's side padding (OnboardingShell.PlaceLanguages)
        double tile = (width - (2 * side) - ((columns - 1) * OnboardingLayout.LanguageGap(shape))) / columns;
        Assert.Equal(2, columns);
        foreach (string name in LanguageNames.All.Select(language => language.NativeName))
        {
            foreach ((bool picked, bool ticked) in new[] { (false, false), (true, false), (true, true) })
            {
                double room = OnboardingLayout.LanguageNameRoom(tile, OnboardingLayout.FlagSize(shape), picked, ticked);
                double drawn = NameWidthsAt16[name] * fontScale;
                double size = OnboardingLayout.FittedNameSize(16, drawn, room);
                Assert.True(drawn * size / 16 <= room, $"{name} is cut: {drawn * size / 16:0.0} in {room:0.0}");
                Assert.True(size * fontScale >= 12, $"{name} is too small to read: {size * fontScale:0.0}");
            }
        }
    }

    // Slice 701 part E (boards win_O1, win_O2, duo_O1 and duo_O2): the same on Windows, on the two screens of a Duo and on the inner screens of the Folds.
    [Theory]
    [InlineData(1280, 768, true, false)]
    [InlineData(800, 528, true, true)] // the smallest Dino window
    [InlineData(867, 613, false, false)]
    [InlineData(867, 613, false, true)]
    [InlineData(857, 643, false, true)]
    [InlineData(800, 800, false, true)]
    public void Every_language_name_fits_whole_beside_the_picture(double width, double height, bool windows, bool stories)
    {
        FoldScreen screen = windows ? FoldScreen.None : new FoldScreen(FoldDevice.Duo, true);
        OnboardingShape shape = OnboardingLayout.LanguagesShape(width, height, windows, screen, windows ? null : new FoldGutter(width / 2, 0));
        LanguageTile tile = OnboardingLayout.LanguageTileOf(shape, stories);
        int columns = OnboardingLayout.LanguageColumns(shape, stories);
        double room = shape.StepPane - (2 * OnboardingLayout.PairedSizesOf(shape).Side) - ((columns - 1) * OnboardingLayout.LanguageGap(shape));
        foreach ((string name, double wide) in NameWidthsAt16)
        {
            double drawn = wide * tile.Name / 16;
            double size = OnboardingLayout.FittedNameSize(tile.Name, drawn, OnboardingLayout.LanguageNameRoom(room / columns, tile, picked: true, ticked: stories));
            Assert.True(size >= 10.5, $"{name} is too small to read: {size:0.0}");
        }
    }

    [Fact]
    public void A_name_that_fits_keeps_its_size_and_so_does_one_not_measured_yet()
    {
        Assert.Equal(16, OnboardingLayout.FittedNameSize(16, 60, 90));
        Assert.Equal(16, OnboardingLayout.FittedNameSize(16, 0, 90));
        Assert.Equal(16, OnboardingLayout.FittedNameSize(16, 60, 0));
    }

    // Slice 750 J2: a stale measure (the same width at a smaller size) must not shrink the name a second time.
    [Fact]
    public void A_width_that_did_not_fall_with_the_size_gives_no_second_shrink()
    {
        double size = OnboardingLayout.FittedNameSize(16, 100, 85); // 13.5
        Assert.Equal(13.5, size);
        Assert.Equal(size, OnboardingLayout.CheckedNameSize(size, 100, 100, 85));
        Assert.Equal(size, OnboardingLayout.CheckedNameSize(size, 100, 120, 85));
    }

    [Fact]
    public void A_width_that_fell_and_fits_keeps_the_size()
    {
        Assert.Equal(13.5, OnboardingLayout.CheckedNameSize(13.5, 100, 84, 85));
    }

    [Fact]
    public void A_long_name_that_fell_but_is_still_too_wide_shrinks_once_more()
    {
        double size = OnboardingLayout.CheckedNameSize(13.5, 100, 90, 80); // 90 at 13.5 -> 12 at most
        Assert.Equal(12, size);
        Assert.Equal(13.5, OnboardingLayout.CheckedNameSize(13.5, 100, 0, 80)); // not measured
    }

    [Fact]
    public void The_boundaries_of_the_second_check_keep_the_size()
    {
        Assert.Equal(13.5, OnboardingLayout.CheckedNameSize(13.5, 100, 85, 85)); // the fallen width equals the room: it fits
        Assert.Equal(13.5, OnboardingLayout.CheckedNameSize(13.5, 100, 99.5, 99.5)); // a width just under the previous one that fits
        Assert.Equal(13.5, OnboardingLayout.CheckedNameSize(13.5, 100, -1, 80)); // a negative measure is not a measure
    }

    // The mock's tile: 12 at the sides, 2 of border only when not picked, and a tick that is not shown takes nothing.
    [Theory]
    [InlineData(false, false, 89)]
    [InlineData(true, false, 93)]
    [InlineData(true, true, 65)]
    public void A_name_gets_what_the_flag_and_a_shown_tick_leave(bool picked, bool ticked, double room) =>
        Assert.Equal(room, OnboardingLayout.LanguageNameRoom(156, 28, picked, ticked));

    // Slice 750 J2: a phone held sideways, by the width its page has after the insets.
    private const double SidewaysPanePaddings = 24 + 50; // OL1's right pane (OnboardingShell.SplitPadding, in the head)

    private static OnboardingShape Sideways(double pageWidth) => OnboardingLayout.WithLanguageRoom(
        OnboardingLayout.LanguagesShape(852, 393, windows: false, FoldScreen.None, null),
        pageWidth - OnboardingLayout.PhoneLandscapePane - SidewaysPanePaddings);

    [Theory]
    [InlineData(725, 2)] // the S21
    [InlineData(734, 2)] // an iPhone 15 Pro inside its side insets
    [InlineData(809, 2)]
    [InlineData(810, 3)] // three of exactly 140
    [InlineData(852, 3)] // OL1's window: three of 154
    public void A_phone_held_sideways_has_three_columns_only_where_the_buttons_are_wide_enough(double pageWidth, int columns)
    {
        OnboardingShape shape = Sideways(pageWidth);
        Assert.Equal(columns, OnboardingLayout.LanguageColumns(shape));
        Assert.Equal(columns, OnboardingLayout.LanguageColumns(shape, stories: true));
        Assert.True(OnboardingLayout.LanguageTileWidth(shape, columns) >= OnboardingLayout.SidewaysThreeColumnTile);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_phone_held_sideways_has_the_button_sizes_of_board_OL1(bool stories)
    {
        var drawn = new LanguageTile(Flag: 24, Name: 15, Padding: 10, Gap: 8);
        Assert.Equal(drawn, OnboardingLayout.LanguageTileOf(Sideways(725), stories));
        Assert.Equal(drawn, OnboardingLayout.LanguageTileOf(Sideways(852), stories));
    }

    // "Nederlands" was drawn at 9 on the S21: three buttons of 112 dp had no room for it.
    [Theory]
    [InlineData(725, false, 15)]
    [InlineData(725, true, 15)]
    [InlineData(810, false, 10.5)]
    [InlineData(810, true, 10.5)]
    public void Every_language_name_is_readable_on_a_phone_held_sideways(double pageWidth, bool stories, double smallest)
    {
        OnboardingShape shape = Sideways(pageWidth);
        LanguageTile tile = OnboardingLayout.LanguageTileOf(shape, stories);
        double width = OnboardingLayout.LanguageTileWidth(shape, OnboardingLayout.LanguageColumns(shape, stories));
        foreach ((string name, double wide) in NameWidthsAt16)
        {
            foreach (bool picked in new[] { false, true })
            {
                double room = OnboardingLayout.LanguageNameRoom(width, tile, picked, ticked: picked && stories);
                double size = OnboardingLayout.FittedNameSize(tile.Name, wide * tile.Name / 16, room);
                Assert.True(size >= smallest, $"{name} is too small to read: {size:0.0}");
            }
        }
    }

    [Theory]
    [InlineData(852, 393, -1, -1, 0.0, 852)] // never sized, a sideways window
    [InlineData(852, 393, 0, 0, 118.0, 734)] // never sized: without the side insets
    [InlineData(852, 393, -1, -1, null, 0)] // never sized, insets not known yet
    [InlineData(393, 852, -1, -1, 0.0, 0)] // never sized, an upright window
    [InlineData(852, 393, 734, 372, null, 734)] // sized sideways: its own width
    [InlineData(852, 393, 734, 372, 118.0, 734)] // the insets are already out of it
    [InlineData(852, 393, 393, 800, null, 0)] // still upright right after a turn
    public void The_button_list_takes_its_room_from_the_shell_and_from_the_window_only_before_the_shell_is_sized(double windowWidth, double windowHeight, double shellWidth, double shellHeight, double? sideInsets, double width) =>
        Assert.Equal(width, OnboardingLayout.LanguageRoomWidth(windowWidth, windowHeight, shellWidth, shellHeight, sideInsets));

    // The guess before the shell is sized and the sized shell agree, so the columns never jump.
    [Theory]
    [InlineData(118, 2)] // an iPhone's side insets
    [InlineData(24, 3)] // a small cutout on an Android phone
    public void A_phone_started_sideways_has_the_same_columns_before_and_after_its_shell_is_sized(double sideInsets, int columns)
    {
        OnboardingShape before = Sideways(OnboardingLayout.LanguageRoomWidth(852, 393, -1, -1, sideInsets));
        OnboardingShape after = Sideways(OnboardingLayout.LanguageRoomWidth(852, 393, 852 - sideInsets, 372, null));
        Assert.True(OnboardingLayout.LanguageRoomKnown(before));
        Assert.Equal(columns, OnboardingLayout.LanguageColumns(before));
        Assert.Equal(columns, OnboardingLayout.LanguageColumns(after));
    }

    [Fact]
    public void Insets_that_are_not_known_give_no_room_before_the_shell_is_sized() =>
        Assert.False(OnboardingLayout.LanguageRoomKnown(Sideways(OnboardingLayout.LanguageRoomWidth(852, 393, -1, -1, null))));

    [Fact]
    public void Only_a_phone_held_sideways_carries_the_width_of_its_button_list()
    {
        OnboardingShape sideways = OnboardingLayout.LanguagesShape(852, 393, windows: false, FoldScreen.None, null);
        Assert.False(OnboardingLayout.LanguageRoomKnown(sideways));
        Assert.Equal(2, OnboardingLayout.LanguageColumns(sideways)); // with no room yet
        Assert.True(OnboardingLayout.LanguageRoomKnown(OnboardingLayout.WithLanguageRoom(sideways, 351)));
        Assert.Equal(sideways, OnboardingLayout.WithLanguageRoom(sideways, -14));
        foreach ((double width, double height, bool windows) in new[] { (360.0, 780.0, false), (1180.0, 820.0, false), (820.0, 1180.0, false), (1280.0, 768.0, true), (700.0, 528.0, true) })
        {
            OnboardingShape shape = OnboardingLayout.LanguagesShape(width, height, windows, FoldScreen.None, null);
            Assert.True(OnboardingLayout.LanguageRoomKnown(shape));
            Assert.Equal(shape, OnboardingLayout.WithLanguageRoom(shape, 500));
        }
    }
}
