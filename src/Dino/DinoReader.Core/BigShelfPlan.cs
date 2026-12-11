namespace DinoReader.Core;

/// <summary>One tile of the Debug big shelf: <see cref="Id"/> is the copy's own book id, <see cref="SourceIndex"/> the position of the test book it copies, <see cref="Sold"/> whether the copy is a sold book (opened by the subscription).</summary>
public sealed record BigShelfTile(string Id, int SourceIndex, bool Sold);

/// <summary>
/// Slice 601 (Debug test hook <c>big-shelf</c>): the plan for a shelf of many tiles built from the four local test books, no network. Tile <c>i</c> copies test book <c>i mod count</c> under its own id
/// (the last two hex digits of the original id replaced by <c>i</c>, still a valid 32-digit book id) and every even tile is a sold book, so exactly half of the tiles (rounded up) are locked by a lapse and opened by a renewal.
/// The owner's iPhone died with a full shelf; a 2 to 4 book test shelf cannot show that.
/// </summary>
public static class BigShelfPlan
{
    /// <summary>The tile count when the hook is given none: 16 tiles, 8 of them sold.</summary>
    public const int DefaultTiles = 16;

    /// <summary>The fewest tiles a call may ask for (the four test books, one copy each).</summary>
    public const int MinTiles = 4;

    /// <summary>The most tiles a call may ask for (the copy number is two hex digits, and 64 is far past any real shelf).</summary>
    public const int MaxTiles = 64;

    /// <summary>The title of the last tile the hook puts on the shelf (the newest import shows first): a flow cannot read the hook's log, so it waits for this text to know the shelf is full.</summary>
    public const string LastTitle = "Big shelf ready";

    private const int IndexDigits = 2;

    /// <summary>The tile count a hook argument asks for: empty or unreadable gives <see cref="DefaultTiles"/>, anything else is held between <see cref="MinTiles"/> and <see cref="MaxTiles"/>.</summary>
    public static int ParseTiles(string? text) =>
        int.TryParse(text, out int parsed) ? Math.Clamp(parsed, MinTiles, MaxTiles) : DefaultTiles;

    /// <summary>The copy's book id: <paramref name="originalId"/> (32 hex digits) with its last two digits set to <paramref name="index"/> in hex, so it stays a valid id and differs per index.</summary>
    public static string CopyId(string originalId, int index) =>
        originalId[..(originalId.Length - IndexDigits)] + index.ToString("x2", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The tiles for <paramref name="tiles"/> copies of the books with <paramref name="originalIds"/> (the four test books' ids, in order); the count is held between <see cref="MinTiles"/> and <see cref="MaxTiles"/>.</summary>
    public static IReadOnlyList<BigShelfTile> For(IReadOnlyList<string> originalIds, int tiles)
    {
        if (originalIds.Count == 0)
        {
            return [];
        }

        int count = Math.Clamp(tiles, MinTiles, MaxTiles);
        var result = new List<BigShelfTile>(count);
        for (int i = 0; i < count; i++)
        {
            int source = i % originalIds.Count;
            result.Add(new BigShelfTile(CopyId(originalIds[source], i), source, Sold: i % 2 == 0));
        }

        return result;
    }
}
