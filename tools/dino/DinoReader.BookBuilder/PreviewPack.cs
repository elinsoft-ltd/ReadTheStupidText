using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DinoReader.Core;

namespace DinoReader.BookBuilder;

/// <summary>
/// Slice 648 E2: the free preview of a paid book. <c>preview-v&lt;story version&gt;.dino</c> is the story cut to its first <see cref="MinPageCount"/> pages (or <see cref="MaxPageCount"/> when 2 cannot be proved) (text, every translation, the cover and the two standard page
/// pictures, no back cover); <c>preview-audio-&lt;lang&gt;-v&lt;pack version&gt;.zip</c> is that language's pack cut to the title clip and the clips of those pages, with the same <c>index</c>, hash and schema fields.
/// No page 3 or later text is in either file. The cut is proved per language (<see cref="CutProblems"/>): the spoken pieces of the cut equal the first pieces of the whole book, by position and text hash, so a
/// clip is found by the same key as in the full pack. Nothing here edits a file the reader reads a book with (no reader schema change). Messages name books, languages and positions, never book text (the logs are public).
/// </summary>
internal static class PreviewPack
{
    public const int MinPageCount = 2;

    /// <summary>The most pages a preview may have: when 2 cannot be proved (a page 3 that opens with a "name said:" line makes the splitter read the quote that ends page 2 as one piece), 3 is tried.</summary>
    public const int MaxPageCount = 3;
    private const string TitleKey = "title";

    public static string PackageFileName(int version) => $"preview-v{version}.dino";

    public static string AudioFileName(string language, int packVersion) => $"preview-audio-{language}-v{packVersion}.zip";

    /// <summary>The story cut to its first pages. The cast keeps only the speakers of those pages (the narrator has no cast entry and stays); every translation and "how to read" table keeps only the entries
    /// of the pieces left (and the book's own title); the back cover goes.</summary>
    public static Story Cut(Story whole, int pageCount = MinPageCount)
    {
        if (whole.Pages.Count <= pageCount)
        {
            throw new InvalidOperationException($"the book has {whole.Pages.Count} page(s); a preview needs more than {pageCount}");
        }

        if (whole.CoverStyle == CoverStyle.Picture && whole.CoverPageIndex is { } coverPage && coverPage >= pageCount)
        {
            throw new InvalidOperationException($"the cover is the picture of page {coverPage + 1}, which a preview does not carry");
        }

        Story pages = whole with { Pages = whole.Pages.Take(pageCount).ToList(), BackCover = null, Recordings = null, PieceRecordings = null, UseRecordings = false };
        HashSet<string> texts = PieceTexts(pages);
        HashSet<string> speakers = StoryPieces.Of(pages).Select(p => p.Segment.CharacterId).OfType<string>().ToHashSet(StringComparer.Ordinal);
        return pages with
        {
            Cast = KeepSpeakers(pages.Cast, speakers),
            LanguageCasts = whole.LanguageCasts?.ToDictionary(c => c.Key, c => KeepSpeakers(c.Value, speakers)),
            Translations = whole.Translations?.ToDictionary(t => t.Key, t => KeepEntries(t.Value, texts, whole.Title)),
        };
    }

    /// <summary>The smallest page count from <see cref="MinPageCount"/> to <see cref="MaxPageCount"/> whose cut passes the proof in every language and the leak check. Cut is null when none does; the problems are tagged with the page count (positions, never text).</summary>
    public static (Story? Cut, IReadOnlyList<string> Problems) Prove(string book, Story whole)
    {
        var all = new List<string>();
        for (int pages = MinPageCount; pages <= MaxPageCount; pages++)
        {
            if (whole.Pages.Count <= pages)
            {
                all.Add($"{pages} pages: the book has {whole.Pages.Count} page(s), a preview needs more");
                break;
            }

            Story cut = Cut(whole, pages);
            var problems = CutProblems(book, whole, cut, Languages).ToList();
            problems.AddRange(Leaks(whole, cut).Select(position => $"piece {position} of a later page is in the cut"));
            if (problems.Count == 0)
            {
                return (cut, []);
            }

            all.AddRange(problems.Select(p => $"{pages} pages: {p}"));
        }

        return (null, all);
    }

    private static HashSet<string> PieceTexts(Story story) => StoryPieces.Of(story).Select(p => p.Segment.Text).ToHashSet(StringComparer.Ordinal);

    private static IReadOnlyList<CastMember> KeepSpeakers(IReadOnlyList<CastMember> cast, HashSet<string> speakers) =>
        cast.Where(m => speakers.Contains(m.CharacterId)).ToList();

    // A key is a piece text, a whole speaker-first line (its pieces joined by WrittenLines.KeySeparator, Slice 491) or the book's title.
    private static IReadOnlyDictionary<string, string> KeepEntries(IReadOnlyDictionary<string, string> table, HashSet<string> texts, string title) =>
        table.Where(e => e.Key == title || e.Key.Split(WrittenLines.KeySeparator).All(texts.Contains)).ToDictionary(e => e.Key, e => e.Value);

    /// <summary>Rule 1 as a check: the pieces that only a later page has, found anywhere in the cut (a page, a table key, a cast name). A later piece whose words the kept pages themselves say (read from the whole story's first pages, as whole words) gives nothing away and is no leak. Empty when nothing of page 3 or later is left. Returns positions in the whole book's pieces, never text.</summary>
    public static IReadOnlyList<int> Leaks(Story whole, Story cut)
    {
        HashSet<string> kept = PieceTexts(cut);
        string[] keptPages = whole.Pages.Take(cut.Pages.Count).Select(p => p.Text).ToArray();
        HashSet<string> inCut = cut.Pages.Select(p => p.Text).Concat(cut.Translations?.Values.SelectMany(t => t.Keys) ?? []).Concat(cut.Cast.Select(m => m.Name)).ToHashSet(StringComparer.Ordinal);
        IReadOnlyList<SplitSegment> pieces = StoryPieces.Of(whole);
        return Enumerable.Range(0, pieces.Count)
            .Where(i => !kept.Contains(pieces[i].Segment.Text) && pieces[i].Segment.Text.Any(char.IsLetter)
                && inCut.Any(text => text.Contains(pieces[i].Segment.Text, StringComparison.Ordinal))
                && !keptPages.Any(page => HasWholeWords(page, pieces[i].Segment.Text)))
            .ToList();
    }

    // The words stand in the text as they are: not as a part of a longer word.
    private static bool HasWholeWords(string text, string words)
    {
        bool Edge(int i) => i < 0 || i >= text.Length || !char.IsLetterOrDigit(text[i]);
        for (int at = text.IndexOf(words, StringComparison.Ordinal); at >= 0; at = text.IndexOf(words, at + 1, StringComparison.Ordinal))
        {
            if ((Edge(at - 1) || !char.IsLetterOrDigit(words[0])) && (Edge(at + words.Length) || !char.IsLetterOrDigit(words[^1])))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Rule 2: per language, the spoken pieces of the cut must be the first ones of the whole book (same position, same text hash), and the three spoken lines must match. One line per difference, naming the
    /// language and the position only; empty when the cut is sound in every language.</summary>
    public static IReadOnlyList<string> CutProblems(string book, Story whole, Story cut, IEnumerable<string> languages)
    {
        var problems = new List<string>();
        foreach (string language in languages)
        {
            SentenceListing all = SentenceDump.Build(book, whole, language);
            SentenceListing first = SentenceDump.Build(book, cut, language);
            if (first.Sentences.Count == 0 || first.Sentences.Count > all.Sentences.Count)
            {
                problems.Add($"[{language}] the cut has {first.Sentences.Count} spoken pieces, the whole book {all.Sentences.Count}");
                continue;
            }

            int at = Enumerable.Range(0, first.Sentences.Count).FirstOrDefault(i => !Same(all.Sentences[i], first.Sentences[i]), -1);
            if (at >= 0)
            {
                problems.Add($"[{language}] spoken piece {at} of the cut differs from the whole book's ({Difference(all.Sentences[at], first.Sentences[at])})");
            }

            if (!(all.Spoken ?? []).Select(s => (s.Kind, PremadeAudio.HashOf(s.Text))).SequenceEqual((first.Spoken ?? []).Select(s => (s.Kind, PremadeAudio.HashOf(s.Text)))))
            {
                problems.Add($"[{language}] the title, ending or now-story line of the cut differs from the whole book's");
            }
        }

        return problems;
    }

    // What differs, in numbers only (the logs are public): the position, and the length of the text and of the one it translates.
    private static string Difference(SpokenSentence whole, SpokenSentence cut) =>
        whole.Index != cut.Index ? "position" : $"text hash; length {whole.Text.Length} in the whole book, {cut.Text.Length} in the cut; source length {whole.Source.Length} and {cut.Source.Length}";

    private static bool Same(SpokenSentence whole, SpokenSentence cut) =>
        whole.Index == cut.Index && PremadeAudio.HashOf(whole.Text) == PremadeAudio.HashOf(cut.Text);

    /// <summary>Every language the book is read in: the ones the app offers.</summary>
    public static IReadOnlyList<string> Languages => UiLanguage.Supported;

    /// <summary>The cut story as a package at <paramref name="version"/>; the library must hold the cut story's picture files (the same ids as the whole story).</summary>
    public static async Task WritePackageAsync(Story cut, FileStoryLibrary library, string path, int version)
    {
        RejectBadPictures(cut, library);
        await using FileStream output = File.Create(path);
        await StoryPackageWriter.WriteAsync(cut, library, output, includeRecordings: false, version: version);
    }

    // Slice 808 B: a picture that is a Git LFS pointer (or anything but a JPEG or PNG) would ship as an empty picture, so the package is not written. The message names the file only, never book text.
    private static readonly byte[] JpegMagic = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngMagic = [0x89, 0x50, 0x4E, 0x47];

    /// <summary>The picture file names of <paramref name="cut"/> that are missing, a pointer text or not a JPEG or PNG (empty when all are real pictures).</summary>
    public static IReadOnlyList<string> BadPictures(Story cut, FileStoryLibrary library) =>
        cut.PictureFiles().Where(name => !IsPicture(library.TryResolveFile(cut.Id, name))).Order(StringComparer.Ordinal).ToList();

    private static bool IsPicture(string? path)
    {
        if (path is null || !File.Exists(path))
        {
            return false;
        }

        using FileStream stream = File.OpenRead(path);
        Span<byte> head = stackalloc byte[4];
        int read = stream.Read(head);
        return (read >= JpegMagic.Length && head[..JpegMagic.Length].SequenceEqual(JpegMagic)) || (read >= PngMagic.Length && head.SequenceEqual(PngMagic));
    }

    private static void RejectBadPictures(Story cut, FileStoryLibrary library)
    {
        IReadOnlyList<string> bad = BadPictures(cut, library);
        if (bad.Count > 0)
        {
            throw new InvalidOperationException($"the picture file(s) {string.Join(", ", bad)} are a pointer or not a JPEG or PNG (fetch them with the pull that preview-needs lists)");
        }
    }

    /// <summary>
    /// The pack's manifest cut to the title clip and the entries below <paramref name="spokenCount"/> (the cut's spoken pieces): <c>index</c>, hash and clip untouched, the ending and now-story clips gone.
    /// Returns the manifest bytes, the clip files they name (each once) and the entries whose hash is not the cut piece's (positions only). An entry at a position with no spoken piece is dropped.
    /// </summary>
    public static (byte[] Manifest, IReadOnlyList<string> Clips, IReadOnlyList<int> Mismatches) CutManifest(byte[] manifest, IReadOnlyList<SpokenSentence> cutSentences)
    {
        JsonObject root = JsonNode.Parse(manifest)?.AsObject() ?? throw new InvalidOperationException("the manifest is not a JSON object");
        JsonArray entries = root[AudioPacks.EntriesKey]?.AsArray() ?? throw new InvalidOperationException("the manifest has no entries");
        var kept = new JsonArray();
        var mismatches = new List<int>();
        foreach (JsonNode? entry in entries)
        {
            int? index = entry?[AudioPacks.IndexKey]?.GetValue<int>();
            if (entry is null || index is null || index < 0 || index >= cutSentences.Count)
            {
                continue;
            }

            if (!string.Equals(entry["hash"]?.GetValue<string>(), PremadeAudio.HashOf(cutSentences[index.Value].Text), StringComparison.OrdinalIgnoreCase))
            {
                mismatches.Add(index.Value);
            }

            kept.Add(entry.DeepClone());
        }

        root[AudioPacks.EntriesKey] = kept;
        JsonNode? title = root[PremadeAudio.SpokenKey]?[TitleKey];
        root.Remove(PremadeAudio.SpokenKey);
        if (title is not null)
        {
            root[PremadeAudio.SpokenKey] = new JsonObject { [TitleKey] = title.DeepClone() };
        }

        IEnumerable<JsonNode?> named = kept.Concat(title is null ? [] : [title]);
        List<string> clips = named.Select(n => n?[AudioPacks.ClipKey]?.GetValue<string>()).OfType<string>().Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        return (Encoding.UTF8.GetBytes(root.ToJsonString()), clips, mismatches);
    }

    /// <summary>Writes the preview pack zip as <see cref="AudioPacks.WriteZip"/> does (stored entries, fixed time, manifest first, clips in ordinal order), with the manifest the cut gave plus the full pack's schema fields.</summary>
    public static void WriteAudioZip(string zipPath, string clipsFolder, byte[] manifest, IReadOnlyList<string> clips, BookSchema? schema)
    {
        using FileStream output = File.Create(zipPath);
        using var zip = new ZipArchive(output, ZipArchiveMode.Create);
        ZipArchiveEntry first = zip.CreateEntry(AudioPacks.ManifestFile, CompressionLevel.NoCompression);
        first.LastWriteTime = AudioPacks.ZipTime;
        using (Stream target = first.Open())
        {
            target.Write(schema is null ? manifest : AudioPacks.ManifestWithSchema(manifest, schema));
        }

        foreach (string clip in clips)
        {
            ZipArchiveEntry entry = zip.CreateEntry(clip, CompressionLevel.NoCompression);
            entry.LastWriteTime = AudioPacks.ZipTime;
            using Stream target = entry.Open();
            using FileStream source = File.OpenRead(Path.Combine(clipsFolder, clip));
            source.CopyTo(target);
        }
    }

    /// <summary>The `language:packVersion` pairs of a <c>--packs</c> value (<c>fa:2,de:1</c>), by language; empty for none or "-".</summary>
    public static IReadOnlyDictionary<string, int> ParsePacks(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value == "-")
        {
            return new Dictionary<string, int>();
        }

        return value.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(pair => pair.Split(':')).ToDictionary(
            p => p.Length == 2 && UiLanguage.Supported.Contains(p[0], StringComparer.Ordinal) ? p[0] : throw new InvalidOperationException("--packs takes language:version pairs of the app's book languages"),
            p => int.TryParse(p[1], out int version) && version > 0 ? version : throw new InvalidOperationException("--packs versions are positive whole numbers"));
    }
}

/// <summary>
/// Slice 648 E2: the two commands the publish job runs for the previews it lacks (<c>publish-store-books.mjs --preview-behind</c> names them). <c>preview-needs</c> prints the clip files the previews need, so the job
/// fetches only those; <c>build-preview</c> writes the files into <c>artifacts/store/&lt;id&gt;/</c> (or <c>--out</c>). A cut that fails its proof, or a pack that cannot be cut, fails that book's preview with a named error
/// (book, language, position; never text) and never touches the book itself: these commands write no book file and no meta.json.
/// </summary>
internal static class PreviewCommands
{
    private const string ContentRoot = "content/dino";

    /// <summary>The exit of <c>preview-needs</c> when the cut passed its proof but a language's manifest is missing or its sound cut failed: the book's package and its good languages are still built (the job names the skipped language and ends red). 1 stays "the proof failed: no preview for the book".</summary>
    public const int PartialExit = 3;

    /// <summary>The cut story of the book as the store builds it (text and translations; no pictures needed), proved in every language. Null when it failed (the problems are printed).</summary>
    private static (Story Whole, Story Cut)? ProvedCut(string stem, Story whole)
    {
        (Story? cut, IReadOnlyList<string> problems) = PreviewPack.Prove(stem, whole);
        problems.ToList().ForEach(p => Console.Error.WriteLine($"preview {stem}: {p}"));
        return cut is null ? null : (whole, cut);
    }

    /// <summary>The whole story exactly as the book's live package is built, pictures and cover in <paramref name="library"/>: a store book as <see cref="StoreBuilder.WriteStoryAsync"/> builds it, a starter (the text
    /// ones and the lines.json picture book Good Enough) as <see cref="StarterBuilder.BuildAllAsync"/> does for the store's starter packages. Standard pictures only: never the high-res or quick set.</summary>
    private static async Task<Story> BuiltAsync(string stem, FileStoryLibrary library)
    {
        BookFolder book = Books.Folder(stem);
        if (book.Info.Kind == BookKind.Starter)
        {
            return (await StarterBuilder.BuildAllAsync(library, name => name == book.FileName)).Single().Story;
        }

        Story story = StoreBuilder.Build(Books.SpecOf(stem));
        await library.AddAsync(story);
        StarterBuilder.CopyPictures(story, StarterBuilder.PictureFilesIn(book.PicturesPath), library);
        string? coverSource = StarterBuilder.ExistingFile(Path.Combine(StoreBuilder.StoryArtFolder(stem), "cover.jpg"));
        return await StarterBuilder.WithPictureCoverAsync(story, coverSource, library);
    }

    public static Task<int> NeedsAsync(string stem, string? packs) =>
        RunAsync(stem, (book, library, proved) => Task.FromResult(Needs(book, stem, proved, packs)));

    // Builds the whole story once in a scratch library, proves the cut, and hands both to the command (a failed proof is printed and exits 1).
    private static async Task<int> RunAsync(string stem, Func<BookFolder, FileStoryLibrary, Story, Task<int>> command)
    {
        BookFolder book = Books.Folder(stem);
        int exit = 1;
        await StarterBuilder.InScratchAsync(async library =>
        {
            Story whole = await BuiltAsync(stem, library);
            if (ProvedCut(stem, whole) is { } proved)
            {
                exit = await command(book, library, proved.Cut);
            }
        });
        return exit;
    }

    private static int Needs(BookFolder book, string stem, Story cut, string? packs)
    {
        Console.Error.WriteLine($"preview {stem}: {cut.Pages.Count} pages");
        PictureNeeds(book, stem, cut).ToList().ForEach(Console.WriteLine);
        int failed = 0;
        foreach (string language in PreviewPack.ParsePacks(packs).Keys.Order(StringComparer.Ordinal))
        {
            try
            {
                (_, IReadOnlyList<string> clips, _) = CutAudio(book, stem, cut, language);
                clips.ToList().ForEach(clip => Console.WriteLine($"{ContentRoot}/{stem}/{AudioPacks.ClipsFolderName}/{language}/{clip}"));
            }
            catch (Exception e) when (e is InvalidOperationException or IOException or System.Text.Json.JsonException)
            {
                Console.Error.WriteLine($"preview {stem} [{language}]: {e.Message}");
                failed++;
            }
        }

        return failed == 0 ? 0 : PartialExit;
    }

    /// <summary>Slice 808 A: the source picture files the package build reads, as the build finds them (the cut's page pictures in the same order as <see cref="BuiltAsync"/> and the cover), so the publish pull keeps them as real files.</summary>
    internal static IEnumerable<string> PictureNeeds(BookFolder book, string stem, Story cut)
    {
        IEnumerable<string> pictures = StarterBuilder.PictureFilesIn(book.PicturesPath).Take(cut.Pages.Count).Select(file => $"{ContentRoot}/{stem}/{BookFolder.PicturesDirectory}/{Path.GetFileName(file)}");
        return StarterBuilder.ExistingFile(book.CoverPath) is null ? pictures : pictures.Append($"{ContentRoot}/{stem}/{BookFolder.CoverFile}");
    }

    // The cut manifest of one language from the pulled manifest.json (never a pointer file), with the sentences of the cut.
    private static (byte[] Manifest, IReadOnlyList<string> Clips, IReadOnlyList<int> Mismatches) CutAudio(BookFolder book, string stem, Story cut, string language)
    {
        string folder = AudioPacks.ClipsFolderOf(book, language);
        string manifestPath = Path.Combine(folder, AudioPacks.ManifestFile);
        if (!File.Exists(manifestPath) || AudioPacks.IsLfsPointer(manifestPath))
        {
            throw new InvalidOperationException($"no manifest.json of the pack (fetch it with {ContentHints.Pull($"content/dino/{stem}/audio/{language}/manifest.json")})");
        }

        return PreviewPack.CutManifest(File.ReadAllBytes(manifestPath), SentenceDump.Build(stem, cut, language).Sentences);
    }

    public static Task<int> BuildAsync(string stem, int version, string? packs, bool package) =>
        RunAsync(stem, (book, library, cut) => BuildAsync(book, stem, library, cut, version, packs, package));

    private static async Task<int> BuildAsync(BookFolder book, string stem, FileStoryLibrary library, Story cut, int version, string? packs, bool package)
    {
        string folder = Path.Combine(StoreBuilder.StoreFolder(), book.Info.Id);
        Directory.CreateDirectory(folder);
        int failed = 0;
        if (package)
        {
            try
            {
                await PreviewPack.WritePackageAsync(cut, library, Path.Combine(folder, PreviewPack.PackageFileName(version)), version);
                Console.WriteLine($"built {stem} preview v{version} ({cut.Pages.Count} pages)");
            }
            catch (InvalidOperationException e)
            {
                Console.Error.WriteLine($"preview {stem}: {e.Message}"); // Slice 808 B: a stub picture fails the package, naming the file only
                failed++;
            }
        }

        foreach ((string language, int packVersion) in PreviewPack.ParsePacks(packs).OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            try
            {
                WriteAudio(book, stem, cut, language, packVersion, folder);
            }
            catch (Exception e) when (e is InvalidOperationException or IOException or System.Text.Json.JsonException)
            {
                Console.Error.WriteLine($"preview {stem} [{language}]: {e.Message}");
                failed++;
            }
        }

        return failed == 0 ? 0 : 1;
    }

    private static void WriteAudio(BookFolder book, string stem, Story cut, string language, int packVersion, string folder)
    {
        AudioPackRecord record = AudioPacks.RecordsIn(book.Dir).GetValueOrDefault(language)
            ?? throw new InvalidOperationException("the book has no audio pack record for this language");
        if (record.Version != packVersion)
        {
            throw new InvalidOperationException($"the committed pack is v{record.Version}, the list has v{packVersion}: the pack step owns that, no preview sound is built from it");
        }

        (byte[] manifest, IReadOnlyList<string> clips, IReadOnlyList<int> mismatches) = CutAudio(book, stem, cut, language);
        if (mismatches.Count > 0)
        {
            throw new InvalidOperationException($"the manifest's hash differs from the cut at position(s) {string.Join(", ", mismatches.Take(5))}: the pack is stale against the text");
        }

        string clipsFolder = AudioPacks.ClipsFolderOf(book, language);
        foreach (string clip in clips)
        {
            string path = Path.Combine(clipsFolder, clip);
            if (!File.Exists(path) || AudioPacks.IsLfsPointer(path))
            {
                throw new InvalidOperationException($"the clip {clip} is not there (fetch the clips preview-needs lists)");
            }
        }

        string zip = Path.Combine(folder, PreviewPack.AudioFileName(language, packVersion));
        PreviewPack.WriteAudioZip(zip, clipsFolder, manifest, clips, record.ZipFields); // Slice 800: the fields the published zip carries, not the listed ones
        Console.WriteLine($"built {stem} preview audio {language} v{packVersion} ({new FileInfo(zip).Length} bytes)");
    }
}
