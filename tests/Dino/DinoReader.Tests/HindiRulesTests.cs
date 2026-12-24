using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader.Tests;

/// <summary>Slice 664 part G: who speaks in an untagged Hindi story, and that a Hindi word is never cut inside a syllable. No name is better than a wrong one.</summary>
public class HindiRulesTests
{
    private static readonly LanguageRules Hindi = LanguageRules.For("hi");

    private static AttributionResult Read(string text) =>
        new SpeakerAttributor(Hindi).Attribute(text, new StorySegmenter(Hindi).Split(text));

    private static List<string> Speakers(string text) => Read(text).Characters.Select(c => c.Name).ToList();

    private static string? SpeakerOf(string text, string line)
    {
        AttributionResult result = Read(text);
        string? id = result.Segments.Single(s => s.Text.Contains(line)).CharacterId;
        return result.Characters.SingleOrDefault(c => c.Id == id)?.Name;
    }

    [Theory]
    [InlineData("“नमस्ते!” शेर बोला।", "शेर")]
    [InlineData("“नमस्ते!” लोमड़ी बोली।", "लोमड़ी")]
    [InlineData("“नमस्ते,” खरगोश ने कहा।", "खरगोश")]
    [InlineData("“तुम कहाँ जा रहे हो?” गधे ने पूछा।", "गधा")]
    [InlineData("शेर ने कहा, “नमस्ते!”", "शेर")]
    [InlineData("शेर ने कहा: “नमस्ते!”", "शेर")]
    [InlineData("शेर ने कहा कि “नमस्ते!”", "शेर")]
    [InlineData("यह सुनकर शेर बोला, “नमस्ते!”", "शेर")]
    [InlineData("शेर भी बोला, “नमस्ते!”", "शेर")]
    [InlineData("शेर ज़ोर से चिल्लाया, “नमस्ते!”", "शेर")]
    [InlineData("“नमस्ते!” चूहे ने जवाब दिया।", "चूहा")]
    [InlineData("“नमस्ते!” बोला शेर।", "शेर")]
    public void The_speaker_is_named_in_its_own_form(string text, string name)
    {
        Assert.Equal([name], Speakers(text));
    }

    [Theory]
    [InlineData("शेर खरगोश से बोला, “नमस्ते!”", "शेर")]
    [InlineData("शेर ने खरगोश से कहा, “नमस्ते!”", "शेर")]
    [InlineData("खरगोश से शेर ने कहा, “नमस्ते!”", "शेर")]
    [InlineData("शेर ने खरगोश को देखकर कहा, “नमस्ते!”", "शेर")]
    [InlineData("“नमस्ते!” शेर ने खरगोश से कहा।", "शेर")]
    [InlineData("“नमस्ते!” लोमड़ी खरगोश से बोली।", "लोमड़ी")]
    public void The_listener_is_never_the_speaker(string text, string name)
    {
        Assert.Equal([name], Speakers(text));
    }

    [Theory]
    [InlineData("“नमस्ते!” वह बोला।")]
    [InlineData("“नमस्ते!” उसने कहा।")]
    [InlineData("“नमस्ते!” धीरे से बोला।")]
    [InlineData("“नमस्ते!” खरगोश से कहा।")]
    [InlineData("“नमस्ते!” खरगोश को बताया।")]
    [InlineData("“नमस्ते!” सब बोले।")]
    [InlineData("“नमस्ते!” दोनों ने कहा।")]
    [InlineData("“नमस्ते!” तीनों सूअर बोले।")]
    [InlineData("“नमस्ते!” बच्चों ने कहा।")]
    [InlineData("“नमस्ते!” शेर और चूहा बोले।")]
    [InlineData("“नमस्ते!” शेर बोले।")]
    [InlineData("शेर नहीं बोला। “नमस्ते!”")]
    [InlineData("“नमस्ते!” मुस्कुराकर बोला।")]
    [InlineData("“नमस्ते!” झटपट बोला।")]
    [InlineData("“नमस्ते!” खिलखिलाते बोली।")]
    [InlineData("“नमस्ते!” यह कहा गया।")]
    [InlineData("तभी सीगल को दादी सीगल दिखीं, और वह बोली, “नमस्ते!”")]
    public void A_pronoun_a_group_an_adverb_or_a_listener_makes_no_character(string text)
    {
        Assert.Empty(Speakers(text));
    }

    [Theory]
    [InlineData("“नमस्ते!” फटाफट बोला।")]
    [InlineData("“नमस्ते!” टिंकू बोला।")]
    public void One_bare_tag_with_an_unknown_word_makes_no_character(string text)
    {
        Assert.Empty(Speakers(text));
    }

    [Theory]
    [InlineData("“नमस्ते!” टिंकू बोला।\n\n“चलो!” टिंकू बोला।", "टिंकू")]
    [InlineData("माँ ने टिंकू को बुलाया।\n\n“आया!” टिंकू बोला।", "टिंकू")]
    [InlineData("“आया!” टिंकू ने कहा।", "टिंकू")]
    public void An_unknown_name_the_story_vouches_for_speaks(string text, string name)
    {
        Assert.Contains(name, Speakers(text));
    }

    [Theory]
    [InlineData("“आओ!” दादी सीगल बोलीं।", "दादी सीगल")]
    [InlineData("“आओ!” अली बाबा बोला।", "अली बाबा")]
    [InlineData("“आओ!” बाबा मुस्तफ़ा बोले।\n\nबाबा मुस्तफ़ा ने सुई उठाई।", "बाबा मुस्तफ़ा")]
    [InlineData("“आओ!” राजा बोले।", "राजा")]
    [InlineData("“आओ!” माँ ने कहा, और हँस पड़ीं।", "माँ")]
    [InlineData("“आओ!” दादीजी बोलीं।", "दादी")]
    public void A_whole_name_is_read(string text, string name)
    {
        Assert.Equal([name], Speakers(text));
    }

    [Fact]
    public void One_character_in_both_its_forms_is_one_character()
    {
        Assert.Equal(["गधा"], Speakers("“नमस्ते!” गधा बोला।\n\n“चलो!” गधे ने कहा।\n\n“आओ!” छोटे गधे ने कहा।"));
    }

    [Fact]
    public void Two_spellings_of_one_name_are_one_character()
    {
        Assert.Single(Speakers("“नमस्ते!” ज़ेबरा बोला।\n\n“चलो!” जेबरा बोला।\n\n“आओ!” ज़ेबरे ने कहा।"));
        Assert.Single(Speakers("“नमस्ते!” माँ बोली।\n\n“चलो!” मां बोली।"));
    }

    [Fact]
    public void Size_tells_two_of_a_kind_apart()
    {
        const string text = "“मुझे मत खाओ!” छोटा बकरा बोला।\n\n“मैं आया!” बड़ा बकरा बोला।\n\n“कौन है?” ट्रोल ने पूछा।";

        Assert.Equal(["छोटा बकरा", "बड़ा बकरा", "ट्रोल"], Speakers(text));
    }

    [Fact]
    public void A_listener_in_one_line_and_a_speaker_in_the_next_keep_their_own_lines()
    {
        const string text = "शेर ने चूहे से कहा, “छोटे दोस्त!”\n\nचूहे ने शेर से कहा, “बड़े दोस्त!”";

        Assert.Equal("शेर", SpeakerOf(text, "छोटे दोस्त"));
        Assert.Equal("चूहा", SpeakerOf(text, "बड़े दोस्त"));
    }

    [Fact]
    public void The_subject_of_the_clause_before_speaks()
    {
        Assert.Equal(["शेर"], Speakers("शेर गुफ़ा से निकला और बोला, “कौन है?”"));
        Assert.Equal(["बहराम"], Speakers("बहराम ने हाथ बाँध लिए और कहा: “जी हाँ!”"));
    }

    [Fact]
    public void A_reaction_names_the_speaker_only_before_a_quote()
    {
        Assert.Equal(["शेर"], Speakers("शेर हँसा, “हा हा!”"));
        Assert.Empty(Speakers("“हा हा!” शेर हँसा।"));
    }

    [Theory]
    [InlineData("“चलो।” शेर बोला।")]
    [InlineData("“चलो॥” शेर बोला॥")]
    [InlineData("‘चलो।’ शेर बोला।")]
    [InlineData("\"चलो।\" शेर बोला।")]
    public void A_danda_ends_a_sentence_inside_and_after_the_quote(string text)
    {
        Assert.Equal(["शेर"], Speakers(text));
        Assert.Contains("चलो", Read(text).Segments[0].Text);
    }

    [Theory]
    [InlineData("दादी सीगल", "दादी सीगल आईं।", Gender.Female)]
    [InlineData("लोमड़ी", "लोमड़ी आई।", Gender.Female)]
    [InlineData("राजा", "राजा आए।", Gender.Male)]
    [InlineData("शेर", "“नमस्ते!” शेर बोला।", Gender.Male)]
    [InlineData("टिंकू", "“नमस्ते!” टिंकू बोली।\n\n“चलो!” टिंकू बोली।", Gender.Female)]
    [InlineData("टिंकू", "“नमस्ते!” टिंकू ने कहा।", Gender.Unknown)]
    public void The_gender_comes_from_the_title_or_the_verb(string name, string story, Gender gender)
    {
        Assert.Equal(gender, new GenderGuesser(Hindi).Guess(name, story));
    }

    [Theory]
    [InlineData("क्षमा", 1)]
    [InlineData("त्रिशूल और श्री गणेश", 4)]
    [InlineData("ज़ोर से, बड़ी मछली।", 4)]
    [InlineData("क\u094D\u200Dष है", 2)]
    [InlineData("सच॥ झूठ।", 2)]
    public void A_word_with_vowel_signs_and_conjuncts_counts_once(string text, int words)
    {
        Assert.Equal(words, WordCounter.Count(text));
    }

    [Theory]
    [InlineData("क्ष")]
    [InlineData("त्र")]
    [InlineData("श्री")]
    [InlineData("ज़ि")]
    [InlineData("हिं")]
    [InlineData("क्\u200Dष")]
    public void A_cut_never_falls_inside_a_syllable(string syllable)
    {
        string text = "घर" + syllable + "मन";
        for (int cut = 3; cut < 2 + syllable.Length; cut++)
        {
            Assert.Equal(2, Devanagari.SafeCut(text, cut));
        }

        Assert.Equal(2, Devanagari.SafeCut(text, 2));
        Assert.Equal(2 + syllable.Length, Devanagari.SafeCut(text, 2 + syllable.Length));
    }

    [Fact]
    public void A_cut_in_latin_text_stays_and_a_cut_in_one_long_syllable_still_moves_on()
    {
        Assert.Equal(3, Devanagari.SafeCut("lion", 3));
        Assert.Equal(2, Devanagari.SafeCut("क्ष", 2));
    }

    [Theory]
    [InlineData("शेर", true)]
    [InlineData("Dino और मैं", true)]
    [InlineData("।", true)]
    [InlineData("hello", false)]
    [InlineData("안녕", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Devanagari_is_recognised(string? text, bool expected)
    {
        Assert.Equal(expected, Devanagari.Contains(text));
    }

    [Theory]
    [InlineData("कछुआ और खरगोश", "और यह थी कहानी: कछुआ और खरगोश।", "अब सुनिए कहानी: कछुआ और खरगोश।")]
    [InlineData("बस, इतना काफ़ी है!", "और यह थी कहानी: बस, इतना काफ़ी है!", "अब सुनिए कहानी: बस, इतना काफ़ी है!")]
    public void The_title_is_said_as_it_is_and_ends_the_sentence_once(string title, string ending, string nowStory)
    {
        Assert.Equal(ending, StoryEndingLine.Ending("hi", title));
        Assert.Equal(nowStory, StoryEndingLine.NowStory("hi", title));
    }

    [Fact]
    public void Hindi_is_an_app_language_with_the_hi_code()
    {
        Assert.Equal("hi", AppLanguages.Code(AppLanguage.Hindi));
        Assert.Equal("hi", UiLanguage.Resolve("hi-IN"));
        Assert.Equal("हिन्दी", LanguageNames.NativeName("hi"));
    }
}
