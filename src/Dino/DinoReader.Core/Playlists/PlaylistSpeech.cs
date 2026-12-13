namespace DinoReader.Core.Playlists;

/// <summary>Slice 598 item 5: the spoken lines around a book, each a pre-made clip (Slice 485).</summary>
public enum SpokenStep
{
    /// <summary>"The Three Little Pigs." over the cover.</summary>
    Name,

    /// <summary>"...and that was the story of X." over the back cover.</summary>
    Ending,

    /// <summary>"Now, the story of Y." over the next book's cover.</summary>
    NowStory,
}

/// <summary>Which book of a playlist (or none) is starting; the same rule for every reader of it.</summary>
public enum BookStartKind
{
    /// <summary>Opened from the shelf: the name first, no music, no playlist.</summary>
    FromShelf,

    /// <summary>The first book of a playlist: just the name.</summary>
    FirstInPlaylist,

    /// <summary>Any later book of a playlist: the previous book's ending, then this book's "Now, the story of ...".</summary>
    LaterInPlaylist,
}

/// <summary>
/// Slice 598 item 5 (decisions 8 and 14): the order of the spoken lines. The first book of a playlist and every book opened from the shelf say the name, then page one. A later book of a playlist plays the previous
/// book's ending over its back cover, then "Now, the story of ..." over the next cover, then page one. A line whose clip is missing is left out (<see cref="WithClips"/>), so a book or language without clips reads as it did.
/// </summary>
public static class PlaylistSpeech
{
    /// <summary>The lines before page one, in order, for a book starting this way.</summary>
    public static IReadOnlyList<SpokenStep> Before(BookStartKind kind) => kind switch
    {
        BookStartKind.LaterInPlaylist => [SpokenStep.Ending, SpokenStep.NowStory],
        _ => [SpokenStep.Name],
    };

    /// <summary>The lines that can be said: the ones of <paramref name="steps"/> that have a clip, in the same order.</summary>
    public static IReadOnlyList<SpokenStep> WithClips(IReadOnlyList<SpokenStep> steps, Func<SpokenStep, bool> hasClip) => [.. steps.Where(hasClip)];

    /// <summary>The book start kind: no playlist is a shelf book, the first playable book of a playlist is the first, any other is later.</summary>
    public static BookStartKind KindOf(bool inPlaylist, int position) =>
        !inPlaylist ? BookStartKind.FromShelf : position <= 1 ? BookStartKind.FirstInPlaylist : BookStartKind.LaterInPlaylist;
}
