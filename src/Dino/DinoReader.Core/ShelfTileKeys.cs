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
}
