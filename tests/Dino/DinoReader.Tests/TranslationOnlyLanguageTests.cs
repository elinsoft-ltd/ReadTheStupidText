using System.Text.Json;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Books are written in English and a translation keeps the English line's speaker (.claude/skills/add-dino-language/SKILL.md).</summary>
public class TranslationOnlyLanguageTests
{
    // The languages that had their own speech-tag lists when this guard was written ("hi" was built in Slice 664 part G). A new translation language gets none.
    // Add a code only when the owner asks for a book written in that language.
    private static readonly string[] WithSpeakerParser =
        ["en", "fa", "fr", "es", "pt", "zh", "ar", "ru", "ja", "da", "fi", "sv", "nb", "nl", "de", "it", "pl", "uk", "ko", "ro", "tr", "hi"];

    // Slice 750 T1: the whole rules record, not only the speech verbs, is compared with English. Only the script and the quote marks of a language may differ.
    private static readonly HashSet<string> MayDiffer =
        ["Script", "StraightQuote", "CurlyOpenQuote", "CurlyCloseQuote", "ExtraOpenQuotes", "ExtraCloseQuotes", "QuotePairs"];

    // A language or a book that has no audio pack on purpose; empty today: every supported language has a manifest in every book with English audio.
    private static readonly HashSet<string> LanguagesWithoutAudio = [];
    private static readonly HashSet<string> BooksWithoutAudio = [];

    internal static IReadOnlyList<string> RuleDifferences(LanguageRules rules, LanguageRules other) =>
        typeof(LanguageRules).GetProperties()
            .Where(p => p.GetIndexParameters().Length == 0 && p.DeclaringType == typeof(LanguageRules) && p.Name != "EqualityContract" && !MayDiffer.Contains(p.Name))
            .Where(p => !SameValue(p.GetValue(rules), p.GetValue(other)))
            .Select(p => p.Name)
            .ToList();

    private static bool SameValue(object? a, object? b) => (a, b) switch
    {
        (null, null) => true,
        (null, _) or (_, null) => false,
        (IEnumerable<string> x, IEnumerable<string> y) when a is not string => x.Count() == y.Count() && (a is ISet<string> || a is IReadOnlySet<string> ? new HashSet<string>(x).SetEquals(y) : x.SequenceEqual(y)),
        _ => a.Equals(b),
    };

    [Fact]
    public void NoNewLanguageHasASpeakerParser()
    {
        IEnumerable<string> own = UiLanguage.Supported.Where(code =>
            code != UiLanguage.English && RuleDifferences(LanguageRules.For(code), LanguageRules.English).Count > 0);

        Assert.Empty(own.Except(WithSpeakerParser));
    }

    [Fact]
    public void AnyRuleOtherThanTheScriptAndTheQuotesCountsAsAParser()
    {
        Assert.Empty(RuleDifferences(LanguageRules.English with { Script = ScriptStyle.Unspaced, StraightQuote = '\'', ExtraCloseQuotes = "\u00BB" }, LanguageRules.English));
        Assert.Equal(["AdverbSuffix"], RuleDifferences(LanguageRules.English with { AdverbSuffix = "mente" }, LanguageRules.English));
        Assert.Equal(["SentenceTerminators"], RuleDifferences(LanguageRules.English with { SentenceTerminators = ".!?\u3002" }, LanguageRules.English));
    }

    [Fact]
    public void EveryTranslationSpeaksEachLineInTheEnglishVoice()
    {
        var differing = new List<string>();
        var missing = new List<string>();
        int compared = 0;
        foreach (BookFolder book in Books.All)
        {
            IReadOnlyList<string>? english = VoicesOf(book, UiLanguage.English);
            if (english is null) continue;

            foreach (string language in UiLanguage.Supported.Where(l => l != UiLanguage.English))
            {
                if (VoicesOf(book, language) is not { } voices)
                {
                    if (!LanguagesWithoutAudio.Contains(language) && !BooksWithoutAudio.Contains(book.Stem)) missing.Add($"{book.Stem}/{language}");
                    continue;
                }

                compared++;
                // Persian and Arabic read the speaker first, so their lines are in another order, and a tag with an action is two narrator clips (SpeakerFirst.ActionMarker):
                // each character voice has as many lines as in English; the narrator's lines are not counted, but the narrator must be there on both sides.
                bool same = SpeakerFirst.Applies(language) ? SameCharacterLines(voices, english, NarratorOf(book)) : voices.SequenceEqual(english);
                if (!same) differing.Add($"{book.Stem}/{language}");
            }
        }

        Assert.True(compared > 0, "no audio manifests to compare: pull them with tools/dino/content/content.mjs");
        Assert.Empty(missing);
        Assert.Empty(differing);
    }

    private static List<KeyValuePair<string, int>> CountsPerVoice(IEnumerable<string> voices) =>
        voices.GroupBy(v => v, StringComparer.Ordinal).Select(g => new KeyValuePair<string, int>(g.Key, g.Count())).OrderBy(p => p.Key, StringComparer.Ordinal).ToList();

    private static bool SameCharacterLines(IReadOnlyList<string> voices, IReadOnlyList<string> english, string narrator) =>
        voices.Contains(narrator) && english.Contains(narrator)
        && CountsPerVoice(voices.Where(v => v != narrator)).SequenceEqual(CountsPerVoice(english.Where(v => v != narrator)));

    private static string NarratorOf(BookFolder book)
    {
        using JsonDocument cast = JsonDocument.Parse(File.ReadAllText(Path.Combine(book.Dir, AudioPacks.CastFile)));
        return cast.RootElement.GetProperty("narrator").GetProperty("voice").GetString()!;
    }

    [Fact]
    public void CountsPerVoiceIgnoreTheOrderButNotTheCount()
    {
        Assert.Equal(CountsPerVoice(["a", "b", "a"]), CountsPerVoice(["b", "a", "a"]));
        Assert.NotEqual(CountsPerVoice(["a", "b", "a"]), CountsPerVoice(["a", "b", "b"]));
    }

    [Fact]
    public void SpeakerFirstLinesMayDifferOnlyInTheNarratorsCount()
    {
        Assert.True(SameCharacterLines(["n", "a", "n", "n"], ["a", "n"], "n"));
        Assert.False(SameCharacterLines(["n", "a", "a"], ["n", "a"], "n"));
        Assert.False(SameCharacterLines(["n", "b"], ["n", "a"], "n"));
        Assert.False(SameCharacterLines(["a"], ["n", "a"], "n"));
        Assert.False(SameCharacterLines(["n", "a"], ["a"], "n"));
    }

    private static IReadOnlyList<string>? VoicesOf(BookFolder book, string language)
    {
        string path = Path.Combine(book.Dir, "audio", language, AudioPacks.ManifestFile);
        if (!File.Exists(path)) return null;

        using JsonDocument manifest = JsonDocument.Parse(File.ReadAllText(path));
        return manifest.RootElement.GetProperty("entries").EnumerateArray().Select(e => e.GetProperty("voice").GetString()!).ToList();
    }
}
