using DinoReader.BookBuilder;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Domain.Reading;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Each cast character knows its animal, and the animal sound to match (Slice 125, Decision 132; the engine-voice roster went in Slice 663).</summary>
public class AnimalCharacterTests
{
    private static Character C(string id, string name, Gender gender = Gender.Male) => new(id, name, gender, 10);

    private static Story StoryWith(params CastMember[] cast) =>
        Story.NewOwnBook(Guid.NewGuid().ToString("N"), "en", DateTimeOffset.UnixEpoch, 0) with { Cast = cast };

    // ---- the stored animal ----

    [Fact]
    public void The_animal_is_saved_with_the_cast_and_none_is_its_own_value()
    {
        Story story = StoryWith(
            new CastMember("pip", "Pip", Gender.Male, "M1", Animal: AnimalKind.Pig),
            new CastMember("wolf", "Wolf", Gender.Male, "M2", NotAnimal: true),
            new CastMember("pop", "Pop", Gender.Male, "M3"));

        string json = StoryJson.Serialize(story);
        Story back = StoryJson.Deserialize(json);

        Assert.Contains("\"Animal\": \"Pig\"", json.Replace("\r", string.Empty));
        Assert.Contains("\"Animal\": \"none\"", json.Replace("\r", string.Empty));
        Assert.Equal(AnimalKind.Pig, back.Cast[0].Animal);
        Assert.True(back.Cast[1].NotAnimal);
        Assert.Null(back.Cast[1].Animal);
        Assert.False(back.Cast[2].HasAnimalSetting);
        Assert.DoesNotContain("\"Animal\":", StoryJson.Serialize(StoryWith(new CastMember("pop", "Pop", Gender.Male, "M3"))));
    }

    [Fact]
    public void An_animal_this_build_does_not_know_reads_as_absent()
    {
        string json = StoryJson.Serialize(StoryWith(new CastMember("pip", "Pip", Gender.Male, "M1", Animal: AnimalKind.Pig))).Replace("\"Pig\"", "\"Unicorn\"");

        CastMember member = StoryJson.Deserialize(json).Cast.Single();

        Assert.False(member.HasAnimalSetting);
    }

    [Fact]
    public void A_recast_keeps_the_stored_animal_and_the_builders_animals_fill_the_rest()
    {
        var characters = new[] { C("pip", "Pip"), C("pop", "Pop"), C("jo", "Jo") };
        var stored = new[] { new CastMember("pip", "Pip", Gender.Male, "M1", Animal: AnimalKind.Pig), new CastMember("jo", "Jo", Gender.Male, "M2", NotAnimal: true) };

        IReadOnlyList<CastMember> members = StoryCast.ToMembers(
            characters, stored, new Dictionary<string, AnimalKind> { ["pop"] = AnimalKind.Goat });

        Assert.Equal(AnimalKind.Pig, members.Single(m => m.CharacterId == "pip").Animal);
        Assert.Equal(AnimalKind.Goat, members.Single(m => m.CharacterId == "pop").Animal);
        Assert.True(members.Single(m => m.CharacterId == "jo").NotAnimal);
    }

    // ---- which animal a character is ----

    [Fact]
    public void The_stored_animal_wins_over_the_name_and_none_wins_over_both()
    {
        var characters = new[] { C("tom", "Tom the Cat"), C("pip", "Pip"), C("wolf", "Wolf") };
        var cast = new[]
        {
            new CastMember("tom", "Tom the Cat", Gender.Male, "M1", Animal: AnimalKind.Dog),
            new CastMember("wolf", "Wolf", Gender.Male, "M2", NotAnimal: true),
        };

        var animals = AnimalSounds.Resolve(characters, "en", cast, "Pip is nice.");

        Assert.Equal(AnimalKind.Dog, animals["tom"]);
        Assert.False(animals.ContainsKey("wolf"));
        Assert.False(animals.ContainsKey("pip"));
    }

    [Fact]
    public void An_animal_with_no_sound_is_an_animal_but_makes_none()
    {
        var characters = new[] { C("peter", "Peter") };
        var cast = new[] { new CastMember("peter", "Peter", Gender.Male, "M1", Animal: AnimalKind.Rabbit) };

        Assert.Equal(AnimalKind.Rabbit, AnimalSounds.Resolve(characters, "en", cast)["peter"]);
        Assert.Empty(AnimalSounds.WithSound(AnimalSounds.Resolve(characters, "en", cast), "en"));
        Assert.Null(AnimalSounds.SoundOf(AnimalKind.Rabbit, "en"));
        Assert.Equal("Grr!", AnimalSounds.SoundOf(AnimalKind.Bear, "en"));
    }

    [Fact]
    public void The_story_text_alone_finds_the_pigs_in_the_pigs_starter()
    {
        Story story = StarterBuilder.Build(Books.IdOf("three-little-pigs"), "The Three Little Pigs", Books.Folder("three-little-pigs").Text!, 3);
        var characters = story.Cast.Select(m => C(m.CharacterId, m.Name)).ToList();

        var animals = AnimalSounds.Resolve(characters, "en", [], story.Text);

        Assert.Equal([AnimalKind.Pig, AnimalKind.Pig, AnimalKind.Pig, AnimalKind.Wolf], new[] { "Pip", "Pop", "Pim", "Wolf" }.Select(n => animals[n]));
    }

    // ---- the guess from the text ----

    [Theory]
    [InlineData("Pip the pig lived by the sea.", AnimalKind.Pig)]
    [InlineData("There was a pig called Pip.", AnimalKind.Pig)]
    [InlineData("Here is the smallest pig, Pip.", AnimalKind.Pig)]
    [InlineData("Pip, the little lamb, jumped.", AnimalKind.Sheep)]
    [InlineData("A duck named Pip swam by.", AnimalKind.Duck)]
    public void An_animal_word_next_to_the_name_is_the_guess(string text, AnimalKind kind) =>
        Assert.Equal(kind, AnimalGuess.Guess([C("pip", "Pip")], text, "en")["pip"]);

    [Fact]
    public void A_group_introduction_gives_the_animal_to_every_name_in_it()
    {
        var characters = new[] { C("pip", "Pip"), C("pop", "Pop"), C("pim", "Pim") };

        var found = AnimalGuess.Guess(characters, "Three little pigs lived in a wood. Their names were Pip, Pop and Pim.", "en");

        Assert.All(characters, c => Assert.Equal(AnimalKind.Pig, found[c.Id]));
    }

    [Theory]
    [InlineData("The sheep grazed in the field. Jack and Jill went up the hill.")]
    [InlineData("The pigs saw Jack and Jill.")]
    [InlineData("The pigs ran. They saw Jack and Jill.")]
    [InlineData("The wolf chased Jack.")]
    [InlineData("Jack loves cats.")]
    [InlineData("Jack milked cows.")]
    [InlineData("Jack has been busy.")]
    [InlineData("Jack and Jill were afraid of the pigs.")]
    public void A_verb_or_a_far_animal_word_does_not_make_a_person_an_animal(string text)
    {
        var characters = new[] { C("jack", "Jack"), C("jill", "Jill") };

        Assert.Empty(AnimalGuess.Guess(characters, text, "en"));
    }

    [Fact]
    public void An_animal_that_belongs_to_the_name_before_it_is_not_given_to_the_next_name()
    {
        var found = AnimalGuess.Guess([C("pip", "Pip"), C("pop", "Pop")], "Pip the pig and Pop the cow lived there.", "en");

        Assert.Equal(AnimalKind.Pig, found["pip"]);
        Assert.Equal(AnimalKind.Cow, found["pop"]);
    }

    [Theory]
    [InlineData("Three little sheep lived in a meadow. They were called Baa, Bo and Boo.", AnimalKind.Sheep)]
    [InlineData("Three wolves lived in a cave. Their names were Baa, Bo and Boo.", AnimalKind.Wolf)]
    [InlineData("The pigs ran. Three rabbits, Baa, Bo and Boo, hid.", AnimalKind.Rabbit)]
    [InlineData("Baa, Bo and Boo were three little pigs.", AnimalKind.Pig)]
    [InlineData("There were three little pigs called Baa, Bo and Boo.", AnimalKind.Pig)]
    public void A_group_binds_only_the_names_listed_next_to_the_plural_animal(string text, AnimalKind kind)
    {
        var characters = new[] { C("baa", "Baa"), C("bo", "Bo"), C("boo", "Boo") };

        var found = AnimalGuess.Guess(characters, text, "en");

        Assert.All(characters, c => Assert.Equal(kind, found[c.Id]));
    }

    [Theory]
    [InlineData("Pip", "Pip has been busy all day.")]
    [InlineData("Pip", "Pip would cower, cater and bear it.")]
    public void Ordinary_english_words_are_not_animal_plurals(string name, string text)
    {
        Assert.Empty(AnimalGuess.Guess([C("pip", name)], text, "en"));
    }

    [Theory]
    [InlineData("Pip walked to the farm and saw a pig.")]
    [InlineData("Pip said hello. The pig was asleep in the straw.")]
    [InlineData("A pig lived there. Pip and Pop met in the road.")]
    [InlineData("Pip met the nice and friendly old pig at the gate.")]
    public void An_animal_somewhere_else_in_the_text_is_not_a_guess(string text)
    {
        var characters = new[] { C("pip", "Pip"), C("pop", "Pop") };

        Assert.Empty(AnimalGuess.Guess(characters, text, "en"));
    }

    [Theory]
    [InlineData("fa", "پیپ، خوک کوچولو، به خانه رفت.", "پیپ")]
    [InlineData("es", "Pip el cerdito vivía allí.", "Pip")]
    [InlineData("fr", "Pip le cochon vivait là.", "Pip")]
    [InlineData("ru", "Пип, маленькая свинка, жил там.", "Пип")]
    [InlineData("zh", "皮普是一只小猪。", "皮普")]
    [InlineData("ja", "ピップは ぶたでした。", "ピップ")]
    [InlineData("sv", "Pip grisen bodde där.", "Pip")]
    public void The_guess_reads_each_languages_animal_words(string language, string text, string name)
    {
        var found = AnimalGuess.Guess([C("c", name)], text, language);

        Assert.Equal(AnimalKind.Pig, found["c"]);
    }

    [Fact]
    public void Every_store_and_starter_text_guess_is_gentle_and_never_gives_a_person_an_animal()
    {
        foreach (StoreStorySpec spec in Books.Store)
        {
            Story story = StarterBuilder.Build(spec.Id, spec.Title, spec.Text, spec.ColourIndex);
            var people = story.Cast.Where(m => m.Name is "Jack" or "Goldilocks" or "Hans" or "Greta" or "Red Riding Hood").Select(m => C(m.CharacterId, m.Name)).ToList();

            Assert.Empty(AnimalGuess.Guess(people, story.Text, "en"));
        }
    }

    [Theory]
    [InlineData("Jack hugged Jill, the cows laughed.")]
    [InlineData("She fed the cats, then Jack and Jill ran off.")]
    [InlineData("Jack and Jill, chased by wolves, ran.")]
    [InlineData("Jack and Jill were near cats.")]
    public void Names_that_only_stand_near_a_plural_animal_are_not_a_group(string text)
    {
        var characters = new[] { C("jack", "Jack"), C("jill", "Jill") };

        Assert.Empty(AnimalGuess.Guess(characters, text, "en"));
    }
}
