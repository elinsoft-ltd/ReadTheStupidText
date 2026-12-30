namespace DinoReader.Core;

/// <summary>
/// The geometry of the reorder mode's grid (Slice 264): tiles of one size in rows of <paramref name="Columns"/>, so the page can place each book and find the spot a finger is over.
/// Pure arithmetic, no views. Never mirrored: column 0 is always on the left.
/// <paramref name="FoldGap"/> (0 = none, the even grid) replaces <paramref name="GapX"/> between the two middle columns, over a fold (Slice 750 part Q); it counts only for an even number of columns.
/// </summary>
public readonly record struct ShelfOrderGrid(int Columns, double TileWidth, double TileHeight, double GapX, double GapY, double Left, double Top, double FoldGap = 0)
{
    /// <summary>The narrowest a tile may be, in dp, when the margins leave no room.</summary>
    public const double MinTileWidth = 1;

    /// <summary>A lifted cover's look (Slice 264): scaled by this about its centre and raised by <see cref="LiftRise"/> dp (the tiles' <c>ApplyLift</c>).</summary>
    public const double LiftScale = 1.10;

    public const double LiftRise = 10;

    /// <summary>
    /// How far a lifted cover of <paramref name="coverHeight"/> reaches above its slot: the scale's growth on the top side plus the rise (Slice 746 b). The first row needs this much room above it,
    /// or the scroll area's top edge cuts the lifted book.
    /// </summary>
    public static double LiftOverhang(double coverHeight) => (coverHeight * (LiftScale - 1) / 2) + LiftRise;

    private bool HasFold => FoldGap > 0 && Columns >= 2 && Columns % 2 == 0;

    /// <summary>What a column right of the fold has over the even grid: the fold gap less the ordinary one.</summary>
    private double FoldExtra(int column) => HasFold && column >= Columns / 2 ? FoldGap - GapX : 0;

    /// <summary>The top-left corner of the tile at <paramref name="index"/>.</summary>
    public (double X, double Y) Origin(int index) =>
        (Left + ((index % Columns) * (TileWidth + GapX)) + FoldExtra(index % Columns), Top + ((index / Columns) * (TileHeight + GapY)));

    /// <summary>The height of the whole grid for <paramref name="count"/> tiles, to the bottom of the last row.</summary>
    public double ContentHeight(int count) =>
        count <= 0 ? Top : Top + (((count + Columns - 1) / Columns) * (TileHeight + GapY)) - GapY;

    /// <summary>The slot (0 to count - 1) nearest to a point: the column and row under it, clamped to the grid and to the last book.</summary>
    public int SlotAt(double x, double y, int count)
    {
        if (count <= 0)
        {
            return 0;
        }

        int column = ColumnAt(x);
        int rows = (count + Columns - 1) / Columns;
        int row = Math.Clamp((int)Math.Floor((y - Top) / (TileHeight + GapY)), 0, rows - 1);
        return Math.Min((row * Columns) + column, count - 1);
    }

    // Without a fold gap the one formula; with one, a point left of the middle of the fold gap is in the left half, else in the right half, and a point inside the gap goes to the nearer side.
    private int ColumnAt(double x)
    {
        if (!HasFold)
        {
            return Math.Clamp((int)Math.Floor((x - Left) / (TileWidth + GapX)), 0, Columns - 1);
        }

        int half = Columns / 2;
        double pitch = TileWidth + GapX;
        double leftEnd = Left + (half * pitch) - GapX; // the right edge of the last left column
        if (x < leftEnd + (FoldGap / 2))
        {
            return Math.Clamp((int)Math.Floor((x - Left) / pitch), 0, half - 1);
        }

        return half + Math.Clamp((int)Math.Floor((x - (leftEnd + FoldGap)) / pitch), 0, half - 1);
    }

    /// <summary>A grid that fills <paramref name="width"/> with <paramref name="columns"/> equal tiles between <paramref name="sidePadding"/> margins; a tile is a 3:4 cover plus a title strip of <paramref name="titleHeight"/>.</summary>
    public static ShelfOrderGrid Fit(double width, int columns, double sidePadding, double gapX, double gapY, double titleHeight, double titleSpacing) =>
        Fit(width, columns, sidePadding, sidePadding, gapX, gapY, titleHeight, titleSpacing);

    /// <summary>The same with a different left and right margin (Slice 319: the shelf list beside a rail has 16 on the left and 26 on the right).</summary>
    public static ShelfOrderGrid Fit(double width, int columns, double leftPadding, double rightPadding, double gapX, double gapY, double titleHeight, double titleSpacing) =>
        Fit(width, columns, leftPadding, rightPadding, gapY, gapX, gapY, titleHeight, titleSpacing);

    /// <summary>The same with its own top inset (Slice 319: beside the rail the shelf list starts 14 down, not one gap down).</summary>
    public static ShelfOrderGrid Fit(double width, int columns, double leftPadding, double rightPadding, double topPadding, double gapX, double gapY, double titleHeight, double titleSpacing, double foldGap = 0)
    {
        int cols = Math.Max(1, columns);
        bool fold = foldGap > 0 && cols >= 2 && cols % 2 == 0;
        double extra = fold ? foldGap - gapX : 0; // the fold's gap over the even ones
        double fitted = ShelfOrderLayoutRules.WholeDp((width - leftPadding - rightPadding - ((cols - 1) * gapX) - extra) / cols); // whole dp: a fractional width makes WinUI's measure and arrange disagree by 1
        double tile = Math.Max(MinTileWidth, fitted); // margins wider than the width must not give a negative WidthRequest
        double cover = tile / LandscapeLayout.DefaultPictureAspect;
        double spare = width - leftPadding - rightPadding - ((cols - 1) * gapX) - extra - (cols * tile);
        double left = leftPadding + Math.Floor(Math.Max(0, spare) / 2); // the flooring leaves a remainder: half goes to each side, in whole dp
        return new ShelfOrderGrid(cols, tile, cover + titleSpacing + titleHeight, gapX, gapY, left, Math.Max(topPadding, Math.Ceiling(LiftOverhang(cover))), fold ? foldGap : 0);
    }
}
