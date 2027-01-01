using DinoReader.Core;

namespace DinoReader.BookBuilder;

/// <summary>
/// Slice 800 A2: <c>reader-fields [&lt;stem&gt;...]</c>. After <c>ReaderSchema.Version</c> was raised, says in every pack record and in <c>book.json</c> which readers read each language, from the manifests alone:
/// no clip is fetched, no zip and no track is built, and no version, hash, size, listening length or take changes. A language is refused (named by book and language, never by text, and its fields are not written)
/// when a sentence or spoken line of today's code has no clip, or when the sound no longer is the one the record was made from.
/// </summary>
internal static class ReaderFields
{
    public static int Run(IReadOnlyList<string> stems)
    {
        IReadOnlyList<BookFolder> books = stems.Count == 0 ? Books.All : [.. stems.Select(Books.Folder)];
        int refused = 0;
        foreach (BookFolder book in books)
        {
            refused += UpdateBook(book);
        }

        Console.WriteLine(refused == 0 ? "reader-fields done." : $"reader-fields: {refused} book language(s) refused.");
        return refused == 0 ? 0 : 1;
    }

    private static int UpdateBook(BookFolder book)
    {
        IReadOnlyDictionary<string, AudioPackRecord> records = AudioPacks.RecordsIn(book.Dir);
        var accepted = new SortedDictionary<string, BookSchema>(StringComparer.Ordinal);
        int refused = 0;
        foreach ((string language, AudioPackRecord record) in records.OrderBy(r => r.Key, StringComparer.Ordinal))
        {
            (BookSchema? fields, string? reason) = Decide(book, language, record);
            if (fields is null)
            {
                Console.Error.WriteLine($"{book.Stem} {language}: refused, {reason}");
                refused++;
                continue;
            }

            accepted[language] = fields;
            AudioPackRecord listed = record.Listed(fields);
            if (!listed.Equals(record))
            {
                AudioPacks.SaveRecord(book.Dir, language, listed);
            }
        }

        WriteBookFields(book, accepted);
        return refused;
    }

    /// <summary>The fields of one language, or the reason it is refused.</summary>
    internal static (BookSchema? Fields, string? Reason) Decide(BookFolder book, string language, AudioPackRecord record)
    {
        string clips = AudioPacks.ClipsFolderOf(book, language);
        string manifest = Path.Combine(clips, AudioPacks.ManifestFile);
        if (!File.Exists(manifest) || AudioPacks.IsLfsPointer(manifest))
        {
            return (null, $"the manifest is not pulled: run {ContentHints.PullManifests}");
        }

        try
        {
            if (CoverageProblems(book, language, clips) is { } gaps)
            {
                return (null, gaps);
            }

            if (SoundProblem(language, record, clips) is { } moved)
            {
                return (null, moved);
            }

            return (ReaderCompatibility.SchemaOf(book, language, clips), null);
        }
        catch (Exception e) when (e is InvalidOperationException or IOException or System.Text.Json.JsonException or KeyNotFoundException)
        {
            return (null, $"could not be checked ({e.GetType().Name})"); // never e.Message: it may quote the book
        }
    }

    // Numbers only: a problem line can quote a sentence.
    private static string? CoverageProblems(BookFolder book, string language, string clips)
    {
        int gaps = AudioAlignment.LanguageProblems(book.Stem, SentenceDump.StoryOf(book.Stem), language, clips).Count();
        return gaps == 0 ? null : $"{gaps} gap(s) between the sound and today's text: run check-audio";
    }

    // Real clips: the content hash must be the record's. Pointers (or stubs) state their size: the stored zip those sizes make must be the record's size.
    internal static string? SoundProblem(string language, AudioPackRecord record, string clips)
    {
        IReadOnlyList<string> files = AudioPacks.PackFiles(clips, language, allowPointers: true);
        bool real = files.Skip(1).All(f => !AudioPacks.IsLfsPointer(Path.Combine(clips, f)));
        if (real && !AudioPacks.Matches(record, AudioPacks.ContentHash(clips, files)))
        {
            return "the sound changed since the pack record: run build-audio";
        }

        byte[] manifest = AudioPacks.ManifestInZip(clips, record.ZipFields);
        long size = AudioPacks.ZipSize(files, name => name == AudioPacks.ManifestFile ? manifest.Length : AudioCoverage.SizeInFolder(clips, name) ?? 0);
        return size == record.Bytes ? null : "the sound's size differs from the pack record: run build-audio";
    }

    private static void WriteBookFields(BookFolder book, SortedDictionary<string, BookSchema> accepted)
    {
        if (accepted.Count == 0)
        {
            return;
        }

        BookInfo info = Books.ReadInfo(book.Dir);
        var merged = new Dictionary<string, BookSchema>(info.Schema ?? []);
        foreach ((string language, BookSchema fields) in accepted)
        {
            merged[language] = fields;
        }

        bool same = info.Schema is not null && info.Schema.Count == merged.Count && merged.All(m => info.Schema.TryGetValue(m.Key, out BookSchema? old) && old.Equals(m.Value));
        if (!same)
        {
            Books.WriteInfo(book.Dir, info with { Schema = merged });
        }
    }
}
