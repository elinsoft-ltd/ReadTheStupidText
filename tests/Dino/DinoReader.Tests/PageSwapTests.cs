using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 755 9a: the old page stays until the new picture is there.</summary>
public class PageSwapTests
{
    private static PageSwap Shown(int page = 0)
    {
        var swap = new PageSwap();
        swap.Begin(page, hasPicture: true, sameLayout: true, 0);
        return swap;
    }

    [Fact]
    public void The_first_page_is_drawn_at_once()
    {
        var swap = new PageSwap();
        Assert.False(swap.Begin(0, true, true, 0));
        Assert.False(swap.Pending);
    }

    [Fact]
    public void A_turn_between_pictures_keeps_the_old_page_until_the_picture_has_loaded()
    {
        PageSwap swap = Shown();
        Assert.True(swap.Begin(1, true, true, 100));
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
        swap.Begin(1, true, true, 0);
        swap.OnLoading(swap.Generation, true);
        Assert.Equal(PageSwapReason.Loaded, swap.OnLoading(swap.Generation, false));
    }

    [Fact]
    public void Not_loading_before_it_ever_loaded_means_not_started()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, true, 0);
        Assert.Null(swap.OnLoading(swap.Generation, false));
        Assert.True(swap.Pending);
    }

    [Fact]
    public void A_picture_that_never_starts_is_swapped_at_the_limit()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, true, 1000);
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
        swap.Begin(1, true, true, 0);
        int first = swap.Generation;
        swap.Begin(2, true, true, 10);
        Assert.Null(swap.Expire(first));
        Assert.Equal(PageSwapReason.Limit, swap.Expire(swap.Generation));
        Assert.Null(swap.Expire(swap.Generation));
    }

    [Fact]
    public void A_picture_still_loading_at_the_limit_is_swapped_anyway()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, true, 0);
        swap.OnLoading(swap.Generation, true);
        Assert.Equal(PageSwapReason.Limit, swap.OnTick(swap.Generation, 300));
        Assert.Null(swap.OnLoading(swap.Generation, false));
    }

    [Fact]
    public void A_quick_second_turn_ends_the_first_swap_and_its_late_events_do_nothing()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, true, 0);
        int first = swap.Generation;
        swap.OnLoading(first, true);
        Assert.True(swap.Begin(2, true, true, 50));
        Assert.NotEqual(first, swap.Generation);
        Assert.Null(swap.OnLoading(first, false));
        Assert.Null(swap.OnTick(first, 10_000));
        Assert.True(swap.Pending);
    }

    [Fact]
    public void A_late_event_of_an_earlier_page_does_nothing_after_a_swap_ended()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, true, 0);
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
        Assert.False(swap.Begin(1, hasPicture: false, sameLayout: true, 0));
        Assert.False(swap.Begin(2, hasPicture: true, sameLayout: true, 0));
    }

    [Fact]
    public void A_new_layout_or_a_redraw_of_the_same_page_swaps_at_once()
    {
        PageSwap swap = Shown(3);
        Assert.False(swap.Begin(4, true, sameLayout: false, 0));
        Assert.False(swap.Begin(4, true, sameLayout: true, 0));
    }

    [Fact]
    public void Finish_ends_a_pending_swap_and_silences_its_events()
    {
        PageSwap swap = Shown();
        swap.Begin(1, true, true, 0);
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
        swap.Begin(1, true, true, 40);
        Assert.Equal(25, swap.ElapsedMilliseconds(65));
    }
}
