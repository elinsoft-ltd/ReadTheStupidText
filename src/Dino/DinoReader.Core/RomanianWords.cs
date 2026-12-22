using System.Text.RegularExpressions;

namespace DinoReader.Core;

/// <summary>
/// Two things Romanian text needs before its words match the lists (Slice 664): the old cedilla letters (ş ţ) many documents and
/// keyboards still write for ș ț, and the tortoise, which is a "broască țestoasă" and no frog. Neither changes the story's text.
/// </summary>
internal static partial class RomanianWords
{
    /// <summary>Each word, followed by its cedilla spelling when it has one. Only Romanian words hold ș or ț, so other languages' lists pass through.</summary>
    public static IEnumerable<string> WithCedilla(IEnumerable<string> words)
    {
        foreach (string word in words)
        {
            yield return word;
            string old = Cedilla(word);
            if (old != word)
            {
                yield return old;
            }
        }
    }

    /// <summary><paramref name="text"/> with the letters of every tortoise's two words blanked to "x", the same length, so no frog word is found in it.</summary>
    public static string HideTortoises(string text) => Tortoise().Replace(text, m => Letter().Replace(m.Value, "x"));

    private static string Cedilla(string word) => word.Replace('ș', 'ş').Replace('ț', 'ţ').Replace('Ș', 'Ş').Replace('Ț', 'Ţ');

    [GeneratedRegex(@"(?<!\p{L})bro\p{L}*\s+[țţ]estoas\p{L}*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Tortoise();

    [GeneratedRegex(@"\p{L}")]
    private static partial Regex Letter();
}
