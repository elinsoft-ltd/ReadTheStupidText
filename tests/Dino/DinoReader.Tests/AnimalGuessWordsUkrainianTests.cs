using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

public class AnimalGuessWordsUkrainianTests
{
    [Fact]
    public void Ukrainian_has_link_cue_conjunction_and_preposition_words()
    {
        Assert.Contains("званий", AnimalGuessWords.Links("uk"));
        Assert.Contains("називалися", AnimalGuessWords.Cues("uk"));
        Assert.Contains("і", AnimalGuessWords.Conjunctions("uk"));
        Assert.Contains("біля", AnimalGuessWords.Prepositions("uk"));
    }
}
