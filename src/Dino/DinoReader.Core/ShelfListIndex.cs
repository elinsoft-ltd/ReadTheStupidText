using System.Text.Json;

namespace DinoReader.Core;

/// <summary>Slice 775 C1e (e): how the list file looked when its index was made (length and last write time, both read back from the disk after the move); the index is trusted only while both still match.</summary>
public readonly record struct ShelfListStamp(long Length, long WriteTicks);

/// <summary>Slice 775 C1e (e): why an index was or was not used, for the one Debug line and the tests.</summary>
public enum ShelfIndexOutcome
{
    Used,
    Missing,
    Damaged,
    TooBig,
    OldFormat,
    Stale,
}

/// <summary>The books an index gave back (null when it is no index) and why.</summary>
public sealed record ShelfIndexRead(IReadOnlyList<StoreItem>? Items, ShelfIndexOutcome Outcome);

/// <summary>
/// Slice 775 C1e (e): the small file kept beside the saved store list, with the same books in the same order and only what the child's shelf reads to choose, order and draw a book: its id, version, titles, language,
/// cover address, sale kind, the products that unlock it, whether a free preview exists and the date it was added. Never audio, preview audio, blurbs, credits or download addresses, so an entry read from it
/// (<see cref="IsEntry"/>) can show a cover and is never acted on: a tap first takes the book's full entry from the full list. Pure: the text and the stamp come in, the text goes out.
/// </summary>
public static class ShelfListIndex
{
    /// <summary>The file's name, beside the saved list.</summary>
    public const string FileName = "store-shelf.json";

    /// <summary>Raised when the layout of the index changes: an older file is then no index and is made again.</summary>
    public const int FormatNumber = 1;

    /// <summary>A bigger file is no index (200 books weigh a small part of this).</summary>
    public const long MaxIndexBytes = 2L * 1024 * 1024;

    /// <summary>The preview address an entry carries when the list offers a preview: only its presence is kept, so the address is never usable.</summary>
    private const string PreviewMarker = "index:preview";

    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = false };

    /// <summary>The entry has no download address: it came from the index, never from the list.</summary>
    public static bool IsEntry(StoreItem item) => item.DownloadUrl.Length == 0;

    /// <summary>The index text for <paramref name="items"/> (in the list's order) made from the list file with <paramref name="stamp"/>.</summary>
    public static string Write(IEnumerable<StoreItem> items, ShelfListStamp stamp) =>
        JsonSerializer.Serialize(new Doc(FormatNumber, ReaderSchema, stamp.Length, stamp.WriteTicks, [.. items.Select(EntryOf)]), Options);

    /// <summary>The newest book package this app reads: the list keeps only readable books, so an index made by an app that read fewer (or more) books is no index for this one.</summary>
    public static int ReaderSchema => StoryPackageManifest.CurrentSchemaVersion;

    /// <summary>The books of the index text, or why it is no index: blank (missing), over <see cref="MaxIndexBytes"/>, not readable, another format, or made from another list file than <paramref name="current"/>.</summary>
    public static ShelfIndexRead Read(string? json, ShelfListStamp current)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new ShelfIndexRead(null, ShelfIndexOutcome.Missing);
        }

        if (json.Length > MaxIndexBytes)
        {
            return new ShelfIndexRead(null, ShelfIndexOutcome.TooBig);
        }

        Doc? doc = Parse(json);
        if (doc?.Books is null)
        {
            return new ShelfIndexRead(null, ShelfIndexOutcome.Damaged);
        }

        if (doc.Format != FormatNumber || doc.Reader != ReaderSchema)
        {
            return new ShelfIndexRead(null, ShelfIndexOutcome.OldFormat);
        }

        if (doc.Length != current.Length || doc.WriteTicks != current.WriteTicks)
        {
            return new ShelfIndexRead(null, ShelfIndexOutcome.Stale);
        }

        return Items(doc);
    }

    private static Doc? Parse(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<Doc>(json, Options);
        }
        catch (JsonException)
        {
            // no-fallback: a pure parser; the caller treats the file as no index, reads the full list and writes a new index
            return null;
        }
    }

    private static ShelfIndexRead Items(Doc doc)
    {
        List<StoreItem> items = new(doc.Books.Count);
        foreach (Entry entry in doc.Books)
        {
            if (entry is null || string.IsNullOrWhiteSpace(entry.Id) || entry.Title is null || entry.Language is null)
            {
                return new ShelfIndexRead(null, ShelfIndexOutcome.Damaged); // a half entry never gives half a shelf
            }

            items.Add(ItemOf(entry));
        }

        return new ShelfIndexRead(items, ShelfIndexOutcome.Used);
    }

    private static Entry EntryOf(StoreItem item) => new(
        item.Id, item.Title, item.Language, item.Version, item.CoverUrl,
        item.Titles is null ? null : new Dictionary<string, string>(item.Titles, StringComparer.Ordinal),
        item.Sale == BookSale.Paid, item.UnlockedBy is { Count: > 0 } by ? [.. by] : null, item.HasPreview, item.AddedAt?.UtcTicks);

    private static StoreItem ItemOf(Entry entry) => new(
        entry.Id, entry.Title!, entry.Language!, SchemaVersion: 0, entry.Version, PageCount: null, Minutes: null, entry.Cover, DownloadUrl: string.Empty,
        Titles: entry.Titles,
        Sale: entry.Paid ? BookSale.Paid : BookSale.Free, UnlockedBy: entry.By,
        AddedAt: entry.Added is { } ticks ? new DateTimeOffset(ticks, TimeSpan.Zero) : null,
        PreviewUrl: entry.Preview ? PreviewMarker : null);

    private sealed record Doc(int Format, int Reader, long Length, long WriteTicks, List<Entry> Books);

    private sealed record Entry(string Id, string? Title, string? Language, int Version, string? Cover, Dictionary<string, string>? Titles, bool Paid, List<string>? By, bool Preview, long? Added);
}
