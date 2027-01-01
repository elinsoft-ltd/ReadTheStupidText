using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using DinoReader.Core;
using Sirous.Reading.Domain.Reading;

namespace DinoReader.BookBuilder;

/// <summary>
/// Slice 687: one entry of <c>fa-forbidden.json</c>: the word, the word to write instead, the owner's words with their date, and the books that still hold it (the list only shrinks).
/// Slice 719: <paramref name="Forms"/> are other written forms that count as the word («پارس می‌کرد»), and <paramref name="WholeWord"/> leaves longer words that only hold its letters alone («بحرین»).
/// </summary>
internal sealed record ForbiddenWord(string Word, string Use, string Quote, string Date, string[] AllowedIn, string[]? Forms = null, bool WholeWord = false);

/// <summary>The commands of the book builder (Slice 157): <c>build</c>, <c>check</c>, <c>stamp</c> and <c>dump-pieces</c>.</summary>
internal static class BookCommands
{
    /// <summary>The exit code of <c>build --live</c> when it skipped an invalid store book but built the valid ones: the publish-store job still uploads those, then fails naming the bad book.</summary>
    public const int SkippedBooksExitCode = 2;

    /// <summary>Writes <c>artifacts/store/&lt;id&gt;/{meta.json, cover.jpg, story-v&lt;n&gt;.dino}</c> for every store book (or the named ones), the same for the starters, and rewrites each
    /// committed starter whose content changed. Returns the exit code.</summary>
    public static async Task<int> BuildAsync(IReadOnlyList<string> stems, string? livePath = null)
    {
        IReadOnlyList<BookFolder> chosen = Choose(stems);
        IReadOnlyDictionary<string, LiveEntry>? live = livePath is null ? null : StoreVersioning.Read(livePath);
        // publish-store runs no test suite: this is its gate (Slice 239). An invalid book is skipped and named, the valid ones still build.
        Dictionary<string, IReadOnlyList<string>> invalid = livePath is null ? [] : new(StoreValidation.ProblemsByBook(chosen.Where(b => b.Info.Kind == BookKind.Store), includeAudio: true));
        AddFarsiProblems(chosen, invalid);
        ReportInvalid(invalid);
        var failed = new Dictionary<string, IReadOnlyList<string>>();

        await StarterBuilder.InScratchAsync(async library =>
        {
            foreach (BookFolder book in chosen.Where(b => b.Info.Kind == BookKind.Store && !invalid.ContainsKey(b.Stem)))
            {
                StoreStorySpec spec = StoreVersioning.Versioned(book, live);
                if (await TryWriteStoreBookAsync(book, spec, library) is { } problem)
                {
                    failed[book.Stem] = [problem]; // Slice 375 B (review #3): one book that cannot build (say its high-res pack disagrees with the standard one) is named and skipped, the others still go
                    continue;
                }

                Console.WriteLine($"built {book.Stem} v{spec.Version}");
            }

            foreach (var (fileName, story) in await StarterBuilder.BuildAllAsync(library, name => chosen.Any(b => b.FileName == name && !invalid.ContainsKey(b.Stem))))
            {
                BookFolder book = chosen.Single(b => b.FileName == fileName);
                if (HighResProblemsOf(book) is { Count: > 0 } highResProblems)
                {
                    failed[book.Stem] = highResProblems; // Slice 422: a starter with a complete high-res set is never built standard only, nor with a bad picture
                    continue;
                }

                // The committed starter is written first: the high-res pack overwrites the library's pictures with the print-size ones.
                bool rewritten = await WriteCommittedStarterAsync(story, fileName, library, book.Info.Version);
                StoreStorySpec starterSpec = StoreBuilder.StarterEntries[fileName].ToSpec(story, book.Info.Version) with { LiveBytes = LiveBytesOf(book, live), LiveHdBytes = LiveHdBytesOf(book, live) }; // Slice 260: a starter at the live version keeps the live size, like a store book
                if (await TryWriteStarterPackageAsync(book, story, starterSpec, library) is { } packageProblem)
                {
                    failed[book.Stem] = [packageProblem]; // Slice 422 (review #1): a starter whose high-res pack disagrees with the standard one is named and skipped like a store book
                    continue;
                }

                Console.WriteLine($"built {book.Stem} v{book.Info.Version}{(rewritten ? " (rewrote the committed starter)" : string.Empty)}");
            }
        });
        foreach (BookFolder book in chosen.Where(b => !invalid.ContainsKey(b.Stem) && !failed.ContainsKey(b.Stem)))
        {
            ReaderCompatibility.WriteBookFields(book); // Slice 641: after the committed starter, whose write of book.json starts from the loaded copy
        }

        ReportInvalid(failed);
        return invalid.Count == 0 && failed.Count == 0 ? 0 : SkippedBooksExitCode;
    }

    // The problem text when the store book could not be written (null when it was); its half-written packages are deleted so the upload never picks them up.
    internal static async Task<string?> TryWriteStoreBookAsync(BookFolder book, StoreStorySpec spec, FileStoryLibrary library)
    {
        try
        {
            await StoreBuilder.WriteStoryAsync(spec, library);
            return null;
        }
        catch (Exception e) when (e is InvalidOperationException or JsonException or IOException or InvalidDataException)
        {
            DeleteHalfWrittenPackages(spec);
            return $"{book.Stem} did not build: {e.Message}";
        }
    }

    // Slice 658: a build that failed before it made the store folder has nothing to delete; File.Delete would throw DirectoryNotFoundException and hide the real error.
    private static void DeleteHalfWrittenPackages(StoreStorySpec spec)
    {
        string folder = Path.Combine(StoreBuilder.StoreFolder(), spec.Id);
        if (!Directory.Exists(folder))
        {
            return;
        }

        File.Delete(Path.Combine(folder, StoreBuilder.PackageFileName(spec.Version)));
        File.Delete(Path.Combine(folder, HighResPack.HdPackageFileName(spec.Version)));
        File.Delete(Path.Combine(folder, QuickPack.QuickPackageFileName(spec.Version)));
        InsidePictures.DeleteStale(folder);
    }

    // The problem text when the starter's store packages could not be written (null when they were); half-written packages are deleted so the upload never picks them up.
    private static async Task<string?> TryWriteStarterPackageAsync(BookFolder book, Story story, StoreStorySpec spec, FileStoryLibrary library)
    {
        try
        {
            await StoreBuilder.WritePackageAsync(story, spec, library, book.CoverThumbPath, HighResPack.Find(book), QuickPack.Find(book), InsidePictures.Find(book)); // Slice 648 A3: a starter publishes its inside pictures like a store book
            return null;
        }
        catch (Exception e) when (e is InvalidOperationException or JsonException or IOException or InvalidDataException)
        {
            DeleteHalfWrittenPackages(spec);
            return $"{book.Stem} did not build: {e.Message}";
        }
    }

    private static long? LiveBytesOf(BookFolder book, IReadOnlyDictionary<string, LiveEntry>? live) =>
        live is not null && live.TryGetValue(book.Info.Id, out LiveEntry? entry) && entry.Version == book.Info.Version ? entry.Bytes : null;

    private static IReadOnlyList<string> HighResProblemsOf(BookFolder book) =>
        HighResPack.UnpulledProblem(book) is { } unpulled ? [unpulled] : HighResPack.GateProblems(book);

    private static long? LiveHdBytesOf(BookFolder book, IReadOnlyDictionary<string, LiveEntry>? live) =>
        live is not null && live.TryGetValue(book.Info.Id, out LiveEntry? entry) && entry.Version == book.Info.Version ? entry.HdBytes : null;

    /// <summary>Slice 246 B2: packs the clips folder of one store book or starter language (see <see cref="AudioPacks"/>) beside the book's store folder and prints the version it was built as.</summary>
    public static int BuildAudio(string stem, string language, string? clipsFolder)
    {
        BookFolder book = Books.Folder(stem); // store books and the four starters (Slice 258): both are served by the store route under their id
        string clips = clipsFolder ?? AudioPacks.ClipsFolderOf(book, language);
        BookSchema schema = File.Exists(Path.Combine(clips, AudioPacks.ManifestFile)) ? ReaderCompatibility.SchemaOf(book, language, clips) : new BookSchema(ReaderSchema.Version, []);
        AudioPackRecord record = AudioPacks.Build(book, language, clips, StoreBuilder.StoreFolder(), schema);
        ReaderCompatibility.WriteBookFields(book);
        Console.WriteLine($"built {stem} audio {language} v{record.Version} ({record.Bytes} bytes)");
        return 0;
    }

    /// <summary>Slice 558: <c>check &lt;stem&gt; --stage text|pictures|audio</c>: the publish job's checks for one book, up to that stage, printing the same problem lines; exit 1 when there is any.</summary>
    public static int CheckStage(IReadOnlyList<string> stems, string? stageName)
    {
        if (stems.Count != 1 || StoreValidation.ParseStage(stageName) is not { } stage)
        {
            Console.Error.WriteLine("check --stage needs one book and a stage: check <stem> --stage text|pictures|audio");
            return 1;
        }

        BookFolder book = Books.Folder(stems[0]);
        List<string> problems = StoreValidation.StageProblems(book, stage).ToList();
        problems.AddRange(IdProblems().Where(p => p.Contains(book.Info.Id)));
        problems.AddRange(GlossaryProblems(book));
        problems.ForEach(p => Console.Error.WriteLine(p));
        Console.WriteLine(problems.Count == 0 ? $"{book.Stem} passes the {stageName!.ToLowerInvariant()} stage." : $"{book.Stem}: {problems.Count} problem(s) at the {stageName!.ToLowerInvariant()} stage.");
        return problems.Count == 0 ? 0 : 1;
    }

    /// <summary>Fails (exit code 1) when a starter's content differs from its stored hash (raise its version with <c>stamp</c>), a committed starter differs from what its folder builds, or a store
    /// book does not build or lacks a title in a language. A store book needs no stamp (Slice 239).</summary>
    public static async Task<int> CheckAsync()
    {
        var problems = new List<string>();
        problems.AddRange(CheckHashes());
        problems.AddRange(CheckIds());
        problems.AddRange(CheckBackCovers());
        problems.AddRange(CheckStoreBooksBuild());
        problems.AddRange(CheckStoreTitles());
        problems.AddRange(CheckFarsiGlossary());
        problems.AddRange(await CheckHighResAsync());
        problems.AddRange(await CheckStartersAsync());
        problems.AddRange(SpeakerFirstLines.CheckBooks(Books.All, strict: true, SpeakerFirstLines.Baseline()));
        problems.ForEach(p => Console.Error.WriteLine(p));
        Console.WriteLine(problems.Count == 0 ? $"All {Books.All.Count} books are current." : $"{problems.Count} problem(s).");
        return problems.Count == 0 ? 0 : 1;
    }

    /// <summary>Raises the version of each named book whose content changed and stores the new hash. A book with no stored hash yet (new) keeps its version. <paramref name="keepVersion"/> only refreshes
    /// the hash (one-off seeding); <c>check</c> still fails a content change that did not raise the version above <c>origin/main</c>'s.</summary>
    public static int Stamp(IReadOnlyList<string> stems, bool keepVersion)
    {
        foreach (BookFolder book in Choose(stems))
        {
            if (book.Info.Kind == BookKind.Store)
            {
                Console.WriteLine($"{book.Stem}: a store book needs no stamp (publish-store versions it from its content hash)");
                continue;
            }

            string hash = BookHash.Of(book);
            if (hash == book.Info.ContentHash && !keepVersion)
            {
                Console.WriteLine($"{book.Stem}: unchanged, still v{book.Info.Version}");
                continue;
            }

            bool firstStamp = string.IsNullOrEmpty(book.Info.ContentHash);
            int version = keepVersion || firstStamp ? book.Info.Version : book.Info.Version + 1;
            Books.WriteInfo(book.Dir, book.Info with { Version = version, ContentHash = hash });
            Console.WriteLine($"{book.Stem}: v{version}");
        }

        return 0;
    }

    /// <summary>Writes <c>translations/pieces.json</c> for every book (or the named ones): the distinct piece texts, in story order, that need a translation.</summary>
    public static async Task<int> DumpPiecesAsync(IReadOnlyList<string> stems)
    {
        var options = new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        await StarterBuilder.InScratchAsync(async library =>
        {
            foreach (BookFolder book in Choose(stems))
            {
                Story story = await BareStoryAsync(book, library);
                Directory.CreateDirectory(book.TranslationsPath);
                await File.WriteAllTextAsync(Path.Combine(book.TranslationsPath, BookFolder.PiecesFile), JsonSerializer.Serialize(StoryPieces.TranslatablePieceTexts(story), options));
            }
        });
        return 0;
    }

    private static async Task<Story> BareStoryAsync(BookFolder book, FileStoryLibrary library) =>
        book.Stem == StarterBuilder.GoodEnoughStem
            ? await StarterBuilder.BuildGoodEnoughAsync(library)
            : StarterBuilder.Build(book.Info.Id, book.Info.Title, book.Text!, book.Info.Colour);

    private static IReadOnlyList<BookFolder> Choose(IReadOnlyList<string> stems) =>
        stems.Count == 0 ? Books.All : stems.Select(Books.Folder).ToList();

    private static IEnumerable<string> CheckHashes()
    {
        foreach (BookFolder book in Books.Starters)
        {
            if (BookHash.Of(book) != book.Info.ContentHash)
            {
                yield return $"raise the version of {book.Stem}: its content changed since v{book.Info.Version} (run: dotnet run --project tools/dino/DinoReader.BookBuilder -- stamp {book.Stem})";
            }
            else if (GitBaseline.VersionProblem(book.Stem, book.Info, GitBaseline.Of(book.Stem)) is { } problem)
            {
                yield return problem;
            }
        }
    }

    private static void ReportInvalid(IReadOnlyDictionary<string, IReadOnlyList<string>> invalid)
    {
        foreach ((string stem, IReadOnlyList<string> problems) in invalid)
        {
            Console.Error.WriteLine($"::error::store book {stem} is invalid and was skipped (not built, not uploaded): {string.Join("; ", problems)}");
        }
    }

    private static IEnumerable<string> CheckIds() => IdProblems();

    /// <summary>Slice 359: every book except Good Enough (its pictures are being redrawn, Slice 350 E) has a <c>back-cover.jpg</c>.</summary>
    private static IEnumerable<string> CheckBackCovers() =>
        Books.All.SelectMany(b => BackCoverProblems(b.Stem, b.BackCoverPath, b.Info.BackCover is not null));

    /// <summary>The problem with a book's back-cover picture: missing (Good Enough alone may lack it), not a JPEG, not 3:4 (the reader frames it 3:4), or present while book.json has no credit
    /// fields (<paramref name="hasCredits"/> false: the picture would never be packed or shown); null when it is fine.</summary>
    public static string? BackCoverProblem(string stem, string path, bool hasCredits = true) =>
        BackCoverProblems(stem, path, hasCredits) is { Count: > 0 } problems ? string.Join("; ", problems) : null;

    /// <summary>Every problem with a book's back cover, not only the first: lost credit fields (with or without a picture: the book would show no back cover), a missing, non-JPEG or mis-shaped picture.</summary>
    public static IReadOnlyList<string> BackCoverProblems(string stem, string path, bool hasCredits = true)
    {
        var problems = new List<string>();
        if (!hasCredits)
        {
            problems.Add($"{stem}'s book.json has no credit fields (storyBy, retold, illustration, month), so it shows no back cover and a back-cover.jpg would never be packed or shown");
        }

        if (!File.Exists(path))
        {
            if (stem != StarterBuilder.GoodEnoughStem)
            {
                problems.Add($"{stem} has no back-cover.jpg (every book needs a drawn back cover, Slice 359)");
            }

            return problems;
        }

        problems.AddRange(PictureProblems(stem, path));
        return problems;
    }

    private static IEnumerable<string> PictureProblems(string stem, string path)
    {
        byte[] head = new byte[JpegMagic.Length];
        using (FileStream stream = File.OpenRead(path))
        {
            if (stream.Read(head, 0, head.Length) != head.Length || !head.AsSpan().SequenceEqual(JpegMagic))
            {
                return [$"{stem}/back-cover.jpg is not a JPEG"];
            }
        }

        return AspectProblem(stem, path) is { } problem ? [problem] : [];
    }

    private static string? AspectProblem(string stem, string path)
    {
        if (JpegSize.Of(path) is not { } size)
        {
            return $"{stem}/back-cover.jpg has no readable size";
        }

        double aspect = (double)size.Width / size.Height;
        return Math.Abs(aspect - BackCoverAspect) <= BackCoverAspectTolerance ? null : $"{stem}/back-cover.jpg is {size.Width}x{size.Height}, not 3:4 (the reader frames it 3:4 and would crop it)";
    }

    private const double BackCoverAspect = 0.75;
    private const double BackCoverAspectTolerance = 0.01;

    private static readonly byte[] JpegMagic = [0xFF, 0xD8, 0xFF];

    internal static IEnumerable<string> IdProblems() =>
        Books.All.GroupBy(b => b.Info.Id).Where(g => g.Count() > 1).Select(g => $"the books {string.Join(", ", g.Select(b => b.Stem))} share the id {g.Key}");

    /// <summary>The problem with a store book's <c>titles.json</c>: missing, or not a non-blank title for exactly every other language; null when it is fine.</summary>
    public static string? TitlesProblem(string stem, IReadOnlyDictionary<string, string>? titles)
    {
        if (titles is null)
        {
            return $"{stem} has no titles.json (its title in every other language, so the app needs no row for it)";
        }

        string[] expected = UiLanguage.Supported.Where(code => code != UiLanguage.English).ToArray();
        string[] bad = expected.Where(code => !titles.TryGetValue(code, out string? title) || string.IsNullOrWhiteSpace(title)).Concat(titles.Keys.Except(expected)).ToArray();
        return bad.Length == 0 ? null : $"{stem}/titles.json needs a title for exactly the other languages (problem: {string.Join(",", bad)})";
    }

    /// <summary>Slice 490: the Farsi words the voice misreads without a short-vowel mark, as (plain form, written form). Mirrors the table in
    /// <c>.claude/skills/dino-storytelling/farsi-vowel-glossary.md</c>; add a row to both when the user reports a misread word.</summary>
    internal static readonly IReadOnlyList<(string Plain, string Written)> FarsiGlossary =
        [("کشتی", "کَشتی"), ("گنده", "گُنده")];

    private const string FarsiTranslationFile = "fa.json";

    private static Dictionary<string, string>? ReadFarsiTable(string faJson, out string? error)
    {
        try
        {
            error = null;
            Dictionary<string, string> table = JsonSerializer.Deserialize<Dictionary<string, string>>(faJson) ?? [];
            if (table.Values.Any(v => v is null))
            {
                error = "a value is null";
                return null;
            }

            return table;
        }
        catch (JsonException e)
        {
            // no-fallback: the caller reports the malformed table as a check problem
            error = e.Message;
            return null;
        }
    }

    /// <summary>The glossary words that appear plain (without their mark) in a Farsi table, also inside compounds such as <c>کشتی‌ها</c>; one line per word.</summary>
    internal static IEnumerable<string> GlossaryProblems(string stem, string faJson)
    {
        Dictionary<string, string>? table = ReadFarsiTable(faJson, out string? error);
        if (table is null)
        {
            yield return $"{stem}/translations/{FarsiTranslationFile} is not a plain table of strings ({error}); the Farsi vowel glossary could not be checked";
            yield break;
        }

        string text = string.Join("\n", table.Values);
        foreach (var (plain, written) in FarsiGlossary.Where(g => text.Contains(g.Plain, StringComparison.Ordinal)))
        {
            int count = table.Values.Count(v => v.Contains(plain, StringComparison.Ordinal));
            yield return $"{stem}/translations/{FarsiTranslationFile} writes {plain} plain in {count} line(s); write it as {written} (the Farsi vowel glossary, Slice 490)";
        }
    }

    /// <summary>Slice 687: the Farsi files a forbidden word is searched in; the vowel glossary reads only <see cref="FarsiTranslationFile"/>.</summary>
    private static readonly string[] FarsiFiles = [FarsiTranslationFile, "fa.speak.json", "fa.marks.json"];

    /// <summary>Slice 687: the words the owner forbade in every book, from the story skill's <c>fa-forbidden.json</c>.</summary>
    internal static IReadOnlyList<ForbiddenWord> ForbiddenWords() =>
        JsonSerializer.Deserialize<ForbiddenWord[]>(File.ReadAllText(Path.Combine(Books.RepoRoot(), ".claude", "skills", "create-dino-story", "fa-forbidden.json")), Books.JsonOptions) ?? [];

    private static IReadOnlyList<(string File, string Json)> FarsiFilesOf(BookFolder book) =>
        FarsiFiles.Select(name => (File: name, Path: Path.Combine(book.TranslationsPath, name)))
            .Where(f => File.Exists(f.Path))
            .Select(f => (f.File, File.ReadAllText(f.Path)))
            .ToList();

    /// <summary>Every Farsi word problem of a book: the vowel glossary and the forbidden words (Slice 687).</summary>
    internal static IEnumerable<string> GlossaryProblems(BookFolder book) => GlossaryProblems(book.Stem, FarsiFilesOf(book), ForbiddenWords());

    internal static IEnumerable<string> GlossaryProblems(string stem, IReadOnlyList<(string File, string Json)> files, IReadOnlyList<ForbiddenWord> forbidden) =>
        files.Where(f => f.File == FarsiTranslationFile).SelectMany(f => GlossaryProblems(stem, f.Json))
            .Concat(files.Count == 0 ? [] : ForbiddenListProblems(stem, forbidden))
            .Concat(files.SelectMany(f => ForbiddenProblems(stem, f.File, f.Json, forbidden.Where(w => MissingFieldOf(w) is null).ToList())));

    /// <summary>Whether any Farsi file of the book holds the word, whatever <see cref="ForbiddenWord.AllowedIn"/> says.</summary>
    internal static bool Holds(BookFolder book, ForbiddenWord forbidden) =>
        FarsiFilesOf(book).Any(f => LinesHolding(JsonLines(f.Json), forbidden) > 0);

    // Slice 719: a half-written entry is a problem line that names it, never an exception and never an empty pattern that matches every line.
    private static IEnumerable<string> ForbiddenListProblems(string stem, IReadOnlyList<ForbiddenWord> forbidden) =>
        forbidden.Select((entry, i) => (Number: i + 1, Missing: MissingFieldOf(entry)))
            .Where(e => e.Missing is not null)
            .Select(e => $"{stem}: entry {e.Number} of fa-forbidden.json has no {e.Missing}; that forbidden word was not checked");

    // The list is hand-written JSON, so any field may be missing whatever the record's types say.
    private static string? MissingFieldOf(ForbiddenWord? entry) =>
        IsBlank(entry?.Word) ? "word"
        : IsBlank(entry!.Use) ? "use"
        : entry.AllowedIn is null ? "allowedIn"
        : null;

    private static bool IsBlank(string? text) => text is null || !Bare(text).Any(char.IsLetter);

    private static IEnumerable<string> ForbiddenProblems(string stem, string file, string json, IReadOnlyList<ForbiddenWord> forbidden)
    {
        IReadOnlyList<string> lines;
        try
        {
            lines = JsonLines(json);
        }
        catch (JsonException e)
        {
            // no-fallback: reported as a check problem
            return [$"{stem}/translations/{file} is not JSON ({e.Message}); the forbidden Farsi words could not be checked"];
        }

        return forbidden.Where(f => !f.AllowedIn.Contains(stem))
            .Select(f => (Forbidden: f, Count: LinesHolding(lines, f)))
            .Where(hit => hit.Count > 0)
            .Select(hit => $"{stem}/translations/{file} holds the forbidden word {hit.Forbidden.Word} in {hit.Count} line(s); write {hit.Forbidden.Use} instead (fa-forbidden.json, Slice 687)")
            .ToList();
    }

    private static IReadOnlyList<string> JsonLines(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return LinesOf(document.RootElement, string.Empty).ToList();
    }

    // One line per value, with the keys that lead to it: a forbidden word counts in a key too.
    private static IEnumerable<string> LinesOf(JsonElement element, string keys) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().SelectMany(p => LinesOf(p.Value, $"{keys}\n{p.Name}")),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(v => LinesOf(v, keys)),
        _ => [$"{keys}\n{element}"],
    };

    // A line that holds the word in two forms counts once.
    private static int LinesHolding(IReadOnlyList<string> lines, ForbiddenWord forbidden)
    {
        Regex[] forms = [.. new[] { forbidden.Word }.Concat(forbidden.Forms ?? []).Where(form => !IsBlank(form))
            .SelectMany(form => SpellingsOf(Bare(form))).Select(spelling => RegexOf(spelling, forbidden.WholeWord))];
        return lines.Select(Bare).Count(line => forms.Any(f => f.IsMatch(line)));
    }

    // Slice 719: the endings a whole word may carry with no gap (plural «ها», then «ی», «م», «رو» and the like). A bare «ه» or «ن» is not one: «شرشره» (streamer) and «بحرین» are other words.
    private const string FarsiEnding = "(?:ها)?(?:ی|یی|ای|م|ت|ش|ام|ات|اش|مون|تون|شون|مان|تان|شان|یم|ید|ند|رو|و)?";

    // Slice 750 part F: a compound that ends in one of these verb parts («شرشرکنان», «قاق‌کنان») still holds the word; the tail is a closed list, so a longer word that only holds the letters («شرشره», «بحرین») stays allowed.
    private const string FarsiCompoundTail = @"(?:\u200C*(?:کنان|زنان|کردن|کرد|کن|زدن|زد))?";

    // A long made-up chain of one letter can make the whole-word pattern backtrack heavily; a match that takes longer than this throws instead of hanging the check (Slice 794).
    private static readonly TimeSpan RegexMatchTimeout = TimeSpan.FromSeconds(5);

    // A whole word also counts when a letter is stretched for effect («شرررر»): each letter may repeat. A phrase of a non-whole entry keeps its exact letters.
    private static Regex RegexOf(string spelling, bool wholeWord) =>
        new(wholeWord ? $@"(?<!\p{{L}})(?:{PatternOf(spelling, stretched: true)})+{FarsiEnding}{FarsiCompoundTail}(?!\p{{L}})" : PatternOf(spelling, stretched: false), RegexOptions.CultureInvariant, RegexMatchTimeout);

    // A gap between the parts of a phrase may be typed as a space, a zero-width non-joiner (U+200C) or nothing; inside a part a stray U+200C is ignored.
    private static string PatternOf(string spelling, bool stretched) =>
        string.Join(@"[\s\u200C]*", spelling.Split([' ', '\u200C'], StringSplitOptions.RemoveEmptyEntries)
            .Select(part => string.Join(@"\u200C*", part.Select(c => Regex.Escape(c.ToString()) + (stretched ? "+" : string.Empty)))));

    // The text as a forbidden word is compared: no vowel marks, and the Arabic yeh, alef maksura and kaf an Arabic keyboard types written as the Farsi letters (Slice 719).
    private static string Bare(string text) =>
        WithoutVowelMarks(text).Replace('\u064A', '\u06CC').Replace('\u0649', '\u06CC').Replace('\u0643', '\u06A9');

    // A doubled sound word («شرشر») is also written as its two halves («شر شر»). Only the gaps inside a forbidden word are loose: the text keeps its spaces.
    private static IEnumerable<string> SpellingsOf(string bare)
    {
        yield return bare;
        string half = bare[..(bare.Length / 2)];
        if (bare == half + half)
        {
            yield return $"{half} {half}";
        }
    }

    // Drops what changes how a word is written but not which word it is: the short-vowel marks, the sukun and the other combining marks of the
    // Arabic script and the stretch line (U+0640). The zero-width non-joiner stays: PatternOf handles it.
    internal static string WithoutVowelMarks(string text) =>
        new(text.Where(c => c is not ((>= '\u064B' and <= '\u065F') or '\u0670' or '\u0640')).ToArray());

    private static void AddFarsiProblems(IEnumerable<BookFolder> books, Dictionary<string, IReadOnlyList<string>> invalid)
    {
        foreach (BookFolder book in books)
        {
            if (GlossaryProblems(book).ToList() is { Count: > 0 } problems)
            {
                invalid[book.Stem] = [.. invalid.GetValueOrDefault(book.Stem, []), .. problems];
            }
        }
    }

    private static IEnumerable<string> CheckFarsiGlossary() => Books.All.SelectMany(GlossaryProblems);

    private static IEnumerable<string> CheckStoreTitles() =>
        Books.StoreOnly.Select(b => TitlesProblem(b.Stem, b.Titles)).OfType<string>();

    /// <summary>Slice 375 B, Slice 422: every book with a complete <c>high-res/</c> set has JPEG, 3:4 pictures; a store book builds a high-res pack that carries the same text, audio list and version as its
    /// standard pack (a starter's pair is proved in <see cref="CheckStartersAsync"/>).</summary>
    private static async Task<IReadOnlyList<string>> CheckHighResAsync()
    {
        var problems = new List<string>();
        foreach (BookFolder book in Books.All.Where(b => b.Text is not null || File.Exists(b.LinesPath)))
        {
            if (HighResPack.Find(book) is not { HasPointers: false } files)
            {
                continue; // none, or not pulled (a unit-test checkout): publish-store fails such a book itself (StoreValidation)
            }

            problems.AddRange(HighResPack.PictureProblems(book.Stem, files));
            if (book.Info.Kind == BookKind.Store && await PackPairProblemAsync(book) is { } problem)
            {
                problems.Add(problem);
            }
        }

        return problems;
    }

    private static async Task<string?> PackPairProblemAsync(BookFolder book)
    {
        string? previous = StoreBuilder.OutputFolder;
        string folder = Path.Combine(Path.GetTempPath(), "dino-check-hd-" + Guid.NewGuid().ToString("N"));
        StoreBuilder.OutputFolder = folder;
        try
        {
            await StarterBuilder.InScratchAsync(library => StoreBuilder.WriteStoryAsync(book.ToSpec(), library));
            string storeFolder = Path.Combine(folder, book.Info.Id);
            bool both = File.Exists(Path.Combine(storeFolder, StoreBuilder.PackageFileName(book.Info.Version))) && File.Exists(Path.Combine(storeFolder, HighResPack.HdPackageFileName(book.Info.Version)));
            return both ? null : $"{book.Stem} has a complete high-res/ folder but no high-res pack was built beside the standard one";
        }
        catch (Exception e) when (e is InvalidOperationException or JsonException or IOException or InvalidDataException)
        {
            return $"{book.Stem}: {e.Message}";
        }
        finally
        {
            StoreBuilder.OutputFolder = previous;
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    private static IEnumerable<string> CheckStoreBooksBuild()
    {
        foreach (BookFolder book in Books.StoreOnly.Where(b => b.Text is not null))
        {
            string? problem = TryBuild(() => StarterBuilder.WithTranslations(
                StarterBuilder.WithPictures(StarterBuilder.Build(book.Info.Id, book.Info.Title, book.Text!, book.Info.Colour), StarterBuilder.PictureFilesOf(book.Stem)), book.Stem));
            if (problem is not null)
            {
                yield return $"{book.Stem} does not build: {problem}";
            }
        }
    }

    private static string? TryBuild(Action build)
    {
        try
        {
            build();
            return null;
        }
        catch (Exception e) when (e is InvalidOperationException or JsonException or IOException)
        {
            return e.Message;
        }
    }

    private static async Task<IReadOnlyList<string>> CheckStartersAsync()
    {
        var problems = new List<string>();
        await StarterBuilder.InScratchAsync(async library =>
        {
            IReadOnlyList<(string FileName, Story Story)> stories;
            try
            {
                stories = await StarterBuilder.BuildAllAsync(library);
            }
            catch (Exception e) when (e is InvalidOperationException or JsonException or IOException)
            {
                problems.Add($"the starters do not build: {e.Message}");
                return;
            }

            foreach (var (fileName, story) in stories)
            {
                BookFolder book = Books.Starters.Single(b => b.FileName == fileName);
                string built = await WriteTempPackageAsync(story, library, book.Info.Version);
                string committed = Path.Combine(StarterBuilder.StartersFolder(), fileName);
                if (!File.Exists(committed) || !PackageContent.Same(built, committed))
                {
                    problems.Add($"the committed starter {fileName} differs from content/dino/{book.Stem} (run: dotnet run --project tools/dino/DinoReader.BookBuilder -- build {book.Stem})");
                }

                File.Delete(built);
                if (await StarterPackPairProblemAsync(book, story, library) is { } pairProblem)
                {
                    problems.Add(pairProblem);
                }
            }
        });
        return problems;
    }

    // Slice 422: a starter with a complete, pulled high-res set builds a high-res pack beside its standard one (HighResPack.WriteAsync throws when the two disagree). Last, since it overwrites the library's pictures.
    private static async Task<string?> StarterPackPairProblemAsync(BookFolder book, Story story, FileStoryLibrary library)
    {
        if (HighResPack.Find(book) is not { HasPointers: false } files)
        {
            return null;
        }

        string? previous = StoreBuilder.OutputFolder;
        string folder = Path.Combine(Path.GetTempPath(), "dino-check-hd-" + Guid.NewGuid().ToString("N"));
        StoreBuilder.OutputFolder = folder;
        try
        {
            StoreStorySpec spec = StoreBuilder.StarterEntries[book.FileName].ToSpec(story, book.Info.Version);
            await StoreBuilder.WritePackageAsync(story, spec, library, book.CoverThumbPath, files, insidePictures: InsidePictures.Find(book));
            return File.Exists(Path.Combine(folder, book.Info.Id, HighResPack.HdPackageFileName(book.Info.Version))) ? null : $"{book.Stem} has a complete high-res/ folder but no high-res pack was built beside the standard one";
        }
        catch (Exception e) when (e is InvalidOperationException or JsonException or IOException or InvalidDataException)
        {
            return $"{book.Stem}: {e.Message}";
        }
        finally
        {
            StoreBuilder.OutputFolder = previous;
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    private static async Task<string> WriteTempPackageAsync(Story story, FileStoryLibrary library, int version)
    {
        string path = Path.Combine(Path.GetTempPath(), "dino-check-" + Guid.NewGuid().ToString("N") + ".dino");
        await StarterBuilder.WriteOneAsync(story, path, library, version);
        return path;
    }

    private static async Task<bool> WriteCommittedStarterAsync(Story story, string fileName, FileStoryLibrary library, int version)
    {
        Directory.CreateDirectory(StarterBuilder.StartersFolder());
        string target = Path.Combine(StarterBuilder.StartersFolder(), fileName);
        string built = await WriteTempPackageAsync(story, library, version);
        try
        {
            if (File.Exists(target) && PackageContent.Same(built, target))
            {
                return false;
            }

            File.Copy(built, target, overwrite: true);
            return true;
        }
        finally
        {
            File.Delete(built);
        }
    }
}

/// <summary>Compares two <c>.dino</c> packages by their entries (name and bytes), not by the zip's timestamps, so a rebuild of unchanged content counts as the same.</summary>
internal static class PackageContent
{
    public static bool Same(string a, string b)
    {
        Dictionary<string, string> first = Entries(a);
        Dictionary<string, string> second = Entries(b);
        return first.Count == second.Count && first.All(e => second.TryGetValue(e.Key, out string? other) && other == e.Value);
    }

    private static Dictionary<string, string> Entries(string path)
    {
        using ZipArchive zip = ZipFile.OpenRead(path);
        return zip.Entries.ToDictionary(e => e.FullName, e => Hash(e));
    }

    private static string Hash(ZipArchiveEntry entry)
    {
        using Stream stream = entry.Open();
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
