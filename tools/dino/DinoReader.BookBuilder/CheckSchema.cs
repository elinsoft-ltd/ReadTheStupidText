using System.Text.Json;
using DinoReader.Core;

namespace DinoReader.BookBuilder;

/// <summary>Slice 801: the older readers that read the whole story of one committed pack (<see cref="ReaderCompatibility.ReadersOfTheStory"/>), by the pack's version and size.</summary>
internal sealed record PackReaders(string Stem, string Id, string Language, int Version, long Bytes, IReadOnlyList<int> Readers);

/// <summary>
/// <c>check-schema [&lt;stem&gt;...] [--lang &lt;code&gt;] [--reader &lt;commit|tag&gt;] [--verdict &lt;file&gt;]</c> (Slice 641). With <c>--reader</c> it says what that one reader finds of each book language;
/// without it, it fails when a written compatibility list is not what the frozen readers of the previous versions find.
/// Slice 801: <c>--verdict</c> also writes which older readers read the whole story of each pack that passed; <c>publish-store-books.mjs</c> puts them into the store listing.
/// </summary>
internal static class CheckSchema
{
    public static int Run(IReadOnlyList<string> stems, string? language, string? reader, string? verdictPath = null, bool exact = false)
    {
        WriteVerdict(verdictPath, []); // a crash leaves a file that lists nothing, which the publisher refuses
        IReadOnlyList<BookFolder> books = stems.Count == 0 ? Books.All : [.. stems.Select(Books.Folder)];
        var verdict = new List<PackReaders>();
        int failed = 0;
        foreach (BookFolder book in books)
        {
            IReadOnlyDictionary<string, AudioPackRecord> records = AudioPacks.RecordsIn(book.Dir);
            foreach (string code in records.Keys.Where(k => language is null || k == language).Order(StringComparer.Ordinal))
            {
                bool passed = reader is null ? Written(book, code, records[code], verdictPath is null ? null : verdict, exact) : Probed(book, code, reader);
                failed += passed ? 0 : 1;
            }
        }

        WriteVerdict(verdictPath, verdict);
        Console.WriteLine(failed == 0 ? "check-schema passed." : $"check-schema: {failed} book language(s) failed.");
        return failed == 0 ? 0 : 1;
    }

    /// <summary>The file the publisher reads: <c>{"packs":[{"stem","id","language","version","bytes","readers":[1,2,3]}]}</c>.</summary>
    internal static string VerdictJson(IReadOnlyList<PackReaders> packs) => JsonSerializer.Serialize(new { packs }, JsonSerializerOptions.Web);

    private static void WriteVerdict(string? path, IReadOnlyList<PackReaders> packs)
    {
        if (path is not null)
        {
            File.WriteAllText(path, VerdictJson(packs));
        }
    }

    private static bool Probed(BookFolder book, string language, string reader)
    {
        ProbeResult found = FrozenReader.Probe(reader, book.Stem, language, AudioPacks.ClipsFolderOf(book, language));
        Console.WriteLine($"{book.Stem} {language}: reader {reader} found {found.Found} of {found.Total} clips");
        if (found.Missing.Count > 0)
        {
            Console.WriteLine($"  missing: {string.Join(", ", found.Missing)}");
        }

        return found.Missing.Count == 0;
    }

    // What the app is told (the pack record, which meta.json is made from) and what book.json says must both be what the probe finds.
    private static bool Written(BookFolder book, string language, AudioPackRecord record, List<PackReaders>? verdict, bool exact)
    {
        string clips = AudioPacks.ClipsFolderOf(book, language);
        var probes = new Dictionary<int, ProbeResult>();
        ProbeResult Probe(ReaderBuild build) => probes.TryGetValue(build.Version, out ProbeResult? known) ? known : probes[build.Version] = FrozenReader.Probe(build.Commit, book.Stem, language, clips);

        IReadOnlyList<ReaderBuild> readers = ReaderCompatibility.ReadersIn(ReaderCompatibility.VersionsFile);
        BookSchema probed = ReaderCompatibility.SchemaFor(ReaderCompatibility.Previous(readers), Probe);
        BookSchema packed = record.Schema ?? BookSchema.Original;
        BookSchema? inBook = book.Info.Schema?.GetValueOrDefault(language);
        bool passed = ReaderCompatibility.WrittenMatches(probed, packed) && (inBook is null || ReaderCompatibility.WrittenMatches(probed, inBook));
        Console.WriteLine($"{book.Stem} {language}: {(passed ? "passes" : "FAILS")}, reader {probed.SchemaVersion}, older [{string.Join(',', probed.CompatibleVersions)}]" +
            (passed ? string.Empty : $"; written: reader {packed.SchemaVersion}, older [{string.Join(',', packed.CompatibleVersions)}]; run build-audio and commit the result"));
        if (passed && exact && ExactProblem(language, record, probed, clips) is { } problem)
        {
            Console.WriteLine($"{book.Stem} {language}: FAILS, {problem}; run reader-fields {book.Stem}, push the content, commit content.lock"); // stem and language only: the log of a pull request run is public
            return false;
        }

        if (passed && verdict is not null)
        {
            var pack = new PackReaders(book.Stem, book.Info.Id, language, record.Version, record.Bytes, ReaderCompatibility.ReadersOfTheStory(readers, Probe));
            verdict.Add(pack);
            Console.WriteLine(StoryLine(pack, probes));
        }

        return passed;
    }

    /// <summary>
    /// Slice 840 C, <c>--exact</c>: the record is not what <c>build-audio</c> would write (the publisher then holds the book back as <c>&lt;book&gt;/record</c>), or the sound no longer matches it
    /// (pointer stubs are fine). Null when the record is exact. The text names no sentence.
    /// </summary>
    internal static string? ExactProblem(string language, AudioPackRecord record, BookSchema probed, string clips)
    {
        if (!ListedAsWritten(record, probed))
        {
            return "the pack record lists other readers than the frozen readers find";
        }

        return ReaderFields.SoundProblem(language, record, clips);
    }

    /// <summary>Whether listing <paramref name="record"/> with what the frozen readers find (<paramref name="probed"/>) changes nothing, as <c>build-audio</c> would write it. Pure.</summary>
    internal static bool ListedAsWritten(AudioPackRecord record, BookSchema probed) => record.Listed(probed).Equals(record);

    // Numbers only: the log of the publish job is public.
    private static string StoryLine(PackReaders pack, IReadOnlyDictionary<int, ProbeResult> probes)
    {
        IEnumerable<string> missing = probes.Where(p => !p.Value.ReadsTheStory).OrderBy(p => p.Key).Select(p => $"; reader {p.Key} misses {p.Value.MissedSentences} sentence(s)");
        return $"  the whole story is read by older [{string.Join(',', pack.Readers)}]{string.Concat(missing)}";
    }
}
