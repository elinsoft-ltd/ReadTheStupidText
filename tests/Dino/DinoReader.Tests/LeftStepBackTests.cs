using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 769 A7: repeated Lefts while the read creeps on keep going back.</summary>
public sealed class LeftStepBackTests
{
    private const int Token = 7;

    // One press the way ReadingPage does it: start from, plan, remember the landing.
    private static int Press(LeftStepBack memory, int current, long now, bool playing, int token = Token, int sentenceCount = 20)
    {
        int from = memory.StartFrom(current, now, playing, token);
        SkipPlan plan = SkipPlanner.Plan(from, -1, sentenceCount, playing);
        if (plan.StartsAudio)
        {
            memory.Landed(plan.Target, now, token);
        }

        return plan.Target;
    }

    [Fact]
    public void PressesOnePointThreeSecondsApart_WithTheReadMovingOn_ReachPageOne()
    {
        var memory = new LeftStepBack();
        int current = 5; // page 2 starts at sentence 3; the read is on sentence 5
        long now = 0;
        int target = -1;
        for (int press = 0; press < 8 && target != 0; press++)
        {
            target = Press(memory, current, now, playing: true);
            current = target + 1; // the read moves on one sentence before the next press
            now += 1300;
        }

        Assert.Equal(0, target);
    }

    [Fact]
    public void ASingleLeft_GoesBackExactlyOneSentence() =>
        Assert.Equal(4, Press(new LeftStepBack(), 5, 0, playing: true));

    [Fact]
    public void TwoLeftsMoreThanThreeSecondsApart_AreTwoSingleLefts()
    {
        var memory = new LeftStepBack();
        Press(memory, 5, 0, true); // lands on 4
        Assert.Equal(4, Press(memory, 5, 3001, true)); // from the current sentence 5, not from 4
    }

    [Fact]
    public void ALeftExactlyAtTheWindowEdge_StillContinues()
    {
        var memory = new LeftStepBack();
        Press(memory, 5, 0, true);
        Assert.Equal(3, Press(memory, 5, LeftStepBack.WindowMilliseconds, true));
    }

    [Fact]
    public void NextInBetween_DropsTheMemory()
    {
        var memory = new LeftStepBack();
        Press(memory, 5, 0, true); // lands on 4
        memory.Clear(); // Next
        Assert.Equal(5, Press(memory, 6, 500, true)); // from 6, not from 4
    }

    [Fact]
    public void PauseInBetween_DropsTheMemory()
    {
        var memory = new LeftStepBack();
        Press(memory, 5, 0, true);
        Assert.Equal(7, Press(memory, 8, 500, playing: false)); // paused: one back from the current sentence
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
    public void AtSentenceZero_TheFirstSentenceStaysTheFirst()
    {
        var memory = new LeftStepBack();
        Assert.Equal(0, Press(memory, 0, 0, true));
        Assert.Equal(0, Press(memory, 1, 1000, true));
        Assert.Equal(0, Press(memory, 1, 2000, true));
    }

    [Fact]
    public void ARecordedPage_IsOneUnit()
    {
        // A recorded page covers sentences 3..5: the step starts from its first sentence, as SkipFrom does with SkipRangeOf.
        var memory = new LeftStepBack();
        int from = memory.StartFrom(5, 0, true, Token);
        Assert.Equal(5, from);
        int pageFirst = 3;
        SkipPlan plan = SkipPlanner.Plan(pageFirst, -1, 20, true);
        memory.Landed(plan.Target, 0, Token); // 2
        Assert.Equal(2, plan.Target);

        int next = memory.StartFrom(3, 1300, true, Token); // the read crept to the page's first sentence again
        Assert.Equal(2, next); // continues from the landing; the caller then applies the page's range to it
    }

    [Fact]
    public void ACurrentSentenceBeforeTheLastLanding_Counts()
    {
        var memory = new LeftStepBack();
        Press(memory, 9, 0, true); // lands on 8
        Assert.Equal(1, Press(memory, 2, 500, true)); // the child tapped back to 2: one back from 2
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
