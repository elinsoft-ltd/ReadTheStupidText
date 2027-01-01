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

    private const string KeptMark = "-kept-";

    private readonly IReadOnlyList<Word> _words;

    private SayWords(IEnumerable<Entry> entries) => _words = entries.Select(Compile).ToList();

    private sealed record Entry(string? Word, string? Say, bool OnlyRepeated = false, Dictionary<string, RecordingEntry?>? Recordings = null);

    /// <summary>Slice 809: the kept recording of a word in one voice (paths relative to the list's folder; only the voice's name matters to check-audio).</summary>
    private sealed record RecordingEntry(string? One, string[]? Many);

    private sealed record Word(Regex Run, Regex Part, string Say, Regex SayRun, IReadOnlySet<string> Voices);

    private static string ListPath => Path.Combine(Books.RepoRoot(), "tools", "dino", "premade-audio", "say-words.json");

    private static string AcceptedPath => Path.Combine(Books.RepoRoot(), "tools", "dino", "premade-audio", "accepted-clips.json");

    /// <summary>The words of one language (none when the list has no such language). A missing, unreadable or malformed file throws, which check-audio reports as a tool error, never as a pass.</summary>
    public static SayWords For(string language, string? path = null)
    {
        path ??= ListPath;
        Dictionary<string, Entry[]> list = JsonSerializer.Deserialize<Dictionary<string, Entry[]>>(File.ReadAllText(path), Books.JsonOptions) ?? throw new InvalidDataException($"{path} is empty");
        if (list.Values.Any(entries => entries is null || entries.Any(e => e is null || string.IsNullOrEmpty(e.Word) || string.IsNullOrEmpty(e.Say) || !RecordingsAreValid(e.Recordings))))
        {
            throw new InvalidDataException($"{path}: every entry needs a word and a say, and each recording a file `one` and a list `many` of files");
        }

        return new SayWords(list.GetValueOrDefault(language) ?? []);
    }

    private static bool RecordingsAreValid(Dictionary<string, RecordingEntry?>? recordings) =>
        recordings is null || recordings.Values.All(r => r is not null && !string.IsNullOrEmpty(r.One) && (r.Many ?? []).All(name => !string.IsNullOrEmpty(name)));

    /// <summary>
    /// Slice 809: the clip files of <c>&lt;book&gt;/&lt;language&gt;</c> the owner accepted before kept recordings (<c>accepted-clips.json</c>); none for a book that is not in it. A missing or malformed record
    /// throws, which check-audio reports as a tool error, never as a pass.
    /// </summary>
    public static IReadOnlySet<string> AcceptedClips(string book, string language, string? path = null)
    {
        path ??= AcceptedPath;
        Dictionary<string, string[]> record = JsonSerializer.Deserialize<Dictionary<string, string[]>>(File.ReadAllText(path)) ?? throw new InvalidDataException($"{path} is empty");
        if (record.Values.Any(names => names is null || names.Any(string.IsNullOrEmpty)))
        {
            throw new InvalidDataException($"{path}: every entry must be a list of clip file names");
        }

        return record.GetValueOrDefault($"{book}/{language}")?.ToHashSet() ?? [];
    }

    /// <summary>The text (NFC) with every listed word in the spelling the voice says right.</summary>
    public string Apply(string text) =>
        _words.Aggregate(text.Normalize(NormalizationForm.FormC), (said, word) => word.Run.Replace(said, run => word.Part.Replace(run.Value, _ => word.Say)));

    /// <summary>
    /// At most one problem line: the clips of a manifest that were not sent as this list asks. What was sent may never hold a listed word uncorrected; a text that holds one must have been sent as the list
    /// spells it now, or as one of the cast's own says (<paramref name="ownSays"/>). A song and an entry without a text are not judged.
    /// </summary>
    public IEnumerable<string> Problems(IReadOnlyList<ManifestEntry> entries, IReadOnlyDictionary<string, ManifestSpoken>? spoken, IReadOnlySet<string> ownSays, IReadOnlySet<string>? accepted = null)
    {
        List<string> wrong = entries.Where(e => IsWrong(e.Text, e.Say, e.Variant, ownSays)).Select(e => $"position {e.Index} \"{e.Text}\"")
            .Concat((spoken?.Values ?? []).Where(s => IsWrong(s.Text, s.Say, s.Variant, ownSays)).Select(s => $"the {s.Kind} line \"{s.Text}\"")).ToList();
        List<string> voiced = entries.Where(e => IsVoiceTake(e.Text, e.Say, e.Voice, e.Variant, e.Clip, accepted)).Select(e => $"position {e.Index} \"{e.Text}\"")
            .Concat((spoken?.Values ?? []).Where(s => IsVoiceTake(s.Text, s.Say, s.Voice, s.Variant, s.Clip, accepted)).Select(s => $"the {s.Kind} line \"{s.Text}\"")).ToList();
        return (wrong.Count == 0
            ? []
            : new[] { $"{wrong.Count} clip(s) were recorded without the spelling say-words.json gives a word the voice says wrong: render them again (first: {string.Join("; ", wrong.Take(NamedExamples))})" })
            .Concat(voiced.Count == 0
                ? []
                : [$"{voiced.Count} clip(s) hold a word that has a kept recording in their voice but were recorded by the voice itself: render them again, the word is cut in from the kept recording (first: {string.Join("; ", voiced.Take(NamedExamples))})"]);
    }

    /// <summary>
    /// Slice 809: a clip (not a song) of a voice that has a kept recording for a word its text or say holds, whose variant does not hold <c>-kept-</c> and that the owner did not accept earlier.
    /// An entry with no voice is not judged (an older manifest).
    /// </summary>
    private bool IsVoiceTake(string? text, string? say, string? voice, string? variant, string? clip, IReadOnlySet<string>? accepted)
    {
        if (string.IsNullOrEmpty(voice) || variant?.StartsWith(SongVariant, StringComparison.Ordinal) == true || variant?.Contains(KeptMark, StringComparison.Ordinal) == true
            || (clip is not null && accepted?.Contains(clip) == true))
        {
            return false;
        }

        return HoldsRecorded(text, voice) || HoldsRecorded(say, voice);
    }

    private bool HoldsRecorded(string? text, string voice)
    {
        string? normal = text?.Normalize(NormalizationForm.FormC);
        return !string.IsNullOrEmpty(normal) && _words.Any(w => w.Voices.Contains(voice) && (w.Run.IsMatch(normal) || w.SayRun.IsMatch(normal)));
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
        // A joined kept clip (Slice 809) is built from the text around the word and the kept recording, so what was "sent" says nothing about how the word sounds.
        if (string.IsNullOrEmpty(text) || variant?.StartsWith(SongVariant, StringComparison.Ordinal) == true || variant?.Contains(KeptMark, StringComparison.Ordinal) == true)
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

    private static Word Compile(Entry entry)
    {
        string say = entry.Say!.Normalize(NormalizationForm.FormC);
        return new Word(RunOf(entry.Word!, entry.OnlyRepeated), new Regex(PartOf(entry.Word!), RegexOptions.CultureInvariant), say, RunOf(say, entry.OnlyRepeated),
            (entry.Recordings ?? []).Keys.ToHashSet());
    }

    private static string PartOf(string word) => string.Concat(word.Normalize(NormalizationForm.FormC).Select(letter => Regex.Escape(letter.ToString()) + VowelMarks));

    private static Regex RunOf(string word, bool onlyRepeated)
    {
        string part = PartOf(word);
        string joined = onlyRepeated ? $"{HalfSpace}?" : "";
        string repeats = onlyRepeated ? "+" : "*";
        return new Regex($"(?<!{WordChar}{joined}){part}(?:{Separator}{part}){repeats}(?!{joined}{WordChar})", RegexOptions.CultureInvariant);
    }
}
