namespace DinoReader.Core;

/// <summary>The four tabs of the grown-ups' corner (Slice 325 part A; Slice 598 adds Playlists after Books). Never persisted.</summary>
public enum CornerTab
{
    Books,
    Playlists,
    Store,
    Settings,
}

/// <summary>The corner's and the shelf's chrome: a bar (header on top, tabs along the bottom for the corner) under 600 dp wide, a left rail from 600.</summary>
public enum ChromeKind
{
    Bar,
    Rail,
}

/// <summary>Which of the 2026-11-08 mock's size families a window belongs to; the rail width, columns and sizes follow it.</summary>
public enum ChromeFamily
{
    Phone,
    PhoneLandscape,
    TabletPortrait,
    TabletLandscape,
    Windows,
}

/// <summary>The width class of a bar (phone portrait): iPhone 8 (375), iPhone 15 Pro (393), Pixel 10 Pro (412) and iPhone 17 Pro Max (440) have their own sizes in the mock.</summary>
public enum PhoneWidth
{
    Compact,
    Regular,
    Medium,
    Large,
}

/// <summary>Four sides in dp, in the order of a Thickness.</summary>
public readonly record struct Edges(double Left, double Top, double Right, double Bottom);

/// <summary>What chrome a window gets: the kind, the family, the phone width class (bars) and the rail width in dp (0 for a bar).</summary>
public readonly record struct ChromeShape(ChromeKind Kind, ChromeFamily Family, PhoneWidth Width, double RailWidth, bool Corner = false)
{
    /// <summary>The grown-ups' corner on Windows (Slice 648 F1, boards Win*): its rail is the boards' white 210 wide rail, not the kids' shelf's 270 one. False for every other chrome.</summary>
    public bool IsWindowsCorner => Corner && Family == ChromeFamily.Windows;

    public bool IsRail => Kind == ChromeKind.Rail;

    /// <summary>The tour's rail on an open foldable (Slice 701 part E, boards duo_T1 to duo_T5): the tabs stacked, icon over word, in a rail 84 wide. False for every other chrome; made only by <see cref="CornerLayout.NarrowRailOf"/>.</summary>
    public bool Narrow { get; init; }

    /// <summary>The rail's coral button says "Back to my child's shelf" (full words fit) on tablets and Windows, "Child's shelf" on a phone held sideways.</summary>
    public bool FullWords => IsRail && Family != ChromeFamily.PhoneLandscape;

    public bool IsTabletPortrait => Family == ChromeFamily.TabletPortrait;

    /// <summary>A tablet held upright or sideways (Slice 648 F2: the corner's menu is the bottom bar there, the family keeps the tablet's book sizes).</summary>
    public bool IsTablet => Family is ChromeFamily.TabletPortrait or ChromeFamily.TabletLandscape;
}

/// <summary>
/// The grown-ups' corner of the 2026-11-08 design (Slice 325 part A, grown-up mock frames P1-P5, L1, T1, T2, W1), as pure rules: which chrome a window gets, the sizes of its header, rail and tabs,
/// the Books grid and the cover. The shelf (<see cref="ShelfTitleRules"/>) uses the same <see cref="ChromeShape"/>. Sizes are in dp; the status area and the home-bar inset belong to the platform (safe areas).
/// </summary>
public static class CornerLayout
{
    /// <summary>Whether the corner header draws the Dino icon: always on a rail; on a bar before "Books" and, on a phone, before "Store" (a tablet's Store is the word alone, PadMain).</summary>
    public static bool HeaderShowsIcon(bool rail, bool tabletBar, CornerTab tab) =>
        rail || tab == CornerTab.Books || (tab == CornerTab.Store && !tabletBar);

    /// <summary>From this width the chrome is a left rail (decision 2 of the slice); a window held sideways always gets one.</summary>
    public const double RailFromWidth = LandscapeLayout.TabletShortSide;

    public const double PhoneLandscapeRail = 250;
    public const double TabletPortraitRail = 260;
    public const double TabletLandscapeRail = 290;
    public const double WindowsRail = 270; // mock WL1/WL2 (One Shelf with a Lock) draws the rail 270 wide; the kids' shelf keeps it

    /// <summary>Slice 648 F1 (boards WinMain, WinAllBooks, WinBook, WinPreview, WinPlans; newer than WL1/WL2): the grown-ups' corner's rail on Windows is 210 wide, on Books, Playlists, Store and Settings alike.</summary>
    public const double WindowsCornerRail = 210;

    private const double CompactBelow = 380;
    private const double RegularBelow = 400;
    private const double MediumBelow = 430;

    public const int PhonePortraitBooks = 3;
    public const int TabletPortraitMaxColumns = 3;
    public const int TabletLandscapeColumns = 4;
    public const int WindowsMinColumns = 4;
    public const int MaxColumns = 6;
    public const int MinColumns = 2;
    public const int PhoneLandscapeMaxBooks = 5;

    /// <summary>The cover width a column needs at least, by family: it picks how many columns a narrow window keeps.</summary>
    private const double PhoneLandscapeBookPitch = 90;
    private const double TabletPortraitBookPitch = 120;
    private const double WindowsBookPitch = 190;

    /// <summary>
    /// The chrome for a window of this size. <paramref name="width"/> and <paramref name="height"/> are the window's, already passed through <see cref="WindowShapeSeam.Effective"/> on Windows.
    /// A rail from 600 dp wide, or whenever the window is held sideways (a 568 x 320 phone has no room for a bottom bar); Windows is always a rail.
    /// </summary>
    public static ChromeShape ChromeOf(double width, double height, bool windows)
    {
        PhoneWidth phone = PhoneWidthOf(width);
        if (windows)
        {
            return new ChromeShape(ChromeKind.Rail, ChromeFamily.Windows, phone, WindowsRail);
        }

        if (width < RailFromWidth && !LandscapeLayout.IsLandscape(width, height))
        {
            return new ChromeShape(ChromeKind.Bar, ChromeFamily.Phone, phone, 0);
        }

        return WindowShapeSeam.DeviceShapeOf(width, height) switch
        {
            WindowShape.TabletUpright => new ChromeShape(ChromeKind.Rail, ChromeFamily.TabletPortrait, phone, TabletPortraitRail),
            WindowShape.TabletLandscape => new ChromeShape(ChromeKind.Rail, ChromeFamily.TabletLandscape, phone, TabletLandscapeRail),
            _ => new ChromeShape(ChromeKind.Rail, ChromeFamily.PhoneLandscape, phone, PhoneLandscapeRail),
        };
    }

    /// <summary>The chrome on a foldable's screen (Slice 403): the inner screen is a rail (the tablet-landscape family) of 230; every other screen and device keeps <see cref="ChromeOf(double, double, bool)"/>.</summary>
    public static ChromeShape ChromeOf(double width, double height, bool windows, FoldScreen screen) =>
        FoldLayout.EffectiveScreen(screen, width).IsInner ? new ChromeShape(ChromeKind.Rail, ChromeFamily.TabletLandscape, PhoneWidthOf(width), FoldLayout.InnerCornerRail) : ChromeOf(width, height, windows);

    /// <summary>
    /// The chrome of the grown-ups' corner (Slice 648 F2): as <see cref="ChromeOf(double, double, bool)"/>, except that a tablet (iPad or Android, upright or sideways) gets the phone's bottom bar, as the iPad boards draw it, so the menu
    /// never jumps from the side to the bottom when the store opens. The family stays the tablet's (its book sizes, its columns). A phone held sideways, Windows and a foldable's screens keep their rail. The kids' shelf keeps <see cref="ChromeOf(double, double, bool)"/>.
    /// </summary>
    public static ChromeShape CornerChromeOf(double width, double height, bool windows, bool foldable)
    {
        ChromeShape shape = ChromeOf(width, height, windows);
        if (windows)
        {
            return shape with { RailWidth = WindowsCornerRail, Corner = true }; // Slice 648 F1: the corner's own rail; the kids' shelf keeps 270
        }

        return !foldable && shape.IsTablet ? shape with { Kind = ChromeKind.Bar, RailWidth = 0 } : shape;
    }

    /// <summary>
    /// The corner's chrome on a foldable's screen: the inner screen's menu is the bottom bar on every tab, as on a tablet (Slice 648 F3, D4: it never jumps from the side to the bottom when the store opens; the family stays the inner screen's, so
    /// the Books grid keeps the shelf's four columns, one grid in both lock states); every other screen is <see cref="CornerChromeOf(double, double, bool, bool)"/>. The kids' shelf keeps its rail (<see cref="ChromeOf(double, double, bool, FoldScreen)"/>).
    /// </summary>
    public static ChromeShape CornerChromeOf(double width, double height, bool windows, FoldScreen screen) =>
        FoldLayout.EffectiveScreen(screen, width).IsInner ? ChromeOf(width, height, windows, screen) with { Kind = ChromeKind.Bar, RailWidth = 0 } : CornerChromeOf(width, height, windows, screen.IsFoldable);

    /// <summary>The narrow rail of the Duo boards (duo_T1 to duo_T5).</summary>
    public const double NarrowRail = 84;

    /// <summary>
    /// The corner's chrome while the tour runs on an open foldable (Slice 701 part E, E4): the narrow rail in place of the bottom bar, as much wider as the system keeps free at the left (<paramref name="leftInset"/>). When the tour ends the
    /// corner is <see cref="CornerChromeOf(double, double, bool, FoldScreen)"/> again.
    /// </summary>
    public static ChromeShape NarrowRailOf(double width, double leftInset) =>
        new(ChromeKind.Rail, ChromeFamily.TabletLandscape, PhoneWidthOf(width), NarrowRail + Math.Max(0, leftInset)) { Narrow = true };

    /// <summary>The sizes of <paramref name="shape"/> on a foldable's screen: the inner screen's Books gap is the mock's (14 Duo, 12 Folds), and its rail (the kids' shelf's) has 44 high tabs; else <see cref="SizesOf(ChromeShape)"/>. The corner's bar on the inner screen is the tablet's bar.</summary>
    public static CornerSizes SizesOf(ChromeShape shape, double width, FoldScreen screen)
    {
        FoldScreen effective = FoldLayout.EffectiveScreen(screen, width);
        if (!effective.IsInner || shape.Narrow)
        {
            return SizesOf(shape);
        }

        CornerSizes sizes = SizesOf(shape) with { GapX = FoldLayout.CornerBookGap(effective) ?? 0 };
        return shape.IsRail ? sizes with { RailWidth = FoldLayout.InnerCornerRail, TabHeight = FoldLayout.InnerCornerTabHeight } : sizes;
    }

    /// <summary>The Books columns on a foldable's screen (outer 4, Ultra 3; inner 5, Ultra 4); else <see cref="BookColumns(ChromeShape, double)"/>.</summary>
    public static int BookColumns(ChromeShape shape, double width, FoldScreen screen) =>
        FoldLayout.CornerBookColumns(FoldLayout.EffectiveScreen(screen, width)) ?? BookColumns(shape, width);

    public static PhoneWidth PhoneWidthOf(double width) => width switch
    {
        < CompactBelow => PhoneWidth.Compact,
        < RegularBelow => PhoneWidth.Regular,
        < MediumBelow => PhoneWidth.Medium,
        _ => PhoneWidth.Large,
    };

    /// <summary>Whether the coral button keeps its words: only when the title (as wide as it needs) and the button with its label fit one row. The title never gives way; the label does (frame P1 note).</summary>
    public static bool PillKeepsLabel(double headerWidth, double titleWidth, double pillWithLabelWidth, double gap) =>
        titleWidth + gap + pillWithLabelWidth <= headerWidth;

    /// <summary>Line height multiple of a bar tab label: room for descenders ("g") and for Arabic and Farsi marks above and below the line (Slice 349).</summary>
    public const double TabLabelLineHeight = 1.4;

    /// <summary>The least height of one bar tab (Slice 349). As in the mock (frame P1: the bar's 4 pt padding around a 52 pt row), the padding is the bar's and the row is <see cref="CornerSizes.TabRow"/> (52 or 56) holding the pill, the 2 gap and one label line at <see cref="TabLabelLineHeight"/>, which always fit; only a content taller than the row (a larger system font scale) grows it.</summary>
    public static double TabBarMinHeight(CornerSizes sizes, double labelGap)
    {
        double content = sizes.TabPillHeight + labelGap + Math.Ceiling(sizes.TabLabel * TabLabelLineHeight);
        return sizes.TabBar.Top + sizes.TabBar.Bottom + Math.Max(sizes.TabRow, content);
    }

    /// <summary>The foot's gaps in the rail (Slice 746 line e): the line's bottom margin and the stack's spacing, in dp.</summary>
    public const double RailFootGap = 4;

    /// <summary>
    /// Whether the rail has the height for four tab rows, the foot's line and lock row, and the open lock's tip (Slice 746 line e). The rail's rows are spaced
    /// <see cref="CornerSizes.RailGap"/> apart (six rows, five gaps); the tabs and the lock row never move or shrink, so when this is false the tip is hidden.
    /// A name on two lines grows its row (Slice 821), so the rows count as tall as they are drawn (<paramref name="tabRowHeights"/>), never under <see cref="CornerSizes.TabHeight"/>: a row not given or not laid out yet counts at that.
    /// No screen size is named: the answer comes from the rail's height, its rows, its sizes and the tip's measured height at the rail's width.
    /// </summary>
    public static bool RailTipFits(double railHeight, CornerSizes sizes, double lockRowHeight, double tipHeight, params ReadOnlySpan<double> tabRowHeights)
    {
        const int Tabs = 4;
        const int RailRows = 6;
        double tabs = (RailRows - 1) * sizes.RailGap;
        for (int i = 0; i < Tabs; i++)
        {
            tabs += Math.Max(sizes.TabHeight, i < tabRowHeights.Length ? tabRowHeights[i] : 0);
        }

        double foot = 1 + RailFootGap + RailFootGap + lockRowHeight + RailFootGap + tipHeight; // line, its margin, the stack's spacing, the lock row, the spacing, the tip
        return tabs + foot <= railHeight;
    }

    /// <summary>Slice 841: the least height of a touch target, in dp; the side menu's rows never go under it.</summary>
    public const double TouchTarget = 44;

    /// <summary>Slice 841: the gap between the side menu's rows when they have to be squeezed to fit.</summary>
    public const double TightRailGap = 2;

    /// <summary>Slice 841: the gap between the rows, the least height of a row and of the lock row the side menu is drawn with.</summary>
    public readonly record struct RailSpacing(double Gap, double TabHeight, double LockHeight);

    /// <summary>
    /// Slice 841: the spacing of the side menu's four rows and its lock row in a rail <paramref name="railHeight"/> high. Where everything fits at the sizes' own spacing (normal text on a tall window) nothing changes; else the gap
    /// goes to <see cref="TightRailGap"/>, and if that is still too little the rows and the lock row go down to <see cref="TouchTarget"/> (never under it). What does not fit then is left to the menu's scroll.
    /// <paramref name="grownRows"/> are the rows' drawn heights that are more than the least height they had (a name on two lines, a large text size): they keep what they need.
    /// </summary>
    public static RailSpacing RailSpacingFor(double railHeight, CornerSizes sizes, double lockHeight, double grownLock, params ReadOnlySpan<double> grownRows)
    {
        var own = new RailSpacing(sizes.RailGap, sizes.TabHeight, lockHeight);
        if (!(railHeight > 0) || RailRowsFit(railHeight, own, grownLock, grownRows))
        {
            return own;
        }

        var tight = own with { Gap = Math.Min(own.Gap, TightRailGap) };
        if (RailRowsFit(railHeight, tight, grownLock, grownRows))
        {
            return tight;
        }

        return tight with { TabHeight = Math.Min(own.TabHeight, TouchTarget), LockHeight = Math.Min(own.LockHeight, TouchTarget) };
    }

    // four rows, four gaps (three between the rows and one above the foot), and the foot: its line, the margin, the spacing and the lock row
    private static bool RailRowsFit(double railHeight, RailSpacing spacing, double grownLock, ReadOnlySpan<double> grownRows)
    {
        const int Tabs = 4;
        double total = Tabs * spacing.Gap + 1 + 2 * RailFootGap + Math.Max(spacing.LockHeight, grownLock);
        for (int i = 0; i < Tabs; i++)
        {
            total += Math.Max(spacing.TabHeight, i < grownRows.Length ? grownRows[i] : 0);
        }

        return total <= railHeight;
    }

    /// <summary>What the rail's tip was drawn with when it was found cut off: the rail's height, the tip's measured height (it follows the text size) and the lock state.</summary>
    public readonly record struct TipKey(double RailHeight, double TipHeight, bool Locked);

    /// <summary>Slice 830 F1: a tip found cut off stays hidden only while nothing that changes the room has happened: the rail locking or a row changing its height forgets it (the tip is asked again once the foot is arranged).</summary>
    public static TipKey? CutAfter(TipKey? cutAt, bool lockChanged, bool rowHeightChanged) => lockChanged || rowHeightChanged ? null : cutAt;

    /// <summary>Slice 830 D3: whether the tip, as drawn, ends below the rail's own height (a half dp of rounding is allowed).</summary>
    public static bool TipIsCut(double tipBottom, double railHeight) => railHeight > 0 && tipBottom > railHeight + 0.5;

    /// <summary>Slice 830 D3: the tip shows when the forecast says it fits and it was not found cut off under this same key; a new rail height, text size or lock state asks again (no show and hide loop: one hide per key).</summary>
    public static bool TipShown(bool forecastFits, TipKey? cutAt, TipKey now) => forecastFits && cutAt != now;

    /// <summary>The columns of the Books grid (decision 3): phone portrait 3, phone landscape up to 5, tablet portrait up to 3, tablet landscape 4, Windows 4 and more on a wide window.</summary>
    public static int BookColumns(ChromeShape shape, double width)
    {
        double room = ContentWidth(shape, width);
        CornerSizes sizes = SizesOf(shape);
        return shape.Family switch
        {
            ChromeFamily.Phone => PhonePortraitBooks,
            ChromeFamily.PhoneLandscape => Fit(room, sizes.GapX, PhoneLandscapeBookPitch, MinColumns, PhoneLandscapeMaxBooks),
            ChromeFamily.TabletPortrait => Fit(room, sizes.GapX, TabletPortraitBookPitch, MinColumns, TabletPortraitMaxColumns),
            ChromeFamily.TabletLandscape => TabletLandscapeColumns,
            _ => Fit(room, sizes.GapX, WindowsBookPitch, WindowsMinColumns, MaxColumns),
        };
    }

    /// <summary>Slice 648 D: the side margin of the host that shows a tab's view. The Store draws its own 18 dp sides (its boards), so under a bar the host adds none for it, nor beside the Windows corner's rail (F1: the store's own 36); every other tab keeps <paramref name="hostSide"/>.</summary>
    public static double TabHostSide(ChromeShape shape, CornerTab tab, double hostSide) => StoreFillsHost(shape, tab) ? 0 : hostSide;

    /// <summary>The top margin of the same host. A sub page beside a rail takes <paramref name="hostTop"/>, for the title row that stepped aside; the Windows corner's Store pages draw their own (Slice 648 F1, boards WinAllBooks and WinBook: 14).</summary>
    public static double TabHostTop(ChromeShape shape, CornerTab tab, bool subPage, double hostTop) => subPage && shape.IsRail && !StoreFillsHost(shape, tab) ? hostTop : 0;

    private static bool StoreFillsHost(ChromeShape shape, CornerTab tab) => tab == CornerTab.Store && (!shape.IsRail || shape.IsWindowsCorner || shape.Narrow);

    /// <summary>The width of the content column (everything right of the rail, less its own sides).</summary>
    public static double ContentWidth(ChromeShape shape, double width)
    {
        Edges content = SizesOf(shape).Content;
        return Math.Max(0, width - shape.RailWidth - content.Left - content.Right);
    }

    /// <summary>How many columns of at least <paramref name="pitch"/> wide (the gap included) fit in <paramref name="room"/>, between <paramref name="min"/> and <paramref name="max"/>.</summary>
    public static int Fit(double room, double gap, double pitch, int min, int max) =>
        (int)Math.Clamp(Math.Floor((Math.Max(0, room) + gap) / (pitch + gap)), min, max);

    /// <summary>The shelf list's margins, columns and gaps for the corner's Books tab, inside its own column (the rail is not part of it).</summary>
    public static WindowShapeSeam.ShelfGeometry BooksGeometry(ChromeShape shape, int columns)
    {
        CornerSizes sizes = SizesOf(shape);
        return new WindowShapeSeam.ShelfGeometry(sizes.Content.Left, 0, sizes.Content.Right, columns, sizes.GapX, sizes.GapY);
    }

    public static CornerSizes SizesOf(ChromeShape shape) => shape.Family switch
    {
        _ when shape.Narrow => NarrowRailSizes(),
        ChromeFamily.Phone => BarSizes(shape.Width),
        ChromeFamily.PhoneLandscape => PhoneLandscapeSizes(),
        ChromeFamily.TabletPortrait when !shape.IsRail => TabletBarSizes(),
        ChromeFamily.TabletLandscape when !shape.IsRail => TabletBarSizes(),
        ChromeFamily.TabletPortrait => TabletSizes(TabletPortraitRail, new Edges(26, 40, 18, 32), new Edges(28, 40, 32, 0), 16, 22),
        ChromeFamily.TabletLandscape => TabletSizes(TabletLandscapeRail, new Edges(32, 36, 20, 32), new Edges(32, 36, 40, 0), 16, 22),
        ChromeFamily.Windows when shape.Corner => WindowsCornerSizes(),
        _ => WindowsSizes(),
    };

    /// <summary>The iPad boards' side padding (Slice 648 F2): the tablet's bar and its content keep 28 on both sides.</summary>
    public const double TabletBarSide = 28;

    // Slice 648 F2: a tablet's bottom bar is the phone's (the widest class), with the tablet's book sizes: 28 sides, 16 and 22 between covers, radius 14, 36 dp dots. The title is the boards' 28.
    private static CornerSizes TabletBarSizes() => BarSizes(PhoneWidth.Large) with
    {
        Title = 28, Header = new Edges(TabletBarSide, 6, 20, 16), Content = new Edges(TabletBarSide, 0, TabletBarSide, 0), GapX = 16, GapY = 22, CoverRadius = 14, TileTitle = 15, TileGap = 7, DotSize = 36, DotInset = 6,
    };

    // Frames P1 to P3 and P4: the bar. Header, note and Books grid per width class; the tab bar is 52 high up to 393 (a 52 x 28 pill) and 56 from 412 (56 x 30). Padding: 4 above and below at 375 (no home bar); from 393 6 above and 0 below: the mock's bottom padding is the home-bar inset itself (P2 34, P4 24), which the bar's safe area adds; a phone with no inset matches the mock's own layout.
    private static CornerSizes BarSizes(PhoneWidth width) => width switch
    {
        PhoneWidth.Compact => Bar(width, new Edges(16, 8, 12, 12), 11.5, 22, 44, 15, 12, 16, 7, 13, new Edges(16, 10, 16, 8), 52, 52, 28, 12, 20, new Edges(8, 4, 8, 4), 12, 10, 10, 12, 12, 5, 30, 4),
        PhoneWidth.Regular => Bar(width, new Edges(18, 6, 12, 14), 11.5, 22, 44, 15, 12, 16, 7, 13.5, new Edges(18, 12, 18, 10), 52, 52, 28, 12, 20, new Edges(10, 6, 10, 0), 14, 10, 10, 12, 12.5, 5, 30, 4),
        PhoneWidth.Medium => Bar(width, new Edges(20, 6, 14, 14), 11.5, 22, 48, 15, 14, 18, 7, 13.5, new Edges(20, 12, 20, 10), 56, 56, 30, 12, 20, new Edges(10, 6, 10, 0), 16, 10, 12, 12, 12.5, 5, 30, 4),
        _ => Bar(width, new Edges(22, 6, 16, 16), 12, 24, 48, 16, 14, 18, 8, 14, new Edges(22, 14, 22, 12), 56, 56, 30, 13, 22, new Edges(16, 6, 16, 0), 18, 12, 14, 14, 13.5, 6, 32, 5),
    };

    private static CornerSizes Bar(
        PhoneWidth width, Edges header, double eyebrow, double title, double pillHeight, double pillLabel, double pillLeft, double pillRight, double pillGap,
        double noteSize, Edges note, double tabRow, double tabPillWidth, double tabPillHeight, double tabLabel, double tabIcon, Edges tabBar,
        double side, double gapX, double gapY, double coverRadius, double tileTitle, double tileGap, double dot, double dotInset) =>
        new()
        {
            Header = header, Eyebrow = eyebrow, Title = title, PillHeight = pillHeight, PillLabel = pillLabel, PillPadLeft = pillLeft, PillPadRight = pillRight, PillGap = pillGap,
            NoteSize = noteSize, Note = note, TabRow = tabRow, TabPillWidth = tabPillWidth, TabPillHeight = tabPillHeight, TabLabel = tabLabel, TabIcon = tabIcon, TabBar = tabBar,
            Content = new Edges(side, 0, side, 0), GapX = gapX, GapY = gapY, CoverRadius = coverRadius, TileTitle = tileTitle, TileGap = tileGap, DotSize = dot, DotInset = dotInset,
            PillIcon = 14,
        };

    // Frame L1: the 250 rail with a short coral button, the title row (with "Only grown-ups see this." beside it) above 5 columns.
    private static CornerSizes PhoneLandscapeSizes() => new()
    {
        RailWidth = PhoneLandscapeRail, RailPadding = new Edges(14, 18, 14, 18), RailGap = 8, NameIcon = 18, NameSize = 16, NamePadding = new Edges(4, 0, 4, 4),
        PillHeight = 44, PillLabel = 15, PillIcon = 14, PillGap = 7, DividerMargin = new Edges(0, 6, 0, 2), NoteInRail = false, NoteSize = 12.5,
        TabHeight = 46, TabRadius = 14, TabPadding = 12, TabLabelSize = 15, TabIcon = 20, TabIconGap = 10,
        Content = new Edges(20, 16, 50, 0), ContentTitle = 20, ContentGap = 10, GapX = 10, GapY = 12, CoverRadius = 12, TileTitle = 12, TileGap = 5, DotSize = 30, DotInset = 4,
    };

    // Frames T1 and T2: 260 / 290 rail with the full words, 28 pt title, covers of radius 14.
    private static CornerSizes TabletSizes(double rail, Edges padding, Edges content, double gapX, double gapY) => new()
    {
        RailWidth = rail, RailPadding = padding, RailGap = 12, NameIcon = 26, NameSize = 22, NamePadding = new Edges(4, 0, 4, 6),
        PillHeight = 56, PillLabel = 16, PillIcon = 16, PillGap = 8, DividerMargin = new Edges(0, 8, 0, 4), NoteInRail = true, NoteSize = 14, NotePadding = new Edges(4, 2, 4, 0),
        TabHeight = 56, TabRadius = 16, TabPadding = 16, TabLabelSize = 17, TabIcon = 22, TabIconGap = 12,
        Content = content, ContentTitle = 28, ContentGap = 20, GapX = gapX, GapY = gapY, CoverRadius = 14, TileTitle = 15, TileGap = 7, DotSize = 36, DotInset = 6,
    };

    // Slice 648 F1 (boards Win*): the corner's rail is 210 wide, padding 16 and 12, rows 48 high with radius 14, 16 px words and 22 px icons, 4 apart; the lock row 52 high with a 28 px glyph. The boards draw no shortcut words
    // (the keys show in each row's tooltip), so TabHints is off. The Books grid keeps the Windows covers and gaps, so it follows the freed width.
    private static CornerSizes WindowsCornerSizes() => WindowsSizes() with
    {
        RailWidth = WindowsCornerRail, RailPadding = new Edges(12, 16, 12, 16), RailGap = 4, NameIcon = 36, NameSize = 18, NamePadding = new Edges(6, 0, 6, 14),
        TabHeight = 48, TabRadius = 14, TabPadding = 14, TabLabelSize = 16, TabIcon = 22, TabIconGap = 12, TabHints = false, RailLockHeight = 52, RailLockGlyph = 28,
    };

    // Slice 701 part E (boards duo_T1 to duo_T5): the rail 84 wide, the Dino icon 44 (radius 12) at its top, items 72 x 64 (radius 16) 4 apart with a 24 icon over an 11.5 word, the lock's glyph 28 in an item of its own at the foot; the title
    // 24 in a row 44 high, 16 from the top and 20 from the rail.
    private static CornerSizes NarrowRailSizes() => new()
    {
        RailWidth = NarrowRail, RailPadding = new Edges(6, 16, 6, 16), RailGap = 4, NameIcon = 44, NamePadding = new Edges(0, 0, 0, 16),
        TabStacked = true, TabHeight = 64, TabRadius = 16, TabLabelSize = 11.5, TabIcon = 24, TabIconGap = 3, RailLockHeight = 64, RailLockGlyph = 28,
        Content = new Edges(20, 16, 16, 0), ContentTitle = 24, ContentGap = 4, GapX = TourWideLayout.ShelfGap, GapY = TourWideLayout.ShelfRowGap,
        CoverRadius = TourWideLayout.ShelfCoverCorner, TileTitle = TourWideLayout.ShelfTitle, TileGap = TourWideLayout.ShelfTitleGap, DotSize = 34, DotInset = 8,
    };

    // Frame W1 (WL1): the 270 rail with the shortcut hints, 26 pt title.
    private static CornerSizes WindowsSizes() => new()
    {
        RailWidth = WindowsRail, RailPadding = new Edges(28, 14, 20, 24), RailGap = 10, NameIcon = 24, NameSize = 21, NamePadding = new Edges(4, 0, 4, 6),
        PillHeight = 52, PillLabel = 15.5, PillIcon = 16, PillGap = 8, DividerMargin = new Edges(0, 8, 0, 4), NoteInRail = true, NoteSize = 13.5, NotePadding = new Edges(4, 2, 4, 0),
        TabHeight = 48, TabRadius = 14, TabPadding = 14, TabLabelSize = 16, TabIcon = 20, TabIconGap = 12, TabHints = true,
        Content = new Edges(32, 20, 40, 0), ContentTitle = 26, ContentGap = 12, GapX = 18, GapY = 24, CoverRadius = 16, TileTitle = 16, TileGap = 7, DotSize = 36, DotInset = 6,
    };
}

/// <summary>All the sizes of the corner's chrome and Books grid for one <see cref="ChromeShape"/> (the fields of the other chrome kind are 0). Dp.</summary>
public sealed record CornerSizes
{
    // The coral button (both kinds)
    public double PillHeight { get; init; }
    public double PillLabel { get; init; }
    public double PillPadLeft { get; init; }
    public double PillPadRight { get; init; }
    public double PillGap { get; init; }
    public double PillIcon { get; init; }

    // Bar: the ink header, the note, the tab bar
    public Edges Header { get; init; }
    public double Eyebrow { get; init; }
    public double Title { get; init; }
    public double NoteSize { get; init; }
    public Edges Note { get; init; }
    public double TabRow { get; init; }
    public double TabPillWidth { get; init; }
    public double TabPillHeight { get; init; }
    public double TabLabel { get; init; }
    public double TabIcon { get; init; }
    public Edges TabBar { get; init; }

    // Rail
    public double RailWidth { get; init; }
    public Edges RailPadding { get; init; }
    public double RailGap { get; init; }
    public double NameIcon { get; init; }
    public double NameSize { get; init; }
    public Edges NamePadding { get; init; }
    public Edges DividerMargin { get; init; }
    public bool NoteInRail { get; init; }
    public Edges NotePadding { get; init; }
    public double TabHeight { get; init; }
    public double TabRadius { get; init; }
    public double TabPadding { get; init; }
    public double TabLabelSize { get; init; }
    public double TabIconGap { get; init; }
    public bool TabHints { get; init; }

    /// <summary>A rail item is its icon over its word, not beside it (<see cref="ChromeShape.Narrow"/>).</summary>
    public bool TabStacked { get; init; }

    /// <summary>The lock row's height and glyph in a rail (0: the tabs' own row height and the glyph the rail always had).</summary>
    public double RailLockHeight { get; init; }
    public double RailLockGlyph { get; init; }

    // Content: the column right of the rail (or the whole width under a bar), its title row, and the Books grid
    public Edges Content { get; init; }
    public double ContentTitle { get; init; }
    public double ContentGap { get; init; }
    public double GapX { get; init; }
    public double GapY { get; init; }
    public double CoverRadius { get; init; }
    public double TileTitle { get; init; }
    public double TileGap { get; init; }
    public double DotSize { get; init; }
    public double DotInset { get; init; }
}
