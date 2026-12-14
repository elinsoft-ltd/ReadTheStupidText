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
}

/// <summary>
/// Slice 641: which older readers still read a book language, decided by a real test. A version is listed only when its frozen reader finds the clip of every piece it splits
/// today's text into; the builder writes the result, never a person.
/// </summary>
internal static class ReaderCompatibility
{
    private const int VersionsBack = 2;

    public static string VersionsFile => Path.Combine(Books.RepoRoot(), "tools", "dino", "reader-schema", "versions.json");

    public static IReadOnlyList<ReaderBuild> ReadersIn(string path) =>
        JsonSerializer.Deserialize<ReaderList>(File.ReadAllText(path), Books.JsonOptions)?.Readers ?? [];

    /// <summary>The rows of the two versions before <paramref name="current"/>, oldest first.</summary>
    public static IReadOnlyList<ReaderBuild> Previous(IReadOnlyList<ReaderBuild> readers, int current = ReaderSchema.Version) =>
        [.. readers.Where(r => r.Version < current && r.Version >= current - VersionsBack).OrderBy(r => r.Version)];

    public static BookSchema SchemaFor(IReadOnlyList<ReaderBuild> previous, Func<ReaderBuild, ProbeResult> probe, int current = ReaderSchema.Version) =>
        new(current, [.. previous.Where(reader => probe(reader).Missing.Count == 0).Select(reader => reader.Version)]);

    /// <summary>The fields of one language of a book, from the frozen readers of the two previous versions; at version 1 there are none, so nothing is built or read.</summary>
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
        if (probed.SchemaVersion > BookSchema.Original.SchemaVersion && !probed.Equals(packed))
        {
            Console.Error.WriteLine($"{book.Stem} {language}: the sound pack was built with other schema fields; run build-audio {book.Stem} --lang {language}");
        }

        return probed;
    }

    private static bool SameFields(Dictionary<string, BookSchema>? written, SortedDictionary<string, BookSchema> fields) =>
        written is not null && written.Count == fields.Count && fields.All(f => written.TryGetValue(f.Key, out BookSchema? found) && found.Equals(f.Value));
}
