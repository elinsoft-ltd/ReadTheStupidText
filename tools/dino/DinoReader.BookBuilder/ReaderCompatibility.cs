using System.Text.Json;
using DinoReader.Core;

namespace DinoReader.BookBuilder;

/// <summary>A frozen reader: the schema version it stands for and the commit of the last reader of that version (<c>tools/dino/reader-schema/versions.json</c>).</summary>
internal sealed record ReaderBuild(int Version, string Commit);

internal sealed record ReaderList(ReaderBuild[] Readers);

/// <summary>What one reader found for one book and language: how many of the pieces it reads have their clip, and which have none.</summary>
internal sealed record ProbeResult(int Total, IReadOnlyList<int> Missing)
{
    public int Found => Total - Missing.Count;

    /// <summary>Slice 801: how many story sentences have no clip. A piece has its position (0 and up) as its number, a title, ending or now-story line a negative one (<see cref="FrozenReader.CountSpoken"/>).</summary>
    public int MissedSentences => Missing.Count(number => number >= 0);

    /// <summary>Slice 801: true when the whole story is heard; only a title, ending or now-story line may be missing, which the released apps pass over in silence.</summary>
    public bool ReadsTheStory => Found > 0 && MissedSentences == 0;
}

/// <summary>
/// Slice 641: which older readers still read a book language, decided by a real test. A version is listed only when its frozen reader finds the clip of every piece it splits
/// today's text into; the builder writes the result, never a person.
/// </summary>
internal static class ReaderCompatibility
{
    /// <summary>Slice 806 A2: every frozen reader is tested, reader 1 included; the newest 10 are listed (what <see cref="BookSchema"/> reads back).</summary>
    private const int FirstListed = 1;
    private const int MaxListed = 10;

    public static string VersionsFile => Path.Combine(Books.RepoRoot(), "tools", "dino", "reader-schema", "versions.json");

    public static IReadOnlyList<ReaderBuild> ReadersIn(string path) =>
        JsonSerializer.Deserialize<ReaderList>(File.ReadAllText(path), Books.JsonOptions)?.Readers ?? [];

    /// <summary>
    /// The rows of every version from 1 before <paramref name="current"/> (the newest 10), oldest first. <paramref name="allowed"/> keeps only the versions the app minimums still allow
    /// (<c>check-hidden-packs.mjs --print-allowed</c>); null keeps every one.
    /// </summary>
    public static IReadOnlyList<ReaderBuild> Previous(IReadOnlyList<ReaderBuild> readers, int current = ReaderSchema.Version, IReadOnlySet<int>? allowed = null) =>
        [.. readers.Where(r => r.Version < current && r.Version >= FirstListed && (allowed is null || allowed.Contains(r.Version)))
            .OrderByDescending(r => r.Version).Take(MaxListed).OrderBy(r => r.Version)];

    /// <summary>
    /// Whether <paramref name="written"/> (a pack record or <c>book.json</c>) says what the probe <paramref name="probed"/> finds. Records written before reader 1 was probed leave it out: that is an under-claim and passes.
    /// A written list naming a reader the probe does not find, or missing any reader other than 1, or another own number, does not.
    /// </summary>
    public static bool WrittenMatches(BookSchema probed, BookSchema written) =>
        probed.SchemaVersion == written.SchemaVersion
        && written.CompatibleVersions.All(probed.CompatibleVersions.Contains)
        && probed.CompatibleVersions.Except(written.CompatibleVersions).All(version => version == FirstListed);

    public static BookSchema SchemaFor(IReadOnlyList<ReaderBuild> previous, Func<ReaderBuild, ProbeResult> probe, int current = ReaderSchema.Version) =>
        new(current, [.. previous.Where(reader => probe(reader).Missing.Count == 0).Select(reader => reader.Version)]);

    /// <summary>
    /// Slice 801: every older reader of <c>versions.json</c> (not only the two versions back) that reads the whole story of a pack, oldest first. The store listing names them beside the pack's own strict list,
    /// so an app that has no pack yet still gets sound; the pack, its record and its version keep the strict list.
    /// </summary>
    public static IReadOnlyList<int> ReadersOfTheStory(IReadOnlyList<ReaderBuild> readers, Func<ReaderBuild, ProbeResult> probe, int current = ReaderSchema.Version) =>
        [.. readers.Where(r => r.Version < current).OrderBy(r => r.Version).Where(r => probe(r).ReadsTheStory).Select(r => r.Version)];

    /// <summary>The fields of one language of a book, from the frozen readers of every version before the current one; at version 1 there are none, so nothing is built or read.</summary>
    public static BookSchema SchemaOf(BookFolder book, string language, string clipsFolder) =>
        SchemaFor(Previous(ReadersIn(VersionsFile)), reader => FrozenReader.Probe(reader.Commit, book.Stem, language, clipsFolder));

    /// <summary>
    /// Writes <c>schema</c> into the book's <c>book.json</c> for every language with a sound pack: probed where the clips are pulled, else as the pack was built.
    /// A probed language whose pack says something else is named: <c>build-audio</c> makes the pack again (<c>check-schema</c> fails the publish until then).
    /// </summary>
    public static void WriteBookFields(BookFolder book)
    {
        IReadOnlyDictionary<string, AudioPackRecord> records = AudioPacks.RecordsIn(book.Dir);
        if (records.Count == 0)
        {
            return;
        }

        var fields = new SortedDictionary<string, BookSchema>(StringComparer.Ordinal);
        foreach ((string language, AudioPackRecord record) in records)
        {
            fields[language] = BuiltFields(book, language, record);
        }

        BookInfo info = Books.ReadInfo(book.Dir);
        if (!SameFields(info.Schema, fields))
        {
            Books.WriteInfo(book.Dir, info with { Schema = new Dictionary<string, BookSchema>(fields) });
        }
    }

    private static BookSchema BuiltFields(BookFolder book, string language, AudioPackRecord record)
    {
        BookSchema packed = record.Schema ?? BookSchema.Original;
        string clips = AudioPacks.ClipsFolderOf(book, language);
        string manifest = Path.Combine(clips, AudioPacks.ManifestFile);
        if (!File.Exists(manifest) || AudioPacks.IsLfsPointer(manifest))
        {
            return packed;
        }

        BookSchema probed = SchemaOf(book, language, clips);
        if (probed.SchemaVersion > BookSchema.Original.SchemaVersion && !WrittenMatches(probed, packed))
        {
            Console.Error.WriteLine($"{book.Stem} {language}: the sound pack was built with other schema fields; run build-audio {book.Stem} --lang {language}");
        }

        return probed;
    }

    private static bool SameFields(Dictionary<string, BookSchema>? written, SortedDictionary<string, BookSchema> fields) =>
        written is not null && written.Count == fields.Count && fields.All(f => written.TryGetValue(f.Key, out BookSchema? found) && found.Equals(f.Value));
}
