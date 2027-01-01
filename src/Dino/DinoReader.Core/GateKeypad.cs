using System.Globalization;

namespace DinoReader.Core;

/// <summary>The grown-up gate's number pad (Slice 164): what a key press does to the typed answer.</summary>
public static class GateKeypad
{
    /// <summary>The largest right answer, <see cref="GateChallenge.MaxAnswer"/>, has two digits.</summary>
    public const int MaxAnswerDigits = 2;
    public const string BackspaceKey = "⌫";
    public const string OkKey = "OK";

    public static bool IsSubmit(string key) => key == OkKey;

    /// <summary>The answer after a digit or backspace key; OK leaves it unchanged (the caller submits).</summary>
    public static string Press(string answer, string key)
    {
        if (key == OkKey)
        {
            return answer;
        }

        if (key == BackspaceKey)
        {
            return answer.Length > 0 ? answer[..^1] : answer;
        }

        return answer.Length < MaxAnswerDigits ? answer + key : answer;
    }
}

/// <summary>A caption with one word drawn as a key cap (Slice 363): "hold the Space bar" shows "Space bar" as a key, "Type it, then Enter" shows "Enter".</summary>
public readonly record struct CaptionParts(string Before, string Key, string After)
{
    private const char LastLatinLetter = 'ɏ'; // U+024F

    /// <summary>
    /// The caption cut around the first <paramref name="key"/> in it, found ignoring case and by the current culture; the key is the caption's own spelling of it
    /// ("barra espaciadora" for the key "Barra espaciadora"), and a Latin word the caption ends differently ("mellemrumstasten") is taken whole.
    /// A caption with no such word comes back whole in <see cref="Before"/>, with an empty key.
    /// </summary>
    public static CaptionParts Split(string caption, string key)
    {
        int matchLength = 0;
        int at = string.IsNullOrEmpty(key) ? -1 : CultureInfo.CurrentCulture.CompareInfo.IndexOf(caption, key, CompareOptions.IgnoreCase, out matchLength);
        if (at < 0)
        {
            return new CaptionParts(caption, string.Empty, string.Empty);
        }

        int end = at + matchLength;
        while (end < caption.Length && char.IsLetter(caption[end]) && caption[end] <= LastLatinLetter)
        {
            end++;
        }

        return new CaptionParts(caption[..at], caption[at..end], caption[end..]);
    }

    /// <summary>
    /// The caption as runs that never break inside (Slice 818): each run holds the pieces between two spaces, so a line may break only between runs. The key is one piece of its own
    /// (its own space stays inside it) and any text touching it with no space, a full stop or a quote mark, stays in the same run. A caption with no key is one plain piece, whole.
    /// Spaces are never added: a caption written without spaces (Japanese, Chinese) gives only as many runs as it has spaces.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<CaptionPiece>> Runs()
    {
        if (Key.Length == 0)
        {
            return [[new CaptionPiece(Before, false)]];
        }

        var runs = new List<List<CaptionPiece>>();
        AddWords(runs, Before, continueFirst: false);
        StartOrContinue(runs, Before.Length > 0 && !char.IsWhiteSpace(Before[^1])).Add(new CaptionPiece(Key, true));
        AddWords(runs, After, continueFirst: After.Length > 0 && !char.IsWhiteSpace(After[0]));
        return runs.Select(run => (IReadOnlyList<CaptionPiece>)run).ToList();
    }

    private static List<CaptionPiece> StartOrContinue(List<List<CaptionPiece>> runs, bool continueLast)
    {
        if (!continueLast || runs.Count == 0)
        {
            runs.Add([]);
        }

        return runs[^1];
    }

    private static void AddWords(List<List<CaptionPiece>> runs, string text, bool continueFirst)
    {
        bool first = true;
        foreach (string word in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            StartOrContinue(runs, first && continueFirst).Add(new CaptionPiece(word, false));
            first = false;
        }
    }
}

/// <summary>One piece of a caption run (Slice 818): plain words, or the key's name to draw as a key cap.</summary>
public readonly record struct CaptionPiece(string Text, bool IsKey);
