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
    public void The_storyteller_is_not_offered_as_a_choice()
    {
        Assert.DoesNotContain(VoiceFlavour.Storyteller, VoiceFlavours.Pickable);
        Assert.Equal(5, VoiceFlavours.Pickable.Count);
    }
}
