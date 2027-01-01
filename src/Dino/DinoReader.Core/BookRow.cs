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

/// <summary>A book's title, description and credits in one language.</summary>
public sealed record BookTextRow(string Language, string Title, string? Blurb, string? Credits);

/// <summary>A book's link to an author, theme, tag or unlocking product.</summary>
public sealed record BookLinkRow(BookLinkKind Kind, string Value);

/// <summary>
/// One file of a book: the server's last change of it, its size and reader format, and the server date of the copy the phone holds (null: none yet).
/// A file's two dates are compared for "different", never "newer" (Slice 789 decision 14). <see cref="Language"/> is empty for a file that has no language.
/// </summary>
public sealed record BookFileRow(BookFileKind Kind, string Language, DateTimeOffset ServerModified, long? Bytes, int? ReaderFormat, DateTimeOffset? PhoneModified = null)
{
    /// <summary>True when the phone holds no copy, or a copy made from another server date.</summary>
    public bool NeedsDownload => PhoneModified is null || PhoneModified.Value.UtcTicks != ServerModified.UtcTicks;
}

/// <summary>One book as the phone keeps it. Times are UTC. "New" is never stored: it is worked out from <see cref="AddedAt"/>.</summary>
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
    IReadOnlyList<BookFileRow> Files);

/// <summary>The one row of list state: the server's time (<c>asOf</c>, as given, never the phone's clock) of the first page of the last read, and the languages that read asked for.</summary>
public sealed record BookListState(DateTimeOffset AsOf, IReadOnlyList<string> Languages);

/// <summary>What one write holds: the books to put in (each replaces its earlier rows), the ids to remove, and the new state. <see cref="ReplaceAll"/> first empties the list (a whole read).</summary>
public sealed record BookListWrite(IReadOnlyList<BookRow> Books, IReadOnlyList<string> RemovedIds, BookListState? State, bool ReplaceAll);

/// <summary>The columns the shelf draws, in the shelf's order (date added, then id).</summary>
public sealed record ShelfRow(string Id, string OriginalLanguage, DateTimeOffset AddedAt, int Sale, string? ProductId, string? Title);
