using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 755 9a, 9b: the old page stays until the new picture is there.</summary>
public class PageSwapTests
{
    private static PageSwap Shown(int page = 0)
    {
        var swap = new PageSwap();
        swap.Begin(page, hasPicture: true, change: LayoutChange.Same, 0);
        return swap;
    }

    [Fact]
    public void The_first_page_is_drawn_at_once()
    {
        var swap = new PageSwap();
        Assert.False(swap.Begin(0, true, LayoutChange.Same, 0));
        Assert.False(swap.Pending);
    }

    [Fact]
    public void A_turn_between_pictures_keeps_the_old_page_until_the_picture_has_loaded()
    {
        PageSwap swap = Shown();
        Assert.True(swap.Begin(1, true, LayoutChange.Same, 100));
        int gen = swap.Generation;
        Assert.Null(swap.OnLoading(gen, true));
        Assert.True(swap.Pending);
        Assert.Equal(PageSwapReason.Loaded, swap.OnLoading(gen, false));
        Assert.False(swap.Pending);
    }

    [Fact]
    public void A_failed_picture_ends_the_swap_like_a_loaded_one()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, LayoutChange.Same, 0);
        swap.OnLoading(swap.Generation, true);
        Assert.Equal(PageSwapReason.Loaded, swap.OnLoading(swap.Generation, false));
    }

    [Fact]
    public void Not_loading_before_it_ever_loaded_means_not_started()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, LayoutChange.Same, 0);
        Assert.Null(swap.OnLoading(swap.Generation, false));
        Assert.True(swap.Pending);
    }

    [Fact]
    public void A_picture_that_never_starts_is_swapped_at_the_limit()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, LayoutChange.Same, 1000);
        int gen = swap.Generation;
        Assert.Null(swap.OnTick(gen, 1000 + PageSwap.LimitMilliseconds - 1));
        Assert.Equal(PageSwapReason.Limit, swap.OnTick(gen, 1000 + PageSwap.LimitMilliseconds));
        Assert.False(swap.Pending);
        Assert.Null(swap.OnTick(gen, 5000));
    }

    [Fact]
    public void A_timer_a_few_milliseconds_early_still_ends_the_swap_and_only_for_its_own_turn()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, LayoutChange.Same, 0);
        int first = swap.Generation;
        swap.Begin(2, true, LayoutChange.Same, 10);
        Assert.Null(swap.Expire(first));
        Assert.Equal(PageSwapReason.Limit, swap.Expire(swap.Generation));
        Assert.Null(swap.Expire(swap.Generation));
    }

    [Fact]
    public void A_picture_still_loading_at_the_limit_is_swapped_anyway()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, LayoutChange.Same, 0);
        swap.OnLoading(swap.Generation, true);
        Assert.Equal(PageSwapReason.Limit, swap.OnTick(swap.Generation, 300));
        Assert.Null(swap.OnLoading(swap.Generation, false));
    }

    [Fact]
    public void A_quick_second_turn_ends_the_first_swap_and_its_late_events_do_nothing()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, LayoutChange.Same, 0);
        int first = swap.Generation;
        swap.OnLoading(first, true);
        Assert.True(swap.Begin(2, true, LayoutChange.Same, 50));
        Assert.NotEqual(first, swap.Generation);
        Assert.Null(swap.OnLoading(first, false));
        Assert.Null(swap.OnTick(first, 10_000));
        Assert.True(swap.Pending);
    }

    [Fact]
    public void A_late_event_of_an_earlier_page_does_nothing_after_a_swap_ended()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, LayoutChange.Same, 0);
        int first = swap.Generation;
        swap.OnLoading(first, true);
        swap.OnLoading(first, false);
        Assert.Null(swap.OnLoading(first, true));
        Assert.Null(swap.OnLoading(first, false));
    }

    [Fact]
    public void A_page_without_a_picture_swaps_at_once_before_and_after()
    {
        PageSwap swap = Shown();
        Assert.False(swap.Begin(1, hasPicture: false, change: LayoutChange.Same, 0));
        Assert.False(swap.Begin(2, hasPicture: true, change: LayoutChange.Same, 0));
    }

    [Fact]
    public void A_new_layout_or_a_redraw_of_the_same_page_swaps_at_once()
    {
        PageSwap swap = Shown(3);
        Assert.False(swap.Begin(4, true, change: LayoutChange.Far, 0));
        Assert.False(swap.Begin(4, true, LayoutChange.Same, 0));
    }

    [Fact]
    public void Finish_ends_a_pending_swap_and_silences_its_events()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, LayoutChange.Same, 0);
        int gen = swap.Generation;
        Assert.True(swap.Finish());
        Assert.False(swap.Pending);
        Assert.Null(swap.OnLoading(gen, true));
        Assert.Null(swap.OnTick(gen, 9999));
        Assert.False(swap.Finish());
    }

    [Fact]
    public void Elapsed_time_counts_from_the_turn()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, LayoutChange.Same, 40);
        Assert.Equal(25, swap.ElapsedMilliseconds(65));
    }

    [Fact]
    public void A_small_height_change_on_the_same_page_keeps_the_old_page()
    {
        PageSwap swap = Shown(0);
        Assert.True(swap.Begin(0, true, LayoutChange.Close, 100));
        Assert.True(swap.Pending);
    }

    [Fact]
    public void A_small_change_with_a_new_page_keeps_the_old_page()
    {
        PageSwap swap = Shown(0);
        Assert.True(swap.Begin(1, true, LayoutChange.Close, 100));
    }

    [Fact]
    public void A_rotation_or_a_large_change_swaps_at_once()
    {
        PageSwap swap = Shown(0);
        Assert.False(swap.Begin(1, true, PageSwap.Classify(400, 800, 800, 400), 0));
        Assert.False(swap.Begin(2, true, PageSwap.Classify(400, 800, 400, 1200), 0));
        Assert.False(swap.Begin(2, true, PageSwap.Classify(0, 0, 400, 800), 0));
    }

    [Fact]
    public void Classify_reads_a_quarter_of_each_side()
    {
        Assert.Equal(LayoutChange.Same, PageSwap.Classify(400, 800, 400, 800));
        Assert.Equal(LayoutChange.Close, PageSwap.Classify(400, 800, 400, 1000));
        Assert.Equal(LayoutChange.Close, PageSwap.Classify(400, 800, 300, 600));
        Assert.Equal(LayoutChange.Far, PageSwap.Classify(400, 800, 400, 1001));
        Assert.Equal(LayoutChange.Far, PageSwap.Classify(400, 800, 299, 800));
    }

    [Fact]
    public void The_same_page_at_the_same_size_swaps_at_once()
    {
        PageSwap swap = Shown(2);
        Assert.False(swap.Begin(2, true, LayoutChange.Same, 0));
    }

    [Fact]
    public void A_relayout_during_a_pending_turn_keeps_the_first_deadline()
    {
        PageSwap swap = Shown(0);
        swap.Begin(1, true, LayoutChange.Same, 1000);
        int turn = swap.Generation;
        Assert.True(swap.Begin(1, true, LayoutChange.Close, 1200));
        int again = swap.Generation;
        Assert.NotEqual(turn, again);
        Assert.Null(swap.OnTick(turn, 1300));
        Assert.Null(swap.OnTick(again, 1299));
        Assert.Equal(PageSwapReason.Limit, swap.OnTick(again, 1300));
        Assert.Equal(300, swap.ElapsedMilliseconds(1300));
    }

    [Fact]
    public void A_new_book_does_not_keep_the_page_of_the_book_before()
    {
        PageSwap swap = Shown(0);
        swap.Begin(1, true, LayoutChange.Same, 0);
        swap.Forget();
        Assert.False(swap.Pending);
        Assert.False(swap.Begin(0, true, LayoutChange.Close, 10));
    }

    [Fact]
    public void The_timer_of_a_kept_relayout_is_armed_with_the_time_left_of_the_turn()
    {
        PageSwap swap = Shown(0);
        swap.Begin(1, true, LayoutChange.Same, 1000);
        Assert.Equal(300, swap.RemainingMilliseconds(1000));
        Assert.True(swap.Begin(1, true, LayoutChange.Close, 1200));
        Assert.Equal(100, swap.RemainingMilliseconds(1200));
        Assert.Equal(0, swap.RemainingMilliseconds(1500));
    }

    // Slice 755 9c: on iOS a file picture goes to loading and done inside the add of the new view.
    private static int Adding(PageSwap swap, int page, int pictures, long now = 0)
    {
        Assert.True(swap.Begin(page, true, LayoutChange.Same, now));
        swap.StartAdd(pictures);
        return swap.Generation;
    }

    [Fact]
    public void A_picture_loaded_during_the_add_swaps_only_after_the_add()
    {
        PageSwap swap = Shown();
        int gen = Adding(swap, 1, pictures: 1);
        Assert.Null(swap.OnPicture(gen, 0, false));
        Assert.Null(swap.OnPicture(gen, 0, true));
        Assert.Null(swap.OnPicture(gen, 0, false));
        Assert.True(swap.Pending);
        Assert.Equal(PageSwapReason.Loaded, swap.EndAdd(gen));
        Assert.False(swap.Pending);
        Assert.Null(swap.Expire(gen));
    }

    [Fact]
    public void One_of_two_pictures_loaded_during_the_add_waits_for_the_other()
    {
        PageSwap swap = Shown();
        int gen = Adding(swap, 1, pictures: 2);
        swap.OnPicture(gen, 0, true);
        Assert.Null(swap.OnPicture(gen, 0, false));
        Assert.Null(swap.EndAdd(gen));
        Assert.True(swap.Pending);
        Assert.Null(swap.OnPicture(gen, 1, false));
        Assert.Null(swap.OnPicture(gen, 1, true));
        Assert.Equal(PageSwapReason.Loaded, swap.OnPicture(gen, 1, false));
    }

    [Fact]
    public void A_picture_that_starts_during_the_add_and_is_done_later_swaps_when_it_is_done()
    {
        PageSwap swap = Shown();
        int gen = Adding(swap, 1, pictures: 1);
        swap.OnPicture(gen, 0, true);
        Assert.Null(swap.EndAdd(gen));
        Assert.Equal(PageSwapReason.Loaded, swap.OnPicture(gen, 0, false));
    }

    [Fact]
    public void Nothing_loaded_during_the_add_waits_for_the_limit()
    {
        PageSwap swap = Shown();
        int gen = Adding(swap, 1, pictures: 1, now: 1000);
        Assert.Null(swap.OnPicture(gen, 0, false));
        Assert.Null(swap.EndAdd(gen));
        Assert.True(swap.Pending);
        Assert.Equal(300, swap.RemainingMilliseconds(1000));
        Assert.Equal(PageSwapReason.Limit, swap.Expire(gen));
    }

    [Fact]
    public void A_new_turn_right_after_a_picture_loaded_during_the_add_starts_clean()
    {
        PageSwap swap = Shown();
        int first = Adding(swap, 1, pictures: 1);
        swap.OnPicture(first, 0, true);
        swap.OnPicture(first, 0, false);
        int second = Adding(swap, 2, pictures: 1);
        Assert.Null(swap.EndAdd(first));
        Assert.Null(swap.OnPicture(first, 0, true));
        Assert.Null(swap.OnPicture(first, 0, false));
        Assert.Null(swap.EndAdd(second));
        Assert.True(swap.Pending);
        swap.OnPicture(second, 0, true);
        Assert.Equal(PageSwapReason.Loaded, swap.OnPicture(second, 0, false));
    }

    // Slice 822: a switch of reading mode (picture only <-> words and picture) changes the picture card a lot, yet keeps the old page.
    [Theory]
    [InlineData(LayoutChange.Far)]
    [InlineData(LayoutChange.Same)]
    public void A_mode_change_keeps_the_old_page_until_the_picture_has_loaded(LayoutChange change)
    {
        PageSwap swap = Shown();
        swap.MarkModeChange();
        Assert.True(swap.Begin(0, true, change, 100));
        int gen = swap.Generation;
        swap.StartAdd(1);
        Assert.Null(swap.EndAdd(gen));
        swap.OnPicture(gen, 0, true);
        Assert.Equal(PageSwapReason.Loaded, swap.OnPicture(gen, 0, false));
    }

    [Fact]
    public void The_way_back_is_the_same_rule_as_the_way_there()
    {
        PageSwap swap = Shown(3);
        swap.MarkModeChange();
        Assert.True(swap.Begin(3, true, LayoutChange.Far, 0)); // picture only -> words and picture
        swap.Finish();
        swap.MarkModeChange();
        Assert.True(swap.Begin(3, true, LayoutChange.Far, 1000)); // and back
    }

    [Fact]
    public void A_mode_change_holds_for_the_first_draw_only()
    {
        PageSwap swap = Shown();
        swap.MarkModeChange();
        Assert.True(swap.Begin(0, true, LayoutChange.Far, 0));
        swap.EndModeChange(); // the layout was adopted
        Assert.False(swap.Begin(0, true, LayoutChange.Far, 50)); // a rotation after it swaps at once
    }

    [Fact]
    public void A_draw_by_the_old_renderer_does_not_spend_the_mode_change()
    {
        PageSwap swap = Shown();
        swap.MarkModeChange();
        swap.Begin(1, true, LayoutChange.Same, 0); // a page turn while the new layout composes
        Assert.True(swap.ModeChangePending);
        Assert.True(swap.Begin(1, true, LayoutChange.Far, 10)); // the adopting draw still holds
    }

    [Fact]
    public void A_mode_change_keeps_nothing_when_nothing_of_ours_is_on_screen()
    {
        PageSwap swap = Shown();
        swap.MarkModeChange();
        Assert.False(swap.Begin(0, true, LayoutChange.Far, 0, oldOnScreen: false));
    }

    [Fact]
    public void A_mode_change_is_not_lost_when_no_draw_happened_yet()
    {
        PageSwap swap = Shown();
        swap.MarkModeChange(); // a relayout superseded or run twice draws nothing in between
        Assert.True(swap.ModeChangePending);
        Assert.True(swap.Begin(0, true, LayoutChange.Far, 0));
        Assert.True(swap.ModeChangePending); // spent only when the layout is adopted
        swap.EndModeChange();
        Assert.False(swap.ModeChangePending);
    }

    [Fact]
    public void A_spent_or_forgotten_mode_change_leaves_nothing_for_a_later_rotation()
    {
        PageSwap swap = Shown();
        swap.MarkModeChange();
        swap.EndModeChange();
        Assert.False(swap.Begin(0, true, LayoutChange.Far, 0));
        swap.MarkModeChange();
        swap.Forget();
        Assert.False(swap.ModeChangePending);
    }

    [Fact]
    public void A_mode_change_never_waits_for_a_page_without_a_picture()
    {
        PageSwap swap = Shown();
        swap.MarkModeChange();
        Assert.False(swap.Begin(0, hasPicture: false, LayoutChange.Far, 0));
        PageSwap fromText = new();
        fromText.Begin(0, hasPicture: false, LayoutChange.Same, 0);
        fromText.MarkModeChange();
        Assert.False(fromText.Begin(0, true, LayoutChange.Far, 0));
    }

    [Fact]
    public void A_mode_change_still_ends_at_the_time_limit()
    {
        PageSwap swap = Shown();
        swap.MarkModeChange();
        swap.Begin(0, true, LayoutChange.Far, 0);
        int gen = swap.Generation;
        Assert.Null(swap.OnTick(gen, PageSwap.LimitMilliseconds - 1));
        Assert.Equal(PageSwapReason.Limit, swap.OnTick(gen, PageSwap.LimitMilliseconds));
    }
}
