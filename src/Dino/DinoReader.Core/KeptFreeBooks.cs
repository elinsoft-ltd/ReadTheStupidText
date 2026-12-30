namespace DinoReader.Core;

/// <summary>The detail of a <c>kept_free</c> count (Slice 773 A4); the Worker's closed list (<c>KEPT_FREE_DETAILS</c> in <c>worker/events/lists.ts</c>) holds the same four words.</summary>
public enum KeptFreeDetail
{
    /// <summary>A kept book opened on the shelf for the first time in a run.</summary>
    Shelf,

    /// <summary>A kept book was downloaded again.</summary>
    Download,

    /// <summary>A kept book was updated.</summary>
    Update,

    /// <summary>Our server refused a kept book's files: a family is locked out.</summary>
    Refused,
}

/// <summary>
/// Slice 773 part A (Decision 181): the 4 books that were free and stay open to the phones that already hold them once they become paid. There are no accounts, so the phone's own
/// <see cref="BookUnlock.Free"/> record (or a copy on the shelf with no record at all, which can only have come from the free time) counts as owned. A closed list: no other book can ever be opened this way.
/// The same ids as <c>worker/kept-free.ts</c> (a test keeps the two lists the same). Pure.
/// </summary>
public static class KeptFreeBooks
{
    /// <summary>The request header the app sends with a kept book's file requests; the Worker lets the book's own files through for the 4 ids.</summary>
    public const string HeaderName = "X-Kept-Free";

    public const string HeaderValue = "1";

    /// <summary>The Gingerbread Man, The Three Little Pigs, The Lion and the Mouse, X Marks the Treasure!</summary>
    public static IReadOnlyList<string> Ids { get; } =
    [
        "bee62232085d4c1ab50cdf574530f473",
        "966400017c494fb5b045786f53852c9e",
        "1ca50c6936cc44788b992726784e8132",
        "a02c0731b7ac475a896e9184f3575e7b",
    ];

    public static bool IsListed(string? bookId) => bookId is not null && Ids.Contains(bookId, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The one rule: on the list and recorded <see cref="BookUnlock.Free"/>, or on the list, on the shelf and with no record. A <see cref="BookUnlock.Subscription"/> or <see cref="BookUnlock.FromBefore"/> record never counts.
    /// </summary>
    public static bool IsKept(string? bookId, BookUnlock? record, bool onShelf) =>
        IsListed(bookId) && (record == BookUnlock.Free || (record is null && onShelf));

    /// <summary>The record a removed book leaves behind: a kept book keeps <see cref="BookUnlock.Free"/> (also one that had no record yet); any other book's record is forgotten (null).</summary>
    public static BookUnlock? RecordAfterRemoval(string? bookId, BookUnlock? record) =>
        IsKept(bookId, record, onShelf: true) ? BookUnlock.Free : null;

    /// <summary>The record the first store read after the sale began writes for a sold shelf book with no record: a kept book becomes <see cref="BookUnlock.Free"/>, never <see cref="BookUnlock.FromBefore"/>.</summary>
    public static BookUnlock? StampWithoutRecord(string bookId) => IsListed(bookId) ? BookUnlock.Free : null;

    public static string Wire(KeptFreeDetail detail) => detail switch
    {
        KeptFreeDetail.Shelf => "shelf",
        KeptFreeDetail.Download => "download",
        KeptFreeDetail.Update => "update",
        KeptFreeDetail.Refused => "refused",
        _ => throw new ArgumentOutOfRangeException(nameof(detail)),
    };

    /// <summary>The backup's value (Slice 773 A3): the kept ids among the recorded books, comma-joined; empty when there are none.</summary>
    public static string BackupValue(IReadOnlyDictionary<string, BookUnlock> records) =>
        string.Join(',', Ids.Where(id => records.TryGetValue(id, out BookUnlock held) && held == BookUnlock.Free));

    /// <summary>The ids of a backup's value that are on the list (any other text is dropped), each once, in the list's own spelling.</summary>
    public static IReadOnlyList<string> FromBackupValue(string? value)
    {
        string[] asked = (value ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return [.. Ids.Where(id => asked.Contains(id, StringComparer.OrdinalIgnoreCase))];
    }
}
