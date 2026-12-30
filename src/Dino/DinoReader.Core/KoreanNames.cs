using System.Text.RegularExpressions;

namespace DinoReader.Core;

/// <summary>
/// Slice 664: how Korean names are read. Particles stick to a word and there are no capitals, so this tells a name from an
/// adverbial or a listener, keeps the words that end in a particle syllable whole (고양이), keeps a title with the animal before it
/// (토끼 할머니) and drops the colloquial 이 after a consonant (민준이가 is 민준). Used by rules with a <see cref="LanguageRules.NameSuffix"/>.
/// </summary>
internal static class KoreanNames
{
    private const string NicknameSuffix = "이";
    // Not the topic (은, 는) or "too" (도) particle: an adverbial carries those as well (속으로는).
    private const string SubjectParticles = "께서는|께서|이|가";
    // The two particle groups an unknown word must show to be a name. One word+이 form can be read both ways (깨끗이 as
    // 깨끗+이, 깨끗이도 as 깨끗+nickname 이+도), so next to a nickname topic the subject must be one of the strong forms.
    private const string SubjectGroup = "께서|이|가";
    private const string StrongSubjects = "께서|이가";
    private const string OtherGroup = "께서는|은|는|도|에게(?:" + ListenerTails + ")?";
    // Adverbs of these adjectives (힘없이, 똑같이, 굳이, 곧이) take 은 as well (힘없는, 똑같은, 굳은, 곧은), so both groups prove nothing.
    private static readonly string[] AdjectiveStemEndings = ["없", "같", "굳", "곧"];
    // What may follow a listener ending (할머니에게도, 토끼한테는).
    private const string ListenerTails = "는|도|만";
    private const char FirstSyllable = '가';
    private const char LastSyllable = '힣';
    private const int FinalConsonants = 28;

    private static readonly string[] ListenerEndings = ["에게", "한테", "께", "에게서", "한테서"];

    // Words said before an animal or a title that are part of the name (아기 곰).
    private static readonly string[] NameLeads = ["아기", "꼬마", "새끼"];

    // Story characters the animal table has no entry for.
    private static readonly string[] OtherNouns =
        ["거북이", "호랑이", "원숭이", "달팽이", "지렁이", "어린이", "아이", "젖먹이", "포도", "여우", "펭귄", "기린", "코끼리", "다람쥐", "사슴", "악어", "공룡"];

    /// <summary>What may stick to the end of an animal word or a name in running text: particles, links and copulas.</summary>
    private static readonly string[] AttachedSuffixes =
        ["은", "는", "이", "가", "도", "을", "를", "의", "와", "과", "랑", "하고", "에게", "한테", "께", "께서", "만", "야", "아", "라는", "이라는",
            "라고", "이라고", "였어요", "이었어요", "이에요", "예요", "였다", "이었다", "였습니다", "이었습니다", "였죠", "이었죠"];

    private static readonly Lazy<HashSet<string>> Nouns = new(() =>
        AnimalSoundWords.For("ko").Entries.SelectMany(e => e.Names).Concat(OtherNouns).ToHashSet());

    /// <summary>The word edge after an animal word or a name in running text, with an optional plural 들 in <paramref name="pluralGroup"/>.</summary>
    public static string AttachedEdge(string pluralGroup) =>
        $@"(?<{pluralGroup}>들)?(?=(?:{TagPatterns.Alternation(AttachedSuffixes)})*(?![\p{{L}}\p{{M}}\p{{N}}]))";

    /// <summary>Where a name ends: before its particle, with the colloquial 이 in front of it.</summary>
    public static string NameEnd(LanguageRules rules) => $@"(?=(?:{NicknameSuffix})?(?:{rules.NameSuffix})?(?!\p{{L}}))";

    /// <summary>
    /// One raw name run: a listener with its ending (<see cref="Shape"/> refuses it whole), a known noun with its title, or a word
    /// without its particle. A title or lead goes with the next word only when that word is known or carries a subject particle.
    /// </summary>
    public static string Pattern(LanguageRules rules)
    {
        var end = $@"(?=(?:{rules.NameSuffix})?(?![\p{{L}}‌]))";
        var titles = TagPatterns.Alternation(rules.MaleTitles.Concat(rules.FemaleTitles));
        var leads = TagPatterns.Alternation(rules.MaleTitles.Concat(rules.FemaleTitles).Concat(NameLeads));
        var nouns = TagPatterns.Alternation(Nouns.Value);
        var names = Nouns.Value.Concat(rules.MaleNames).Concat(rules.FemaleNames).ToList();
        var whole = TagPatterns.Alternation(names.Where(n => EndsInParticle(n, rules)));
        var word = $@"(?:[\p{{L}}‌]*?(?:{whole})|[\p{{L}}‌]+?){end}";
        var known = TagPatterns.Alternation(names.Concat(rules.MaleTitles).Concat(rules.FemaleTitles));
        var second = $@"(?:(?:{known}){end}|{word}(?=(?:{SubjectParticles})(?![\p{{L}}‌])))";
        var listener = $@"(?:(?:{nouns}|{leads})[ \t]+)?[\p{{L}}‌]+?(?:{TagPatterns.Alternation(ListenerEndings)})(?:{ListenerTails})?(?![\p{{L}}‌])";
        return $@"\b(?:{listener}|(?:{nouns})[ \t]+(?:{titles}){end}|(?:{leads})[ \t]+(?!{TagPatterns.Verb(rules)}){second}|{word})";
    }

    /// <summary>The words of the name in a run: null for a listener (토끼에게), and without the colloquial 이 when the stem is one of <paramref name="stems"/>.</summary>
    public static string[]? Shape(string[] words, LanguageRules rules, IReadOnlySet<string>? stems)
    {
        var last = words[^1];
        if (IsListener(last)) return null;
        return [.. words[..^1], Stem(last, stems)];
    }

    /// <summary>
    /// Whether a tagged word is a name: a known noun, title or name, or a word the story shows with a particle of both groups
    /// (농부가 and 농부는). An unknown name seen with one group only is not one.
    /// </summary>
    public static bool IsName(string name, string story, LanguageRules rules)
    {
        var word = name[(name.LastIndexOf(' ') + 1)..];
        return IsNoun(word, rules) || IsShownAsName(word, story);
    }

    private static bool IsShownAsName(string word, string story)
    {
        if (AdjectiveStemEndings.Any(e => word.EndsWith(e, StringComparison.Ordinal))) return false;
        // The colloquial 이 may stand between a name and its particle (지훈이는).
        var nicknamed = EndsInConsonant(word) ? word + NicknameSuffix : null;
        if (IsShownWith(word, OtherGroup, story))
            return IsShownWith(word, SubjectGroup, story) || (nicknamed is not null && IsShownWith(nicknamed, SubjectGroup, story));
        return nicknamed is not null && IsShownWith(nicknamed, OtherGroup, story)
            && (IsShownWith(word, StrongSubjects, story) || IsShownWith(nicknamed, "께서", story));
    }

    private static bool IsShownWith(string word, string particles, string story) =>
        Regex.IsMatch(story, $@"(?<!\p{{L}}){Regex.Escape(word)}(?:{particles})(?!\p{{L}})");

    private static bool IsListener(string word) =>
        ListenerEndings.Any(e => Regex.IsMatch(word, $"{e}(?:{ListenerTails})?$"));

    private static bool IsNoun(string word, LanguageRules rules) =>
        Nouns.Value.Contains(word) || rules.MaleTitles.Contains(word) || rules.FemaleTitles.Contains(word)
        || rules.MaleNames.Contains(word) || rules.FemaleNames.Contains(word);

    private static bool EndsInParticle(string word, LanguageRules rules) =>
        rules.NameSuffix.Split('|').Any(p => word.EndsWith(p, StringComparison.Ordinal));

    private static string Stem(string word, IReadOnlySet<string>? stems)
    {
        if (stems is null || word.Length < 2 || !word.EndsWith(NicknameSuffix, StringComparison.Ordinal) || Nouns.Value.Contains(word)) return word;
        var stem = word[..^1];
        return EndsInConsonant(stem) && stems.Contains(stem) ? stem : word;
    }

    private static bool EndsInConsonant(string word) =>
        word[^1] is >= FirstSyllable and <= LastSyllable && (word[^1] - FirstSyllable) % FinalConsonants != 0;
}
