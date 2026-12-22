namespace DinoReader.Core;

/// <summary>
/// Korean (Slice 664): “ ” quotes, no capitals, spaces between words but particles stuck to them (토끼가, 곰은), so a name is read
/// without its particle (<see cref="LanguageRules.NameSuffix"/>). The tag follows the quote as <c>라고 토끼가 말했어요</c>.
/// </summary>
internal static class KoreanRules
{
    // The subject, topic and "too" particles a name carries. Not the object particle: an object is not a speaker.
    private const string Particles = "께서는|께서|은|는|이|가|도";

    public static LanguageRules Create() => new(
        StraightQuote: '"',
        CurlyOpenQuote: '“',
        CurlyCloseQuote: '”',
        SpeechVerbs: RuleSets.Set("말했어요, 말했습니다, 말했다, 말해요, 말했죠, 물었어요, 물었습니다, 물었다, 물어봤어요, 대답했어요, 대답했습니다, 대답했다, "
            + "외쳤어요, 외쳤습니다, 외쳤다, 소리쳤어요, 소리쳤다, 속삭였어요, 속삭였다, 웃었어요, 웃었다, 생각했어요, 생각했다, 불렀어요, 불렀다, "
            + "덧붙였어요, 설명했어요, 중얼거렸어요, 중얼거렸다, 투덜거렸어요, 투덜거렸다, 노래했어요, 부탁했어요, 약속했어요"),
        // 작게, 크게, 조용하게 말했어요.
        AdverbSuffix: "게",
        MaleTitles: RuleSets.Set("아빠, 아버지, 할아버지, 아저씨, 왕, 임금님, 왕자, 왕자님, 삼촌, 오빠, 형"),
        FemaleTitles: RuleSets.Set("엄마, 어머니, 할머니, 아주머니, 아줌마, 여왕, 여왕님, 공주, 공주님, 이모, 고모, 언니, 누나"),
        TitleAbbreviations: new HashSet<string>(),
        MaleNames: RuleSets.Set("민준, 서준, 도윤, 예준, 시우, 주원, 하준, 지호, 준서, 건우, 피터, 톰, 존, 잭, 프레디"),
        FemaleNames: RuleSets.Set("서연, 서윤, 지우, 하은, 하윤, 민서, 지유, 채원, 수아, 지아, 메리, 루시, 앨리스, 에마, 애나, 골디락스"),
        MaleSubjectPronouns: RuleSets.Set("그는, 그가, 그도"),
        FemaleSubjectPronouns: RuleSets.Set("그녀는, 그녀가, 그녀도"),
        MalePronouns: RuleSets.Set("그는, 그가, 그도, 그의, 그를, 그에게"),
        FemalePronouns: RuleSets.Set("그녀는, 그녀가, 그녀도, 그녀의, 그녀를, 그녀에게, 그녀"),
        NonNameWords: RuleSets.Set("그, 이, 저, 그리고, 그러자, 그러나, 그런데, 그래서, 하지만, 그때, 갑자기, 마침내, 다시, 또, 모두, 라고, 하고, 하며, 라며, 이라고, "
            + "웃으며, 울면서, 말하며, 정말, 아주, 안녕, 네, 아니, 뭐, 왜, 어디, 누가, 오늘, 내일, 어느, 날, "
            // Adverbs ending in a particle syllable (같이), as written and as read without it.
            + "같이, 같, 많이, 많, 깊이, 깊, 높이, 높, 가까이, 가까, 아직, 함께"),
        IndefinitePronouns: RuleSets.Set("모두, 아무도, 누구, 누군가, 둘, 다들, 모두들, 우리, 그들, 그들은, 그들이"),
        SentenceTerminators: ".!?…",
        DialogueGapChars: RuleSets.GapChars,
        ExtraOpenQuotes: "‘「『",
        ExtraCloseQuotes: "’」』",
        Script: ScriptStyle.CaselessSpaced,
        NameVerbGap: $@"(?:{Particles})?\s+",
        NameLead: @"(?:(?:라고|하고|하며|라며|이라고)\s+)?",
        Flavours: FlavourWords.Korean,
        NameSuffix: Particles);
}
