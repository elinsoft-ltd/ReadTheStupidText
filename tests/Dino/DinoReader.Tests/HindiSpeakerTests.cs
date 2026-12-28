using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 664 part G: a ने phrase belongs to the verb that takes it, never to a later बोला or चिल्लाया; a sound word is one word in either nasal spelling.</summary>
public class HindiSpeakerTests
{
    private static readonly LanguageRules Hindi = LanguageRules.For("hi");

    private static List<string> Speakers(string text) =>
        new SpeakerAttributor(Hindi).Attribute(text, new StorySegmenter(Hindi).Split(text)).Characters.Select(c => c.Name).ToList();

    private static string? QuoteSpeaker(string text)
    {
        AttributionResult result = new SpeakerAttributor(Hindi).Attribute(text, new StorySegmenter(Hindi).Split(text));
        string? id = result.Segments.Single(s => s.Text.Contains("अरे")).CharacterId;
        return result.Characters.SingleOrDefault(c => c.Id == id)?.Name;
    }

    [Theory]
    [InlineData("शेर ने पंजा उठाया तो चूहा चिल्लाया।", "चूहा")]
    [InlineData("शेर ने पंजा उठाया तो लोमड़ी बोली।", "लोमड़ी")]
    [InlineData("शेर ने पंजा उठाया फिर चूहा ज़ोर से चिल्लाया।", "चूहा")]
    [InlineData("शेर ने चूहा पकड़ा तो लोमड़ी शेर से बोली।", "लोमड़ी")]
    [InlineData("शेर आया तो चूहा बोला।", "चूहा")]
    [InlineData("जब शेर ने पंजा उठाया तो चूहा बोल उठा।", "चूहा")]
    public void A_later_verb_without_ने_has_its_own_speaker(string sentence, string name)
    {
        Assert.Equal(name, QuoteSpeaker($"“अरे!” {sentence}"));
        Assert.Equal(name, QuoteSpeaker($"{sentence.TrimEnd('।')}, “अरे!”"));
    }

    [Theory]
    [InlineData("शेर ने पंजा उठाया तो चिल्लाया।")]
    [InlineData("शेर ने चूहा पकड़ा तो चिल्लाया।")]
    [InlineData("शेर ने चूहा देखा तो डरकर चिल्लाया।")]
    [InlineData("शेर ने पंजा उठाया तो वह चिल्लाया।")]
    [InlineData("शेर ने पंजा उठाया तो उसने कहा।")]
    [InlineData("शेर ने पंजा उठाया तो टिंकू चिल्लाया।")]
    [InlineData("शेर ने पंजा उठाया तो लोमड़ी बोला।")]
    public void The_ने_of_an_earlier_action_names_no_speaker_when_the_later_one_is_not_clear(string sentence)
    {
        Assert.Null(QuoteSpeaker($"“अरे!” {sentence}"));
        Assert.Null(QuoteSpeaker($"{sentence.TrimEnd('।')}, “अरे!”"));
    }

    [Theory]
    [InlineData("शेर ने पंजा उठाया, चूहा चिल्लाया, “अरे!”", "चूहा")]
    [InlineData("शेर ने पंजा उठाया लेकिन चूहा चिल्लाया, “अरे!”", "चूहा")]
    [InlineData("शेर ने सिर उठाया और बोला, “अरे!”", "शेर")]
    [InlineData("शेर ने सिर उठाया लेकिन बोला, “अरे!”", "शेर")]
    [InlineData("शेर ने चूहा पकड़ा और बोला, “अरे!”", "शेर")]
    [InlineData("शेर ने तो कहा, “अरे!”", "शेर")]
    [InlineData("शेर ने चूहा देखा तो कहा, “अरे!”", "शेर")]
    [InlineData("शेर आया तो चूहे ने कहा, “अरे!”", "चूहा")]
    [InlineData("शेर तो बोला, “अरे!”", "शेर")]
    [InlineData("शेर ने पंजा उठाया तो चूहा डर गया और बोला, “अरे!”", "चूहा")]
    [InlineData("“अरे!” शेर ने पंजा उठाया तो चूहा डर गया और बोला।", "चूहा")]
    public void The_subject_carries_on_to_the_verb_of_the_next_clause(string text, string name)
    {
        Assert.Equal(name, QuoteSpeaker(text));
    }

    [Theory]
    [InlineData("शेर आया तो टिंकू बोला।")]
    [InlineData("शेर आया तो टिंकू तो बोला।")]
    [InlineData("जब शेर आया तो टिंकू बोला।")]
    [InlineData("शेर आया फिर टिंकू बोला।")]
    [InlineData("शेर आया, टिंकू बोला।")]
    [InlineData("शेर आया लेकिन टिंकू बोला।")]
    [InlineData("शेर आया और टिंकू बोला।")]
    [InlineData("शेर ने चूहे को देखा तो टिंकू चिल्लाया।")]
    // Slice 750 T1: how the new name is said does not make the lion the speaker.
    [InlineData("शेर आया और टिंकू हँसकर बोला।")]
    [InlineData("शेर आया और टिंकू तो बोला।")]
    [InlineData("शेर आया और टिंकू फिर से बोला।")]
    [InlineData("शेर आया और काँव-काँव करता कौआ बोला।")]
    public void A_new_name_in_a_later_part_is_never_the_earlier_subject(string sentence)
    {
        Assert.Null(QuoteSpeaker($"“अरे!” {sentence}"));
        Assert.Null(QuoteSpeaker($"{sentence.TrimEnd('।')}, “अरे!”"));
    }

    [Theory]
    [InlineData("शेर आया फिर चूहा बोला।", "चूहा")]
    [InlineData("शेर आया तो चूहा डर गया और बोला।", "चूहा")]
    [InlineData("शेर ने पंजा उठाया फिर चूहा डर गया और बोला।", "चूहा")]
    [InlineData("शेर आया तो बोला।", "शेर")]
    [InlineData("शेर आया फिर ज़ोर से बोला।", "शेर")]
    [InlineData("शेर ने सिर उठाया फिर पूँछ हिलाई और बोला।", "शेर")]
    [InlineData("शेर आया, गहरी आवाज़ में बोला।", "शेर")]
    [InlineData("शेर आया, नन्ही-सी आवाज़ में बोला।", "शेर")]
    [InlineData("शेर आया और काँपता हुआ बोला।", "शेर")]
    [InlineData("शेर आया और गरजता हुआ बोला।", "शेर")]
    [InlineData("लोमड़ी आई और इठलाती हुई बोली।", "लोमड़ी")]
    [InlineData("शेर रुका और हँसता हुआ बोला।", "शेर")]
    [InlineData("चूहा दौड़ा आया और हाँफता हुआ बोला।", "चूहा")]
    [InlineData("शेर जब उठा तो बोला।", "शेर")]
    [InlineData("शेर जब लौटा तो बोला।", "शेर")]
    [InlineData("शेर तो काँप गया और बोला।", "शेर")]
    [InlineData("शेर फिर दहाड़ने लगा और बोला।", "शेर")]
    [InlineData("शेर तो हक्का-बक्का होकर बोला।", "शेर")]
    [InlineData("शेर ने सिर उठाया फिर दहाड़ लगाई और बोला।", "शेर")]
    [InlineData("शेर ने चूहे को देखा तो हँसकर बोला।", "शेर")]
    [InlineData("शेर आया और दहाड़ा फिर बोला।", "शेर")]
    [InlineData("शेर ने जब चूहे को देखा तब बोला।", "शेर")]
    [InlineData("शेर ने पंजा उठाया तो डर गया और बोला।", "शेर")]
    // Ordinary narration.
    [InlineData("कछुआ धीरे-धीरे चला और बोला।", "कछुआ")]
    [InlineData("बंदर पेड़ से कूदा और हँसकर बोला।", "बंदर")]
    [InlineData("हाथी नदी पर पहुँचा तो खुश होकर बोला।", "हाथी")]
    [InlineData("लोमड़ी ने अंगूर देखे, फिर मुँह बनाकर बोली।", "लोमड़ी")]
    [InlineData("चूहा बिल से निकला और काँपते हुए बोला।", "चूहा")]
    [InlineData("शेर ने आँखें खोलीं और दहाड़कर कहा।", "शेर")]
    [InlineData("बिल्ली दबे पाँव आई, फिर मीठी आवाज़ में बोली।", "बिल्ली")]
    [InlineData("गधा थोड़ी देर सोचता रहा, फिर बोला।", "गधा")]
    [InlineData("खरगोश उछलता हुआ आया और बोला।", "खरगोश")]
    [InlineData("मुर्गी ने चूज़े को बुलाया तो प्यार से बोली।", "मुर्गी")]
    // Slice 750 T1: what is done to a thing, how it is done and a past verb in ई are no new name.
    [InlineData("शेर आया और दुम हिलाकर बोला।", "शेर")]
    [InlineData("शेर आया तो पंजा उठाकर बोला।", "शेर")]
    [InlineData("शेर ने चूहे को देखा तो दुम हिलाकर बोला।", "शेर")]
    [InlineData("शेर आया तो खूब हँसकर बोला।", "शेर")]
    [InlineData("शेर आया तो बेहद घबराकर बोला।", "शेर")]
    [InlineData("शेर आया और मंद-मंद मुस्कुराकर बोला।", "शेर")]
    [InlineData("शेर आया और बातें करता वहीं बोला।", "शेर")]
    [InlineData("लोमड़ी आई और शरमाई फिर बोली।", "लोमड़ी")]
    [InlineData("सीता खुशी-खुशी बोली।", "सीता")]
    public void A_later_part_keeps_the_earlier_subject_only_without_its_own(string sentence, string name)
    {
        Assert.Equal(name, QuoteSpeaker($"“अरे!” {sentence}"));
        Assert.Equal(name, QuoteSpeaker($"{sentence.TrimEnd('।')}, “अरे!”"));
    }

    [Theory]
    [InlineData("शंकर ने हाथ हिलाया। “अरे!” नटखट शंकर बोला।")]
    [InlineData("शंकर ने हाथ हिलाया। नटखट शंकर बोला, “अरे!”")]
    public void A_known_name_ending_in_कर_is_never_trimmed(string text)
    {
        Assert.Equal("शंकर", QuoteSpeaker(text));
    }

    [Theory]
    [InlineData("शेर ने पंजा उठाया तो वह डर गया और बोला, “अरे!”")]
    public void A_pronoun_in_a_later_part_names_nobody(string text)
    {
        Assert.Empty(Speakers(text));
    }

    [Fact]
    public void A_name_the_story_vouches_for_speaks_in_a_later_part()
    {
        Assert.Equal("टिंकू", QuoteSpeaker("टिंकू ने हाथ हिलाया। शेर आया तो टिंकू बोला, “अरे!”"));
    }

    [Theory]
    [InlineData("बां बां!", AnimalKind.Sheep)]
    [InlineData("मूं, मूं!", AnimalKind.Cow)]
    [InlineData("चूं चूं!", AnimalKind.Mouse)]
    [InlineData("कुकड़ूं कूं!", AnimalKind.Rooster)]
    [InlineData("कुकडूँ कूँ!", AnimalKind.Rooster)]
    [InlineData("बाँ बाँ!", AnimalKind.Sheep)]
    public void A_Hindi_sound_is_already_said_in_either_spelling(string line, AnimalKind kind)
    {
        Assert.True(AnimalSounds.SaysIt(line, kind, "hi"));
    }

    [Fact]
    public void Another_word_is_not_the_sound()
    {
        Assert.False(AnimalSounds.SaysIt("मुझे बहुत डर लगता है।", AnimalKind.Sheep, "hi"));
    }
}
