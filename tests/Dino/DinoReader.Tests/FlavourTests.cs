using DinoReader.Core;
using Sirous.Reading.Domain.Reading;

namespace DinoReader.Tests;

public class FlavourGuessTests
{
    private static VoiceFlavour GuessEnglish(string name) => FlavourGuess.Guess(name, LanguageRules.English);

    [Theory]
    [InlineData("Little Pig", VoiceFlavour.Small)]
    [InlineData("The Wolf", VoiceFlavour.Big)]
    [InlineData("Mother Pig", VoiceFlavour.Normal)]
    [InlineData("Baby Bear", VoiceFlavour.Small)]
    [InlineData("Big Bear", VoiceFlavour.Big)]
    [InlineData("the lamb", VoiceFlavour.Small)]
    [InlineData("Mouse", VoiceFlavour.Small)]
    [InlineData("Rabbit", VoiceFlavour.Small)]
    [InlineData("Elephant", VoiceFlavour.Big)]
    [InlineData("The Giant", VoiceFlavour.Big)]
    [InlineData("Old Owl", VoiceFlavour.Sleepy)]
    [InlineData("Grandad", VoiceFlavour.Sleepy)]
    [InlineData("Grandpa Bear", VoiceFlavour.Sleepy)]
    [InlineData("Little Wolf", VoiceFlavour.Small)]
    [InlineData("Big Owl", VoiceFlavour.Big)]
    [InlineData("Peter", VoiceFlavour.Normal)]
    [InlineData("", VoiceFlavour.Normal)]
    public void English_names_are_guessed_as_in_the_mock(string name, VoiceFlavour expected)
    {
        Assert.Equal(expected, GuessEnglish(name));
    }

    [Theory]
    [InlineData("ja", "アリス")]
    [InlineData("ja", "クリス")]
    [InlineData("ja", "おにいさん")]
    [InlineData("ja", "おにいちゃん")]
    [InlineData("ja", "竜太")]
    [InlineData("zh", "小明")]
    public void Unspaced_names_never_match_a_part_in_the_middle(string language, string name)
    {
        Assert.Equal(VoiceFlavour.Normal, FlavourGuess.Guess(name, LanguageRules.For(language)));
    }

    [Fact]
    public void A_word_inside_another_word_does_not_count()
    {
        Assert.Equal(VoiceFlavour.Normal, GuessEnglish("Bearnard"));
    }

    [Theory]
    [InlineData("fr", "Le Loup", VoiceFlavour.Big)]
    [InlineData("fr", "Petit Cochon", VoiceFlavour.Small)]
    [InlineData("es", "El Lobo", VoiceFlavour.Big)]
    [InlineData("es", "Cerdito pequeño", VoiceFlavour.Small)]
    [InlineData("pt", "O Lobo", VoiceFlavour.Big)]
    [InlineData("pt", "O Coelho", VoiceFlavour.Small)]
    [InlineData("ru", "Волк", VoiceFlavour.Big)]
    [InlineData("ru", "Мышонок", VoiceFlavour.Small)]
    [InlineData("fa", "گرگ", VoiceFlavour.Big)]
    [InlineData("fa", "خرگوش کوچولو", VoiceFlavour.Small)]
    [InlineData("fa", "جغد", VoiceFlavour.Sleepy)]
    [InlineData("ar", "الذئب", VoiceFlavour.Big)]
    [InlineData("ar", "أرنب", VoiceFlavour.Small)]
    [InlineData("zh", "大灰狼", VoiceFlavour.Big)]
    [InlineData("zh", "小兔子", VoiceFlavour.Small)]
    [InlineData("zh", "猫头鹰", VoiceFlavour.Sleepy)]
    [InlineData("ja", "オオカミ", VoiceFlavour.Big)]
    [InlineData("ja", "うさぎ", VoiceFlavour.Small)]
    [InlineData("ja", "小さなうさぎ", VoiceFlavour.Small)]
    [InlineData("fa", "پدر بزرگ", VoiceFlavour.Sleepy)]
    [InlineData("da", "Ulv", VoiceFlavour.Big)]
    [InlineData("da", "Lille Gris", VoiceFlavour.Small)]
    [InlineData("sv", "Varg", VoiceFlavour.Big)]
    [InlineData("nb", "Ugle", VoiceFlavour.Sleepy)]
    [InlineData("fi", "Karhu", VoiceFlavour.Big)]
    [InlineData("fi", "Pieni Hiiri", VoiceFlavour.Small)]
    [InlineData("nl", "De Wolf", VoiceFlavour.Big)]
    [InlineData("nl", "Het Konijntje", VoiceFlavour.Small)]
    public void Every_language_has_its_own_word_lists(string language, string name, VoiceFlavour expected)
    {
        Assert.Equal(expected, FlavourGuess.Guess(name, LanguageRules.For(language)));
    }

    [Fact]
    public void Every_app_language_lists_words_for_all_three_flavours()
    {
        foreach (string code in RuleSets.Codes)
        {
            FlavourWords words = LanguageRules.For(code).FlavourWordLists;
            Assert.True(words.Small.Count > 0 && words.Big.Count > 0 && words.Sleepy.Count > 0 && words.Diminutives.Count > 0, code);
        }
    }

    [Fact]
    public void A_stored_flavour_wins_over_the_guess()
    {
        var member = new CastMember("pig", "Little Pig", Gender.Male, "M1", true, VoiceFlavour.Big);

        Assert.Equal(VoiceFlavour.Big, FlavourGuess.Effective(member, LanguageRules.English));
    }

    [Fact]
    public void A_stored_flavour_of_an_unedited_member_still_stands_over_the_guess()
    {
        var member = new CastMember("pig", "Little Pig", Gender.Male, "M1", false, VoiceFlavour.Big);

        Assert.Equal(VoiceFlavour.Big, FlavourGuess.Effective(member, LanguageRules.English));
    }

    [Fact]
    public void A_member_saved_before_flavours_is_guessed_from_its_name()
    {
        var member = new CastMember("pig", "Little Pig", Gender.Male, "M1");

        Assert.Equal(VoiceFlavour.Small, FlavourGuess.Effective(member, LanguageRules.English));
    }
}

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

public class FlavourReviewTests
{
    [Fact]
    public void ForCast_survives_duplicate_character_ids()
    {
        Character[] twins = [new("pig", "Little Pig", Gender.Male, 4), new("pig", "Little Pig", Gender.Male, 2)];

        var flavours = FlavourGuess.ForCast(twins, [], LanguageRules.English);

        Assert.Equal(VoiceFlavour.Small, flavours["pig"]);
    }
}

public class FlavourTransformCacheTests
{
    [Fact]
    public void For_returns_one_instance_per_flavour()
    {
        foreach (VoiceFlavour flavour in Enum.GetValues<VoiceFlavour>().Where(f => f != VoiceFlavour.Normal))
        {
            Assert.Same(FlavourTransform.For(flavour), FlavourTransform.For(flavour));
        }
    }

    [Fact]
    public void Every_flavour_keeps_its_pre_slice_129_cache_tag()
    {
        foreach (VoiceFlavour flavour in Enum.GetValues<VoiceFlavour>())
        {
            var transform = FlavourTransform.For(flavour);
            if (flavour == VoiceFlavour.Normal)
            {
                Assert.Null(transform);
                continue;
            }

            Assert.Equal(flavour.ToString(), transform!.CacheTag);
        }
    }

    [Fact]
    public void Normal_gap_matches_the_engine_default()
    {
        Assert.Equal(Sirous.Reading.Application.Reading.VoicedAudio.DefaultSentenceGap, VoiceFlavours.ShapeOf(VoiceFlavour.Normal).SentenceGap);
    }
}
