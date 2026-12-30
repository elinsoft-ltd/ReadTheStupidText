using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

public class StoryEndingLineTests
{
    [Fact]
    public void English_ending_names_the_book()
    {
        Assert.Equal("And that was the story of The Three Little Pigs.", StoryEndingLine.Ending("en", "The Three Little Pigs"));
    }

    [Fact]
    public void English_now_story_names_the_book()
    {
        Assert.Equal("Now, the story of The Ugly Duckling.", StoryEndingLine.NowStory("en", "The Ugly Duckling"));
    }

    [Fact]
    public void Every_supported_language_has_both_sentences_with_the_title()
    {
        foreach (string language in UiLanguage.Supported)
        {
            Assert.True(StoryEndingLine.Has(language), language);
            Assert.Contains("TITLE", StoryEndingLine.Ending(language, "TITLE"));
            Assert.Contains("TITLE", StoryEndingLine.NowStory(language, "TITLE"));
            Assert.DoesNotContain("{0}", StoryEndingLine.Ending(language, "TITLE"));
        }
    }

    [Fact]
    public void The_two_sentences_differ_in_every_language()
    {
        foreach (string language in UiLanguage.Supported)
        {
            Assert.NotEqual(StoryEndingLine.Ending(language, "T"), StoryEndingLine.NowStory(language, "T"));
        }
    }

    // Slice 782: the title is set off after a colon, so no preposition stands before a title that starts with an article.
    [Theory]
    [InlineData("de", "Der Nordwind", "Und das war die Geschichte: Der Nordwind.", "Jetzt die Geschichte: Der Nordwind.")]
    [InlineData("fr", "Le Vent du nord", "Et voilà l'histoire : Le Vent du nord.", "Maintenant, l'histoire : Le Vent du nord.")]
    [InlineData("it", "Il Vento del nord", "E questa era la storia: Il Vento del nord.", "Ora, la storia: Il Vento del nord.")]
    [InlineData("pt", "O Vento Norte", "E essa foi a história: O Vento Norte.", "Agora, a história: O Vento Norte.")]
    [InlineData("pl", "Wiatr północny", "I to była historia: Wiatr północny.", "Teraz historia: Wiatr północny.")]
    public void Five_languages_set_the_title_off_after_a_colon(string language, string title, string ending, string nowStory)
    {
        Assert.Equal(ending, StoryEndingLine.Ending(language, title));
        Assert.Equal(nowStory, StoryEndingLine.NowStory(language, title));
    }

    [Fact]
    public void An_unknown_language_reads_in_English()
    {
        Assert.Equal("And that was the story of X.", StoryEndingLine.Ending("xx", "X"));
    }
}
