namespace DinoReader.Core;

/// <summary>How the first-run and intro pages are arranged: one column, two panes, or (waits, offline, ready) one centred column.</summary>
public enum OnboardingMode
{
    Stack,
    Split,
    Centred,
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
/// (the iPhone 8 frames), which moves the icon beside the title and shrinks the buttons.
/// </summary>
public readonly record struct OnboardingShape(OnboardingMode Mode, OnboardingFamily Family, double LeftPane, bool Compact)
{
    public bool Split => Mode == OnboardingMode.Split;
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
    /// <summary>The gate's answer keys: 52 dp upright, up to 64 dp held sideways so a covering hand never hides the sum (frame 122).</summary>
    public const double UprightKeyHeight = 52;

    public const double SidewaysKeyHeight = 64;

    /// <summary>The hold ring on a phone, in dp.</summary>
    public const double PhoneHoldRing = 120;
    public const double MinSidewaysKeyHeight = 40;

    /// <summary>The number pad has four rows.</summary>
    public const int KeyRows = 4;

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
            ? new OnboardingShape(OnboardingMode.Split, OnboardingFamily.TabletLandscape, pages.Left.Width - FoldLayout.ContentLeftInset(screen), false) // the page's left padding (the Duo's island strip) is already inside the left page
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

    /// <summary>Language buttons per row (frames O1, OL1, OTL1): 2 stacked, 3 on a phone held sideways, 2 on the wide panes.</summary>
    public static int LanguageColumns(OnboardingShape shape) =>
        shape.Split && shape.Family == OnboardingFamily.PhoneLandscape ? 3 : 2;

    /// <summary>
    /// The shape of the two language steps (Slice 701, boards i8, px and pad): a touch tablet is one centred column (<see cref="LanguagesColumn"/>), every other window is <see cref="Shape(double, double, bool, bool, FoldScreen, FoldGutter?)"/>,
    /// so Windows and the foldables keep their two panes.
    /// </summary>
    public static OnboardingShape LanguagesShape(double width, double height, bool windows, FoldScreen screen, FoldGutter? fold)
    {
        OnboardingShape shape = Shape(width, height, windows, intro: false, screen, fold);
        bool tablet = shape.Family is OnboardingFamily.TabletPortrait or OnboardingFamily.TabletLandscape;
        return tablet && !screen.IsFoldable ? new OnboardingShape(OnboardingMode.Centred, shape.Family, 0, false) : shape;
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

    /// <summary>A language button's height (boards i8, px, pad): 50 (44 on the iPhone 8), 56 on a tablet, 46 on a phone held sideways, 64 on the wide panes.</summary>
    public static double LanguageButtonHeight(OnboardingShape shape) => shape switch
    {
        { Mode: OnboardingMode.Centred } => 56,
        { Split: false, Compact: true } => 44,
        { Split: false } => 50,
        { Family: OnboardingFamily.PhoneLandscape } => 46,
        _ => 64,
    };

    /// <summary>The space between two language buttons, both ways: 8 (6 on the iPhone 8), 10 on a tablet, 12 on the wide panes.</summary>
    public static double LanguageGap(OnboardingShape shape) => shape switch
    {
        { Mode: OnboardingMode.Centred } => 10,
        { Split: false, Compact: true } => 6,
        { Split: false } or { Family: OnboardingFamily.PhoneLandscape } => 8,
        _ => 12,
    };

    /// <summary>The flag in a language button: 28 round (26 on the iPhone 8), 24 on a phone held sideways, 34 on the wide panes.</summary>
    public static double FlagSize(OnboardingShape shape) => shape switch
    {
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

    // Device pixels are whole, so a name that fits to the last fraction of a dp can still be cut; and a fitted size is rounded down to this step.
    private const double LanguageNameSlack = 1;
    private const double LanguageNameSizeStep = 0.25;

    /// <summary>The width a language's name has in a button <paramref name="tileWidth"/> wide. A tick that is not shown takes no width and no gap.</summary>
    public static double LanguageNameRoom(double tileWidth, double flag, bool picked, bool ticked)
    {
        double border = picked ? 0 : LanguageTileBorder;
        double tick = ticked ? LanguageTileGap + LanguageTickSize : 0;
        return tileWidth - (2 * (LanguageTilePadding + border)) - flag - LanguageTileGap - tick - LanguageNameSlack;
    }

    /// <summary>
    /// The size a language's name is drawn at: <paramref name="size"/> when the <paramref name="nameWidth"/> it measures there fits <paramref name="room"/>, else as much smaller as keeps the whole name (a name is never cut: narrow phones, larger
    /// system fonts). A width or room that is not known yet leaves the size alone.
    /// </summary>
    public static double FittedNameSize(double size, double nameWidth, double room) =>
        nameWidth <= room || nameWidth <= 0 || room <= 0 ? size : Math.Floor(size * room / nameWidth / LanguageNameSizeStep) * LanguageNameSizeStep;

    /// <summary>The heading of a language step: 28 (24 on the iPhone 8), 34 on a tablet, and the panes' sizes as before.</summary>
    public static double LanguagesHeading(OnboardingShape shape) => shape switch
    {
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
    public static GateShape Gate(double width, double height)
    {
        if (height < GateShortBelowHeight)
        {
            return new GateShape(GateMode.ShortCard, Math.Max(0, Math.Min(GateShortCardWidth, width - (2 * GateCardMargin))));
        }

        if (width >= SplitFromWidth)
        {
            return new GateShape(GateMode.Card, Math.Max(0, Math.Min(GateCardWidth, width - (2 * GateCardMargin))));
        }

        return new GateShape(GateMode.Sheet);
    }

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
