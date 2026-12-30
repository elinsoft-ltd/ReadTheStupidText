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

    /// <summary>The headers of one request for a book's file: the purchase proof (null when none is sent) and whether <see cref="HeaderName"/> goes with it.</summary>
    public readonly record struct FileHeaders(string? Proof, bool KeptFree);

    /// <summary>
    /// Slice 773 A2: a kept book's request carries the proof (when one is held) AND the kept header: the Worker judges the proof first and the header covers a missing or refused one.
    /// <paramref name="withProof"/> false is the resend with the header alone. A book that is not kept carries the proof only.
    /// </summary>
    public static FileHeaders RequestHeaders(bool kept, string? proof, bool withProof) => new(withProof ? proof : null, kept);

    /// <summary>The Worker answers 503 (the store cannot be asked) or 429 (limit) to a request with a proof where the same request with the header alone is served: such a request is sent once more, header alone.</summary>
    public static bool ShouldResendHeaderAlone(int status, bool sentProof, bool sentKeptHeader) =>
        sentProof && sentKeptHeader && status is 503 or 429;

    /// <summary>A status that counts as "our server refused a kept book's files" (for the answer that is final, never for one that is resent).</summary>
    public static bool IsRefusedStatus(int status) => status is 402 or 403 or 429 or 503;

    /// <summary>
    /// The kept answer at a moment: <paramref name="shelf"/> is the shelf's ids at that moment (null when never read). A listed book with a <see cref="BookUnlock.Free"/> record is kept; a listed book with no record only
    /// when its copy is on the shelf; a clean phone that bought or subscribed gets none.
    /// </summary>
    public static bool IsKeptOnShelf(string? bookId, BookUnlock? record, IReadOnlySet<string>? shelf) =>
        IsKept(bookId, record, bookId is not null && shelf is not null && shelf.Contains(bookId));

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
