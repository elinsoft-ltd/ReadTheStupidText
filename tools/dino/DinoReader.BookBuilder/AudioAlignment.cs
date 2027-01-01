using System.Text;
using System.Text.Json;
using DinoReader.Core;

namespace DinoReader.BookBuilder;

/// <summary>One manifest entry as the check needs it: the piece position, the text hash the app compares, the text, and (Slice 784) the <c>say</c> the voice read instead and the variant (which service made the clip).</summary>
internal sealed record ManifestEntry(int Index, string Hash, string? Text, string? Clip = null, string? Say = null, string? Variant = null, string? Voice = null);

/// <summary>Slice 688: one entry of the manifest's <c>spoken</c> section (title, ending or nowStory): the text hash the app compares, the clip file and the <c>say</c> the generator read instead, when it had one.</summary>
internal sealed record ManifestSpoken(string Kind, string Hash, string? Clip, string? Say, string? Text = null, string? Variant = null, string? Voice = null);

/// <summary>
/// The verdict on one book (Slice 277): its stem and store id, the gaps found (one line each) and the tool error if the check itself failed. A book is complete only with no gap and no tool error;
/// the publish job uploads a book only when it finds a complete verdict for it.
/// </summary>
internal sealed record BookVerdict(string Stem, string Id, IReadOnlyList<string> Gaps, string? ToolError = null)
{
    public bool Complete => ToolError is null && Gaps.Count == 0;
}

/// <summary>What a check-audio run found: manifests checked, manifest problems (exit 1), tool errors (exit 2) and one verdict per book checked.</summary>
internal sealed record AudioCheckResult(int Checked, List<string> Problems, List<string> ToolErrors, IReadOnlyList<BookVerdict>? Verdicts = null)
{
    public IReadOnlyList<BookVerdict> BookVerdicts => Verdicts ?? [];
}

/// <summary>
/// <c>check-audio [&lt;stem&gt;...]</c> (Slice 272): every book x language that has an <c>audio/&lt;lang&gt;/manifest.json</c> is compared with the sentences the current app reads (the same listing
/// <c>dump-sentences</c> prints). The app finds a clip by the piece's position and the text hash at that position (<see cref="PremadeAudio.ClipAt"/>), so a manifest whose entry at position N
/// does not hash the app's piece N makes the device voice read that piece. Slice 255 changed the count (animal sounds left out) and eight Farsi packs silently stopped fitting; this fails
/// until a pack is re-aligned. Manifests are fetched on their own by the CI step (<c>.github/actions/dino-content</c>) and on a PC by <c>node tools/dino/content/content.mjs pull --dir content/dino --include "content/dino/*/audio/*/manifest.json"</c>.
/// </summary>
internal static class AudioAlignment
{
    private const string AudioFolder = "audio";
    private const string LangField = "lang";
    private const string KindField = "kind";
    private const string SayField = "say";
    private const string LinesKey = "lines";
    private const string HashField = "hash";
    private const string ClipField = "clip";
    private const string TextField = "text";
    private const string VariantField = "variant";
    private const string VoiceField = "voice";

    /// <summary>
    /// Checks the named books (all with an audio folder when none is named). Prints one line per problem, naming the book and language, and returns 1 when there is any.
    /// <paramref name="verdictPath"/> gets the structured verdict file (<see cref="VerdictJson"/>) for the publish job: an empty one is written before anything runs, so a crash leaves a file that publishes nothing.
    /// </summary>
    public static int Run(IReadOnlyList<string> stems, bool live = false, string? verdictPath = null)
    {
        WriteVerdicts(verdictPath, []);
        AudioCheckResult result = live
            ? LiveAudioCheck.RunAsync(stems, LiveAudioCheck.StoriesUrl, Path.Combine(Path.GetTempPath(), "dino-live-audio")).GetAwaiter().GetResult()
            : CheckBooks(stems.Count == 0 ? Books.All : stems.Select(Books.Folder), CheckBook);
        WriteVerdicts(verdictPath, result.BookVerdicts);
        result.Problems.ForEach(Console.Error.WriteLine);
        result.ToolErrors.ForEach(Console.Error.WriteLine);
        Console.WriteLine(SummaryOf(result));
        return ExitCodeOf(result);
    }

    /// <summary>The verdict file the publish job reads: <c>{"books":[{"stem","id","complete","gaps":[...],"toolError"}]}</c>, one entry per book checked. A book absent from it is not published.</summary>
    internal static string VerdictJson(IReadOnlyList<BookVerdict> verdicts) =>
        JsonSerializer.Serialize(new { books = verdicts.Select(v => new { stem = v.Stem, id = v.Id, complete = v.Complete, gaps = v.Gaps, toolError = v.ToolError }) });

    private static void WriteVerdicts(string? path, IReadOnlyList<BookVerdict> verdicts)
    {
        if (path is not null)
        {
            File.WriteAllText(path, VerdictJson(verdicts));
        }
    }

    /// <summary>Runs <paramref name="check"/> on each book, which adds that book's gap lines to the list it is given. Each book gets a verdict; any exception the check throws is a tool bug, recorded as that book's tool error (no verdict of "complete") so the other books are still checked.</summary>
    internal static AudioCheckResult CheckBooks(IEnumerable<BookFolder> books, Func<BookFolder, List<string>, int> check)
    {
        var problems = new List<string>();
        var toolErrors = new List<string>();
        var verdicts = new List<BookVerdict>();
        int checkedManifests = 0;
        foreach (BookFolder book in books)
        {
            var own = new List<string>();
            try
            {
                checkedManifests += check(book, own);
                problems.AddRange(own);
                verdicts.Add(new BookVerdict(book.Stem, book.Info.Id, own));
            }
            catch (Exception e)
            {
                string error = $"TOOL ERROR {book.Stem}: check-audio itself failed ({e.GetType().Name}: {e.Message})";
                toolErrors.Add(error);
                verdicts.Add(new BookVerdict(book.Stem, book.Info.Id, [], error));
            }
        }

        return new AudioCheckResult(checkedManifests, problems, toolErrors, verdicts);
    }

    /// <summary>2 when the tool itself failed, 1 for a manifest problem or when no manifest was found at all (nothing was checked), else 0.</summary>
    internal static int ExitCodeOf(AudioCheckResult result) =>
        result.ToolErrors.Count > 0 ? 2 : result.Problems.Count > 0 || result.Checked == 0 ? 1 : 0;

    private static string SummaryOf(AudioCheckResult result) =>
        result.ToolErrors.Count > 0 ? $"check-audio failed on {result.ToolErrors.Count} book(s): a tool error, not a manifest problem."
        : result.Checked == 0 ? $"No audio manifest found to check (a mistyped book name, or the manifests are not pulled: run {ContentHints.PullManifests})."
        : result.Problems.Count == 0 ? $"All {result.Checked} audio manifests line up with the sentences the app reads."
        : $"{result.Problems.Count} of {result.Checked} audio manifest(s) do not line up.";

    /// <summary>Slice 277: every language the book is offered in must have a complete pack. A language with no manifest is a problem (it used to be skipped), as is any gap <see cref="AudioCoverage"/> finds. Returns the languages checked.</summary>
    private static int CheckBook(BookFolder book, List<string> problems)
    {
        problems.AddRange(ProblemsOf(book));
        return AudioCoverage.OfferedLanguages.Count;
    }

    /// <summary>Every audio gap of one book as <c>&lt;stem&gt; &lt;language&gt;: &lt;gap&gt;</c> lines (empty when the book's audio is complete in every offered language). A tool bug throws.</summary>
    internal static List<string> ProblemsOf(BookFolder book)
    {
        var lines = new List<string>();
        Story? story = StoryOrNull(book.Stem, out string? storyProblem);
        IReadOnlyDictionary<string, AudioPackRecord> records = AudioPacks.RecordsIn(book.Dir);
        foreach (string language in AudioCoverage.OfferedLanguages)
        {
            string folder = Path.Combine(book.Dir, AudioFolder, language);
            IEnumerable<string> found = story is null ? [storyProblem!] : LanguageProblems(book.Stem, story, language, folder);
            lines.AddRange(found.Concat(RecordProblem(records, language, folder)).Select(problem => $"{book.Stem} {language}: {problem}"));
        }

        return lines;
    }

    /// <summary>Slice 277: clips and a manifest are not enough; the pack the store serves comes from the language's <c>audioPacks</c> record in audio-cast.json (<c>build-audio</c> writes it), so a language without one ships no audio. Not asked when the manifest is missing (that is already a gap).</summary>
    /// <remarks>Slice 409: a language with a record must also have its listening track (<see cref="ListenTrackFiles.Problems"/>), committed on the PC, so CI needs no ffmpeg.</remarks>
    private static IEnumerable<string> RecordProblem(IReadOnlyDictionary<string, AudioPackRecord> records, string language, string folder)
    {
        if (!File.Exists(Path.Combine(folder, PremadeAudio.ManifestFile)))
        {
            return [];
        }

        KeyValuePair<string, AudioPackRecord> own = records.FirstOrDefault(pair => string.Equals(pair.Key, language, StringComparison.OrdinalIgnoreCase));
        return own.Value is null
            ? [$"{AudioPacks.CastFile} has no {AudioPacks.RecordsKey} record for this language: run build-audio"]
            : ListenTrackFiles.Problems(own.Value, language, folder).ToList();
    }

    internal static IEnumerable<string> LanguageProblems(string stem, Story story, string language, string folder)
    {
        string manifestPath = Path.Combine(folder, PremadeAudio.ManifestFile);
        return File.Exists(manifestPath)
            ? ProblemsOfPack(stem, story, language, folder, manifestPath)
            : [$"no audio pack: audio/{language}/{PremadeAudio.ManifestFile} is missing"];
    }

    // A book with a manifest but no readable story (no story.md and not the known picture book) is one problem line per language, not a crash that hides the other books.
    private static Story? StoryOrNull(string stem, out string? problem)
    {
        try
        {
            problem = null;
            return SentenceDump.StoryOf(stem);
        }
        catch (Exception e) when (e is InvalidOperationException or IOException or JsonException or KeyNotFoundException)
        {
            problem = $"the book cannot be read to compare with ({e.Message})";
            return null;
        }
    }

    private static IReadOnlyList<string> ProblemsOfPack(string stem, Story story, string language, string folder, string manifestPath)
    {
        if (AudioPacks.IsLfsPointer(manifestPath))
        {
            return [$"the manifest is a pointer, not the file: run {ContentHints.PullManifests} first"];
        }

        string json;
        try
        {
            json = File.ReadAllText(manifestPath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [$"the manifest cannot be read ({e.Message})"];
        }

        // Anything thrown below this line is a tool bug and reaches CheckBooks as a tool error.
        if (ParseProblem(json, language) is { } rejected)
        {
            return [rejected];
        }

        SentenceListing listing = SentenceDump.Build(stem, story, language);
        Func<string, long?> size = clip => AudioCoverage.SizeInFolder(folder, clip);
        string castPath = Path.Combine(folder, "..", "..", AudioPacks.CastFile);
        IReadOnlyList<ManifestEntry> entries = ReadEntries(json);
        IReadOnlyDictionary<string, ManifestSpoken>? spoken = ReadSpoken(json);
        IReadOnlyList<SpokenBookLine> spokenLines = listing.Spoken ?? [];
        SayWords words = SayWords.For(language); // Slice 784
        IReadOnlyDictionary<string, string> says = words.WithListed(SpokenSaysIn(castPath, language), spoken, spokenLines);
        return AudioCoverage.Gaps(entries, listing.Sentences, size).Concat(AudioCoverage.SpokenGaps(spoken, spokenLines, says, size)).Concat(SpokenCastProblems(castPath)).Concat(words.Problems(entries, spoken, OwnSaysIn(castPath, language), SayWords.AcceptedClips(stem, language))).ToList();
    }

    /// <summary>Slice 784: every own <c>say</c> the cast has for one language, of <c>lines</c> and <c>spoken</c>, NFC-trimmed as the generator sends and records it.</summary>
    internal static IReadOnlySet<string> OwnSaysIn(string castPath, string language)
    {
        var says = new HashSet<string>(SpokenSaysIn(castPath, language).Values);
        if (!File.Exists(castPath))
        {
            return says;
        }

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(castPath));
        if (document.RootElement.TryGetProperty(LinesKey, out JsonElement lines) && lines.ValueKind == JsonValueKind.Array)
        {
            says.UnionWith(lines.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object && StringOf(e, LangField) == language)
                .Select(e => StringOf(e, SayField)).OfType<string>().Select(say => say.Normalize(NormalizationForm.FormC).Trim()));
        }

        return says;
    }

    /// <summary>Slice 750 L2: one problem for each <c>spoken</c> entry of the cast whose <c>say</c>, <c>kind</c> or <c>lang</c> is missing or not a string (or that is not an object); <see cref="SpokenSaysIn"/> skips such an entry, so without this a malformed cast would pass.</summary>
    internal static IReadOnlyList<string> SpokenCastProblems(string castPath)
    {
        var problems = new List<string>();
        if (!File.Exists(castPath))
        {
            return problems;
        }

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(castPath));
        if (!document.RootElement.TryGetProperty(PremadeAudio.SpokenKey, out JsonElement entries) || entries.ValueKind != JsonValueKind.Array)
        {
            return problems;
        }

        int index = 0;
        foreach (JsonElement entry in entries.EnumerateArray())
        {
            index++;
            string[] bad = entry.ValueKind == JsonValueKind.Object
                ? new[] { KindField, SayField, LangField }.Where(field => StringOf(entry, field) is null).ToArray()
                : ["entry"];
            if (bad.Length > 0)
            {
                problems.Add($"the cast's spoken entry {index} has no string {string.Join(", ", bad)}");
            }
        }

        return problems;
    }

    /// <summary>Slice 688: the cast's <c>spoken</c> says for one language, kind to the NFC-trimmed say (the form the generator sends and records); empty when the cast is missing or has none.</summary>
    internal static IReadOnlyDictionary<string, string> SpokenSaysIn(string castPath, string language)
    {
        var says = new Dictionary<string, string>();
        if (!File.Exists(castPath))
        {
            return says;
        }

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(castPath));
        if (!document.RootElement.TryGetProperty(PremadeAudio.SpokenKey, out JsonElement entries) || entries.ValueKind != JsonValueKind.Array)
        {
            return says;
        }

        // A field that is not a string is skipped, never thrown on: build-audio's cast check is where a malformed cast is refused.
        foreach (JsonElement entry in entries.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object))
        {
            if (StringOf(entry, LangField) == language && StringOf(entry, KindField) is { } kind && StringOf(entry, SayField) is { } say)
            {
                says[kind] = say.Normalize(NormalizationForm.FormC).Trim();
            }
        }

        return says;
    }

    /// <summary>Slice 688: the manifest's <c>spoken</c> section by kind; null when it has none (an older pack).</summary>
    internal static IReadOnlyDictionary<string, ManifestSpoken>? ReadSpoken(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty(PremadeAudio.SpokenKey, out JsonElement section) || section.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var spoken = new Dictionary<string, ManifestSpoken>();
        foreach (JsonProperty entry in section.EnumerateObject().Where(e => e.Value.ValueKind == JsonValueKind.Object))
        {
            spoken[entry.Name] = new ManifestSpoken(entry.Name, StringOf(entry.Value, HashField)?.ToLowerInvariant() ?? "", StringOf(entry.Value, ClipField), StringOf(entry.Value, SayField),
                StringOf(entry.Value, TextField), StringOf(entry.Value, VariantField), StringOf(entry.Value, VoiceField));
        }

        return spoken;
    }

    private static string? StringOf(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>Null when the app's own <see cref="PremadeAudio.Parse"/> accepts the manifest and it was made for <paramref name="language"/>; else why not (the app then reads that book with the device voice).</summary>
    public static string? ParseProblem(string json, string language)
    {
        try
        {
            string made = PremadeAudio.Parse(json).Language;
            return string.Equals(made, language, StringComparison.OrdinalIgnoreCase) ? null : $"the manifest is for language \"{made}\", not \"{language}\"";
        }
        catch (PremadeAudioException e)
        {
            return $"the app rejects the manifest ({e.Message})";
        }
    }

    /// <summary>The entries of a version-3 manifest with an index, a hash and a clip file name (an entry without any of them has no clip, exactly as <see cref="PremadeAudio.Parse"/> skips it).</summary>
    public static IReadOnlyList<ManifestEntry> ReadEntries(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        var entries = new List<ManifestEntry>();
        foreach (JsonElement entry in document.RootElement.GetProperty("entries").EnumerateArray())
        {
            if (entry.TryGetProperty("index", out JsonElement index) && index.ValueKind == JsonValueKind.Number && index.TryGetInt32(out int position)
                && entry.TryGetProperty("hash", out JsonElement hash) && hash.ValueKind == JsonValueKind.String && hash.GetString() is { Length: > 0 } text && HasClip(entry))
            {
                entries.Add(new ManifestEntry(position, text.ToLowerInvariant(), entry.TryGetProperty(TextField, out JsonElement said) ? said.GetString() : null, entry.GetProperty(ClipField).GetString(),
                    StringOf(entry, SayField), StringOf(entry, VariantField), StringOf(entry, VoiceField)));
            }
        }

        return entries;
    }

    private static bool HasClip(JsonElement entry) =>
        entry.TryGetProperty("clip", out JsonElement clip) && clip.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(clip.GetString());
}
