namespace DinoReader.Core;

/// <summary>Slice 789 A2: what a link row of a book holds (an author, a theme, a tag, or a product that unlocks it).</summary>
public enum BookLinkKind
{
    Author = 1,
    Theme = 2,
    Tag = 3,
    UnlockedBy = 4,
}

/// <summary>Slice 789 A2: the kinds of file a book has. Sound and preview sound are one file per language; the others one per book.</summary>
public enum BookFileKind
{
    Cover = 1,
    Book = 2,
    BookHd = 3,
    BookQuick = 4,
    Preview = 5,
    Sound = 6,
    PreviewSound = 7,
}

/// <summary>A book's title, description, credits and paperback link in one language; each is null when the list has none for it.</summary>
public sealed record BookTextRow(string Language, string? Title, string? Blurb, string? Credits, string? Paperback = null);

/// <summary>Slice 789 C1: a writer's name in one language (the list's <c>authorNames</c>).</summary>
public sealed record BookAuthorNameRow(string Writer, string Language, string Name);

/// <summary>A book's link to an author, theme, tag or unlocking product.</summary>
public sealed record BookLinkRow(BookLinkKind Kind, string Value);

/// <summary>
/// One file of a book: the server's last change of it, its size and reader format, and the server date of the copy the phone holds (null: none yet).
/// A file's two dates are compared for "different", never "newer" (Slice 789 decision 14). <see cref="Language"/> is empty for a file that has no language.
/// </summary>
public sealed record BookFileRow(BookFileKind Kind, string Language, DateTimeOffset ServerModified, long? Bytes, int? ReaderFormat, DateTimeOffset? PhoneModified = null,
    int? Version = null, string? Url = null, IReadOnlyList<int>? ReaderCompatible = null)
{
    /// <summary>Slice 789 C1: the date of a file read from <c>/api/stories</c>, which gives none (the books API of part D does). Never a real server date.</summary>
    public static readonly DateTimeOffset NoDate = DateTimeOffset.UnixEpoch;

    /// <summary>True when the phone holds no copy, or a copy made from another server date.</summary>
    public bool NeedsDownload => PhoneModified is null || PhoneModified.Value.UtcTicks != ServerModified.UtcTicks;
}

/// <summary>
/// One book as the phone keeps it. Times are UTC. "New" is never stored: it is worked out from <see cref="AddedAt"/>. The last parameters (Slice 789 C1) hold what today's list gives beyond the books API:
/// its place in the list, the book's own title and credits, the package's format and version, and the writers' names by language.
/// </summary>
public sealed record BookRow(
    string Id,
    string OriginalLanguage,
    DateTimeOffset AddedAt,
    int Sale,
    string? ProductId,
    string? PriceGroup,
    string? PriceProductId,
    int? AgeMin,
    int? AgeMax,
    int? Pages,
    int? Minutes,
    IReadOnlyList<BookTextRow> Texts,
    IReadOnlyList<BookLinkRow> Links,
    IReadOnlyList<BookFileRow> Files,
    int Position = 0,
    string? Title = null,
    string? Credits = null,
    string? Author = null,
    int PackageSchema = 1,
    int Version = 1,
    long? ListedBytes = null,
    IReadOnlyList<BookAuthorNameRow>? AuthorNames = null)
{
    /// <summary>Slice 789 C1: the date a book without a date added carries (the list gives none for an old book); a real book is never added at the epoch.</summary>
    public static readonly DateTimeOffset NoAddedAt = DateTimeOffset.UnixEpoch;
}

/// <summary>The one row of list state: the server's time (<c>asOf</c>, as given, never the phone's clock) of the first page of the last read, and the languages that read asked for.</summary>
public sealed record BookListState(DateTimeOffset AsOf, IReadOnlyList<string> Languages);

/// <summary>
/// What one write holds: the books to put in (each replaces its earlier rows), the ids to remove, and the new state. <see cref="ReplaceAll"/> first empties the list (a whole read).
/// <see cref="Moved"/> (Slice 789 C2): books with no other change whose place in the list is now another, so only their place is written.
/// </summary>
public sealed record BookListWrite(IReadOnlyList<BookRow> Books, IReadOnlyList<string> RemovedIds, BookListState? State, bool ReplaceAll, IReadOnlyList<BookPlace>? Moved = null, IReadOnlyList<LegacyMark>? Marks = null);

/// <summary>Slice 789 C2: a book's place in the list's own order.</summary>
public sealed record BookPlace(string Id, int Position);

/// <summary>The columns the shelf draws, in the shelf's order (date added, then id).</summary>
public sealed record ShelfRow(string Id, string OriginalLanguage, DateTimeOffset AddedAt, int Sale, string? ProductId, string? Title);
