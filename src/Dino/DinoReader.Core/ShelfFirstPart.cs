namespace DinoReader.Core;

/// <summary>
/// Slice 775 C1e (c): how many tiles of the child's shelf are made in the first main-thread step, so a shelf of 200 books draws its first screenful first and adds the rest afterwards, in the same order. Pure: the page gives
/// the sizes and draws the tiles.
/// </summary>
public static class ShelfFirstPart
{
    /// <summary>What an unknown or zero size gives.</summary>
    public const int UnknownSize = 24;

    /// <summary>
    /// The tiles of the first part: the rows that fit in <paramref name="listHeight"/> plus one, times <paramref name="columns"/>, always whole rows, never fewer than <paramref name="minimum"/> (the books on their way plus the family's own
    /// books) and never more than <paramref name="total"/>. An unknown size (a height, a row height or a column count of zero or less) gives <see cref="UnknownSize"/>.
    /// </summary>
    public static int Count(int columns, double listHeight, double rowHeight, int minimum, int total)
    {
        int first = columns >= 1 && listHeight > 0 && rowHeight > 0 ? WholeRows(columns, listHeight, rowHeight, minimum) : Math.Max(UnknownSize, minimum);
        return Math.Clamp(first, 0, Math.Max(total, 0));
    }

    /// <summary>True when the first part leaves books for the rest: only then is the shelf built in two steps.</summary>
    public static bool IsCut(int first, int total) => first < total;

    private static int WholeRows(int columns, double listHeight, double rowHeight, int minimum)
    {
        int rows = (int)Math.Ceiling(listHeight / rowHeight) + 1;
        int needed = (int)Math.Ceiling(Math.Max(minimum, 0) / (double)columns);
        return Math.Max(rows, needed) * columns;
    }
}
