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

    [Fact]
    public void NoNewLanguageHasASpeakerParser()
    {
        IEnumerable<string> own = UiLanguage.Supported.Where(code =>
            code != UiLanguage.English && !LanguageRules.For(code).SpeechVerbs.SetEquals(LanguageRules.English.SpeechVerbs));

        Assert.Empty(own.Except(WithSpeakerParser));
    }

    [Fact]
    public void EveryTranslationSpeaksEachLineInTheEnglishVoice()
    {
        var differing = new List<string>();
        int compared = 0;
        foreach (BookFolder book in Books.All)
        {
            IReadOnlyList<string>? english = VoicesOf(book, UiLanguage.English);
            if (english is null) continue;

            // Persian and Arabic read the speaker first, so their lines are in another order.
            foreach (string language in UiLanguage.Supported.Where(l => l != UiLanguage.English && !SpeakerFirst.Applies(l)))
            {
                if (VoicesOf(book, language) is not { } voices) continue;
                compared++;
                if (!voices.SequenceEqual(english)) differing.Add($"{book.Stem}/{language}");
            }
        }

        Assert.True(compared > 0, "no audio manifests to compare: pull them with tools/dino/content/content.mjs");
        Assert.Empty(differing);
    }

    private static IReadOnlyList<string>? VoicesOf(BookFolder book, string language)
    {
        string path = Path.Combine(book.Dir, "audio", language, AudioPacks.ManifestFile);
        if (!File.Exists(path)) return null;

        using JsonDocument manifest = JsonDocument.Parse(File.ReadAllText(path));
        return manifest.RootElement.GetProperty("entries").EnumerateArray().Select(e => e.GetProperty("voice").GetString()!).ToList();
    }
}
