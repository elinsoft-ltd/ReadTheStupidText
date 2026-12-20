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

    // Windows (Slice 648 F1, the Win boards): the filters as an always-open panel at the right of All books, the book page's blurb and buttons in the details column, the plans in two columns.
    /// <summary>All books shows the filters as a docked panel (no "Add filter", no sheet); false in a content column too narrow for it.</summary>
    public bool FilterPanel { get; init; }
    public double FilterPanelWidth { get; init; }

    /// <summary>The blurb sits in the details column beside the cover (Windows), not under the header at full width.</summary>
    public bool BlurbBesideCover { get; init; }
    public double DetailsMaxWidth { get; init; }
    public double ButtonsMaxWidth { get; init; }

    /// <summary>The Dino Plus page draws covers, headline and benefits on the left and the plans column on the right.</summary>
    public bool PlusTwoColumns { get; init; }
    public double PlusPlansColumn { get; init; }
    public double PlusColumnGap { get; init; }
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
    public static StoreSizes SizesOf(StoreShape shape, double width) => shape switch
    {
        StoreShape.Tablet => Tablet(width),
        StoreShape.Windows => Windows(Math.Max(0, width - CornerLayout.WindowsCornerRail)),
        _ => Phone(shape),
    };

    // The Win boards (1280 wide, the rail 210): side padding 36, covers 150 apart 14, row titles 20, themes in 3 columns; All books beside the 300 filter panel (covers 14 radius, 16 and 18 apart); the book page's cover 250 beside badges,
    // title 32, info 14, blurb 16 and the buttons (at most 420 wide, the column at most 520), the inside tiles 150 x 200, the rows' 140 cards under 17 px titles; the Dino Plus page in two columns (sides 56, plans column 400, 48 between).
    // <paramref name="content"/> is the window less the rail. Under 600 the panel gives way to the chips row and pop-up, under 760 the plans are the tablet's one 500 column, and the book page's cover is 180 (W6, W7, W10).
    private static StoreSizes Windows(double content)
    {
        bool panel = content >= WindowsPanelFromContent;
        return new StoreSizes
        {
            Shape = StoreShape.Windows,
            SidePad = WindowsSide, CardWidth = 150, CardGap = 14, RowTitle = 20, RowLine = 13, ThemeColumns = 3,
            AllBooksSide = WindowsSide, AllBooksMaxWidth = double.PositiveInfinity, AllBooksGapX = TabletGapX, AllBooksGapY = TabletGapY, AllBooksColumns = WindowsColumns(content, panel), AllBooksBackLeft = 26, GridCoverRadius = 14, GridTitle = 14,
            BookMaxWidth = double.PositiveInfinity, BookSide = WindowsSide, BookCover = content >= WindowsPreviewSplitFromContent ? 250 : WindowsNarrowCover, BookCoverRadius = 18, BookTitle = 32, BookInfo = 14, BookBlurb = 16,
            InsideTileWidth = 150, InsideTileHeight = 200, BookRowCard = 140, BookRowTitle = 17, ButtonsBesideCover = true, BlurbBesideCover = true, DetailsMaxWidth = 520, ButtonsMaxWidth = 420,
            PageBackLeft = 24, BookHeaderGap = 36, BookBlurbTop = 4, BookInsideTop = 24, BookRowTop = 22, InsideGap = 12,
            PlusColumn = 500, PlusSide = content >= WindowsPlusTwoColumnsFromContent ? 56 : 22, PlusTop = content >= WindowsPlusTwoColumnsFromContent ? 8 : 30,
            PlusTwoColumns = content >= WindowsPlusTwoColumnsFromContent, PlusPlansColumn = 400, PlusColumnGap = 48,
            PopupSheets = true, FilterPopupWidth = FilterPopup, EndPopupWidth = WindowsEndPopup, MemberPopupWidth = MemberPopup,
            FilterPanel = panel, FilterPanelWidth = WindowsPanel,
        };
    }

    public const double WindowsSide = 36;
    /// <summary>The filter panel as drawn (WinAllBooks.dc.html): <c>width:300px</c> with 22 padding each side and a 1 px line, content-box (only the board's root sets border-box), so 345 in all.</summary>
    public const double WindowsPanel = 345;
    public const double WindowsEndPopup = 440;
    public const double WindowsNarrowCover = 180;

    /// <summary>The least content column (the window less the rail) that holds the 345 panel, the two sides and two covers of <see cref="WindowsMinCover"/> with their gap (W6): 643.</summary>
    public const double WindowsPanelFromContent = WindowsPanel + (2 * WindowsSide) + (2 * WindowsMinCover) + TabletGapX;

    /// <summary>The preview is split (picture and words side by side) from this content column (W8).</summary>
    public const double WindowsPreviewSplitFromContent = 600;

    /// <summary>The Dino Plus page keeps two columns from this content width (W10); narrower, it is the tablet's one centred column.</summary>
    public const double WindowsPlusTwoColumnsFromContent = 760;

    public const double WindowsMinCover = 105;
    private const int WindowsBoardColumns = 5;
    private const double WindowsBoardContent = 1070; // the boards' 1280 window less the 210 rail

    /// <summary>
    /// All books' columns on Windows (W5): 5 at the boards' 1280, one fewer for every time a cover would be narrower than 105 (never under 2), one more while a cover would grow past 1.5 times the board's.
    /// <paramref name="content"/> is the window less the rail; the panel (when docked) takes its width off the list.
    /// </summary>
    public static int WindowsColumns(double content, bool panel)
    {
        double boardCover = WindowsCoverWidth(ListRoom(WindowsBoardContent, true), WindowsBoardColumns);
        double limit = boardCover * CoverGrowthLimit;
        double room = ListRoom(content, panel);
        int columns = WindowsBoardColumns;
        while (columns > 2 && WindowsCoverWidth(room, columns) < WindowsMinCover)
        {
            columns--;
        }

        while (columns < TabletMaxColumns && WindowsCoverWidth(room, columns) > limit)
        {
            columns++;
        }

        return columns;
    }

    private static double ListRoom(double content, bool panel) => Math.Max(0, content - (panel ? WindowsPanel : 0) - (2 * WindowsSide));

    /// <summary>The width of one cover in a Windows grid of <paramref name="columns"/> in <paramref name="room"/> (the sides and the panel already off).</summary>
    public static double WindowsCoverWidth(double room, int columns) => (room - ((columns - 1) * TabletGapX)) / columns;

    /// <summary>The free preview's picture (3 parts) and words (2 parts) stand side by side on Windows from a content column (the window less the rail) of 600; narrower, the phone's preview (W8).</summary>
    public static bool PreviewIsSplit(double windowWidth, bool windows) =>
        windows && windowWidth - CornerLayout.WindowsCornerRail >= WindowsPreviewSplitFromContent;

    /// <summary>
    /// Slice 648 F1 (WinBook): the width of the book buttons in the details column beside the cover, 0 when the column has no room: the column (the grid less its two sides, the cover and the gap) capped at <paramref name="max"/>.
    /// A Fill view with a finite maximum is centred in MAUI, so the page gives the buttons this width at the column's left edge instead.
    /// </summary>
    public static double ButtonsColumnWidth(double gridWidth, double sides, double cover, double gap, double max) =>
        Math.Min(max, Math.Max(0, gridWidth - sides - cover - gap));

    public const double PreviewSplitGap = 20;
    public const double PreviewSplitSide = 24;
    public const int PreviewPicturePart = 3;
    public const int PreviewWordsPart = 2;

    /// <summary>The picture's width in the split preview: 3 of the 5 parts of the room that is left after the gap between the two.</summary>
    public static double PreviewPictureWidth(double room) =>
        Math.Max(0, (room - PreviewSplitGap) * PreviewPicturePart / (PreviewPicturePart + PreviewWordsPart));

    /// <summary>The split preview's picture radius (WinPreview) and where the cropped picture is held: object-fit cover, centred sideways, 38% down the overflow.</summary>
    public const double PreviewPictureRadius = 18;
    public const double PreviewPictureFocusY = 0.38;

    /// <summary>The frame a picture of <paramref name="aspect"/> (width over height) is drawn in so it covers an area, cropped to fill, centred sideways and held <see cref="PreviewPictureFocusY"/> of the way down what overflows (CSS object-position 50% 38%). An unknown shape fills the area.</summary>
    public static (double X, double Y, double Width, double Height) PreviewCoverFrame(double areaWidth, double areaHeight, double aspect)
    {
        if (areaWidth <= 0 || areaHeight <= 0 || aspect <= 0)
        {
            return (0, 0, Math.Max(0, areaWidth), Math.Max(0, areaHeight));
        }

        bool widthBound = areaWidth / areaHeight >= aspect;
        double width = widthBound ? areaWidth : areaHeight * aspect;
        double height = widthBound ? areaWidth / aspect : areaHeight;
        return ((areaWidth - width) / 2, (areaHeight - height) * PreviewPictureFocusY, width, height);
    }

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

    /// <summary>The room under a cover of the Windows grid: two title lines, the 5 gap and the tallest pill (one line 22; two lines when the longest pill words do not fit beside the star in the narrowest cover), at the system's text scale.</summary>
    public static double GridWordsHeight(double titleSize, int longestPill, double textScale)
    {
        double pill = (longestPill * textScale) > PillOneLineLetters ? PillTwoLines : PillOneLine;
        return Math.Ceiling(((2 * TitleLineHeight * titleSize) + pill) * textScale) + PillGap;
    }

    private const double TitleLineHeight = 1.2;
    private const double PillOneLine = 22;
    private const double PillTwoLines = 38;
    private const double PillGap = 5;
    private const int PillOneLineLetters = 13;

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
