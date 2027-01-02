namespace DinoReader.Core;

/// <summary>How much of the shelf's title the header shows (frame K1-de): the title is the first thing to give way, the Grown-ups pill and the flag never do.</summary>
public enum ShelfTitle
{
    Full,
    Short,
    Hidden,
}

/// <summary>
/// The kids' shelf of the 2026-11-08 design (Slice 325 part C, grown-up mock frames K1-K5, KL1, KT1, KT2, KW1) as pure rules: the same chrome kind and rail widths as the corner
/// (<see cref="CornerLayout.ChromeOf"/>), the title give-way, the columns and the header, rail and cover sizes. Sizes are in dp.
/// </summary>
public static class ShelfTitleRules
{
    public const int PhonePortraitColumns = 2;
    public const int TabletPortraitColumns = 3;
    public const int TabletLandscapeColumns = 4;
    public const int PhoneLandscapeMaxColumns = 4;
    public const int WindowsMinColumns = 4;
    public const int MaxColumns = 6;

    private const double PhoneLandscapeShelfPitch = 110;
    private const double WindowsShelfPitch = 190;

    /// <summary>
    /// The title that fits <paramref name="availableWidth"/>: the full form ("My stories") if it does, else the short one ("Stories"), else none (the Dino icon stands alone).
    /// Widths are measured by the page in the title's own font; this is the one rule for all three.
    /// </summary>
    public static ShelfTitle Fit(double availableWidth, double fullWidth, double shortWidth)
    {
        if (fullWidth <= availableWidth)
        {
            return ShelfTitle.Full;
        }

        return shortWidth <= availableWidth ? ShelfTitle.Short : ShelfTitle.Hidden;
    }

    /// <summary>Added to a measured title width: a measure can be a pixel short once the platform rounds it.</summary>
    public const double TitleSlack = 2;

    /// <summary>The width left for the title in a header row: the row less its sides, the icon, the flag button (0 when not shown), the pill and the gaps between the pieces (one per piece after the first).</summary>
    public static double AvailableForTitle(double rowWidth, double sides, double icon, double flagButton, double pill, double gap)
    {
        int pieces = flagButton > 0 ? 4 : 3; // icon, title, [flag], pill
        return Math.Max(0, rowWidth - sides - icon - flagButton - pill - ((pieces - 1) * gap));
    }

    /// <summary>The columns of the shelf (decision 3): phone portrait 2, phone landscape up to 4, tablet portrait 3, tablet landscape 4, Windows 4 and more on a wide window.</summary>
    public static int Columns(ChromeShape shape, double width)
    {
        double room = Math.Max(0, width - shape.RailWidth - SizesOf(shape).Content.Left - SizesOf(shape).Content.Right);
        double gap = SizesOf(shape).GapX;
        return shape.Family switch
        {
            ChromeFamily.Phone => PhonePortraitColumns,
            ChromeFamily.PhoneLandscape => CornerLayout.Fit(room, gap, PhoneLandscapeShelfPitch, CornerLayout.MinColumns, PhoneLandscapeMaxColumns),
            ChromeFamily.TabletPortrait => TabletPortraitColumns,
            ChromeFamily.TabletLandscape => TabletLandscapeColumns,
            _ => CornerLayout.Fit(room, gap, WindowsShelfPitch, WindowsMinColumns, MaxColumns),
        };
    }

    /// <summary>The shelf list's margins, columns and gaps inside its own column (the rail is not part of it): the sides and top of the content padding, no top under a bar.</summary>
    public static WindowShapeSeam.ShelfGeometry Geometry(ChromeShape shape, int columns, FoldScreen screen = default, bool fillsDisplay = true)
    {
        ShelfSizes sizes = SizesOf(shape, screen, fillsDisplay);
        return new WindowShapeSeam.ShelfGeometry(sizes.Content.Left, sizes.Content.Top, sizes.Content.Right, columns, sizes.GapX, sizes.GapY);
    }

    private const int NarrowCoverColumns = 3;

    /// <summary>
    /// The title and menu button of one shelf tile (Slice 714 decision 3), the only place these numbers live: a phone-width shelf of 3 or more columns has narrow covers, so its titles are
    /// smaller with a third line and its menu circle is smaller and nearer the corner; every other shelf keeps two lines at its own title size and Slice 618's circle. Narrow are the closed Galaxy Z Fold8 and
    /// a half-width split on an inner screen; the closed Duo's covers use the full width, so they are not (decision 5).
    /// </summary>
    public static ShelfTileSizes TileSizesOf(ChromeShape shape, int columns, FoldScreen screen = default, bool fillsDisplay = true, double textScale = 1)
    {
        ShelfTileSizes sizes = shape.Family == ChromeFamily.Phone && columns >= NarrowCoverColumns && !FoldLayout.ShelfIsFullWidth(screen, shape.IsRail, fillsDisplay)
            ? new ShelfTileSizes { TitleLines = 3, TitleSize = 13, MenuCircle = 26, MenuInset = 4, MenuGlyph = 14 }
            : new ShelfTileSizes { TitleSize = SizesOf(shape, screen, fillsDisplay).TileTitle };
        return sizes with { TitleLines = sizes.TitleLines + ExtraTitleLines(textScale) };
    }

    /// <summary>Slice 830 A1: the lines a title gains at a large system text size, so its words wrap whole instead of ending in dots: none up to 1.3 times, one up to 1.75, two above (Windows' 225%, the largest phone text size).</summary>
    public static int ExtraTitleLines(double textScale) => textScale > LargeTextScale ? 2 : textScale > MediumTextScale ? 1 : 0;

    private const double MediumTextScale = 1.3;
    private const double LargeTextScale = 1.75;

    /// <summary>The smallest share of the full size a tile title is drawn at before its words must simply fit.</summary>
    public const double TitleFloorShare = 0.6;

    private const double TitleSizeStep = 1;

    /// <summary>A tile title's fitted size and whether the system's text size applies on top of it.</summary>
    public readonly record struct TitleSize(double Size, bool FollowSystem);

    /// <summary>Whether the title, drawn at <paramref name="size"/> with (<paramref name="followSystem"/>) or without the system's text size, wraps within its lines with every word whole.</summary>
    public delegate bool TitleFits(double size, bool followSystem);

    /// <summary>
    /// Slice 830 F1/F2: the size a tile title is drawn at. It keeps <paramref name="full"/> with the system's text size when it fits (its lines, no word broken in the middle); else the largest size, drawn WITHOUT the
    /// system's scale (so the width really follows the size, Slice 821), from what the system would have drawn (<paramref name="full"/> times <paramref name="textScale"/>) down to <see cref="TitleFloorShare"/> of
    /// <paramref name="full"/> at which it fits; the floor when none does. The caller measures each guess on the attached label.
    /// </summary>
    public static TitleSize TitleSizeFor(double full, double textScale, TitleFits fits)
    {
        if (!(full > 0) || fits(full, true))
        {
            return new TitleSize(full, true);
        }

        double floor = Math.Floor(full * TitleFloorShare * 10) / 10;
        for (double size = Math.Floor(full * Math.Max(1, textScale) * 10) / 10; size > floor; size -= TitleSizeStep)
        {
            if (fits(size, false))
            {
                return new TitleSize(size, false);
            }
        }

        return new TitleSize(floor, false);
    }

    /// <summary>The line height of a tile title, times its size (the TileTitleFont style's 1.25).</summary>
    public const double TitleLineHeight = 1.25;

    /// <summary>Slice 830 D1: the least height of a title box of <paramref name="lines"/> lines at <paramref name="size"/>, rounded up: the box is never lower than what the lines draw.</summary>
    public static double MinTitleBox(double size, int lines) => Math.Ceiling(Math.Max(0, lines) * Math.Max(0, size) * TitleLineHeight);

    /// <summary>The longest word of <paramref name="title"/> (the one most likely to be cut in the middle); empty when there is none.</summary>
    public static string LongestWord(string? title) =>
        (title ?? "").Split([' ', '\n', '\u00A0'], StringSplitOptions.RemoveEmptyEntries).OrderByDescending(word => word.Length).FirstOrDefault() ?? "";

    /// <summary>Slice 830 F3: the word a title must show whole, or empty when there is none to keep: Japanese and Chinese (kana, Han) have no spaces and wrap between any two characters, so the "word" is the whole title and only the line count limits it. Korean keeps its spaced words.</summary>
    public static string WordToKeepWhole(string? title)
    {
        string word = LongestWord(title);
        return word.Any(WrapsBetweenCharacters) ? "" : word;
    }

    private static bool WrapsBetweenCharacters(char c) => c is (>= '\u3040' and <= '\u30ff') or (>= '\u3400' and <= '\u4dbf') or (>= '\u4e00' and <= '\u9fff') or (>= '\uf900' and <= '\ufaff');

    /// <summary>Slice 830 F2: whether the system's text size moved since the titles were last set up (a change inside one line band keeps the shelf's shape key, but the titles' line height and box follow the scale).</summary>
    public static bool TextScaleMoved(double configured, double now) => Math.Abs(now - configured) > 0.01;

    /// <summary>The grid sizes of <paramref name="shape"/> on a foldable's screen: the closed Duo's are mock F's (Slice 714), every other screen's <see cref="SizesOf(ChromeShape)"/>. The header's sizes are <see cref="HeaderSizesOf"/>.</summary>
    public static ShelfSizes SizesOf(ChromeShape shape, FoldScreen screen, bool fillsDisplay) =>
        FoldLayout.ShelfIsFullWidth(screen, shape.IsRail, fillsDisplay) ? OuterDuoGrid(SizesOf(shape)) : SizesOf(shape);

    /// <summary>
    /// The sizes the header is drawn with while <paramref name="shownTab"/> is open: mock F's header over the closed Duo's covers (Slice 714), and the 44 high language pill beside the unfolded Duo's narrow rail (Slice 698 C5, board D8); the other tabs there, and every other screen, keep <see cref="SizesOf(ChromeShape)"/>.
    /// </summary>
    public static ShelfSizes HeaderSizesOf(ChromeShape shape, FoldScreen screen, bool fillsDisplay, CornerTab shownTab) =>
        shape.Narrow && screen.Device == FoldDevice.Duo ? InnerDuoHeader(SizesOf(shape))
        : FoldLayout.ShelfIsFullWidth(screen, shape.IsRail, fillsDisplay) && shownTab == CornerTab.Books ? OuterDuoHeader(SizesOf(shape)) : SizesOf(shape);

    // Slice 698 C5, board D8: the row beside the rail holds a language pill like the closed Duo's, 44 high (radius 22) with a 30 flag and a 14 chevron.
    private static ShelfSizes InnerDuoHeader(ShelfSizes rail) => rail with { FlagButton = StoreLayout.DuoLanguageButtonHeight, Flag = 30, FlagButtonWidth = 66 };

    // Slice 714, mock F: 16 at the left and nothing beyond the system's 84 pt at the right, 14 above, 10 below, gap 10, the icon 36 (radius 10), the title 21, a flag pill 44 tall (6 + 30 flag + 6 + 14 chevron + 10 wide).
    private static ShelfSizes OuterDuoHeader(ShelfSizes phone) => phone with
    {
        Header = new Edges(16, 14, 0, 10), HeaderGap = 10, Icon = 36, IconRadius = 10, Title = 21, FlagButton = 44, Flag = 30, FlagButtonWidth = 66,
    };

    // Slice 714, mock F (docs/design/dino-reader/2026-12-25-duo-outer-shelf/project/OptF.dc.html): 16 at the sides, 14 between columns, 16 between rows, covers of radius 14 with a 3 dp shadow, 14 dp titles 6 under them.
    private static ShelfSizes OuterDuoGrid(ShelfSizes phone) => phone with
    {
        Content = new Edges(16, 0, 16, 0), GapX = 14, GapY = 16, CoverRadius = 14, ShadowOffset = 3, TileTitle = 14, TileGap = 6,
    };

    public static ShelfSizes SizesOf(ChromeShape shape) => shape.Family switch
    {
        ChromeFamily.Phone => BarSizes(shape.Width),
        ChromeFamily.PhoneLandscape => PhoneLandscapeSizes(),
        ChromeFamily.TabletPortrait when !shape.IsRail => TabletBarSizes(),
        ChromeFamily.TabletLandscape when !shape.IsRail => TabletBarSizes(),
        ChromeFamily.TabletPortrait => TabletSizes(CornerLayout.TabletPortraitRail, new Edges(26, 40, 18, 32), new Edges(28, 40, 32, 0)),
        ChromeFamily.TabletLandscape => TabletSizes(CornerLayout.TabletLandscapeRail, new Edges(32, 36, 20, 32), new Edges(32, 36, 40, 0)),
        ChromeFamily.Windows when shape.Corner => WindowsCornerSizes(),
        _ => WindowsSizes(),
    };

    // Slice 648 F2: the corner's header and list on a tablet that has the bottom bar: the phone's header row (widest class) with the tablet's book sizes (covers of radius 18 with a 5 dp shadow, 17 dp titles, 18 and 28 between) and the boards' 28 sides.
    private static ShelfSizes TabletBarSizes() => BarSizes(PhoneWidth.Large) with
    {
        Title = 28, Header = new Edges(CornerLayout.TabletBarSide, 10, 20, 18), Content = new Edges(CornerLayout.TabletBarSide, 0, CornerLayout.TabletBarSide, 0), GapX = 18, GapY = 28, CoverRadius = 18, ShadowOffset = 5, TileTitle = 17, TileGap = 7,
    };

    // Frames K1 to K4: the cream header (icon, title, flag, pill) and the 2-column grid.
    private static ShelfSizes BarSizes(PhoneWidth width) => width switch
    {
        PhoneWidth.Compact => Bar(new Edges(16, 10, 12, 14), 10, 40, 11, 22, 44, 26, 44, 11, 14, new Edges(14, 0, 14, 0), 12, 14, 14),
        PhoneWidth.Regular => Bar(new Edges(18, 10, 12, 16), 10, 44, 12, 22, 44, 26, 44, 11, 14, new Edges(16, 0, 16, 0), 14, 16, 14.5),
        PhoneWidth.Medium => Bar(new Edges(18, 10, 12, 16), 10, 44, 12, 22, 48, 30, 48, 14, 18, new Edges(16, 0, 16, 0), 14, 16, 14.5),
        _ => Bar(new Edges(22, 10, 16, 18), 10, 48, 13, 24, 48, 30, 48, 14, 18, new Edges(20, 0, 20, 0), 16, 18, 15),
    };

    private static ShelfSizes Bar(
        Edges header, double headerGap, double icon, double iconRadius, double title, double flagButton, double flag, double pillHeight, double pillLeft, double pillRight,
        Edges content, double gapX, double gapY, double tileTitle) =>
        new()
        {
            Header = header, HeaderGap = headerGap, Icon = icon, IconRadius = iconRadius, Title = title, FlagButton = flagButton, Flag = flag,
            PillHeight = pillHeight, PillLabel = 15, PillPadLeft = pillLeft, PillPadRight = pillRight, PillGap = 6, PillIcon = 20, PillRadius = pillHeight / 2,
            Content = content, GapX = gapX, GapY = gapY, CoverRadius = 16, ShadowOffset = 4, TileTitle = tileTitle, TileGap = 7,
        };

    // Frame KL1: the cream rail 250 with the name row and a full-width Grown-ups pill, four columns.
    private static ShelfSizes PhoneLandscapeSizes() => new()
    {
        RailWidth = CornerLayout.PhoneLandscapeRail, RailPadding = new Edges(14, 18, 14, 18), RailGap = 10, Icon = 28, IconRadius = 8, Title = 16, FlagButton = 44, Flag = 26,
        PillHeight = 44, PillLabel = 15, PillIcon = 20, PillGap = 6, PillRadius = 22,
        Content = new Edges(22, 18, 50, 0), GapX = 14, GapY = 16, CoverRadius = 16, ShadowOffset = 4, TileTitle = 14, TileGap = 7,
    };

    // Frames KT1 and KT2: the rail 260 / 290, covers of radius 18 with a 5 dp shadow.
    private static ShelfSizes TabletSizes(double rail, Edges padding, Edges content) => new()
    {
        RailWidth = rail, RailPadding = padding, RailGap = 12, Icon = 40, IconRadius = 12, Title = 20, FlagButton = 48, Flag = 30,
        PillHeight = 56, PillLabel = 16, PillIcon = 22, PillGap = 8, PillRadius = 28,
        Content = content, GapX = 18, GapY = 28, CoverRadius = 18, ShadowOffset = 5, TileTitle = 17, TileGap = 7,
    };

    // Slice 648 F1 (boards Win*): the grown-ups' corner's rail on Windows: 210 wide, padding 16 and 12, the Dino icon 36 (radius 10) and "Dino" 18 over the rows; the covers and gaps are the shelf's, so the grid follows the freed width.
    private static ShelfSizes WindowsCornerSizes() => WindowsSizes() with
    {
        RailWidth = CornerLayout.WindowsCornerRail, RailPadding = new Edges(12, 16, 12, 16), RailGap = 4, Icon = 36, IconRadius = 10, Title = 18,
    };

    // Frame KW1: the rail 280, covers 16 at 4 columns.
    private static ShelfSizes WindowsSizes() => new()
    {
        RailWidth = CornerLayout.WindowsRail, RailPadding = new Edges(28, 14, 20, 24), RailGap = 10, Icon = 40, IconRadius = 12, Title = 21, FlagButton = 48, Flag = 30,
        PillHeight = 52, PillLabel = 15.5, PillIcon = 22, PillGap = 8, PillRadius = 26,
        Content = new Edges(32, 20, 40, 0), GapX = 18, GapY = 24, CoverRadius = 16, ShadowOffset = 4, TileTitle = 16, TileGap = 7,
    };
}

/// <summary>One shelf tile's title and menu button (<see cref="ShelfTitleRules.TileSizesOf"/>); the defaults are the shelf's normal tile (Slice 618's button). Dp. The button's tap area is 48 at every size.</summary>
public sealed record ShelfTileSizes
{
    /// <summary>The most lines a title takes; every tile keeps the height of this many.</summary>
    public int TitleLines { get; init; } = 2;
    public double TitleSize { get; init; } = 14;

    /// <summary>The white circle's width.</summary>
    public double MenuCircle { get; init; } = 34;

    /// <summary>The circle's distance from the cover's top and right edge.</summary>
    public double MenuInset { get; init; } = 8;
    public double MenuGlyph { get; init; } = 18;
}

/// <summary>The sizes of the kids' shelf's chrome and grid for one <see cref="ChromeShape"/> (the fields of the other chrome kind are 0). Dp.</summary>
public sealed record ShelfSizes
{
    public Edges Header { get; init; }
    public double HeaderGap { get; init; }
    public double Icon { get; init; }
    public double IconRadius { get; init; }
    public double Title { get; init; }
    public double FlagButton { get; init; }
    public double Flag { get; init; }

    /// <summary>0: the flag button is round, <see cref="FlagButton"/> across; else it is a pill this wide with a chevron, <see cref="FlagButton"/> tall (Slice 714, mock F).</summary>
    public double FlagButtonWidth { get; init; }

    /// <summary>The width the flag button takes in the header row.</summary>
    public double FlagWidth => FlagButtonWidth > 0 ? FlagButtonWidth : FlagButton;

    public double PillHeight { get; init; }
    public double PillLabel { get; init; }
    public double PillPadLeft { get; init; }
    public double PillPadRight { get; init; }
    public double PillGap { get; init; }
    public double PillIcon { get; init; }
    public double PillRadius { get; init; }

    public double RailWidth { get; init; }
    public Edges RailPadding { get; init; }
    public double RailGap { get; init; }

    public Edges Content { get; init; }
    public double GapX { get; init; }
    public double GapY { get; init; }
    public double CoverRadius { get; init; }
    public double ShadowOffset { get; init; }
    public double TileTitle { get; init; }
    public double TileGap { get; init; }
}
