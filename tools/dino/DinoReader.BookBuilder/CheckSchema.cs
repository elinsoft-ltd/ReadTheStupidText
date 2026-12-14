using DinoReader.Core;

namespace DinoReader.BookBuilder;

/// <summary>
/// <c>check-schema [&lt;stem&gt;...] [--lang &lt;code&gt;] [--reader &lt;commit|tag&gt;]</c> (Slice 641). With <c>--reader</c> it says what that one reader finds of each book language;
/// without it, it fails when a written compatibility list is not what the frozen readers of the previous versions find.
/// </summary>
internal static class CheckSchema
{
    public static int Run(IReadOnlyList<string> stems, string? language, string? reader)
    {
        IReadOnlyList<BookFolder> books = stems.Count == 0 ? Books.All : [.. stems.Select(Books.Folder)];
        int failed = 0;
        foreach (BookFolder book in books)
        {
            IReadOnlyDictionary<string, AudioPackRecord> records = AudioPacks.RecordsIn(book.Dir);
            foreach (string code in records.Keys.Where(k => language is null || k == language).Order(StringComparer.Ordinal))
            {
                bool passed = reader is null ? Written(book, code, records[code]) : Probed(book, code, reader);
                failed += passed ? 0 : 1;
            }
        }

        Console.WriteLine(failed == 0 ? "check-schema passed." : $"check-schema: {failed} book language(s) failed.");
        return failed == 0 ? 0 : 1;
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
    private static bool Written(BookFolder book, string language, AudioPackRecord record)
    {
        BookSchema probed = ReaderCompatibility.SchemaOf(book, language, AudioPacks.ClipsFolderOf(book, language));
        BookSchema packed = record.Schema ?? BookSchema.Original;
        BookSchema? inBook = book.Info.Schema?.GetValueOrDefault(language);
        bool passed = probed.Equals(packed) && (inBook is null || probed.Equals(inBook));
        Console.WriteLine($"{book.Stem} {language}: {(passed ? "passes" : "FAILS")}, reader {probed.SchemaVersion}, older [{string.Join(',', probed.CompatibleVersions)}]" +
            (passed ? string.Empty : $"; written: reader {packed.SchemaVersion}, older [{string.Join(',', packed.CompatibleVersions)}]; run build-audio and commit the result"));
        return passed;
    }
}
