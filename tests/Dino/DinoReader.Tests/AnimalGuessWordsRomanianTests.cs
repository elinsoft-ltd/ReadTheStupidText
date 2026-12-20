using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

public class AnimalGuessWordsRomanianTests
{
    [Fact]
    public void Romanian_has_link_cue_conjunction_and_preposition_words()
    {
        Assert.Contains("numit", AnimalGuessWords.Links("ro"));
        Assert.Contains("numiți", AnimalGuessWords.Cues("ro"));
        Assert.Contains("și", AnimalGuessWords.Conjunctions("ro"));
        Assert.Contains("lângă", AnimalGuessWords.Prepositions("ro"));
    }

    [Fact]
    public void Romanian_words_use_comma_below_letters_never_cedilla()
    {
        var words = AnimalGuessWords.Links("ro")
            .Concat(AnimalGuessWords.Cues("ro"))
            .Concat(AnimalGuessWords.Conjunctions("ro"))
            .Concat(AnimalGuessWords.Prepositions("ro"));

        Assert.DoesNotContain(words, word => word.IndexOfAny(['Ş', 'ş', 'Ţ', 'ţ']) >= 0);
    }
}
