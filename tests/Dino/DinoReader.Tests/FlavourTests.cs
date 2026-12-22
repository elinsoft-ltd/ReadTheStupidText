using DinoReader.Core;
using Sirous.Reading.Domain.Reading;

namespace DinoReader.Tests;

public class FlavourCastTests
{
    private static Story Sample(CastMember member) => new(
        StoryIds.New(), "Title", "en", DateTimeOffset.UnixEpoch, [new StoryPage("Text")], [member], CoverStyle.Colour, 0, "M1");

    [Fact]
    public void A_flavour_survives_a_round_trip_through_story_json()
    {
        var member = new CastMember("pig", "Little Pig", Gender.Male, "M1", true, VoiceFlavour.Bouncy);

        Story back = StoryJson.Deserialize(StoryJson.Serialize(Sample(member)));

        Assert.Equal(VoiceFlavour.Bouncy, back.Cast.Single().Flavour);
    }

    [Fact]
    public void A_story_without_a_flavour_writes_no_field_and_reads_as_none()
    {
        string json = StoryJson.Serialize(Sample(new CastMember("pig", "Pig", Gender.Male, "M1")));

        Assert.DoesNotContain("\"Flavour\"", json);
        Assert.Null(StoryJson.Deserialize(json).Cast.Single().Flavour);
    }

    [Theory]
    [InlineData("Storyteller")]
    [InlineData("Whispering")]
    [InlineData("42")]
    public void A_flavour_this_build_does_not_know_reads_as_none(string name)
    {
        string json = StoryJson.Serialize(Sample(new CastMember("pig", "Pig", Gender.Male, "M1", true, VoiceFlavour.Big)))
            .Replace("\"Big\"", $"\"{name}\"");

        Assert.Null(StoryJson.Deserialize(json).Cast.Single().Flavour);
    }
}

public class VoiceFlavourTests
{
    [Fact]
    public void Normal_changes_nothing()
    {
        FlavourShape shape = VoiceFlavours.ShapeOf(VoiceFlavour.Normal);

        Assert.Equal(0, shape.Semitones);
        Assert.Equal(1f, shape.Pace);
    }

    [Theory]
    [InlineData(VoiceFlavour.Small, true, true)]
    [InlineData(VoiceFlavour.Bouncy, true, true)]
    [InlineData(VoiceFlavour.Big, false, false)]
    [InlineData(VoiceFlavour.Sleepy, false, false)]
    public void Small_and_bouncy_are_higher_and_quicker_big_and_sleepy_lower_and_slower(VoiceFlavour flavour, bool higher, bool quicker)
    {
        FlavourShape shape = VoiceFlavours.ShapeOf(flavour);

        Assert.Equal(higher, shape.Semitones > 0);
        Assert.Equal(quicker, shape.Pace > 1f);
    }

    [Fact]
    public void Every_shift_stays_within_four_semitones()
    {
        foreach (VoiceFlavour flavour in Enum.GetValues<VoiceFlavour>())
        {
            Assert.InRange(VoiceFlavours.ShapeOf(flavour).Semitones, -4.0, 4.0);
        }
    }

    [Fact]
    public void The_storyteller_is_slower_than_normal_with_no_pitch_change_and_warmer_pauses()
    {
        FlavourShape storyteller = VoiceFlavours.ShapeOf(VoiceFlavour.Storyteller);

        Assert.Equal(0, storyteller.Semitones);
        Assert.InRange(storyteller.Pace, 0.9f, 0.99f);
        Assert.True(storyteller.SentenceGap > VoiceFlavours.ShapeOf(VoiceFlavour.Normal).SentenceGap);
    }

    [Fact]
    public void The_storyteller_is_not_offered_as_a_choice()
    {
        Assert.DoesNotContain(VoiceFlavour.Storyteller, VoiceFlavours.Pickable);
        Assert.Equal(5, VoiceFlavours.Pickable.Count);
    }
}

public class FlavourGapTests
{
    [Fact]
    public void Normal_gap_matches_the_engine_default()
    {
        Assert.Equal(Sirous.Reading.Application.Reading.VoicedAudio.DefaultSentenceGap, VoiceFlavours.ShapeOf(VoiceFlavour.Normal).SentenceGap);
    }
}
