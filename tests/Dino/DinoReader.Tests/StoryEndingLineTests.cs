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

    [Fact]
    public void An_unknown_language_reads_in_English()
    {
        Assert.Equal("And that was the story of X.", StoryEndingLine.Ending("xx", "X"));
    }
}
