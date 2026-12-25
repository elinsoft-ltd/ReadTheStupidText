using DinoReader.Core;

namespace DinoReader.Tests;

public class SwipeBackHoldsTests
{
    [Fact]
    public void Nothing_held_leaves_both_gestures_on()
    {
        var holds = new SwipeBackHolds();
        Assert.False(holds.EdgeOff);
        Assert.False(holds.ContentOff);
    }

    [Fact]
    public void A_reading_page_switches_off_only_the_swipe_from_anywhere()
    {
        var holds = new SwipeBackHolds();
        holds.SetContent(new object(), true);
        Assert.False(holds.EdgeOff);
        Assert.True(holds.ContentOff);
    }

    [Fact]
    public void Recording_switches_off_both()
    {
        var holds = new SwipeBackHolds();
        holds.SetFull(true);
        Assert.True(holds.EdgeOff);
        Assert.True(holds.ContentOff);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_reading_page_giving_back_never_frees_what_recording_holds(bool pageFirst)
    {
        var holds = new SwipeBackHolds();
        var page = new object();
        if (pageFirst)
        {
            holds.SetContent(page, true);
            holds.SetFull(true);
        }
        else
        {
            holds.SetFull(true);
            holds.SetContent(page, true);
        }

        holds.SetContent(page, false);
        Assert.True(holds.EdgeOff);
        Assert.True(holds.ContentOff);
        holds.SetFull(false);
        Assert.False(holds.ContentOff);
    }

    [Fact]
    public void Recording_ending_leaves_the_reading_page_hold()
    {
        var holds = new SwipeBackHolds();
        holds.SetContent(new object(), true);
        holds.SetFull(true);
        holds.SetFull(false);
        Assert.False(holds.EdgeOff);
        Assert.True(holds.ContentOff);
    }

    [Fact]
    public void A_covered_page_cannot_give_back_the_hold_of_the_page_now_on_top()
    {
        var holds = new SwipeBackHolds();
        var first = new object();
        var second = new object();
        holds.SetContent(first, true);
        holds.SetContent(second, true);
        holds.SetContent(first, false);
        Assert.True(holds.ContentOff);
        holds.SetContent(second, false);
        Assert.False(holds.ContentOff);
    }

    [Fact]
    public void The_reading_page_takes_its_hold_when_it_appears_and_gives_it_back_when_covered_or_left()
    {
        string root = FindRoot();
        string page = File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "ReadingPage.xaml.cs"));
        int appearing = page.IndexOf("protected override void OnAppearing()", StringComparison.Ordinal);
        int disappearing = page.IndexOf("protected override void OnDisappearing()", StringComparison.Ordinal);
        Assert.True(appearing >= 0 && disappearing > appearing);
        Assert.Contains("RecordSwipeBack.HoldContent(this, true);", page[appearing..disappearing]);
        int end = page.IndexOf("protected override void OnNavigatedFrom", disappearing, StringComparison.Ordinal);
        Assert.Contains("RecordSwipeBack.HoldContent(this, false);", page[disappearing..end]);
    }

    [Fact]
    public void A_held_gesture_follows_a_replaced_root_and_gives_the_old_one_back()
    {
        var oldNav = new object();
        var newNav = new object();
        Assert.True(SwipeBackHolds.MovedAway(oldNav, newNav, true));
        Assert.Same(newNav, SwipeBackHolds.Target(oldNav, newNav, true));
        Assert.False(SwipeBackHolds.MovedAway(oldNav, oldNav, true));
        Assert.False(SwipeBackHolds.MovedAway(oldNav, null, true));
        Assert.Same(oldNav, SwipeBackHolds.Target(oldNav, null, true));
    }

    [Fact]
    public void With_nothing_held_giving_back_goes_to_the_controller_switched_off_never_the_one_on_top()
    {
        var oldNav = new object();
        var newNav = new object();
        Assert.False(SwipeBackHolds.MovedAway(oldNav, newNav, false));
        Assert.Same(oldNav, SwipeBackHolds.Target(oldNav, newNav, false));
        Assert.Same(newNav, SwipeBackHolds.Target<object>(null, newNav, false));
    }

    [Fact]
    public void AnyHeld_is_true_for_either_hold()
    {
        var holds = new SwipeBackHolds();
        Assert.False(holds.AnyHeld);
        holds.SetContent(new object(), true);
        Assert.True(holds.AnyHeld);
    }

    [Fact]
    public void Leaving_the_page_gives_the_hold_back_too()
    {
        string page = File.ReadAllText(Path.Combine(FindRoot(), "src", "Dino", "DinoReader.App", "ReadingPage.xaml.cs"));
        int leave = page.IndexOf("private void LeavePage()", StringComparison.Ordinal);
        Assert.True(leave >= 0);
        Assert.Contains("RecordSwipeBack.HoldContent(this, false);", page[leave..(leave + 400)]);
    }

    private static string FindRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "ReadTheStupidText.slnx")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return dir ?? throw new DirectoryNotFoundException("repo root");
    }
}
