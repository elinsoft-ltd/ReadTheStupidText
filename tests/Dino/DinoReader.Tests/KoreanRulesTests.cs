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
    [InlineData("“안녕.”라고 토끼가 큰 소리로 말했어요.")]
    [InlineData("“안녕.”라고 웃으면서 말했어요.")]
    [InlineData("“안녕.” 이렇게 말했어요.")]
    [InlineData("“안녕.” 같이 말했어요.")]
    [InlineData("“안녕.”라고 토끼에게 말했어요.")]
    [InlineData("“안녕.” 할머니한테 말했어요.")]
    [InlineData("“안녕.” 토끼 할머니께 말했어요.")]
    public void An_adverbial_or_a_listener_is_not_a_speaker(string text)
    {
        Assert.Empty(Speakers(text));
    }

    [Theory]
    [InlineData("“안녕.”라고 토끼 할머니가 말했어요.", "토끼 할머니")]
    [InlineData("“안녕.” 곰 아저씨는 말했어요.", "곰 아저씨")]
    [InlineData("“안녕.”라고 아기 곰이 말했어요.", "아기 곰")]
    [InlineData("“야옹.” 고양이 말했어요.", "고양이")]
    [InlineData("“안녕.” 거북이 아저씨가 말했어요.", "거북이 아저씨")]
    [InlineData("“안녕.” 호랑이 말했어요.", "호랑이")]
    [InlineData("“안녕.” 포도가 말했어요.", "포도")]
    [InlineData("“안녕.” 원숭이가 말했어요.", "원숭이")]
    [InlineData("“안녕.” 민준이가 말했어요.", "민준")]
    [InlineData("“안녕.” 서윤이는 말했어요.", "서윤")]
    public void A_whole_name_is_read(string text, string name)
    {
        Assert.Equal([name], Speakers(text));
    }

    [Theory]
    [InlineData("“안녕.” 민준이가 말했어요.\n“응.” 민준은 대답했어요.", "민준")]
    [InlineData("“안녕.” 지훈이가 말했어요.\n“응.” 지훈은 대답했어요.", "지훈")]
    public void One_child_is_one_character(string text, string name)
    {
        Assert.Equal([name], Speakers(text));
    }

    [Fact]
    public void An_animal_and_its_parent_are_two_characters()
    {
        Assert.Equal(["토끼", "토끼 엄마"], Speakers("“안녕.” 토끼가 말했어요.\n\n“응.” 토끼 엄마가 말했어요."));
    }

    [Theory]
    [InlineData("“어쩌지?” 속으로는 생각했어요.")]
    [InlineData("“좋아.” 이번에는 말했어요.")]
    public void A_word_without_a_subject_particle_is_no_new_character(string text)
    {
        Assert.Empty(Speakers(text));
    }

    [Theory]
    [InlineData("“어쩌지?” 곰곰이 생각했어요.")]
    [InlineData("“안녕.” 빙긋이 웃었어요.")]
    [InlineData("“안녕.” 방긋이 웃었어요.")]
    [InlineData("“안녕.” 나직이 말했어요.")]
    [InlineData("“안녕.” 똑같이 말했어요.")]
    [InlineData("“안녕.” 나직이 말했어요.\n\n“응.” 나직이 대답했어요.\n\n“그래.” 나직이 속삭였어요.")]
    public void An_adverb_ending_in_i_is_no_character(string text)
    {
        Assert.Empty(Speakers(text));
    }

    [Theory]
    [InlineData("농부")]
    [InlineData("마녀")]
    public void An_unknown_name_shown_with_both_particle_groups_speaks(string name)
    {
        Assert.Equal([name], Speakers($"{name}가 밭에 갔어요.\n\n“누구냐?” {name}는 말했어요."));
    }

    [Fact]
    public void An_unknown_name_shown_with_one_particle_group_has_no_voice()
    {
        Assert.Empty(Speakers("“누구냐?” 농부는 말했어요."));
    }

    [Theory]
    [InlineData("“안녕.” 힘없이 말했어요.\n\n힘없는 토끼가 누워 있었어요.")]
    [InlineData("“안녕.” 똑같이 말했어요.\n\n똑같은 모자였어요.")]
    [InlineData("“다 씻었어.” 깨끗이 말했어요.\n\n“깨끗이도 씻었네!”")]
    [InlineData("“안녕.” 나직이 말했어요.\n\n나직이는 말고 크게 해.")]
    public void An_adverb_whose_other_form_is_in_the_story_is_no_character(string text)
    {
        Assert.Empty(Speakers(text));
    }

    // Slice 719: these words show both particle groups in a story as well, and are no name.
    [Theory]
    [InlineData("“안 자.” 아직도 말했어요.\n\n“다 했어?” “아직이?”")]
    [InlineData("“갈래.” 굳이 말했어요.\n\n굳은 빵이 있었어요.")]
    [InlineData("“정말이야.” 곧이 말했어요.\n\n곧은 길이 있었어요.")]
    public void Not_yet_and_the_adverbs_of_hard_and_straight_are_no_character(string text)
    {
        Assert.Empty(Speakers(text));
    }

    [Fact]
    public void An_unknown_name_with_a_bare_i_subject_and_a_plain_topic_speaks()
    {
        Assert.Equal(["춘향"], Speakers("“안녕.” 춘향이 말했어요.\n“응.” 춘향은 대답했어요."));
    }

    [Theory]
    [InlineData("토끼 할머니에게도 말했어요, “잘 잤어요?”")]
    [InlineData("토끼 할머니한테는 말했어요, “잘 잤어요?”")]
    [InlineData("토끼 할머니께만 말했어요, “잘 잤어요?”")]
    [InlineData("할머니에게는 말했어요, “잘 잤어요?”")]
    [InlineData("“잘 잤어요?” 토끼에게도 말했어요.")]
    public void A_listener_followed_by_a_particle_is_not_voiced_by_the_animal(string line)
    {
        LanguageRules rules = LanguageRules.For("ko");
        var text = $"“안녕.” 토끼가 말했어요.\n\n아침이 왔어요.\n\n{line}";

        var result = new SpeakerAttributor(rules).Attribute(text, new StorySegmenter(rules).Split(text));

        Assert.Null(result.Segments.Single(s => s.Text.Contains("잘 잤어요")).CharacterId);
        Assert.Equal(["토끼"], result.Characters.Select(c => c.Name));
    }

    [Theory]
    [InlineData("“안녕.” 하은 말했어요.", "하은")]
    [InlineData("“안녕.” 할아버지 농부가 말했어요.", "할아버지 농부")]
    public void A_table_name_and_a_leading_title_are_kept(string text, string name)
    {
        Assert.Equal([name], Speakers(text));
    }

    [Fact]
    public void A_listener_with_a_title_does_not_give_the_line_to_the_animal()
    {
        LanguageRules rules = LanguageRules.For("ko");
        const string text = "“안녕.” 토끼가 말했어요.\n\n아침이 왔어요.\n\n토끼 할머니께 말했어요, “잘 잤어요?”";

        var result = new SpeakerAttributor(rules).Attribute(text, new StorySegmenter(rules).Split(text));

        Assert.Null(result.Segments.Single(s => s.Text.Contains("잘 잤어요")).CharacterId);
    }

    [Theory]
    [InlineData("토끼 할머니", Gender.Female)]
    [InlineData("서윤", Gender.Female)]
    [InlineData("곰 아저씨", Gender.Male)]
    public void A_title_after_the_name_gives_the_gender(string name, Gender gender)
    {
        Assert.Equal(gender, new GenderGuesser(LanguageRules.For("ko")).Guess(name, name + "가 왔어요."));
    }

    [Theory]
    [InlineData("토끼 민준이가 웃었어요.")]
    [InlineData("민준이라는 토끼가 살았어요.")]
    [InlineData("민준, 토끼였어요.")]
    public void The_animal_is_guessed_past_particles_and_copulas(string text)
    {
        var found = AnimalGuess.Guess([new Character("m", "민준", Gender.Male, 10)], text, "ko");

        Assert.Equal(AnimalKind.Rabbit, found["m"]);
    }

    [Fact]
    public void A_Korean_group_is_guessed_from_the_plural()
    {
        Character[] characters = [new("m", "민준", Gender.Male, 10), new("s", "서윤", Gender.Female, 10)];

        var found = AnimalGuess.Guess(characters, "토끼들, 민준과 서윤이가 웃었어요.", "ko");

        Assert.All(characters, c => Assert.Equal(AnimalKind.Rabbit, found[c.Id]));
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
