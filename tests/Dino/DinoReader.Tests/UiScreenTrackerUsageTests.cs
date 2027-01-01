using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 750 part J: the screen beneath a name-only popup is not counted again when it shows itself as the popup closes.
public sealed class UiScreenTrackerUsageTests
{
    private static UiScreenTracker Over(string beneath, string popup)
    {
        var tracker = new UiScreenTracker();
        Assert.True(tracker.Show(beneath, "page"));
        Assert.True(tracker.Show(popup, "popup"));
        return tracker;
    }

    [Fact]
    public void The_screen_beneath_the_rate_popup_shown_again_is_not_counted()
    {
        UiScreenTracker tracker = Over(UiScreens.CornerBooks, UiScreens.RatePopup);

        Assert.False(tracker.Show(UiScreens.CornerBooks, "page"));
        Assert.Equal(UiScreens.CornerBooks, tracker.Current);
        Assert.Null(tracker.Restore("popup"));
        Assert.False(tracker.Show(UiScreens.CornerBooks, "page"));
    }

    [Fact]
    public void The_shelf_beneath_the_new_books_popup_shown_again_is_not_counted()
    {
        UiScreenTracker tracker = Over(UiScreens.Shelf, UiScreens.NewBooks);

        Assert.False(tracker.Show(UiScreens.Shelf, "page"));
        Assert.Equal(UiScreens.Shelf, tracker.Current);
        Assert.Equal(UiScreens.Shelf, tracker.LockScreen);
    }

    [Fact]
    public void The_screen_beneath_the_slow_popup_shown_again_is_not_counted()
    {
        UiScreenTracker tracker = Over(UiScreens.CornerBooks, UiScreens.SlowPopup);

        Assert.False(tracker.Show(UiScreens.CornerBooks, "page"));
        Assert.Equal(UiScreens.CornerBooks, tracker.Current);
        Assert.True(tracker.Show(UiScreens.Shelf, "other"));
    }

    [Fact]
    public void A_different_screen_shown_over_the_popup_is_still_counted()
    {
        UiScreenTracker tracker = Over(UiScreens.CornerBooks, UiScreens.RatePopup);

        Assert.True(tracker.Show(UiScreens.Shelf, "other"));
        Assert.Equal(UiScreens.Shelf, tracker.Current);
    }

    [Fact]
    public void The_modal_closing_after_the_shown_again_counts_nothing()
    {
        UiScreenTracker tracker = Over(UiScreens.CornerBooks, UiScreens.RatePopup);

        Assert.False(tracker.Show(UiScreens.CornerBooks, "page"));
        Assert.Null(tracker.Restore("popup"));
        Assert.Equal(UiScreens.CornerBooks, tracker.Current);
    }

    [Fact]
    public void The_modal_closing_first_then_the_page_showing_counts_nothing_either()
    {
        UiScreenTracker tracker = Over(UiScreens.CornerBooks, UiScreens.RatePopup);

        Assert.Equal(UiScreens.CornerBooks, tracker.Restore("popup"));
        Assert.False(UiScreens.CountsRestoreAfter(UiScreens.RatePopup));
        Assert.False(tracker.Show(UiScreens.CornerBooks, "page"));
    }

    [Fact]
    public void A_screen_over_a_real_modal_is_unchanged()
    {
        UiScreenTracker tracker = Over(UiScreens.CornerBooks, UiScreens.Gate);

        Assert.True(tracker.Show(UiScreens.CornerBooks, "page"));
    }
}
