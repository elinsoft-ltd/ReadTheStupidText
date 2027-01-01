using System.Globalization;
using System.Text;

namespace DinoReader.Core;

/// <summary>
/// Slice 776 A2: the one form used to compare a typed search with a title or a name, and where a match starts. Case, accents and vowel marks are ignored, the Arabic and Persian forms of one
/// letter are equal (ye, kaf, the alef forms, te marbuta and he), the Turkish dotted and dotless i are <c>i</c>, and a Farsi half-space is a space. Every folded letter remembers the letters of the
/// shown text it came from, so a mark can point at the right letters even when the compared form is longer or shorter than the shown text.
/// </summary>
public static class SearchText
{
    /// <summary>The folded text and, for each folded character, the span of the shown text it came from.</summary>
    public sealed record Folded(string Text, IReadOnlyList<int> From, IReadOnlyList<int> To, int ShownLength);

    /// <summary>Where a match sits in the shown text.</summary>
    public readonly record struct Mark(int Start, int Length);

    private static readonly Dictionary<char, string> Letters = new()
    {
        ['\u0130'] = "i", ['\u0131'] = "i", ['\u00F8'] = "o", ['\u00D8'] = "o", ['\u0142'] = "l", ['\u0141'] = "l", ['\u0111'] = "d", ['\u0110'] = "d",
        ['\u00E6'] = "ae", ['\u00C6'] = "ae", ['\u0153'] = "oe", ['\u0152'] = "oe", ['\u00DF'] = "ss",
        ['\u064A'] = "\u06CC", ['\u0649'] = "\u06CC", ['\u0626'] = "\u06CC", // Arabic ye, alef maksura, ye with hamza -> Persian ye
        ['\u0643'] = "\u06A9", // Arabic kaf -> Persian kaf
        ['\u0623'] = "\u0627", ['\u0625'] = "\u0627", ['\u0622'] = "\u0627", ['\u0671'] = "\u0627", // alef forms
        ['\u0629'] = "\u0647", ['\u06C0'] = "\u0647", // te marbuta, he with hamza -> he
        ['\u0624'] = "\u0648", // waw with hamza
        ['\u200C'] = " ", // the half-space starts a word
    };

    /// <summary>The folded form of <paramref name="shown"/>, each folded character tied to the letters it came from.</summary>
    public static Folded Fold(string? shown)
    {
        string text = shown ?? string.Empty;
        StringBuilder folded = new();
        List<int> from = [];
        List<int> to = [];
        for (int index = 0; index < text.Length;)
        {
            int length = char.IsHighSurrogate(text[index]) && index + 1 < text.Length ? 2 : 1;
            foreach (char letter in FoldOne(text.Substring(index, length)))
            {
                folded.Append(letter);
                from.Add(index);
                to.Add(index + length);
            }

            index += length;
        }

        return new Folded(folded.ToString(), from, to, text.Length);
    }

    private static string FoldOne(string element)
    {
        if (element.Length == 1 && Letters.TryGetValue(element[0], out string? mapped))
        {
            return mapped;
        }

        StringBuilder kept = new();
        foreach (char part in element.Normalize(NormalizationForm.FormD))
        {
            UnicodeCategory category = char.GetUnicodeCategory(part);
            if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.Format || part == '\u0640')
            {
                continue; // accents, vowel marks, joiners and the tatweel
            }

            kept.Append(Letters.TryGetValue(part, out string? again) ? again : char.ToLowerInvariant(part).ToString());
        }

        return kept.ToString();
    }

    /// <summary>Whether a folded character begins a word: the first one, or one after anything that is not part of a word.</summary>
    public static bool IsWordStart(string folded, int index) => index == 0 || !IsPartOfWord(folded[index - 1]);

    // A spacing vowel sign (Hindi's ा, ि, ी) is not a letter, but the consonant after it is still inside the same word.
    private static bool IsPartOfWord(char letter) => char.IsLetterOrDigit(letter) || char.GetUnicodeCategory(letter) == UnicodeCategory.SpacingCombiningMark;

    /// <summary>Whether Chinese and Japanese (no spaces between words) are searched anywhere in the text.</summary>
    public static bool SearchesAnywhere(string language) => language is "zh" or "ja";

    /// <summary>
    /// The first place the typed <paramref name="query"/> matches in <paramref name="shown"/>: at the start of a word, or anywhere when <paramref name="anywhere"/>. Null when it does not, or when the query has nothing to compare.
    /// </summary>
    public static Mark? Find(string? shown, string? query, bool anywhere)
    {
        string wanted = Fold(query).Text.Trim();
        if (wanted.Length == 0)
        {
            return null;
        }

        Folded text = Fold(shown);
        for (int at = text.Text.IndexOf(wanted, StringComparison.Ordinal); at >= 0; at = text.Text.IndexOf(wanted, at + 1, StringComparison.Ordinal))
        {
            if (anywhere || IsWordStart(text.Text, at))
            {
                return MarkOf(text, at, wanted.Length);
            }
        }

        return null;
    }

    private static Mark MarkOf(Folded text, int at, int length)
    {
        int start = text.From[at];
        int last = at + length - 1;
        int end = last + 1 < text.From.Count ? text.From[last + 1] : text.ShownLength; // marks dropped after the last letter stay inside the mark
        return new Mark(start, Math.Max(text.To[last], end) - start);
    }
}
