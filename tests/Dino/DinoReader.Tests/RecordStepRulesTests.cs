using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 481 (Claude Design RC1): the buttons the Record screen shows per step state. Skip and Next are never shown together; while recording only Stop shows, Back and Done included.</summary>
public sealed class RecordStepRulesTests
{
    [Fact]
    public void NotRecordedShowsSkipAndRecordOnly()
    {
        RecordRowShown s = RecordStepRules.ShownFor(RecordRowState.NotRecorded, onboarding: false, listening: false);

        Assert.True(s.Skip);
        Assert.True(s.Record);
        Assert.False(s.Stop || s.Redo || s.Play || s.Next);
        Assert.True(s.Back);
        Assert.True(s.Done);
    }

    [Fact]
    public void RecordedShowsRecordAgainPlayAndNextButNoSkip()
    {
        RecordRowShown s = RecordStepRules.ShownFor(RecordRowState.Recorded, onboarding: false, listening: false);

        Assert.True(s.Redo);
        Assert.True(s.Play);
        Assert.True(s.Next);
        Assert.False(s.Skip || s.Record || s.Stop);
        Assert.True(s.Back);
        Assert.True(s.Done);
    }

    [Fact]
    public void RecordingShowsStopOnlyAndHidesBackAndDone()
    {
        RecordRowShown s = RecordStepRules.ShownFor(RecordRowState.Recording, onboarding: false, listening: false);

        Assert.True(s.Stop);
        Assert.False(s.Skip || s.Record || s.Redo || s.Play || s.Next || s.Back || s.Done);
    }

    [Theory]
    [InlineData(RecordRowState.NotRecorded, false)]
    [InlineData(RecordRowState.NotRecorded, true)]
    [InlineData(RecordRowState.Recorded, false)]
    [InlineData(RecordRowState.Recorded, true)]
    [InlineData(RecordRowState.Recording, false)]
    [InlineData(RecordRowState.Recording, true)]
    public void SkipAndNextAreNeverShownTogether(RecordRowState state, bool onboarding)
    {
        RecordRowShown s = RecordStepRules.ShownFor(state, onboarding, listening: false);

        Assert.False(s.Skip && s.Next);
    }

    [Theory]
    [InlineData(RecordRowState.NotRecorded)]
    [InlineData(RecordRowState.Recorded)]
    public void OnboardingHasNoSkipAndNoDoneButKeepsRecordOrNext(RecordRowState state)
    {
        RecordRowShown s = RecordStepRules.ShownFor(state, onboarding: true, listening: false);

        Assert.False(s.Skip);
        Assert.False(s.Done);
        Assert.Equal(state == RecordRowState.NotRecorded, s.Record);
        Assert.Equal(state == RecordRowState.Recorded, s.Next);
    }

    [Fact]
    public void ListeningHidesSkipOnANotRecordedPiece()
    {
        Assert.False(RecordStepRules.ShownFor(RecordRowState.NotRecorded, onboarding: false, listening: true).Skip);
    }

    // Slice 486 (mock RC3): the ending is the last step and Next reads Finish there, so its header has no Done.
    [Theory]
    [InlineData(RecordRowState.NotRecorded)]
    [InlineData(RecordRowState.Recorded)]
    [InlineData(RecordRowState.Recording)]
    public void TheEndingStepHasNoDoneInAnyState(RecordRowState state)
    {
        RecordRowShown ending = RecordStepRules.ShownFor(state, onboarding: false, listening: false, SpokenLine.Ending);

        Assert.False(ending.Done);
        Assert.Equal(RecordStepRules.ShownFor(state, onboarding: false, listening: false, SpokenLine.Title) with { Done = false }, ending);
        Assert.False(ending.Skip && ending.Next);
    }

    // Slice 486 (mock RC3): a recorded title or ending shows the big Record button again ("Record again") and Next; no Play and no small Record again.
    [Theory]
    [InlineData(SpokenLine.Title)]
    [InlineData(SpokenLine.Ending)]
    public void ARecordedLineStepShowsRecordAgainAndNextOnly(SpokenLine line)
    {
        RecordRowShown s = RecordStepRules.ShownFor(RecordRowState.Recorded, onboarding: false, listening: false, line);

        Assert.True(s.Record);
        Assert.True(s.Next);
        Assert.False(s.Skip || s.Stop || s.Redo || s.Play);
    }

    // Slice 486: a title or ending recorded again is not saved until Next, so it has to be playable first.
    [Theory]
    [InlineData(SpokenLine.Title)]
    [InlineData(SpokenLine.Ending)]
    public void ANewTakeOnALineStepCanBePlayedBeforeNextSavesIt(SpokenLine line)
    {
        RecordRowShown s = RecordStepRules.ShownFor(RecordRowState.Recorded, onboarding: false, listening: false, line, newTake: true);

        Assert.True(s.Play);
        Assert.True(s.Redo);
        Assert.True(s.Next);
        Assert.False(s.Skip || s.Record || s.Stop);
    }

    [Theory]
    [InlineData(SpokenLine.Title)]
    [InlineData(SpokenLine.Ending)]
    public void ListenAndChangeKeepsAPagesButtonsOnALineStep(SpokenLine line)
    {
        foreach (RecordRowState state in Enum.GetValues<RecordRowState>())
        {
            RecordRowShown page = RecordStepRules.ShownFor(state, onboarding: false, listening: true);
            RecordRowShown around = RecordStepRules.ShownFor(state, onboarding: false, listening: true, line);

            Assert.Equal(page with { Done = around.Done }, around);
        }
    }

    [Fact]
    public void EveryStateShowsSomethingOnTheRow()
    {
        foreach (RecordRowState state in Enum.GetValues<RecordRowState>())
        {
            Assert.True(RecordStepRules.ShownFor(state, onboarding: false, listening: false).AnyOnRow);
        }
    }
}
