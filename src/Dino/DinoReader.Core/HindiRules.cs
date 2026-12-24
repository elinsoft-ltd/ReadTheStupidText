namespace DinoReader.Core;

/// <summary>
/// Hindi (Slice 664): “ ” and ‘ ’ quotes, no capitals, sentences end with a danda (।). Who speaks is marked by a word after the name, not by the
/// word order (शेर ने कहा, शेर बोला), so names and tags are read by <see cref="HindiNames"/> (<see cref="LanguageRules.MarkedSubjects"/>); its words
/// are in <see cref="HindiWords"/>.
/// </summary>
internal static class HindiRules
{
    public static LanguageRules Create() => new(
        StraightQuote: '"',
        CurlyOpenQuote: '“',
        CurlyCloseQuote: '”',
        SpeechVerbs: HindiWords.Verbs.Where(v => !v.Value.Reaction).Select(v => v.Key).ToHashSet(StringComparer.OrdinalIgnoreCase),
        AdverbSuffix: "",
        MaleTitles: RuleSets.Set(HindiWords.MaleTitles),
        FemaleTitles: RuleSets.Set(HindiWords.FemaleTitles),
        TitleAbbreviations: new HashSet<string>(),
        MaleNames: RuleSets.Set(HindiWords.MaleNames),
        FemaleNames: RuleSets.Set(HindiWords.FemaleNames),
        // वह, यह and उसने are "he", "she" and "it" alike: a pronoun tells nothing about who speaks.
        MaleSubjectPronouns: new HashSet<string>(),
        FemaleSubjectPronouns: new HashSet<string>(),
        MalePronouns: new HashSet<string>(),
        FemalePronouns: new HashSet<string>(),
        NonNameWords: HindiWords.NotNames,
        IndefinitePronouns: HindiWords.Pronouns,
        SentenceTerminators: ".!?…।॥",
        DialogueGapChars: RuleSets.GapChars,
        ExtraOpenQuotes: "‘",
        ExtraCloseQuotes: "’",
        Script: ScriptStyle.CaselessSpaced,
        Flavours: FlavourWords.Hindi,
        MarkedSubjects: true);
}
