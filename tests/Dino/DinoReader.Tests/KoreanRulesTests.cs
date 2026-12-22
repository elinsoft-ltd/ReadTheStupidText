using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader.Tests;

public class KoreanRulesTests
{
    private static IReadOnlyList<string> Speakers(string text)
    {
        LanguageRules rules = LanguageRules.For("ko");
        return new SpeakerAttributor(rules).Attribute(text, new StorySegmenter(rules).Split(text))
            .Characters.Select(c => c.Name).ToList();
    }

    [Theory]
    [InlineData("“안녕.”라고 토끼가 말했어요.", "토끼")]
    [InlineData("“안녕.” 곰은 말했어요.", "곰")]
    [InlineData("“안녕.”라고 여우도 속삭였어요.", "여우")]
    public void The_speaker_is_named_without_its_particle(string text, string name)
    {
        Assert.Equal([name], Speakers(text));
    }

    [Fact]
    public void A_name_ending_in_a_particle_letter_keeps_it_before_the_particle()
    {
        Assert.Equal(["고양이"], Speakers("“야옹.”라고 고양이가 말했어요."));
    }

    [Theory]
    [InlineData("안녕", true)]
    [InlineData("abc 토끼", true)]
    [InlineData("hello", false)]
    [InlineData("こんにちは", false)]
    [InlineData("中文", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Hangul_is_recognised(string? text, bool expected)
    {
        Assert.Equal(expected, Hangul.Contains(text));
    }

    [Fact]
    public void Korean_has_link_cue_conjunction_and_preposition_words()
    {
        Assert.Contains("라는", AnimalGuessWords.Links("ko"));
        Assert.Contains("이름은", AnimalGuessWords.Cues("ko"));
        Assert.Contains("그리고", AnimalGuessWords.Conjunctions("ko"));
        Assert.Contains("옆에", AnimalGuessWords.Prepositions("ko"));
    }

    [Fact]
    public void Korean_is_an_app_language_with_the_ko_code()
    {
        Assert.Equal("ko", AppLanguages.Code(AppLanguage.Korean));
        Assert.Equal("ko", UiLanguage.Resolve("ko"));
    }
}
