using DinoReader.BookBuilder;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Domain.Reading;
using Xunit;

namespace DinoReader.Tests;

/// <summary>What a book says about each character (Slice 156, Decision 161): the suggestion and traits stay as book data; the app no longer casts engine voices from them (Slice 663).</summary>
public class AuthoredVoiceTests
{
    private static readonly CharacterTraits SeagullTraits = new(CharacterAge.Adult, null, [VoiceQuality.Squawky, VoiceQuality.Bouncy]);

    private static Character C(string id, string name, Gender gender = Gender.Unknown) => new(id, name, gender, 10);

    // ---- the saved cast ----

    [Fact]
    public void The_suggestion_and_traits_are_saved_and_read_back()
    {
        var member = new CastMember("gull", "Seagull", Gender.Female, "kokoro:x", SuggestedVoice: "duckling2", Traits: SeagullTraits);
        Story story = Story.NewOwnBook(Guid.NewGuid().ToString("N"), "en", DateTimeOffset.UnixEpoch, 0) with { Cast = [member] };

        CastMember back = StoryJson.Deserialize(StoryJson.Serialize(story)).Cast.Single();

        Assert.Equal(member, back);
        Assert.Equal(VoiceSource.Book, back.Source);
    }

    [Fact]
    public void A_cast_without_the_new_fields_reads_as_before_and_edited_means_a_grown_up()
    {
        Story story = Story.NewOwnBook(Guid.NewGuid().ToString("N"), "en", DateTimeOffset.UnixEpoch, 0) with
        {
            Cast = [new CastMember("a", "A", Gender.Male, "v"), new CastMember("b", "B", Gender.Male, "v", Edited: true)],
        };
        string json = StoryJson.Serialize(story);

        Story back = StoryJson.Deserialize(json);

        Assert.DoesNotContain("SuggestedVoice", json);
        Assert.Equal([VoiceSource.App, VoiceSource.Grownup], back.Cast.Select(m => m.Source));
    }

    [Fact]
    public void A_trait_this_build_does_not_know_reads_as_absent()
    {
        var member = new CastMember("a", "A", Gender.Male, "v", SuggestedVoice: "owl", Traits: new CharacterTraits(CharacterAge.Old, null, [VoiceQuality.Gruff]));
        string json = StoryJson.Serialize(Story.NewOwnBook(Guid.NewGuid().ToString("N"), "en", DateTimeOffset.UnixEpoch, 0) with { Cast = [member] }).Replace("\"Old\"", "\"Ancient\"").Replace("\"Gruff\"", "\"Fuzzy\"");

        CastMember back = StoryJson.Deserialize(json).Cast.Single();

        Assert.Null(back.Traits);
        Assert.Equal("owl", back.SuggestedVoice);
    }

    // ---- the authored books ----

    [Fact]
    public void Every_character_of_an_authored_book_has_traits_and_a_suggestion_that_no_one_else_in_the_book_shares()
    {
        foreach (Story book in AuthoredBooks())
        {
            Assert.All(book.Cast, m => Assert.True(m.Traits is not null && m.SuggestedVoice is not null, $"{book.Title}: {m.Name} has no voice choice"));
            Assert.Equal(book.Cast.Count, book.Cast.Select(m => m.SuggestedVoice).Distinct().Count());
        }
    }

    [Fact]
    public void An_animal_has_no_second_kind_in_its_traits()
    {
        foreach (CastMember member in AuthoredBooks().SelectMany(b => b.Cast).Where(m => m.Animal is not null))
        {
            Assert.Null(member.Traits!.Being);
        }
    }

    [Fact]
    public void A_character_that_is_no_animal_has_a_person_or_fantasy_kind_in_its_traits()
    {
        var missing = AuthoredBooks().SelectMany(b => b.Cast.Where(m => m.Animal is null && m.Traits!.Being is null).Select(m => $"{b.Title}/{m.Name}")).ToList();

        // These are animals that have no AnimalKind (no sound word), so they have no second kind to state either; everyone else must be a person or a fantasy kind.
        string[] animalsWithoutKind = ["Swan", "Robin", "Flopsy", "Seagull", "Hare", "Tortoise", "Squirrel", "Hedgehog", "Donkey", "Dog", "Cat", "Rooster"];
        Assert.All(missing, m => Assert.Contains(m[(m.IndexOf('/') + 1)..], animalsWithoutKind));
    }

    [Fact]
    public void Only_a_described_character_with_a_known_gender_overrides_the_gender_read_from_the_story()
    {
        AttributionResult raw = new([], [C("a", "A", Gender.Female), C("b", "B", Gender.Female), C("c", "C", Gender.Female)]);
        var stored = new[]
        {
            new CastMember("a", "A", Gender.Male, "v", SuggestedVoice: "owl"),
            new CastMember("b", "B", Gender.Male, "v", SuggestedVoice: "owl", Traits: new CharacterTraits(CharacterAge.Old)),
            new CastMember("c", "C", Gender.Unknown, "v", SuggestedVoice: "owl", Traits: new CharacterTraits(CharacterAge.Old)),
        };

        Assert.Equal([Gender.Female, Gender.Male, Gender.Female], StoryCast.Resolve(raw, stored).Characters.Select(c => c.Gender));
    }

    [Fact]
    public void Only_the_authored_books_have_traits()
    {
        Assert.Contains(Books.IdOf("x-marks-the-treasure"), StarterVoices.AuthoredBooks);
        Assert.Contains(Books.IdOf("three-little-pigs"), StarterVoices.AuthoredBooks);
        Assert.All(Books.Store.Where(s => !StarterVoices.AuthoredBooks.Contains(s.Id)).Select(StoreBuilder.Build).SelectMany(b => b.Cast), m => Assert.Null(m.Traits));
    }

    [Fact]
    public void A_book_cast_carries_no_engine_voice()
    {
        Assert.All(AllBooks().SelectMany(b => b.Cast), m =>
        {
            Assert.Equal(string.Empty, m.VoiceId);
            Assert.Null(m.Flavour);
        });
    }

    private static IEnumerable<Story> AuthoredBooks() =>
        Books.Store.Where(s => StarterVoices.AuthoredBooks.Contains(s.Id)).Select(StoreBuilder.Build)
            .Concat(StarterBuilder.Starters.Where(s => StarterVoices.AuthoredBooks.Contains(s.Id)).Select(s => StarterBuilder.Build(s.Id, s.Title, s.Text, s.ColourIndex)));

    private static IEnumerable<Story> AllBooks() =>
        Books.Store.Select(StoreBuilder.Build)
            .Concat(StarterBuilder.Starters.Select(s => StarterBuilder.Build(s.Id, s.Title, s.Text, s.ColourIndex)));
}
