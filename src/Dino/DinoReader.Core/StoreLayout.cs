namespace DinoReader.Core;

/// <summary>
/// Which of the store boards' families a window is (Slice 648 part F). <see cref="Phone"/> is every window the phone boards fit, a phone held sideways included; <see cref="Tablet"/> is the iPad
/// and Android tablet boards (600 wide, not a phone held sideways, upright and sideways); <see cref="Windows"/> and <see cref="TwoPane"/> (an unfolded fold-out phone) exist so the choice is one
/// place: until their own pull requests (F1, F3) they carry the phone's numbers, so those windows look as they do today.
/// </summary>
public enum StoreShape
{
    Phone,
    Tablet,
    Windows,
    TwoPane,
}

/// <summary>
/// Every width the store's views use, for one <see cref="StoreShape"/> (Slice 648 part F). The views read these and hold no width number of their own. Dp. The phone's values are the ones the store had before part F.
/// </summary>
public sealed record StoreSizes
{
    public StoreShape Shape { get; init; }

    // Home
    public double SidePad { get; init; }
    public double CardWidth { get; init; }
    public double CardGap { get; init; }
    public double RowTitle { get; init; }
    public double RowLine { get; init; }
    public int ThemeColumns { get; init; }

    // All books
    public double AllBooksSide { get; init; }
    public double AllBooksMaxWidth { get; init; }
    public double AllBooksGapX { get; init; }
    public double AllBooksGapY { get; init; }
    public int AllBooksColumns { get; init; }
    public double AllBooksBackLeft { get; init; }

    /// <summary>The grid card's cover radius and title size (the phone grid keeps the row card's 12 and 13.5; the wide grids are 14 and 14).</summary>
    public double GridCoverRadius { get; init; }
    public double GridTitle { get; init; }

    // Book page
    public double BookMaxWidth { get; init; }
    public double BookSide { get; init; }
    public double BookCover { get; init; }
    public double BookCoverRadius { get; init; }
    public double BookTitle { get; init; }
    public double BookInfo { get; init; }
    public double BookBlurb { get; init; }
    public double InsideTileWidth { get; init; }
    public double InsideTileHeight { get; init; }
    public double BookRowCard { get; init; }
    public double BookRowTitle { get; init; }
    public double PageBackLeft { get; init; }
    public double BookHeaderGap { get; init; }
    public double BookBlurbTop { get; init; }
    public double BookInsideTop { get; init; }
    public double BookRowTop { get; init; }
    public double InsideGap { get; init; }

    /// <summary>The buttons sit under the title and info, in the details column beside the cover (the iPad board), not full width under both.</summary>
    public bool ButtonsBesideCover { get; init; }

    // Dino Plus page: the column's width inside its side padding
    public double PlusColumn { get; init; }
    public double PlusSide { get; init; }
    public double PlusTop { get; init; }

    // The filter sheet, the end of preview and the member sheet: centred pop-ups on a tablet (all corners round), bottom sheets elsewhere
    public bool PopupSheets { get; init; }
    public double FilterPopupWidth { get; init; }
    public double EndPopupWidth { get; init; }
    public double MemberPopupWidth { get; init; }
}

/// <summary>
/// The store's shape and its numbers (Slice 648 part F, settled points 1 to 5; boards Main, AllBooks, Book, Plans and the Pad boards). Pure: the window's size, the platform and the fold state in, one
/// <see cref="StoreSizes"/> out. The phone shape keeps every number the store had before part F; the tablet takes the Pad boards'.
/// </summary>
public static class StoreLayout
{
    /// <summary>The filter pop-up on a phone held sideways, Windows and a fold-out phone has been a centred pop-up from this content width since Slice 648 D (they keep it until F1 and F3).</summary>
    public const double LegacyPopupFromContentWidth = 600;

    public const double FilterPopup = 520;
    public const double EndPopup = 460;
    public const double MemberPopup = 520;

    private const double TabletSide = 28;
    private const double TabletGapX = 16;
    private const double TabletGapY = 18;
    private const int TabletMinColumns = 4;
    private const int TabletMaxColumns = 8;

    /// <summary>A cover may grow to this many times the board's (the Pad boards' 4 columns at 834) before another column is added (settled point 2).</summary>
    private const double CoverGrowthLimit = 1.5;
    private const double BoardWidth = 834;

    /// <summary>The shape of a window. <paramref name="width"/> and <paramref name="height"/> are the window's (on Windows already through the window-shape seam).</summary>
    public static StoreShape ShapeOf(double width, double height, bool windows, FoldScreen fold)
    {
        if (windows)
        {
            return StoreShape.Windows;
        }

        if (FoldLayout.EffectiveScreen(fold, width).IsInner)
        {
            return StoreShape.TwoPane;
        }

        return IsTabletWindow(width, height) ? StoreShape.Tablet : StoreShape.Phone;
    }

    /// <summary>The corner's own test for a tablet: a window the rail rule calls a tablet upright or sideways (600 wide, the shorter side 600 or more), never a phone held sideways.</summary>
    public static bool IsTabletWindow(double width, double height) =>
        width >= CornerLayout.RailFromWidth && WindowShapeSeam.DeviceShapeOf(width, height) is WindowShape.TabletUpright or WindowShape.TabletLandscape;

    public static StoreSizes SizesOf(double width, double height, bool windows, FoldScreen fold) => SizesOf(ShapeOf(width, height, windows, fold), width);

    /// <summary>The numbers of <paramref name="shape"/> in a window <paramref name="width"/> wide (only the tablet's All books columns follow the width).</summary>
    public static StoreSizes SizesOf(StoreShape shape, double width) => shape == StoreShape.Tablet ? Tablet(width) : Phone(shape);

    // The phone's numbers, as the store had them (Slice 648 B to E). Windows and a fold-out phone keep them until F1 and F3.
    private static StoreSizes Phone(StoreShape shape) => new()
    {
        Shape = shape,
        SidePad = 18, CardWidth = 118, CardGap = 12, RowTitle = 19, RowLine = 12.5, ThemeColumns = 2,
        AllBooksSide = 18, AllBooksMaxWidth = 720, AllBooksGapX = 14, AllBooksGapY = 16, AllBooksColumns = 2, AllBooksBackLeft = 8, GridCoverRadius = 12, GridTitle = 13.5,
        BookMaxWidth = 560, BookSide = 20, BookCover = 138, BookCoverRadius = 16, BookTitle = 24, BookInfo = 13.5, BookBlurb = 15,
        InsideTileWidth = 96, InsideTileHeight = 128, BookRowCard = 118, BookRowTitle = 16, ButtonsBesideCover = false,
        PageBackLeft = 10, BookHeaderGap = 16, BookBlurbTop = 16, BookInsideTop = 16, BookRowTop = 18, InsideGap = 10,
        PlusColumn = 476, PlusSide = 22, PlusTop = 0,
        PopupSheets = false, FilterPopupWidth = FilterPopup, EndPopupWidth = EndPopup, MemberPopupWidth = MemberPopup,
    };

    // The Pad boards (834 wide): side padding 28, covers 140 apart 14, row titles 20, themes in 3 columns, All books in 4 (16 and 18 apart), the book page's cover 250 beside the title (30) and info (14) with the buttons in that column, the blurb 17 at full width,
    // the inside tiles 160 x 214, the rows' 140 cards under 17 px titles, the Dino Plus column 500.
    private static StoreSizes Tablet(double width) => new()
    {
        Shape = StoreShape.Tablet,
        SidePad = TabletSide, CardWidth = 140, CardGap = 14, RowTitle = 20, RowLine = 13, ThemeColumns = 3,
        AllBooksSide = TabletSide, AllBooksMaxWidth = double.PositiveInfinity, AllBooksGapX = TabletGapX, AllBooksGapY = TabletGapY, AllBooksColumns = TabletColumns(width), AllBooksBackLeft = 18, GridCoverRadius = 14, GridTitle = 14,
        BookMaxWidth = double.PositiveInfinity, BookSide = TabletSide, BookCover = 250, BookCoverRadius = 18, BookTitle = 30, BookInfo = 14, BookBlurb = 17,
        InsideTileWidth = 160, InsideTileHeight = 214, BookRowCard = 140, BookRowTitle = 17, ButtonsBesideCover = true,
        PageBackLeft = 16, BookHeaderGap = 28, BookBlurbTop = 22, BookInsideTop = 22, BookRowTop = 22, InsideGap = 12,
        PlusColumn = 500, PlusSide = 22, PlusTop = 30,
        PopupSheets = true, FilterPopupWidth = FilterPopup, EndPopupWidth = EndPopup, MemberPopupWidth = MemberPopup,
    };

    /// <summary>
    /// All books' columns on a tablet: 4 (the boards at 834), and one more only when a cover would otherwise grow past 1.5 times the board's. The board's cover is (834 less two sides less three gaps) over 4.
    /// </summary>
    public static int TabletColumns(double width)
    {
        double boardCover = (BoardWidth - (2 * TabletSide) - ((TabletMinColumns - 1) * TabletGapX)) / TabletMinColumns;
        double limit = boardCover * CoverGrowthLimit;
        double room = Math.Max(0, width - (2 * TabletSide));
        int columns = TabletMinColumns;
        while (columns < TabletMaxColumns && CoverWidth(room, columns) > limit)
        {
            columns++;
        }

        return columns;
    }

    /// <summary>The width of one cover in a grid of <paramref name="columns"/> in <paramref name="room"/> (the sides already off).</summary>
    public static double CoverWidth(double room, int columns) => (room - ((columns - 1) * TabletGapX)) / columns;

    /// <summary>Whether the filter sheet is a centred pop-up: always on a tablet, and (as before part F) on any other window whose content column is 600 wide or more.</summary>
    public static bool FilterIsPopup(StoreSizes sizes, double contentWidth) => sizes.PopupSheets || contentWidth >= LegacyPopupFromContentWidth;

    /// <summary>The corner radii of a sheet card: all four round as a pop-up, the top two as a bottom sheet.</summary>
    public static (double TopLeft, double TopRight, double BottomRight, double BottomLeft) SheetRadii(bool popup, double radius) =>
        popup ? (radius, radius, radius, radius) : (radius, radius, 0, 0);

    /// <summary>The width a sheet card takes in a window <paramref name="available"/> wide: the pop-up's own width (never wider than the window), or the bottom sheet's cap.</summary>
    public static double SheetWidth(double available, double popupWidth) => available > 0 ? Math.Min(available, popupWidth) : popupWidth;

    /// <summary>The tallest a pop-up's scrolling part may be: the share of the window's height it may use, never below <paramref name="floor"/>.</summary>
    public static double SheetScrollMax(double windowHeight, double share, double floor) => Math.Max(floor, windowHeight * share);
}
