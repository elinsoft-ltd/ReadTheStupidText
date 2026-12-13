namespace DinoReader.Core.Playlists;

/// <summary>
/// Slice 598: one playlist a grown-up made (or the built-in "All books on the shelf"): an id, a name, whether the shared background music plays under it, the book ids in reading order
/// and the index of its card icon in a small fixed set. Immutable; every change gives a new value.
/// </summary>
public sealed record Playlist(string Id, string Name, bool MusicOn, IReadOnlyList<string> BookIds, int IconIndex)
{
    /// <summary>The id of the built-in playlist. It is never stored as a playlist of its own (its books come from the shelf each time).</summary>
    public const string AllBooksId = "all-books";

    /// <summary>The icons and tints a card gets in turn (decision 20): a fixed set, no picker.</summary>
    public const int IconCount = 6;

    public bool IsBuiltIn => Id == AllBooksId;
}

/// <summary>One book on the grown-up's shelf as playlists see it: its id, and whether a lapsed subscription locks it (it stays on the grown-up shelf but is never read).</summary>
public readonly record struct ShelfEntry(string Id, bool Lapsed);

/// <summary>What a playlist's book is now: read, or skipped (no longer on the shelf, or lapsed).</summary>
public enum BookPlayState
{
    Plays,
    Skipped,
}

/// <summary>One row of a playlist as the editor shows it.</summary>
public readonly record struct PlaylistRow(string BookId, BookPlayState State);

/// <summary>The counts the cards and the editor show: "4 of 5 will play", "5 books · 1 skipped". The words are the UI's.</summary>
public readonly record struct PlaylistCounts(int Total, int Playable)
{
    public int Skipped => Total - Playable;

    public bool NothingToPlay => Playable == 0;
}
