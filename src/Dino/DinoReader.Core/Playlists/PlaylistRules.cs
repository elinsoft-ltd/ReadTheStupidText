namespace DinoReader.Core.Playlists;

/// <summary>
/// Slice 598 item 1: the pure rules of playlists. Create, rename, change the books of, reorder and delete the grown-up's own playlists; the built-in "All books on the shelf" is computed from the shelf each time
/// and is never changed except for its music switch. Which books will play now (on the grown-up shelf and not lapsed), the counts and the length sum.
/// </summary>
public static class PlaylistRules
{
    /// <summary>A name longer than this is cut (a card shows one line).</summary>
    public const int MaxNameLength = 40;

    /// <summary>The built-in playlist: every book of the shelf in shelf order, music as saved. <paramref name="name"/> is the UI's word for it.</summary>
    public static Playlist BuiltIn(string name, IReadOnlyList<ShelfEntry> shelf, bool musicOn) =>
        new(Playlist.AllBooksId, name, musicOn, [.. shelf.Select(entry => entry.Id)], 0);

    /// <summary>A new playlist: a new id, a trimmed name, music on, no books, and the next icon in turn.</summary>
    public static Playlist Create(string name, IReadOnlyList<Playlist> existing, Func<string> newId) =>
        new(newId(), CleanName(name), true, [], existing.Count % Playlist.IconCount);

    /// <summary>Trims the name and cuts it at <see cref="MaxNameLength"/>; blank stays blank (the editor refuses to save it).</summary>
    public static string CleanName(string? name)
    {
        string trimmed = (name ?? string.Empty).Trim();
        return trimmed.Length <= MaxNameLength ? trimmed : trimmed[..Devanagari.SafeCut(trimmed, MaxNameLength)].TrimEnd();
    }

    public static bool IsNameValid(string? name) => CleanName(name).Length > 0;

    /// <summary>True when the editor's Save may run: the built-in list has no name to check; any other needs a valid one (a blank name is dropped on the next launch).</summary>
    public static bool CanSave(Playlist draft) => draft.IsBuiltIn || IsNameValid(draft.Name);

    public static Playlist Rename(Playlist playlist, string name) => playlist.IsBuiltIn ? playlist : playlist with { Name = CleanName(name) };

    public static Playlist SetMusic(Playlist playlist, bool on) => playlist with { MusicOn = on };

    /// <summary>The books added at the end in the order given; one already in the playlist is not added twice.</summary>
    public static Playlist AddBooks(Playlist playlist, IEnumerable<string> bookIds)
    {
        if (playlist.IsBuiltIn)
        {
            return playlist;
        }

        List<string> books = [.. playlist.BookIds];
        foreach (string id in bookIds.Where(id => !string.IsNullOrEmpty(id)))
        {
            if (!books.Contains(id))
            {
                books.Add(id);
            }
        }

        return playlist with { BookIds = books };
    }

    public static Playlist RemoveBook(Playlist playlist, string bookId) =>
        playlist.IsBuiltIn ? playlist : playlist with { BookIds = [.. playlist.BookIds.Where(id => id != bookId)] };

    /// <summary>
    /// Slice 596: a book's new copy took the old one's place under a new id: every playlist that holds <paramref name="oldId"/> holds <paramref name="newId"/> at the same place. The same state (the same object) when
    /// no playlist holds it, so nothing is saved.
    /// </summary>
    public static PlaylistState ReplaceBook(PlaylistState state, string oldId, string newId) =>
        state.Playlists.Any(playlist => playlist.BookIds.Contains(oldId))
            ? state with { Playlists = [.. state.Playlists.Select(playlist => playlist with { BookIds = [.. playlist.BookIds.Select(id => id == oldId ? newId : id).Distinct()] })] }
            : state;

    /// <summary>The book moved to <paramref name="slot"/> (0-based, clamped); a skipped book moves like any other.</summary>
    public static Playlist MoveBook(Playlist playlist, string bookId, int slot) =>
        playlist.IsBuiltIn || !playlist.BookIds.Contains(bookId) ? playlist : playlist with { BookIds = ShelfOrder.MoveToSlot(playlist.BookIds, bookId, slot) };

    /// <summary>The playlists without <paramref name="id"/>. The built-in one cannot be deleted.</summary>
    public static List<Playlist> Delete(IReadOnlyList<Playlist> playlists, string id) =>
        id == Playlist.AllBooksId ? [.. playlists] : [.. playlists.Where(playlist => playlist.Id != id)];

    /// <summary>The playlists with <paramref name="id"/> moved to <paramref name="slot"/> (0-based, clamped).</summary>
    public static List<Playlist> MovePlaylist(IReadOnlyList<Playlist> playlists, string id, int slot)
    {
        Playlist? moving = playlists.FirstOrDefault(playlist => playlist.Id == id);
        if (moving is null)
        {
            return [.. playlists];
        }

        List<Playlist> result = [.. playlists.Where(playlist => playlist.Id != id)];
        result.Insert(Math.Clamp(slot, 0, result.Count), moving);
        return result;
    }

    /// <summary>The playlist's books with what each is now: on the grown-up shelf, not lapsed and with an open door plays; a closed one is passed over for now; anything else is skipped.</summary>
    public static List<PlaylistRow> Rows(Playlist playlist, IReadOnlyList<ShelfEntry> shelf)
    {
        var byId = new Dictionary<string, ShelfEntry>();
        foreach (ShelfEntry entry in shelf)
        {
            byId.TryAdd(entry.Id, entry);
        }

        return [.. playlist.BookIds.Select(id => new PlaylistRow(id, StateOf(byId, id)))];
    }

    private static BookPlayState StateOf(IReadOnlyDictionary<string, ShelfEntry> shelf, string id) =>
        !shelf.TryGetValue(id, out ShelfEntry entry) || entry.Lapsed ? BookPlayState.Skipped : entry.Closed ? BookPlayState.Closed : BookPlayState.Plays;

    public static PlaylistCounts Counts(Playlist playlist, IReadOnlyList<ShelfEntry> shelf)
    {
        List<PlaylistRow> rows = Rows(playlist, shelf);
        return new PlaylistCounts(rows.Count, rows.Count(row => row.State == BookPlayState.Plays));
    }

    /// <summary>The ids that will play, in reading order.</summary>
    public static List<string> PlayableIds(Playlist playlist, IReadOnlyList<ShelfEntry> shelf) =>
        [.. Rows(playlist, shelf).Where(row => row.State == BookPlayState.Plays).Select(row => row.BookId)];

    /// <summary>The books of the grown-up shelf that can be added: readable (not lapsed) and not yet in the playlist, in shelf order.</summary>
    public static List<string> Addable(Playlist playlist, IReadOnlyList<ShelfEntry> shelf) =>
        [.. shelf.Where(entry => !entry.Lapsed && !playlist.BookIds.Contains(entry.Id)).Select(entry => entry.Id)];

    /// <summary>
    /// The length of the playable books in seconds (decision 19): the sum of the lengths that are known; a book whose audio is not on the phone is left out. Null when no playable book has a length,
    /// so the line "about … min" is not shown.
    /// </summary>
    public static double? LengthSeconds(Playlist playlist, IReadOnlyList<ShelfEntry> shelf, Func<string, double?> lengthOf)
    {
        double total = 0;
        bool any = false;
        foreach (string id in PlayableIds(playlist, shelf))
        {
            double? seconds = lengthOf(id);
            if (seconds is > 0)
            {
                total += seconds.Value;
                any = true;
            }
        }

        return any ? total : null;
    }
}
