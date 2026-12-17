using DinoReader.BookBuilder;
using DinoReader.Core;
using Sirous.Reading.Domain.Reading;
using Xunit;

namespace DinoReader.Tests;

/// <summary>A character's animal comes from the book, never from a voice (Slice 152, Decision 157). Written back without the voice casting by Slice 663 part B.</summary>
public class AnimalFromBookTests
{
    private static Character C(string id, string name, Gender gender = Gender.Male) => new(id, name, gender, 10);

    private static CastMember Member(string id, string name, AnimalKind? animal = null, bool notAnimal = false) =>
        new(id, name, Gender.Male, "v", Animal: animal, NotAnimal: notAnimal);

    [Fact]
    public void A_member_the_book_decided_keeps_its_animal_while_an_undecided_one_is_found_by_its_name()
    {
        var cast = new[] { Member("big", "Big Billy", AnimalKind.Goat), Member("wolf", "Wolf") };

        var animals = AnimalSounds.Resolve([C("big", "Big Billy"), C("wolf", "Wolf")], "en", cast);

        Assert.Equal(AnimalKind.Goat, animals["big"]);
        Assert.Equal(AnimalKind.Wolf, animals["wolf"]);
    }

    [Fact]
    public void A_member_the_book_says_is_no_animal_stays_one_even_when_its_name_says_otherwise()
    {
        var animals = AnimalSounds.Resolve([C("wolf", "Wolf")], "en", [Member("wolf", "Wolf", notAnimal: true)]);

        Assert.False(animals.ContainsKey("wolf"));
    }

    [Fact]
    public void The_builder_refuses_an_animal_left_undecided()
    {
        var pig = new Character("pip", "Pip", Gender.Male, 3);
        var members = new[] { new CastMember("pip", "Pip", Gender.Male, "v") };

        Assert.Throws<InvalidOperationException>(() => StarterAnimals.Explicit("x", "Pip the pig said hello. \"Hello,\" said Pip.", [pig], members));
    }

    [Fact]
    public void The_builder_marks_a_member_that_is_no_animal_as_none_and_keeps_a_decided_one()
    {
        var man = new Character("tom", "Tom", Gender.Male, 3);
        var goat = new Character("big", "Big Billy", Gender.Male, 3);
        var members = new[] { new CastMember("tom", "Tom", Gender.Male, "v"), Member("big", "Big Billy", AnimalKind.Goat) };

        IReadOnlyList<CastMember> result = StarterAnimals.Explicit("x", "Tom walked home.", [man, goat], members);

        Assert.True(result.Single(m => m.CharacterId == "tom").NotAnimal);
        Assert.Equal(AnimalKind.Goat, result.Single(m => m.CharacterId == "big").Animal);
    }

    [Fact]
    public void Switching_animal_sounds_off_silences_every_book()
    {
        foreach (Story story in AllShippedBooks())
        {
            var characters = story.Cast.Select(m => C(m.CharacterId, m.Name)).ToList();
            var animals = AnimalSounds.Resolve(characters, story.Language, story.Cast);
            var plan = AnimalSounds.Plan([], animals, story.Language);

            Assert.Empty(AnimalSounds.Audible(animals, soundsOn: false));
            Assert.Empty(AnimalSounds.Audible(plan, soundsOn: false));
            Assert.Equal(animals.Count, AnimalSounds.Audible(animals, soundsOn: true).Count);
        }
    }

    [Fact]
    public void The_voicing_applies_the_app_wide_switch_the_settings_card_saves()
    {
        string app = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        string voicing = File.ReadAllText(Path.Combine(app, "StoryVoicing.cs"));
        string settings = File.ReadAllText(Path.Combine(app, "SettingsRows.cs"));

        Assert.Contains("AnimalSounds.Audible(AnimalPlan(story, prepared, spokenLanguage), AnimalSoundsPreference.Load())", voicing);
        Assert.Contains("toggle.Toggled += (_, _) => SaveQuietly(toggle.IsOn);", settings);
    }

    [Fact]
    public void The_voicing_always_resolves_animals_with_AnimalSounds_Resolve_so_an_old_edited_story_still_gets_its_animals()
    {
        string voicing = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "StoryVoicing.cs"));

        Assert.Contains("AnimalSounds.Resolve(characters, story.Language, story.CastIn(castLanguage), story.Text)", voicing);
    }

    [Fact]
    public void Every_starter_and_store_book_names_an_animal_or_none_for_every_character()
    {
        foreach (Story story in AllShippedBooks())
        {
            Assert.NotEmpty(story.Cast);
            Assert.True(story.Cast.All(m => m.HasAnimalSetting), $"{story.Title} has a character with no animal decided: {string.Join(", ", story.Cast.Where(m => !m.HasAnimalSetting).Select(m => m.Name))}");
        }
    }

    [Fact]
    public void The_billy_goats_and_the_pigs_keep_their_animals_in_the_book()
    {
        Story goats = StoreBuilder.Build(Books.SpecOf("billy-goats-gruff"));
        Story pigs = StarterBuilder.Build(Books.IdOf("three-little-pigs"), "The Three Little Pigs", Books.Folder("three-little-pigs").Text!, 3);

        Assert.All(goats.Cast.Where(m => m.Name.EndsWith("Billy")), m => Assert.Equal(AnimalKind.Goat, m.Animal));
        Assert.All(pigs.Cast.Where(m => m.Name is "Pip" or "Pop" or "Pim"), m => Assert.Equal(AnimalKind.Pig, m.Animal));
    }

    private static IEnumerable<Story> AllShippedBooks() =>
        StarterBuilder.Starters.Select(s => StarterBuilder.Build(s.Id, s.Title, s.Text, s.ColourIndex))
            .Concat(Books.Store.Select(StoreBuilder.Build));
}
