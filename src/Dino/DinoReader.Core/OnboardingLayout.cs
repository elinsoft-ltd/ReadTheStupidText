namespace DinoReader.Core;

/// <summary>How the first-run and intro pages are arranged: one column, two panes, (waits, offline, ready) one centred column, or a setup step beside its picture (Slice 701 part E).</summary>
public enum OnboardingMode
{
    Stack,
    Split,
    Centred,

    /// <summary>Boards <c>win_O1-O6</c> and <c>duo_O1-O6</c>: the logo or the picture on the left, the whole step on the right; on an open foldable each fills its own page.</summary>
    Paired,
}

/// <summary>Which of the mock's size families a window belongs to; the pane widths, columns and button sizes follow it (Slice 325 part D, onboarding mock frames O1-O9).</summary>
public enum OnboardingFamily
{
    Phone,
    PhoneLandscape,
    TabletPortrait,
    TabletLandscape,
    Windows,
}

/// <summary>
/// The first-run and intro skeleton for one window (Slice 325 part D, onboarding mock): <see cref="Mode"/> is <see cref="OnboardingMode.Stack"/> under 600 dp wide and
/// <see cref="OnboardingMode.Split"/> from 600; <see cref="LeftPane"/> is the left pane's width in dp (0 when stacked); <see cref="Compact"/> is a stacked page under 700 dp tall
/// (the iPhone 8 frames), which moves the icon beside the title and shrinks the buttons; a paired page is compact when its step pane is under <see cref="OnboardingLayout.PairedCompactBelow"/>.
/// </summary>
public readonly record struct OnboardingShape(OnboardingMode Mode, OnboardingFamily Family, double LeftPane, bool Compact)
{
    public bool Split => Mode == OnboardingMode.Split;

    public bool Paired => Mode == OnboardingMode.Paired;

    /// <summary>A paired page's strip between the picture and the step that nothing may stand on: the fold, 0 in a window with none.</summary>
    public double Gap { get; init; }

    /// <summary>A paired page's step pane, in dp; on a phone held sideways the width of a language step's button list (<see cref="OnboardingLayout.WithLanguageRoom"/>), 0 until it is known; 0 in every other mode.</summary>
    public double StepPane { get; init; }
}

/// <summary>The drawn sizes of a paired setup page (Slice 701 part E, boards win_O1-O6 and duo_O1-O6): the step's paddings, the explaining rows' room, the logo on the left and the record button.</summary>
public readonly record struct PairedSizes(double Side, double Top, double Bottom, double RowsTop, double RowsGap, double Record, double Mic, double RecordGap);

/// <summary>The logo pane of the two language steps: the icon, its corner, the name's size and the space between them.</summary>
public readonly record struct LogoSizes(double Icon, double Corner, double Name, double Gap);

/// <summary>Inside a language button: the flag, the name's size, the side padding and the gap after the flag and before the tick.</summary>
public readonly record struct LanguageTile(double Flag, double Name, double Padding, double Gap);

/// <summary>The device's word in "Your voice stays only on this ...".</summary>
public enum OnboardingDevice
{
    Phone,
    Ipad,
    Tablet,
    Computer,
}

/// <summary>The grown-up gate's arrangement (Slice 363, mock Missing States G1-G3): the phone's bottom sheet, or one centred cream card.</summary>
public enum GateMode
{
    /// <summary>A window under 600 wide: the bottom sheet, as built.</summary>
    Sheet,

    /// <summary>600 or wider and tall enough: the upright card (G1, G2), 440 wide.</summary>
    Card,

    /// <summary>600 or wider but short (a phone held sideways): the short card (G3), 470 wide, the ring or keys beside the heading.</summary>
    ShortCard,
}

/// <summary>Which of the three arrangements the window gets and how wide the card is.</summary>
/// <remarks><see cref="CardWidth"/> is 0 for the sheet.</remarks>
public readonly record struct GateShape(GateMode Mode, double CardWidth = 0)
{
    public bool Card => Mode != GateMode.Sheet;

    public bool Short => Mode == GateMode.ShortCard;
}

/// <summary>One cell of a grid, counted from 0.</summary>
public readonly record struct GridCell(int Row, int Column);

/// <summary>
/// The pure size rules of the first run, the intro and the grown-up gate (Slice 232 part E for the gate; Slice 325 part D for the first run and the intro, onboarding mock frames O1-O9).
/// Phone or tablet and sideways or upright come from <see cref="LandscapeLayout"/> and <see cref="WindowLayout"/>; this file only adds what these screens decide on top.
/// Each page asks once per size change and only places the views it already has: the wizard step, the gate's sum and the first-run pick are never in a layout.
/// </summary>
public static class OnboardingLayout
{
    /// <summary>From this width the pages are two panes (frames OL1, OT2, OTL1, OW2).</summary>
    public const double SplitFromWidth = 600;

    /// <summary>Below this height a stacked page is the iPhone 8 layout (frames O1-8, O2-8, O6-8).</summary>
    public const double CompactBelowHeight = 700;

    /// <summary>Left pane widths: phone landscape 300, tablet portrait 320, tablet landscape 460 (560 for the intro, which carries a picture), Windows 380 (500 for the intro).</summary>
    public const double PhoneLandscapePane = 300;

    public const double TabletPortraitPane = 320;
    public const double TabletLandscapePane = 460;
    public const double TabletLandscapeIntroPane = 560;
    public const double WindowsPane = 380;
    public const double WindowsIntroPane = 500;

    /// <summary>The centred column of the waits, offline and ready pages, in dp (frames O3-O5).</summary>
    public const double CentredColumn = 440;

    /// <summary>The picture of an intro step: 100% on a phone, 80% beside the words on a phone held sideways or a short stacked page, 115% on a tablet held upright, 160% on a tablet held sideways.</summary>
    public const double ArtScaleDefault = 1.0;

    public const double ArtScaleReduced = 0.8;
    public const double ArtScaleTabletPortrait = 1.15;
    public const double ArtScaleTabletLandscape = 1.6;
    public const double ArtScaleWindows = 1.4;

    /// <summary>The shape of the first-run and intro pages in a window of this size. <paramref name="width"/> and <paramref name="height"/> are the window's, already passed through <see cref="WindowShapeSeam.Effective"/> on Windows.</summary>
    public static OnboardingShape Shape(double width, double height, bool windows, bool intro)
    {
        OnboardingFamily family = FamilyOf(width, height, windows);
        if (width < SplitFromWidth)
        {
            return new OnboardingShape(OnboardingMode.Stack, family, 0, height < CompactBelowHeight);
        }

        return new OnboardingShape(OnboardingMode.Split, family, PaneOf(family, intro), false);
    }

    /// <summary>
    /// The shape on a foldable's inner screen with a fold in the window (Slice 403 item 8, DI9, DI10): two panes, the left one exactly the left page (the cream pane with the heading and the full text), the right the choices. Anything else, and
    /// <see cref="FoldScreen.None"/>, is <see cref="Shape(double, double, bool, bool)"/>.
    /// </summary>
    public static OnboardingShape Shape(double width, double height, bool windows, bool intro, FoldScreen screen, FoldGutter? fold) =>
        FoldLayout.OpenBookOf(screen, width, height, fold) is { } pages
            ? new OnboardingShape(OnboardingMode.Split, OnboardingFamily.TabletLandscape, pages.Left.Width, false)
            : Shape(width, height, windows, intro);

    private static OnboardingFamily FamilyOf(double width, double height, bool windows)
    {
        if (windows)
        {
            return OnboardingFamily.Windows;
        }

        return WindowShapeSeam.DeviceShapeOf(width, height) switch
        {
            WindowShape.TabletUpright => OnboardingFamily.TabletPortrait,
            WindowShape.TabletLandscape => OnboardingFamily.TabletLandscape,
            WindowShape.PhoneLandscape => OnboardingFamily.PhoneLandscape,
            _ => OnboardingFamily.Phone,
        };
    }

    private static double PaneOf(OnboardingFamily family, bool intro) => family switch
    {
        OnboardingFamily.Windows => intro ? WindowsIntroPane : WindowsPane,
        OnboardingFamily.TabletLandscape => intro ? TabletLandscapeIntroPane : TabletLandscapePane,
        OnboardingFamily.TabletPortrait => TabletPortraitPane,
        _ => PhoneLandscapePane,
    };

    /// <summary>The narrowest language button a phone held sideways has in three columns: OL1 drew three at 154 dp; narrower, long names became too small to read.</summary>
    public const double SidewaysThreeColumnTile = 140;

    /// <summary>
    /// Language buttons per row (frames O1, OL1, OTL1): 2 stacked and on the wide panes; on a phone held sideways 3 where each button is at least <see cref="SidewaysThreeColumnTile"/> wide, else 2; the story languages
    /// (<paramref name="stories"/>) of a compact paired page 3 where the names have the room (board duo_O2).
    /// </summary>
    public static int LanguageColumns(OnboardingShape shape, bool stories = false)
    {
        if (IsSidewaysPhone(shape))
        {
            return LanguageTileWidth(shape, columns: 3) >= SidewaysThreeColumnTile ? 3 : 2;
        }

        return stories && shape is { Paired: true, Compact: true, StepPane: >= StoriesInThreeFrom } ? 3 : 2;
    }

    /// <summary>One button's width when a phone held sideways shows <paramref name="columns"/> of them side by side in its list.</summary>
    public static double LanguageTileWidth(OnboardingShape shape, int columns) => (shape.StepPane - ((columns - 1) * LanguageGap(shape))) / columns;

    /// <summary>
    /// The shape of a language step whose button list is <paramref name="listWidth"/> dp wide. Only a phone held sideways carries it, for its columns depend on it; every other shape comes back as it is. Only the two language steps ask for this, so
    /// a width that changes never re-places another setup page.
    /// </summary>
    public static OnboardingShape WithLanguageRoom(OnboardingShape shape, double listWidth) =>
        IsSidewaysPhone(shape) ? shape with { StepPane = Math.Max(0, listWidth) } : shape;

    /// <summary>False on a phone held sideways while there is no width to take the list's room from (<see cref="LanguageRoomWidth"/>): its columns are not settled yet.</summary>
    public static bool LanguageRoomKnown(OnboardingShape shape) => !IsSidewaysPhone(shape) || shape.StepPane > 0;

    /// <summary>
    /// The width a language step takes its button list's room from, 0 for none. A shell that has never been sized (width 0 or less) in a window wider than tall gives the window's width without its side insets
    /// (<paramref name="sideInsets"/>, left and right together), so a sideways start has its columns before the shell has its own; while the insets are not known (null) it gives none. A sized shell gives its own width when it is wider than
    /// tall; one still upright right after a turn gives none.
    /// </summary>
    public static double LanguageRoomWidth(double windowWidth, double windowHeight, double shellWidth, double shellHeight, double? sideInsets)
    {
        if (shellWidth <= 0)
        {
            return windowWidth > windowHeight && sideInsets is { } insets ? Math.Max(0, windowWidth - insets) : 0;
        }

        return shellWidth > shellHeight ? shellWidth : 0;
    }

    private static bool IsSidewaysPhone(OnboardingShape shape) => shape is { Split: true, Family: OnboardingFamily.PhoneLandscape };

    /// <summary>From this window width a Windows setup page is paired; no Dino window is narrower than <see cref="WindowLayout.MinimumWindowWidth"/>.</summary>
    public const double PairedFromWidth = 760;

    /// <summary>The step pane beside the picture (boards win_O1-O6): 560, half the window when that is less, but never under <see cref="PairedStepMinimum"/>.</summary>
    public const double PairedStep = 560;

    public const double PairedStepMinimum = 400;

    /// <summary>Under this width a step pane takes the sizes of the Duo's one screen (433 wide, boards duo_O1-O6), from it those of the Windows boards.</summary>
    public const double PairedCompactBelow = 480;

    // A Duo's one screen is 433 wide; on a narrower page the longest names would be too small to read in three columns.
    private const double StoriesInThreeFrom = 430;

    /// <summary>
    /// The shape of the setup steps (Slice 701, boards i8, px, pad, win and duo): a foldable open with its fold in the window has the picture on one page and the step on the other, a Windows window the same side by side, a touch tablet
    /// is one centred column (<see cref="LanguagesColumn"/>), and every other window is <see cref="Shape(double, double, bool, bool, FoldScreen, FoldGutter?)"/>.
    /// </summary>
    public static OnboardingShape LanguagesShape(double width, double height, bool windows, FoldScreen screen, FoldGutter? fold)
    {
        if (FoldLayout.OnboardingPages(FoldLayout.OpenBookOf(screen, width, height, fold)) is { } pages)
        {
            return PairedShape(OnboardingFamily.TabletLandscape, pages.Heading.Width, pages.Choices.X - pages.Heading.Width, pages.Choices.Width);
        }

        if (windows && width >= PairedFromWidth)
        {
            double step = Math.Max(PairedStepMinimum, Math.Min(PairedStep, width / 2));
            return PairedShape(OnboardingFamily.Windows, width - step, 0, step);
        }

        OnboardingShape shape = Shape(width, height, windows, intro: false, screen, fold);
        bool tablet = shape.Family is OnboardingFamily.TabletPortrait or OnboardingFamily.TabletLandscape;
        return tablet && !screen.IsFoldable ? new OnboardingShape(OnboardingMode.Centred, shape.Family, 0, false) : shape;
    }

    private static OnboardingShape PairedShape(OnboardingFamily family, double picture, double gap, double step) =>
        new(OnboardingMode.Paired, family, picture, step < PairedCompactBelow) { Gap = gap, StepPane = step };

    /// <summary>
    /// How wide the picture's column of a paired page is inside a view that starts <paramref name="inset"/> from the window's left edge (a side safe area): the picture's pane is measured from the window's edge, so the step still starts after the fold.
    /// </summary>
    public static double PairedPictureColumn(OnboardingShape shape, double inset) => Math.Max(0, shape.LeftPane - Math.Max(0, inset));

    /// <summary>
    /// True when a paired page's left pane runs to the bottom screen edge (Slice 757 item 1): the logo, or a picture that fills its pane. A picture drawn as a card inside <paramref name="pictureMargin"/> keeps the system bar's inset, so what stands at the card's bottom is never under the bar.
    /// </summary>
    public static bool PairedPaneReachesBottom(bool rightIsPicture, double pictureMargin) => !rightIsPicture || pictureMargin <= 0;

    /// <summary>The paddings, rows and record button of a paired page: the Duo boards' when it is compact, else the Windows boards'.</summary>
    public static PairedSizes PairedSizesOf(OnboardingShape shape) => shape.Compact
        ? new PairedSizes(Side: 22, Top: 32, Bottom: 20, RowsTop: 14, RowsGap: 16, Record: 84, Mic: 35, RecordGap: 14)
        : new PairedSizes(Side: 48, Top: 40, Bottom: 36, RowsTop: 18, RowsGap: 18, Record: 96, Mic: 40, RecordGap: 16);

    /// <summary>The logo beside a language step (boards win_O1, win_O2, duo_O1 and duo_O2; the Duo draws it a little larger beside the story languages).</summary>
    public static LogoSizes LogoSizesOf(OnboardingShape shape, bool stories) => (shape.Compact, stories) switch
    {
        (false, _) => new LogoSizes(Icon: 213, Corner: 28, Name: 32, Gap: 14),
        (true, true) => new LogoSizes(Icon: 160, Corner: 24, Name: 28, Gap: 14),
        (true, false) => new LogoSizes(Icon: 150, Corner: 24, Name: 26, Gap: 12),
    };

    /// <summary>The word for this device: a foldable is a phone also when it is open, though the system then calls it a tablet.</summary>
    public static OnboardingDevice DeviceOf(FoldScreen screen, bool phone, bool tablet, bool ios)
    {
        if (screen.IsFoldable || phone)
        {
            return OnboardingDevice.Phone;
        }

        return tablet ? ios ? OnboardingDevice.Ipad : OnboardingDevice.Tablet : OnboardingDevice.Computer;
    }

    /// <summary>The centred column of the language steps on a tablet (boards pad_O1, pad_O2), and the page's padding above and below it.</summary>
    public const double LanguagesColumn = 600;

    public const double LanguagesColumnTop = 40;
    public const double LanguagesColumnBottom = 60;

    // The heading, the bar and their gaps of a language step; with a foot also its line and the button. A little over the drawn heights, so text a size larger still fits.
    private const double LanguagesHeadRoom = 140;
    private const double LanguagesFootRoom = 160;

    /// <summary>
    /// Whether a centred language step fits the window with its whole list shown, so the column can stand in the middle; when it does not (an iPad held sideways) the column fills the height and the list scrolls.
    /// <paramref name="foot"/> is true for the step with a line of text and a Continue.
    /// </summary>
    public static bool LanguagesFit(double height, OnboardingShape shape, int languages, bool foot)
    {
        int rows = RowsFor(languages, LanguageColumns(shape));
        double list = (rows * (LanguageButtonHeight(shape) + LanguageGap(shape))) - LanguageGap(shape);
        return list + LanguagesHeadRoom + (foot ? LanguagesFootRoom : 0) <= height - LanguagesColumnTop - LanguagesColumnBottom;
    }

    /// <summary>A language button's height (boards i8, px, pad, win, duo): 50 (44 on the iPhone 8 and a paired page), 56 on a tablet, 46 on a phone held sideways, 64 on the wide panes.</summary>
    public static double LanguageButtonHeight(OnboardingShape shape) => shape switch
    {
        { Paired: true } => 44,
        { Mode: OnboardingMode.Centred } => 56,
        { Split: false, Compact: true } => 44,
        { Split: false } => 50,
        { Family: OnboardingFamily.PhoneLandscape } => 46,
        _ => 64,
    };

    /// <summary>The space between two language buttons, both ways: 8 (6 on the iPhone 8 and a paired page), 10 on a tablet, 12 on the wide panes.</summary>
    public static double LanguageGap(OnboardingShape shape) => shape switch
    {
        { Paired: true } => 6,
        { Mode: OnboardingMode.Centred } => 10,
        { Split: false, Compact: true } => 6,
        { Split: false } or { Family: OnboardingFamily.PhoneLandscape } => 8,
        _ => 12,
    };

    /// <summary>The flag in a language button: 28 round (26 on the iPhone 8 and a paired page), 24 on a phone held sideways, 34 on the wide panes.</summary>
    public static double FlagSize(OnboardingShape shape) => shape switch
    {
        { Paired: true } => 26,
        { Split: false, Compact: true } => 26,
        { Split: false } => 28,
        { Family: OnboardingFamily.PhoneLandscape } => 24,
        _ => 34,
    };

    /// <summary>Inside a language button (boards i8_O2, px_O2): the side padding, the border of one that is not picked (a picked one has none in the board, so it keeps the whole padding for its name), the gap after the flag and before the tick, and the tick.</summary>
    public const double LanguageTilePadding = 12;

    public const double LanguageTileBorder = 2;
    public const double LanguageTileGap = 10;
    public const double LanguageTickSize = 18;

    private const double LanguageNameSize = 16;
    private const double LanguageNameTabletSize = 17;
    private const double LanguageNamePairedSize = 15;

    /// <summary>The sizes inside a language button; <paramref name="stories"/> is the story languages step, whose three columns on a compact paired page are drawn closer (board duo_O2). A phone held sideways has board OL1's sizes on both steps.</summary>
    public static LanguageTile LanguageTileOf(OnboardingShape shape, bool stories)
    {
        if (IsSidewaysPhone(shape))
        {
            return new LanguageTile(FlagSize(shape), Name: 15, Padding: 10, Gap: 8);
        }

        if (shape.Paired && LanguageColumns(shape, stories) > 2)
        {
            return new LanguageTile(Flag: 22, Name: 14, Padding: 8, Gap: 6);
        }

        double name = shape.Paired ? LanguageNamePairedSize : shape.Mode == OnboardingMode.Centred ? LanguageNameTabletSize : LanguageNameSize;
        return new LanguageTile(FlagSize(shape), name, LanguageTilePadding, LanguageTileGap);
    }

    // Device pixels are whole, so a name that fits to the last fraction of a dp can still be cut; and a fitted size is rounded down to this step.
    private const double LanguageNameSlack = 1;
    private const double LanguageNameSizeStep = 0.25;

    /// <summary>The width a language's name has in a button <paramref name="tileWidth"/> wide. A tick that is not shown takes no width and no gap.</summary>
    public static double LanguageNameRoom(double tileWidth, double flag, bool picked, bool ticked) =>
        LanguageNameRoom(tileWidth, new LanguageTile(flag, LanguageNameSize, LanguageTilePadding, LanguageTileGap), picked, ticked);

    /// <summary>The same, for a button with the sizes of <paramref name="tile"/>.</summary>
    public static double LanguageNameRoom(double tileWidth, LanguageTile tile, bool picked, bool ticked)
    {
        double border = picked ? 0 : LanguageTileBorder;
        double tick = ticked ? tile.Gap + LanguageTickSize : 0;
        return tileWidth - (2 * (tile.Padding + border)) - tile.Flag - tile.Gap - tick - LanguageNameSlack;
    }

    /// <summary>
    /// The size a language's name is drawn at: <paramref name="size"/> when the <paramref name="nameWidth"/> it measures there fits <paramref name="room"/>, else as much smaller as keeps the whole name (a name is never cut: narrow phones, larger
    /// system fonts). A width or room that is not known yet leaves the size alone.
    /// </summary>
    public static double FittedNameSize(double size, double nameWidth, double room) =>
        nameWidth <= room || nameWidth <= 0 || room <= 0 ? size : Math.Floor(size * room / nameWidth / LanguageNameSizeStep) * LanguageNameSizeStep;

    /// <summary>
    /// The one check after a name was shrunk from a measure at the base size: <paramref name="size"/> is the size already set, <paramref name="previousWidth"/> the width measured before it was set, <paramref name="checkedWidth"/> the width measured
    /// after. A width that did not fall with the size is a stale measure (the platform has not re-measured yet), so the size stays; only a width that fell and is still over <paramref name="room"/> shrinks once more. Never compounds on a stale measure.
    /// </summary>
    public static double CheckedNameSize(double size, double previousWidth, double checkedWidth, double room) =>
        checkedWidth <= 0 || checkedWidth >= previousWidth ? size : FittedNameSize(size, checkedWidth, room);

    /// <summary>The heading of a setup step: 28 (24 on the iPhone 8), 34 on a tablet, 30 on a paired page (24 on a compact one), and the panes' sizes as before.</summary>
    public static double LanguagesHeading(OnboardingShape shape) => shape switch
    {
        { Paired: true } => shape.Compact ? 24 : 30,
        { Mode: OnboardingMode.Centred } => 34,
        { Split: false, Compact: true } => 24,
        { Split: false } => 28,
        { Family: OnboardingFamily.PhoneLandscape } => 21,
        { Family: OnboardingFamily.Windows } => 30,
        _ => 36,
    };

    /// <summary>The room for the words that the listen step's panel never goes under, however low the picture is.</summary>
    public const double ListenPanelMinRoom = 72;

    /// <summary>
    /// The listen step's white panel (Slice 701 part B, board i8_O3): as tall as its words and padding, never more than the picture has left once <paramref name="taken"/> (the speaker's tag, the language
    /// switch and the insets) is off it, so longer words scroll. On a very low picture that room is still <see cref="ListenPanelMinRoom"/>.
    /// </summary>
    public static double ListenPanelHeight(double words, double padding, double pictureHeight, double taken) =>
        Math.Min(words + padding, Math.Max(ListenPanelMinRoom, pictureHeight - taken));

    /// <summary>The main coral button's size: 56 high, full width stacked; 50 high and 220 wide beside the panes, 52 high and 260 wide on Windows.</summary>
    public static (double Width, double Height) ContinueSize(OnboardingShape shape) => shape switch
    {
        { Split: false } => (double.NaN, 56),
        { Family: OnboardingFamily.Windows } => (260, 52),
        _ => (220, 50),
    };

    /// <summary>How much of an intro step's picture to draw (frames O6, O6-8, OL7, OT6, OTL7, OW6).</summary>
    public static double ArtScale(OnboardingShape shape) => shape switch
    {
        { Family: OnboardingFamily.TabletLandscape } => ArtScaleTabletLandscape,
        { Family: OnboardingFamily.TabletPortrait } => ArtScaleTabletPortrait,
        { Family: OnboardingFamily.Windows, Split: true } => ArtScaleWindows, // a narrow stacked Windows window follows the phone rules
        { Split: true } => ArtScaleReduced,
        { Compact: true } => ArtScaleReduced,
        _ => ArtScaleDefault,
    };

    /// <summary>The centred column's width in a window this wide, never over <see cref="CentredColumn"/>.</summary>
    public static double CentredWidth(double width, double sidePadding) =>
        Math.Max(0, Math.Min(CentredColumn, width - (2 * sidePadding)));

    /// <summary>The upright gate card is 440 wide, the short one 470 (mock G1-G3), never wider than the window less 24 dp each side.</summary>
    public const double GateCardWidth = 440;
    public const double GateShortCardWidth = 470;
    public const double GateCardMargin = 24;

    /// <summary>The upright card is about 460 dp tall on its tallest step; under this height the short card is used so the card fits with room around it.</summary>
    public const double GateShortBelowHeight = 540;

    /// <summary>Size rule after review: under 540 high is the short card (G3) at any width; else 600 or wider is the card; else the bottom sheet (phone upright).</summary>
    public static GateShape Gate(double width, double height, double textScale = 1)
    {
        if (height < GateShortBelowHeight)
        {
            return new GateShape(GateMode.ShortCard, Math.Max(0, Math.Min(GateShortCardWidth * GrowthFor(textScale), width - (2 * GateCardMargin))));
        }

        if (width >= SplitFromWidth)
        {
            return new GateShape(GateMode.Card, Math.Max(0, Math.Min(GateCardWidth * GrowthFor(textScale), width - (2 * GateCardMargin))));
        }

        return new GateShape(GateMode.Sheet);
    }

    /// <summary>Slice 830 part B: the card grows with the system text size, so a word keeps its room, but never past this share of its normal width (the window still caps it).</summary>
    public const double GateCardMaxGrowth = 1.6;

    /// <summary>How much wider than normal the gate card is at this system text scale: 1 at 100% or less, in step with the text above it, at most <see cref="GateCardMaxGrowth"/>.</summary>
    public static double GrowthFor(double textScale) => Math.Clamp(textScale <= 1 ? 1 : textScale, 1, GateCardMaxGrowth);

    /// <summary>Where the item at <paramref name="index"/> goes in a grid of <paramref name="columns"/> columns, filled row by row.</summary>
    public static GridCell CellOf(int index, int columns)
    {
        int safe = Math.Max(1, columns);
        return new GridCell(Math.Max(0, index) / safe, Math.Max(0, index) % safe);
    }

    /// <summary>How many rows <paramref name="count"/> items need in <paramref name="columns"/> columns.</summary>
    public static int RowsFor(int count, int columns)
    {
        int safe = Math.Max(1, columns);
        return (Math.Max(0, count) + safe - 1) / safe;
    }
}
