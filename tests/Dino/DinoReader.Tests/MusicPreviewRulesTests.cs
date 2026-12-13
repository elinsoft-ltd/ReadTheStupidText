using DinoReader.Core.Playlists;

namespace DinoReader.Tests;

// Slice 598 item 8, decisions 24-31: the music page's preview player rules.
public class MusicPreviewRulesTests
{
    private static readonly string[] Order = ["a", "b", "c", "d", "e"];

    [Theory]
    [InlineData(0.1, LoudnessWord.Quiet)]
    [InlineData(0.45, LoudnessWord.Medium)]
    [InlineData(0.9, LoudnessWord.Loud)]
    public void LoudnessWord_FollowsThePosition(double position, LoudnessWord expected)
    {
        Assert.Equal(expected, MusicPreviewRules.WordFor(position));
    }

    [Fact]
    public void NextAndPrevious_SkipUntickedTracks()
    {
        bool On(string id) => id is "a" or "d" or "e";

        Assert.Equal("d", MusicPreviewRules.Step(Order, On, "a", 1));
        Assert.Equal("a", MusicPreviewRules.Step(Order, On, "d", -1));
        Assert.Equal("d", MusicPreviewRules.Step(Order, On, "b", 1));
    }

    [Fact]
    public void NextAndPrevious_WrapRound()
    {
        Assert.Equal("a", MusicPreviewRules.Step(Order, _ => true, "e", 1));
        Assert.Equal("e", MusicPreviewRules.Step(Order, _ => true, "a", -1));
    }

    [Fact]
    public void Step_WithNothingTicked_IsNull_AndWithOneTickedStaysOnIt()
    {
        Assert.Null(MusicPreviewRules.Step(Order, _ => false, "a", 1));
        Assert.Equal("c", MusicPreviewRules.Step(Order, id => id == "c", "c", 1));
        Assert.Null(MusicPreviewRules.Step([], _ => true, null, 1));
    }

    [Fact]
    public void Step_FromNothing_StartsAtTheFirstOrLastTicked()
    {
        Assert.Equal("a", MusicPreviewRules.Step(Order, _ => true, null, 1));
        Assert.Equal("e", MusicPreviewRules.Step(Order, _ => true, null, -1));
    }

    [Fact]
    public void Place_FollowsTheListAsShown()
    {
        Assert.Equal(3, MusicPreviewRules.Place(Order, "c"));
        Assert.Equal(1, MusicPreviewRules.Place(["c", "a"], "c"));
        Assert.Equal(0, MusicPreviewRules.Place(Order, "zz"));
        Assert.Equal(0, MusicPreviewRules.Place(Order, null));
    }

    [Fact]
    public void Jump_StaysInsideTheTrack()
    {
        Assert.Equal(40, MusicPreviewRules.Jump(30, MusicPreviewRules.JumpSeconds, 200));
        Assert.Equal(0, MusicPreviewRules.Jump(4, -MusicPreviewRules.JumpSeconds, 200));
        Assert.Equal(200, MusicPreviewRules.Jump(195, MusicPreviewRules.JumpSeconds, 200));
    }

    [Fact]
    public void BarFraction_RoundTrips()
    {
        Assert.Equal(50, MusicPreviewRules.AtFraction(0.25, 200));
        Assert.Equal(200, MusicPreviewRules.AtFraction(2, 200));
        Assert.Equal(0.25, MusicPreviewRules.Fraction(50, 200));
        Assert.Equal(0, MusicPreviewRules.Fraction(5, 0));
        Assert.Equal(1, MusicPreviewRules.Fraction(300, 200));
    }

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(65, "1:05")]
    [InlineData(245.4, "4:05")]
    [InlineData(-3, "0:00")]
    public void Clock_ShowsMinutesAndSeconds(double seconds, string expected) =>
        Assert.Equal(expected, MusicPreviewRules.Clock(seconds));
}
