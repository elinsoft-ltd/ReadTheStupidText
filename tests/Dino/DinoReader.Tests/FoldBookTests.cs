using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 403 items 2-5, 8-10: the pure rules behind the open book, the screen guesses and the crease.
public class FoldBookTests
{
    [Theory]
    [InlineData(FoldDevice.Fold8, false, 4)] // DO2 / FO2
    [InlineData(FoldDevice.Fold8Ultra, false, 3)] // UO2
    [InlineData(FoldDevice.Fold8, true, 5)] // DI1 / FI1
    [InlineData(FoldDevice.Fold8Ultra, true, 4)] // UI1
    public void The_books_tab_counts_are_the_corner_counts(FoldDevice device, bool inner, int columns) =>
        Assert.Equal(columns, FoldLayout.CornerBookColumns(new FoldScreen(device, inner)));

    [Theory]
    [InlineData(FoldDevice.Fold8, false, 3)] // DO1
    [InlineData(FoldDevice.Fold8Ultra, false, 2)] // UO1
    [InlineData(FoldDevice.Fold8, true, 4)] // DI4
    [InlineData(FoldDevice.Fold8Ultra, true, 3)] // UI4
    public void The_shelf_grid_is_the_same_locked_and_unlocked(FoldDevice device, bool inner, int columns)
    {
        var screen = new FoldScreen(device, inner);

        Assert.Equal(columns, FoldLayout.GalleryColumns(screen, grownUp: false));
        Assert.Equal(columns, FoldLayout.GalleryColumns(screen, grownUp: true));
    }

    [Fact]
    public void A_wide_window_with_no_fold_is_no_cover_and_waits_for_the_layout()
    {
        Assert.Equal(FoldScreen.None, FoldLayout.AndroidScreenOf(700, 800, false));
        Assert.True(FoldLayout.AndroidLayoutIsStale(857, false));
        Assert.False(FoldLayout.AndroidLayoutIsStale(857, true));
        Assert.False(FoldLayout.AndroidLayoutIsStale(411, false));
        Assert.True(FoldLayout.AndroidLayoutIsStale(411, true)); // review 2 #5: just folded to the cover, the cached layout still has the fold
    }

    [Theory]
    [InlineData(857, 643, true, FoldDevice.Fold8, true)]
    [InlineData(800, 800, true, FoldDevice.Fold8Ultra, true)]
    [InlineData(411, 658, false, FoldDevice.Fold8, false)]
    [InlineData(411, 960, false, FoldDevice.Fold8Ultra, false)]
    public void Android_screens_are_told_apart_by_their_drawn_sizes(double width, double height, bool inner, FoldDevice device, bool expectInner)
    {
        FoldScreen screen = FoldLayout.AndroidScreenOf(width, height, inner);

        Assert.Equal(device, screen.Device);
        Assert.Equal(expectInner, screen.IsInner);
    }

    [Theory]
    [InlineData(857, 600, FoldDevice.Fold8, true)] // system bars take height off the drawn 643
    [InlineData(820, 700, FoldDevice.Fold8, true)] // nearly square is not enough: nearer the Fold8's drawn size
    [InlineData(790, 780, FoldDevice.Fold8Ultra, true)]
    [InlineData(411, 700, FoldDevice.Fold8, false)]
    [InlineData(411, 900, FoldDevice.Fold8Ultra, false)]
    public void An_android_screen_is_the_nearer_of_the_two_drawn_sizes(double width, double height, FoldDevice device, bool inner) =>
        Assert.Equal(device, FoldLayout.AndroidScreenOf(width, height, inner).Device);

    [Fact]
    public void The_drawn_sizes_are_the_ones_in_the_emulator_profiles()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(dir!.FullName, "tools", "emulator", "fold-profiles.json")));
        var sizes = json.RootElement.GetProperty("profiles").EnumerateArray().ToDictionary(
            p => p.GetProperty("name").GetString()!,
            p => p);
        AssertSize(sizes["RTST_Fold8"], "outer", FoldLayout.Fold8OuterWidth, FoldLayout.Fold8OuterHeight);
        AssertSize(sizes["RTST_Fold8"], "inner", FoldLayout.Fold8InnerWidth, FoldLayout.Fold8InnerHeight);
        AssertSize(sizes["RTST_Fold8Ultra"], "outer", FoldLayout.UltraOuterWidth, FoldLayout.UltraOuterHeight);
        AssertSize(sizes["RTST_Fold8Ultra"], "inner", FoldLayout.UltraInnerWidth, FoldLayout.UltraInnerHeight);
    }

    private static void AssertSize(System.Text.Json.JsonElement profile, string screen, double width, double height)
    {
        System.Text.Json.JsonElement size = profile.GetProperty(screen);
        Assert.Equal(width, size.GetProperty("widthDp").GetDouble());
        Assert.Equal(height, size.GetProperty("heightDp").GetDouble());
    }

    [Theory]
    [InlineData(867, 613, FoldDevice.Duo, true)]
    [InlineData(433, 613, FoldDevice.Duo, false)]
    [InlineData(393, 852, FoldDevice.None, false)] // a plain phone upright
    [InlineData(852, 393, FoldDevice.None, false)] // a plain phone held sideways
    [InlineData(1180, 820, FoldDevice.None, false)] // an iPad is not on the phone path; its aspect is 1.44 but the adapter only runs for the phone idiom, so the rule alone still says Duo here
    public void The_Duo_is_told_from_its_aspect_ratio_alone(double width, double height, FoldDevice device, bool inner)
    {
        FoldScreen screen = FoldLayout.IosScreenOf(width, height);

        if (width == 1180)
        {
            Assert.Equal(FoldDevice.Duo, screen.Device); // pinned: the idiom check lives in the iOS adapter
            return;
        }

        Assert.Equal(device, screen.Device);
        Assert.Equal(inner, screen.IsInner);
    }

    [Fact]
    public void The_Duo_gutter_is_the_middle_of_the_inner_window_and_none_outside()
    {
        Assert.Equal(new FoldGutter(433.5, 0), FoldLayout.IosGutterOf(new FoldScreen(FoldDevice.Duo, true), 867));
        Assert.Null(FoldLayout.IosGutterOf(new FoldScreen(FoldDevice.Duo, false), 433));
        Assert.Null(FoldLayout.IosGutterOf(FoldScreen.None, 867));
    }

    [Fact]
    public void An_open_book_needs_an_inner_screen_and_a_fold_in_the_window()
    {
        var inner = new FoldScreen(FoldDevice.Fold8, true);

        Assert.NotNull(FoldLayout.OpenBookOf(inner, 857, 643, new FoldGutter(428.5, 0)));
        Assert.Null(FoldLayout.OpenBookOf(inner, 857, 643, null));
        Assert.Null(FoldLayout.OpenBookOf(FoldScreen.None, 857, 643, new FoldGutter(428.5, 0)));
        Assert.Null(FoldLayout.OpenBookOf(new FoldScreen(FoldDevice.Fold8, false), 411, 658, new FoldGutter(205, 0)));
        Assert.Null(FoldLayout.OpenBookOf(inner, 428, 643, new FoldGutter(214, 0))); // a half-width split shows the cover layouts (Decision 3)
    }

    [Theory]
    [InlineData(ReadingMode.PictureAndText, OpenBookView.PictureLeftWordsRight)]
    [InlineData(ReadingMode.PictureOnly, OpenBookView.PictureAcross)]
    [InlineData(ReadingMode.Text, OpenBookView.WordsAcross)]
    public void Each_reading_view_has_its_book_arrangement(ReadingMode mode, OpenBookView view) =>
        Assert.Equal(view, FoldLayout.ViewOf(mode));

    [Theory]
    [InlineData(0, 4, false, 0, 1)]
    [InlineData(1, 4, false, 2, 3)]
    [InlineData(0, 4, true, 1, 0)] // a right-to-left book starts on the right: page 0 right, page 1 left
    [InlineData(1, 4, true, 3, 2)]
    public void A_spread_holds_pages_2k_and_2k_plus_1_and_a_right_to_left_book_swaps_the_columns(int spread, int pages, bool rtl, int left, int right)
    {
        FoldLayout.SpreadPair pair = FoldLayout.SpreadPagesOf(spread, pages, rtl);

        Assert.Equal(left, pair.Left);
        Assert.Equal(right, pair.Right);
    }

    [Theory]
    [InlineData(false, 4, null)] // the last odd page is shown alone: left column for a left-to-right book ...
    [InlineData(true, null, 4)] // ... right column for a right-to-left one
    public void A_last_odd_page_is_shown_alone(bool rtl, int? left, int? right)
    {
        FoldLayout.SpreadPair pair = FoldLayout.SpreadPagesOf(2, 5, rtl);

        Assert.Equal(left, pair.Left);
        Assert.Equal(right, pair.Right);
    }

    [Theory]
    [InlineData(3, 3)]
    [InlineData(-1, 0)]
    public void A_spread_outside_the_book_holds_nothing(int spread, int pages)
    {
        Assert.Equal(new FoldLayout.SpreadPair(null, null), FoldLayout.SpreadPagesOf(spread, pages, false));
        Assert.Equal(new FoldLayout.SpreadPair(null, null), FoldLayout.SpreadPagesOf(spread, pages, true));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(5, 3)]
    [InlineData(6, 3)]
    public void Pages_pair_up_into_spreads(int pages, int spreads) => Assert.Equal(spreads, FoldLayout.SpreadCount(pages));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(5, 2)]
    [InlineData(-1, -1)]
    public void A_page_belongs_to_one_spread_so_a_fold_keeps_the_reading_position(int page, int spread) => Assert.Equal(spread, FoldLayout.SpreadOfPage(page));

    [Theory]
    [InlineData(ReadingMode.Text, 0, 1)]
    [InlineData(ReadingMode.Text, 1, 3)] // Slice 542 item 2: the text-only spread 1 holds pages 3 and 4
    [InlineData(ReadingMode.Text, 2, 5)]
    [InlineData(ReadingMode.PictureOnly, 1, 2)]
    public void The_wander_pill_counts_pages_not_spreads(ReadingMode mode, int readingPage, int shown) => Assert.Equal(shown, FoldLayout.PageNumberShown(readingPage, mode));

    [Theory]
    [InlineData(2, 5)] // 3 spreads (5 or 6 pages): the last spread starts at page 5
    [InlineData(3, 5)] // the back-cover spread index is clamped to the last real spread
    [InlineData(9, 5)]
    [InlineData(1, 3)]
    public void The_wander_pill_never_shows_a_page_past_the_last_spread(int readingPage, int shown) => Assert.Equal(shown, FoldLayout.PageNumberShown(readingPage, ReadingMode.Text, 3));

    [Theory]
    [InlineData(1, 3, 3)] // the sentence is on the spread's second page: that page is kept
    [InlineData(1, 2, 2)]
    [InlineData(1, 5, 2)] // the sentence is elsewhere: the spread's first page
    [InlineData(1, -1, 2)]
    public void A_fold_keeps_the_page_being_read_not_always_the_left_page(int spread, int sentencePage, int kept) => Assert.Equal(kept, FoldLayout.ShownPageOfSpread(spread, sentencePage));

    [Theory]
    [InlineData(0, true, 3, 1)]
    [InlineData(2, true, 3, 2)] // the last spread stays
    [InlineData(0, false, 3, 0)] // the first spread stays
    [InlineData(2, false, 3, 1)]
    [InlineData(0, true, 0, 0)]
    public void A_swipe_turns_by_one_spread_and_stops_at_the_ends(int spread, bool toNext, int count, int turned) =>
        Assert.Equal(turned, FoldLayout.SpreadAfterTurn(spread, toNext, count));

    [Fact]
    public void Each_text_column_is_one_page_wide_and_the_right_column_starts_where_the_right_page_does()
    {
        BookPages pages = FoldLayout.PagesOf(857, 643, new FoldGutter(428.5, 0))!.Value;

        FoldLayout.SpreadColumns columns = FoldLayout.SpreadColumnsOf(pages, 0)!.Value;

        Assert.Equal(428.5, columns.Width, 6);
        Assert.Equal(428.5, columns.RightX, 6);
    }

    [Fact]
    public void The_island_strip_narrows_the_left_page_and_moves_the_surface_origin()
    {
        BookPages pages = FoldLayout.PagesOf(1000, 700, new FoldGutter(500, 20))!.Value; // left 0..490, right 510..1000

        FoldLayout.SpreadColumns columns = FoldLayout.SpreadColumnsOf(pages, 40)!.Value;

        Assert.Equal(450, columns.Width, 6); // 490 - 40 on the left, 490 on the right: the narrower
        Assert.Equal(470, columns.RightX, 6); // 510 - 40
    }

    [Fact]
    public void A_page_with_no_width_has_no_columns() =>
        Assert.Null(FoldLayout.SpreadColumnsOf(new BookPages(new PageRect(0, 0, 30, 600), new PageRect(100, 0, 500, 600)), 40));

    [Theory]
    [InlineData(0, 3, 6, 0, 2)]
    [InlineData(3, -1, 6, 3, 5)] // the last page runs to the end
    [InlineData(5, 6, 6, 5, 5)]
    [InlineData(-1, 3, 6, null, null)] // a back cover has no sentences
    [InlineData(6, -1, 6, null, null)]
    public void A_page_holds_the_sentences_up_to_the_next_pages_first(int first, int next, int count, int? from, int? to)
    {
        (int First, int Last)? range = FoldLayout.SentencesOfPage(first, next, count);

        Assert.Equal(from, range?.First);
        Assert.Equal(to, range?.Last);
    }

    [Fact]
    public void The_back_cover_goes_right_and_the_end_goes_left()
    {
        BookPages pages = FoldLayout.PagesOf(857, 643, new FoldGutter(428.5, 0))!.Value;

        (PageRect cover, PageRect words) = FoldLayout.BackCoverPages(pages);

        Assert.Equal(pages.Right, cover);
        Assert.Equal(pages.Left, words);
    }

    [Fact]
    public void The_inner_Duo_keeps_content_off_its_island_strip_and_no_other_screen_does()
    {
        Assert.Equal(40, FoldLayout.ContentLeftInset(new FoldScreen(FoldDevice.Duo, true)));
        Assert.Equal(0, FoldLayout.ContentLeftInset(new FoldScreen(FoldDevice.Duo, false))); // Slice 714: the outer screen's island is the system safe area's
        Assert.Equal(0, FoldLayout.ContentLeftInset(new FoldScreen(FoldDevice.Fold8, true)));
        Assert.Equal(0, FoldLayout.ContentLeftInset(FoldScreen.None));
        Assert.Equal(20, FoldLayout.BottomInset(new FoldScreen(FoldDevice.Duo, false)));
        Assert.Equal(24, FoldLayout.BottomInset(new FoldScreen(FoldDevice.Fold8Ultra, true)));
        Assert.Null(FoldLayout.BottomInset(FoldScreen.None));
    }

    [Theory]
    [InlineData(354, 150, 428.5, 0, 436.5)] // centred on the crease: moves to the right side, 8 clear
    [InlineData(100, 150, 428.5, 0, 100)] // already left of it
    [InlineData(500, 150, 428.5, 0, 500)] // already right of it
    [InlineData(380, 90, 428.5, 0, 330.5)] // left of centre: goes to the left side
    public void A_block_on_the_crease_moves_to_a_side(double left, double width, double x, double gutter, double expected) =>
        Assert.Equal(expected, FoldLayout.ClearOfCrease(left, width, new FoldGutter(x, gutter)), 3);

    [Fact]
    public void With_no_fold_a_block_stays_where_it_is() =>
        Assert.Equal(354, FoldLayout.ClearOfCrease(354, 150, null));

    private static readonly FoldScreen Fold8Inner = new(FoldDevice.Fold8, true);

    [Fact]
    public void On_the_open_book_the_gate_keys_go_into_two_columns_with_the_crease_in_the_gap()
    {
        FoldLayout.GatePlacement plan = FoldLayout.GatePlacementOf(Fold8Inner, 857, 643, new FoldGutter(428.5, 0), 150, 100, 160, 3, 10);

        Assert.Equal(2, plan.KeyColumns);
        Assert.True(plan.KeyGap >= 16, "the gap holds the crease and its margins");
        Assert.Equal(0, plan.KeyShift, 3);
    }

    [Fact]
    public void The_gate_keys_follow_a_gutter_that_is_not_in_the_middle()
    {
        FoldLayout.GatePlacement plan = FoldLayout.GatePlacementOf(Fold8Inner, 857, 643, new FoldGutter(440, 20), 150, 100, 160, 3, 10);

        Assert.Equal(11.5, plan.KeyShift, 3);
        Assert.Equal(36, plan.KeyGap, 3); // 20 wide crease and a margin each side
    }

    [Fact]
    public void The_hold_step_moves_the_ring_and_the_buttons_off_the_crease()
    {
        FoldLayout.GatePlacement plan = FoldLayout.GatePlacementOf(Fold8Inner, 857, 643, new FoldGutter(428.5, 0), 150, 100, 160, 3, 10);

        Assert.NotEqual(0, plan.RingShift);
        Assert.NotEqual(0, plan.BackShift);
        Assert.NotEqual(0, plan.ContinueShift);
        double ringLeft = ((857 - 150) / 2.0) + plan.RingShift;
        Assert.True(ringLeft >= 428.5 + 8 || ringLeft + 150 <= 428.5 - 8);
    }

    [Fact]
    public void An_unmeasured_part_gets_no_shift_until_it_has_a_width()
    {
        FoldLayout.GatePlacement plan = FoldLayout.GatePlacementOf(Fold8Inner, 857, 643, new FoldGutter(428.5, 0), 0, -1, double.NaN, 3, 10);

        Assert.Equal(0, plan.RingShift);
        Assert.Equal(0, plan.BackShift);
        Assert.Equal(0, plan.ContinueShift);
    }

    [Theory]
    [InlineData(FoldDevice.None, false, 857)]
    [InlineData(FoldDevice.Fold8, false, 411)] // the cover
    [InlineData(FoldDevice.Fold8, true, 428)] // an inner screen split to a half: the outer result (Decision 3)
    public void Off_the_open_book_the_gate_keeps_its_own_grid(FoldDevice device, bool inner, double width)
    {
        FoldLayout.GatePlacement plan = FoldLayout.GatePlacementOf(new FoldScreen(device, inner), width, 643, new FoldGutter(width / 2, 0), 150, 100, 160, 3, 10);

        Assert.Equal(new FoldLayout.GatePlacement(0, 0, 0, 3, 10, 0), plan);
    }

    [Theory]
    [InlineData(867, 613)]
    [InlineData(857, 643)]
    [InlineData(800, 800)]
    public void The_inner_onboarding_is_two_panes_with_the_left_one_the_left_page(double width, double height)
    {
        var screen = new FoldScreen(FoldDevice.Fold8, true);
        var gutter = new FoldGutter(width / 2, 0);

        OnboardingShape shape = OnboardingLayout.Shape(width, height, false, false, screen, gutter);

        Assert.Equal(OnboardingMode.Split, shape.Mode);
        Assert.Equal(width / 2, shape.LeftPane);
    }

    [Theory]
    [InlineData(0, 321.5)]   // no gutter: the host's width between its two paddings (867 - 433.5 - 2 * 56)
    [InlineData(200, 277.5)] // a wide gutter: the cards start at the right page (533.5), not in the crease
    public void The_first_books_cards_room_is_the_right_pages_usable_width(double gutterWidth, double expected)
    {
        BookPages pages = FoldLayout.PagesOf(867, 613, new FoldGutter(433.5, gutterWidth))!.Value;

        Assert.Equal(expected, FoldLayout.OpenBookCardsRoom(pages, 867, 56), 3);
    }

    [Fact]
    public void On_the_Duo_the_left_pane_ends_at_the_crease_after_the_islands_strip()
    {
        OnboardingShape shape = OnboardingLayout.Shape(867, 613, false, false, new FoldScreen(FoldDevice.Duo, true), new FoldGutter(433.5, 0));

        Assert.Equal(433.5 - FoldLayout.DuoIslandStrip, shape.LeftPane, 3);
    }

    [Theory]
    [InlineData(433, 613)]
    [InlineData(411, 658)]
    [InlineData(411, 960)]
    public void The_outer_onboarding_stays_the_phone_page_and_under_700_tall_drops_the_explanation_box(double width, double height)
    {
        OnboardingShape shape = OnboardingLayout.Shape(width, height, false, false, new FoldScreen(FoldDevice.Fold8, false), null);

        Assert.Equal(OnboardingMode.Stack, shape.Mode);
        Assert.Equal(height < OnboardingLayout.CompactBelowHeight, shape.Compact);
    }

    [Theory]
    [InlineData("none", true, FoldDevice.None, false)]
    [InlineData("fold8-inner", true, FoldDevice.Fold8, true)]
    [InlineData("fold8-outer", true, FoldDevice.Fold8, false)]
    [InlineData("ultra-inner", true, FoldDevice.Fold8Ultra, true)]
    [InlineData("duo-inner", true, FoldDevice.Duo, true)]
    [InlineData("duo", false, FoldDevice.Duo, false)]
    [InlineData("pixel-inner", false, FoldDevice.None, true)]
    [InlineData("", false, FoldDevice.None, false)]
    public void The_fold_state_hook_names_parse_to_a_screen(string name, bool ok, FoldDevice device, bool inner)
    {
        bool parsed = FoldLayout.TryParseHook(name, 857, out FoldScreen screen, out FoldGutter? gutter);

        Assert.Equal(ok, parsed);
        if (ok)
        {
            Assert.Equal(device, screen.Device);
            Assert.Equal(inner, screen.IsInner);
            Assert.Equal(inner ? new FoldGutter(428.5, 0) : null, gutter);
        }
    }

    [Fact]
    public void FoldState_reports_a_change_once_and_only_when_something_changed()
    {
        int raised = 0;
        void Count() => raised++;
        FoldState.Changed += Count;
        try
        {
            var inner = new FoldScreen(FoldDevice.Fold8, true);
            FoldState.Set(inner, new FoldGutter(428.5, 0));
            FoldState.Set(inner, new FoldGutter(428.5, 0));
            FoldState.Set(FoldScreen.None, null);

            Assert.Equal(2, raised);
            Assert.Equal(FoldScreen.None, FoldState.Screen);
            Assert.True(FoldState.FillsDisplay);

            FoldState.Set(FoldScreen.None, null, fillsDisplay: false); // Slice 714: a Split View change alone is a change

            Assert.Equal(3, raised);
            Assert.False(FoldState.FillsDisplay);
        }
        finally
        {
            FoldState.Changed -= Count;
            FoldState.Set(FoldScreen.None, null);
        }
    }
}
