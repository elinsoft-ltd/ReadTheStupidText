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
