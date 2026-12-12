namespace DinoReader.Core;

/// <summary>
/// Which books of the reorder mode wiggle (Slice 624, owner 2026-12-12): only the rows on screen plus <see cref="MarginRows"/> above and below, so a book scrolling in is already moving
/// and a book far off screen stays still (it costs nothing). Pure arithmetic over the grid, the scroll offset and the viewport height; no views.
/// </summary>
public static class ReorderWiggleWindow
{
    /// <summary>The rows kept wiggling above the first visible row and below the last one.</summary>
    public const int MarginRows = 1;

    /// <summary>
    /// The slots (First inclusive, End exclusive) that wiggle for a viewport showing the surface from <paramref name="scrollY"/> for <paramref name="viewportHeight"/> dp;
    /// an empty range (First == End) for no books. A viewport not measured yet (height 0 or less) counts as a point at the scroll offset, so the first rows still start.
    /// </summary>
    public static (int First, int End) Slots(ShelfOrderGrid grid, int count, double scrollY, double viewportHeight, int marginRows = MarginRows)
    {
        double stride = grid.TileHeight + grid.GapY;
        if (count <= 0 || grid.Columns < 1 || stride <= 0)
        {
            return (0, 0);
        }

        int rows = (count + grid.Columns - 1) / grid.Columns;
        double top = Math.Max(0, scrollY);
        double bottom = top + Math.Max(0, viewportHeight);
        int firstVisible = RowAt(top - grid.Top, stride, grid.TileHeight, rows, lastShownRow: false);
        int lastVisible = RowAt(bottom - grid.Top, stride, grid.TileHeight, rows, lastShownRow: true);
        int firstRow = Math.Clamp(firstVisible - Math.Max(0, marginRows), 0, rows - 1);
        int lastRow = Math.Clamp(lastVisible + Math.Max(0, marginRows), 0, rows - 1);
        return (firstRow * grid.Columns, Math.Min(count, (lastRow + 1) * grid.Columns));
    }

    // The row under a surface offset: the offset in the gap under a row belongs to the row above it for the bottom edge and to the row below for the top edge, so a row whose edge only touches the viewport is not counted.
    private static int RowAt(double offset, double stride, double tileHeight, int rows, bool lastShownRow)
    {
        if (offset <= 0)
        {
            return 0;
        }

        int row = (int)Math.Floor(offset / stride);
        double intoRow = offset - (row * stride);
        if (lastShownRow && intoRow <= 0)
        {
            row--; // the viewport ends exactly where this row starts: the row above is the last one shown
        }
        else if (!lastShownRow && intoRow >= tileHeight)
        {
            row++; // the viewport starts in the gap under this row: the next one is the first shown
        }

        return Math.Clamp(row, 0, rows - 1);
    }
}
