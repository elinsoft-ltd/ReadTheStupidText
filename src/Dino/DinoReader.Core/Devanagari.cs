using System.Globalization;
using System.Text;

namespace DinoReader.Core;

/// <summary>
/// Slice 664 G1: which text is Hindi writing, so the app draws it with the bundled Noto Sans Devanagari (Fredoka and Andika have no Devanagari),
/// and where such text may be cut: never inside a syllable (a vowel sign, a nukta, a conjunct joined by a virama).
/// </summary>
public static class Devanagari
{
    private const char Virama = '\u094D';
    private const char Nukta = '\u093C';
    private const char Candrabindu = '\u0901';
    private const char Anusvara = '\u0902';
    private const char ZeroWidthNonJoiner = '\u200C';
    private const char ZeroWidthJoiner = '\u200D';

    /// <summary>Whether <paramref name="c"/> is in the Devanagari block. The danda (।, ॥) is shared by other Indian scripts but written only here.</summary>
    public static bool IsDevanagari(char c) => c is >= '\u0900' and <= '\u097F';

    public static bool Contains(string? text) => text is not null && text.Any(IsDevanagari);

    /// <summary>
    /// The nearest place at or before <paramref name="cut"/> where <paramref name="text"/> can be cut without splitting a syllable;
    /// <paramref name="cut"/> itself for text with no combining marks there. The text's own <paramref name="cut"/> when it is one syllable up to there, so a caller that cuts in a loop always moves on.
    /// </summary>
    public static int SafeCut(string text, int cut)
    {
        int safe = Math.Min(cut, text.Length);
        while (safe > 0 && safe < text.Length && (Continues(text[safe]) || IsBinder(text[safe - 1]) || char.IsSurrogatePair(text[safe - 1], text[safe])))
        {
            safe--;
        }

        return safe > 0 ? safe : Math.Min(cut, text.Length);
    }

    /// <summary>Whether <paramref name="c"/> is a Devanagari sign written on a letter (a vowel sign, a nukta, a virama); <see cref="char.IsLetterOrDigit(char)"/> says no to these.</summary>
    public static bool IsMark(char c) =>
        IsDevanagari(c) && char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;

    /// <summary>
    /// The word without the spellings people mix: the nukta (ज़ and ज), the candrabindu written as an anusvara (माँ and मां) and joiners.
    /// Two spellings of one name are equal here; the name shown stays as written.
    /// </summary>
    internal static string Fold(string word)
    {
        var folded = new StringBuilder(word.Length);
        foreach (char c in word.Normalize(NormalizationForm.FormD))
        {
            if (c is Nukta or ZeroWidthJoiner or ZeroWidthNonJoiner)
            {
                continue;
            }

            folded.Append(c == Candrabindu ? Anusvara : c);
        }

        return folded.ToString();
    }

    private static bool Continues(char c) =>
        c is ZeroWidthJoiner or ZeroWidthNonJoiner || IsMark(c);

    private static bool IsBinder(char c) => c is Virama or ZeroWidthJoiner;
}
