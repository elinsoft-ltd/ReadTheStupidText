using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>The rule behind the colours of the open book's words (Slice 444 B8).</summary>
public class SentenceMarksTests
{
    [Theory]
    [InlineData(4, -1, -1, SentenceMark.None)]
    [InlineData(4, 5, 7, SentenceMark.Read)]
    [InlineData(5, 5, 7, SentenceMark.Current)]
    [InlineData(6, 5, 7, SentenceMark.Current)]
    [InlineData(7, 5, 7, SentenceMark.Current)]
    [InlineData(8, 5, 7, SentenceMark.Coming)]
    [InlineData(5, 5, -1, SentenceMark.Current)]
    [InlineData(6, 5, -1, SentenceMark.Coming)]
    public void A_sentence_is_marked_by_its_place_against_the_ones_being_read(int sentence, int marked, int lastMarked, SentenceMark expected)
    {
        Assert.Equal(expected, SentenceMarks.Of(sentence, marked, lastMarked));
    }

    [Fact]
    public void Every_sentence_of_a_recording_is_marked_when_the_child_taps_one_in_its_middle()
    {
        (int marked, int lastMarked) = SentenceMarks.BeingRead(5, (3, 6));

        Assert.All(Enumerable.Range(3, 4), sentence => Assert.Equal(SentenceMark.Current, SentenceMarks.Of(sentence, marked, lastMarked)));
        Assert.Equal(SentenceMark.Read, SentenceMarks.Of(2, marked, lastMarked));
        Assert.Equal(SentenceMark.Coming, SentenceMarks.Of(7, marked, lastMarked));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(-1)]
    public void Without_a_recording_only_the_sentence_itself_is_marked(int current)
    {
        Assert.Equal((current, current), SentenceMarks.BeingRead(current, null));
    }

    [Theory]
    [InlineData(4, 5, 7, 5)]
    [InlineData(5, 3, 7, 5)] // the recording began on the page before
    [InlineData(5, 5, -1, 5)]
    [InlineData(8, 3, 7, null)] // the recording ended before this page
    [InlineData(4, -1, -1, null)]
    public void The_page_scrolls_to_its_first_marked_sentence(int pageFirst, int marked, int lastMarked, int? expected)
    {
        Assert.Equal(expected, SentenceMarks.FirstMarkedFrom(pageFirst, marked, lastMarked));
    }
}
