using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DinoReader.BookBuilder;

/// <summary>
/// Slice 784: <c>tools/dino/premade-audio/say-words.json</c>, the words the Gemini voice says wrong and the spelling it is asked to read instead. <c>say_words.py</c> applies the same file with the same
/// rules when a clip is recorded; here <c>check-audio</c> finds the clips recorded without it. A match is a run of the whole word, once or repeated, joined by one space, a half-space or nothing, with any
/// vowel marks inside; <c>onlyRepeated</c> needs two parts or more, and a part joined by a half-space to another word does not count.
/// </summary>
internal sealed class SayWords
{
    private const string SongVariant = "elevenlabs-song";
    private const int NamedExamples = 3;
    private const string HalfSpace = "\u200c";
    private const string Separator = "[ \u200c]?";
    private const string VowelMarks = "[\u064b-\u0652\u0670]*";

    // What makes a neighbour part of the same word. .NET's \w takes combining marks in and Python's leaves them out, so both name the class: letters, digits and these marks.
    private const string WordChar = @"[\p{L}\p{N}\u0300-\u036f\u0610-\u061a\u064b-\u065f\u0670\u06d6-\u06dc\u06df-\u06e4\u06e7\u06e8\u06ea-\u06ed]";

    private readonly IReadOnlyList<(Regex Run, Regex Part, string Say)> _words;

    private SayWords(IEnumerable<Entry> entries) => _words = entries.Select(Compile).ToList();

    private sealed record Entry(string? Word, string? Say, bool OnlyRepeated = false);

    private static string ListPath => Path.Combine(Books.RepoRoot(), "tools", "dino", "premade-audio", "say-words.json");

    /// <summary>The words of one language (none when the list has no such language). A missing, unreadable or malformed file throws, which check-audio reports as a tool error, never as a pass.</summary>
    public static SayWords For(string language, string? path = null)
    {
        path ??= ListPath;
        Dictionary<string, Entry[]> list = JsonSerializer.Deserialize<Dictionary<string, Entry[]>>(File.ReadAllText(path), Books.JsonOptions) ?? throw new InvalidDataException($"{path} is empty");
        if (list.Values.Any(entries => entries is null || entries.Any(e => e is null || string.IsNullOrEmpty(e.Word) || string.IsNullOrEmpty(e.Say))))
        {
            throw new InvalidDataException($"{path}: every entry needs a word and a say");
        }

        return new SayWords(list.GetValueOrDefault(language) ?? []);
    }

    /// <summary>The text (NFC) with every listed word in the spelling the voice says right.</summary>
    public string Apply(string text) =>
        _words.Aggregate(text.Normalize(NormalizationForm.FormC), (said, word) => word.Run.Replace(said, run => word.Part.Replace(run.Value, _ => word.Say)));

    /// <summary>
    /// At most one problem line: the clips of a manifest that were not sent as this list asks. What was sent may never hold a listed word uncorrected; a text that holds one must have been sent as the list
    /// spells it now, or as one of the cast's own says (<paramref name="ownSays"/>). A song and an entry without a text are not judged.
    /// </summary>
    public IEnumerable<string> Problems(IReadOnlyList<ManifestEntry> entries, IReadOnlyDictionary<string, ManifestSpoken>? spoken, IReadOnlySet<string> ownSays)
    {
        List<string> wrong = entries.Where(e => IsWrong(e.Text, e.Say, e.Variant, ownSays)).Select(e => $"position {e.Index} \"{e.Text}\"")
            .Concat((spoken?.Values ?? []).Where(s => IsWrong(s.Text, s.Say, s.Variant, ownSays)).Select(s => $"the {s.Kind} line \"{s.Text}\"")).ToList();
        return wrong.Count == 0
            ? []
            : [$"{wrong.Count} clip(s) were recorded without the spelling say-words.json gives a word the voice says wrong: render them again (first: {string.Join("; ", wrong.Take(NamedExamples))})"];
    }

    /// <summary>
    /// The cast's <c>spoken</c> says plus those the manifest took from this list, so a corrected title, ending or now-story line is not read as a say the cast has lost. A line whose clip is not corrected yet
    /// is left out: <see cref="Problems"/> names it.
    /// </summary>
    public IReadOnlyDictionary<string, string> WithListed(IReadOnlyDictionary<string, string> castSays, IReadOnlyDictionary<string, ManifestSpoken>? spoken, IReadOnlyList<SpokenBookLine> lines)
    {
        var says = new Dictionary<string, string>(castSays);
        foreach (SpokenBookLine line in lines)
        {
            string said = Apply(line.Text).Trim();
            if (said != line.Text.Normalize(NormalizationForm.FormC).Trim() && spoken?.GetValueOrDefault(line.Kind)?.Say == said)
            {
                says.TryAdd(line.Kind, said);
            }
        }

        return says;
    }

    private bool IsWrong(string? text, string? say, string? variant, IReadOnlySet<string> ownSays)
    {
        if (string.IsNullOrEmpty(text) || variant?.StartsWith(SongVariant, StringComparison.Ordinal) == true)
        {
            return false;
        }

        string sent = (string.IsNullOrEmpty(say) ? text : say).Normalize(NormalizationForm.FormC);
        if (Apply(sent) != sent)
        {
            return true;
        }

        string listed = Apply(text);
        return listed != text.Normalize(NormalizationForm.FormC) && sent != listed.Trim() && !ownSays.Contains(sent);
    }

    private static (Regex Run, Regex Part, string Say) Compile(Entry entry)
    {
        string part = string.Concat(entry.Word!.Normalize(NormalizationForm.FormC).Select(letter => Regex.Escape(letter.ToString()) + VowelMarks));
        string joined = entry.OnlyRepeated ? $"{HalfSpace}?" : "";
        string repeats = entry.OnlyRepeated ? "+" : "*";
        var run = new Regex($"(?<!{WordChar}{joined}){part}(?:{Separator}{part}){repeats}(?!{joined}{WordChar})", RegexOptions.CultureInvariant);
        return (run, new Regex(part, RegexOptions.CultureInvariant), entry.Say!.Normalize(NormalizationForm.FormC));
    }
}
