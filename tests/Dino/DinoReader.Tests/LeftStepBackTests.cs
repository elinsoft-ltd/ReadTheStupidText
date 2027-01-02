using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 769 A7, per page since Slice 814: repeated Lefts while the read creeps on over short pages keep going back.</summary>
public sealed class LeftStepBackTests
{
    private const int Token = 7;
    private static readonly PageJumpBook Book = new(StoryPages: 20, HasFrontCover: true, EndsOnBackCover: true);

    // One press the way ReadingPage does it: start from, plan, remember the landing. Returns the page, -1 for the front cover.
    private static int Press(LeftStepBack memory, int shown, long now, bool playing, int token = Token)
    {
        int from = memory.StartFrom(shown, now, playing, token);
        PageJump jump = SkipPlanner.Plan(from, -1, Book, page => page * 2);
        if (jump.Kind == PageJumpKind.StoryPage && playing)
        {
            memory.Landed(jump.Page, now, token);
        }

        return jump.Kind == PageJumpKind.FrontCover ? SkipPlanner.FrontCoverPage : jump.Page;
    }

    [Fact]
    public void PressesOnePointThreeSecondsApart_WithTheReadMovingOnAPage_ReachTheFrontCover()
    {
        var memory = new LeftStepBack();
        int shown = 5;
        long now = 0;
        var landed = new List<int>();
        for (int press = 0; press < 8 && (landed.Count == 0 || landed[^1] >= 0); press++)
        {
            landed.Add(Press(memory, shown, now, playing: true));
            shown = landed[^1] + 1; // a page of one short sentence: the read is on the next page before the next press
            now += 1300;
        }

        Assert.Equal([4, 3, 2, 1, 0, SkipPlanner.FrontCoverPage], landed);
    }

    [Fact]
    public void ASingleLeft_GoesBackExactlyOnePage() =>
        Assert.Equal(4, Press(new LeftStepBack(), 5, 0, playing: true));

    [Fact]
    public void TwoLeftsMoreThanThreeSecondsApart_AreTwoSingleLefts()
    {
        var memory = new LeftStepBack();
        Press(memory, 5, 0, true); // lands on 4
        Assert.Equal(4, Press(memory, 5, 3001, true)); // from the shown page 5, not from 4
    }

    [Fact]
    public void ALeftExactlyAtTheWindowEdge_StillContinues()
    {
        var memory = new LeftStepBack();
        Press(memory, 5, 0, true);
        Assert.Equal(3, Press(memory, 5, LeftStepBack.WindowMilliseconds, true));
    }

    [Fact]
    public void NextOrASwipeInBetween_DropsTheMemory()
    {
        var memory = new LeftStepBack();
        Press(memory, 5, 0, true); // lands on 4
        memory.Clear();
        Assert.Equal(5, Press(memory, 6, 500, true)); // from 6, not from 4
    }

    [Fact]
    public void PauseInBetween_DropsTheMemory()
    {
        var memory = new LeftStepBack();
        Press(memory, 5, 0, true);
        Assert.Equal(7, Press(memory, 8, 500, playing: false)); // paused: one back from the shown page
        Assert.Equal(5, Press(memory, 6, 900, playing: true)); // and the earlier landing is gone
    }

    [Fact]
    public void ARead_StartedInAnotherWay_DropsTheMemory()
    {
        var memory = new LeftStepBack();
        Press(memory, 5, 0, true);
        Assert.Equal(9, Press(memory, 10, 500, true, token: Token + 1)); // a tap on a sentence started a read
    }

    [Fact]
    public void FromTheBackCover_TheFirstLeftIsTheLastPage_AndTheNextTheOneBeforeIt()
    {
        var memory = new LeftStepBack();
        Assert.Equal(19, Press(memory, 20, 0, true));
        Assert.Equal(18, Press(memory, 20, 1300, true)); // the last page ended and the ending turned to the back cover again
    }

    [Fact]
    public void AShownPageBeforeTheLastLanding_Counts()
    {
        var memory = new LeftStepBack();
        Press(memory, 9, 0, true); // lands on 8
        Assert.Equal(1, Press(memory, 2, 500, true)); // the child went back to 2: one back from 2
    }

    [Fact]
    public void AnotherBook_StartsWithNoMemory()
    {
        Press(new LeftStepBack(), 5, 0, true);
        Assert.Equal(11, Press(new LeftStepBack(), 12, 100, true)); // a new page object has its own memory
    }

    [Fact]
    public void AClockThatWentBackwards_DropsTheMemory()
    {
        var memory = new LeftStepBack();
        Press(memory, 5, 10_000, true);
        Assert.Equal(5, Press(memory, 6, 9_000, true));
    }
}
