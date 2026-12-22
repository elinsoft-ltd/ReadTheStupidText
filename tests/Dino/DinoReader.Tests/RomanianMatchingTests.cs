using DinoReader.Core;
using Sirous.Reading.Domain.Reading;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Romanian animal, gender and spelling matching (Slice 664, part F).</summary>
public class RomanianMatchingTests
{
    private static IReadOnlyDictionary<string, AnimalKind> Guess(string text, params string[] names) =>
        AnimalGuess.Guess(names.Select(n => new Character(n, n, Gender.Unknown, 1)).ToList(), text, "ro");

    [Theory]
    [InlineData("Pui de leu", AnimalKind.Lion)]
    [InlineData("Puiul de urs", AnimalKind.Bear)]
    [InlineData("Puișor de lup", AnimalKind.Wolf)]
    [InlineData("Pui de găină", AnimalKind.Hen)]
    [InlineData("Purcelușul", AnimalKind.Pig)]
    public void A_name_says_the_animal_it_is(string name, AnimalKind kind)
    {
        Assert.Equal(kind, AnimalSounds.KindOf(name, "ro"));
    }

    [Theory]
    [InlineData("L-a certat Ana pe câine.", "Ana")]
    [InlineData("Am pus-o pe Mia pe cal.", "Mia")]
    public void A_person_next_to_pe_is_not_the_animal(string text, string name)
    {
        Assert.Empty(Guess(text, name));
    }

    [Theory]
    [InlineData("Trei purceluși numiți Pip, Pop și Pim.", AnimalKind.Pig)]
    [InlineData("Cei trei iezi numiți Pip, Pop și Pim.", AnimalKind.Goat)]
    [InlineData("Trei lupi numiți Pip, Pop și Pim.", AnimalKind.Wolf)]
    [InlineData("Trei pisoi numiți Pip, Pop și Pim.", AnimalKind.Cat)]
    [InlineData("Trei ponei numiți Pip, Pop și Pim.", AnimalKind.Horse)]
    [InlineData("Trei rățoi numiți Pip, Pop și Pim.", AnimalKind.Duck)]
    [InlineData("Trei urşi numiţi Pip, Pop şi Pim.", AnimalKind.Bear)]
    public void A_plural_animal_word_names_the_whole_group(string text, AnimalKind kind)
    {
        var found = Guess(text, "Pip", "Pop", "Pim");

        Assert.Equal(3, found.Count);
        Assert.All(found.Values, k => Assert.Equal(kind, k));
    }

    [Fact]
    public void A_word_that_is_singular_and_plural_alike_still_describes_one_character()
    {
        Assert.Equal(AnimalKind.Cat, Guess("Un pisoi numit Pip.", "Pip")["Pip"]);
    }

    // "Zuza" and "Zuzu" are in no name table, so only the words after the name (or its ending) decide.
    [Theory]
    [InlineData("Zuzu", "el a venit.", Gender.Male)]
    [InlineData("Zuzu", "ea a venit.", Gender.Female)]
    [InlineData("Zuza", "și fratele său au plecat.", Gender.Female)]
    [InlineData("Zuzu", "și ei au plecat.", Gender.Unknown)]
    [InlineData("Zuza", "i-a spus lui Ion un secret.", Gender.Female)]
    public void Only_a_word_about_the_owner_votes_for_a_gender(string name, string after, Gender expected)
    {
        Assert.Equal(expected, new GenderGuesser(LanguageRules.For("ro")).Guess(name, $"Am văzut-o pe {name} {after}"));
    }

    [Fact]
    public void Cedilla_letters_match_like_comma_below_ones()
    {
        LanguageRules rules = LanguageRules.For("ro");

        Assert.Contains("şopti", rules.SpeechVerbs);
        Assert.Contains("Şi", rules.NonNameWords);
        Assert.Equal(AnimalKind.Frog, AnimalSounds.KindOf("Broscuţa", "ro"));
        Assert.True(AnimalSounds.SaysIt("Chiţ!", AnimalKind.Mouse, "ro"));
        Assert.Equal(VoiceFlavour.Small, FlavourGuess.Guess("Şoricel", rules));
        Assert.Equal("ro", ScriptLanguageGuesser.Guess("Şi el şi ea să vină după foarte mult."));
    }

    [Theory]
    [InlineData("Broasca țestoasă")]
    [InlineData("Broscuţa ţestoasă")]
    public void A_tortoise_is_not_a_frog(string name)
    {
        Assert.Null(AnimalSounds.KindOf(name, "ro"));
        Assert.Empty(Guess($"Pip, {name.ToLowerInvariant()}, mergea încet.", "Pip"));
    }

    [Fact]
    public void A_frog_is_still_a_frog()
    {
        Assert.Equal(AnimalKind.Frog, AnimalSounds.KindOf("Broasca Oac", "ro"));
    }
}
