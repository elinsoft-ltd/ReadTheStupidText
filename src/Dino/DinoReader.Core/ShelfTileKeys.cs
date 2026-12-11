namespace DinoReader.Core;

/// <summary>Slice 601: the per-book keys the shelf compares to tell which tile changed. Built without ever throwing, whatever the library lists.</summary>
public static class ShelfTileKeys
{
    /// <summary>
    /// The key of each book id. A repeated id (a half-finished import next to the finished book) keeps the last key instead of throwing:
    /// <see cref="ShelfTileEdit.Plan"/> sends such a list to a reset, which never reads the keys of an edit.
    /// </summary>
    public static Dictionary<string, string> ById(IEnumerable<(string Id, string Key)> books)
    {
        Dictionary<string, string> keys = new(StringComparer.Ordinal);
        foreach ((string id, string key) in books)
        {
            keys[id] = key;
        }

        return keys;
    }

    /// <summary>
    /// Slice 606: what a kept book's tile needs after a rebuild. A book with no old key is new (an insert put its tile there): <see cref="TileChange.None"/>.
    /// A changed shown key is a <see cref="TileChange.Replace"/>; when only the corner key (the lock) differs the tile stays and is told (<see cref="TileChange.CornerOnly"/>).
    /// </summary>
    public static TileChange Compare(string? oldShown, string newShown, string? oldCorner, string newCorner)
    {
        if (oldShown is null)
        {
            return TileChange.None;
        }

        if (oldShown != newShown)
        {
            return TileChange.Replace;
        }

        return oldCorner == newCorner ? TileChange.None : TileChange.CornerOnly;
    }
}

/// <summary>What <see cref="ShelfTileKeys.Compare"/> says to do with one kept tile (Slice 606).</summary>
public enum TileChange
{
    /// <summary>Nothing it shows changed (or it is new).</summary>
    None,

    /// <summary>Only the corner-only parts changed: the same tile is notified, not replaced.</summary>
    CornerOnly,

    /// <summary>Something it shows changed: the tile at that index is replaced.</summary>
    Replace,
}
