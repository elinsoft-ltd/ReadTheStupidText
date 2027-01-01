namespace DinoReader.Core;

/// <summary>Which title label is the reading screen's level-1 heading (Slice 441).</summary>
public enum HeadingLabel
{
    None,
    Title,
    Side,
}

/// <summary>The four shapes of the reading screen (Slice 98, Slice 174): upright, picture only held sideways, picture + text held sideways
/// (words over the picture) and text held sideways.</summary>
public enum ReadingLayout
{
    Upright,
    PictureSide,
    PictureOverlay,
    TextRow,

    /// <summary>A tablet held upright (Slice 234, mock Batch 45 frames 134, 135, 150): the picture panel on top, the text card below, the controls row under both.</summary>
    Stacked,
}

/// <summary>Which shape the reading screen takes, and which mode a book can offer (Slice 164 follow-up).</summary>
public static class ReadingLayoutRules
{
    public static ReadingLayout For(double width, double height, ReadingMode mode, bool isPictureTextBook)
    {
        if (LandscapeLayout.IsTabletPortrait(width, height))
        {
            if (!StackedFits(height))
            {
                return ReadingLayout.Upright;
            }

            return mode == ReadingMode.Text || isPictureTextBook ? ReadingLayout.Stacked : ReadingLayout.Upright;
        }

        if (width <= 0 || width <= height)
        {
            return ReadingLayout.Upright;
        }

        if (mode == ReadingMode.Text)
        {
            return ReadingLayout.TextRow;
        }

        if (!isPictureTextBook)
        {
            return ReadingLayout.Upright;
        }

        return mode == ReadingMode.PictureAndText ? ReadingLayout.PictureOverlay : ReadingLayout.PictureSide;
    }

    /// <summary>Slice 648 F2 (PadPreview): the free preview's words on a tablet are 24 px on the phone's box over the picture (left, right, bottom 8; padding 10 14; radius 16; white at 95%; line height 1.55).</summary>
    public const double PreviewWordsSize = 24;
    public const double PreviewWordsLineHeight = 1.55;
    public const float PreviewWordsAlpha = 0.95f;

    /// <summary>
    /// Slice 648 F1 (WinPreview, review 1 item 3): the split preview (picture and words side by side) is drawn only where the picture-and-words layout is the sideways picture-overlay one, in a content column (the window less the rail) of
    /// <see cref="StoreLayout.WindowsPreviewSplitFromContent"/>; a tall window is the phone's preview. The saved reading mode does not count: the split always shows both (item 8).
    /// </summary>
    public static bool PreviewSplitFor(double contentWidth, double contentHeight, bool windows, bool isPictureTextBook) =>
        windows
        && StoreLayout.PreviewIsSplit(contentWidth + CornerLayout.WindowsCornerRail, windows)
        && For(contentWidth, contentHeight, ReadingMode.PictureAndText, isPictureTextBook) == ReadingLayout.PictureOverlay;

    /// <summary>The preview takes the tablet's words only on a tablet window (never Windows, a phone or a fold-out phone's inner screen).</summary>
    public static bool PreviewTabletWords(double width, double height, bool windows, FoldScreen fold) =>
        StoreLayout.ShapeOf(width, height, windows, fold) == StoreShape.Tablet; // the store's own shape decision, so Windows and a fold-out phone's inner screen stay as they were

    /// <summary>The shape of the free preview. On a tablet, picture and words use the phone's upright layout (the box is held to 30% of the picture, so it never covers more than half of it, upright or sideways);
    /// text only keeps its sideways row. Everywhere else it is the normal <see cref="For"/>. A normal book's reading page never asks this.</summary>
    public static ReadingLayout ForPreview(double width, double height, ReadingMode mode, bool isPictureTextBook, bool tabletWords)
    {
        if (!tabletWords)
        {
            return For(width, height, mode, isPictureTextBook);
        }

        bool sideways = width > height;
        if (mode == ReadingMode.Text)
        {
            return sideways ? ReadingLayout.TextRow : ReadingLayout.Upright;
        }

        return mode == ReadingMode.PictureOnly && sideways && isPictureTextBook ? ReadingLayout.PictureSide : ReadingLayout.Upright;
    }

    /// <summary>A mode the switch cannot offer (picture + text on a book whose pages do not change with the words) is folded to picture only.</summary>
    public static ReadingMode Offered(ReadingMode mode, bool offersPictureAndText) =>
        !offersPictureAndText && mode == ReadingMode.PictureAndText ? ReadingMode.PictureOnly : mode;

    /// <summary>The reading surface's margins in dp, and the left inset the floating chip and the tablet controls row start from.</summary>
    public readonly record struct SurfaceInsets(double Left, double Top, double Right, double Bottom);

    /// <summary>Mock Batch 44 frames 113 and 114: a phone held sideways keeps 34 dp clear at the left (camera cut-out).</summary>
    public const double PhoneSidewaysLeft = 34;

    /// <summary>Frames 113 and 114: the phone's right edge keeps 26 dp (the rail itself carries it, so the surface takes none beside a rail).</summary>
    public const double PhoneSidewaysRight = 26;

    public const double TabletSidewaysSide = 14;
    public const double SidewaysTop = 6;
    public const double SidewaysBottom = 8;

    /// <summary>Frame 127: the book title above the tablet's text card, 24 px, in a 36 dp line (6 above, 30 for the text), then a 20 dp gap before the card.</summary>
    public const double TabletTitleSize = 24;
    public const double TabletTitleLine = 36;
    public const double TabletTitleGap = 20;

    /// <summary>The surface's margins when the window is held sideways, by device size and by rail or row.</summary>
    public static SurfaceInsets SidewaysSurface(double width, double height, ControlsPlacement controls)
    {
        bool rail = controls == ControlsPlacement.Rail;
        if (LandscapeLayout.SizeOf(width, height) == DeviceSize.Tablet)
        {
            return new SurfaceInsets(TabletSidewaysSide, SidewaysTop, rail ? 0 : TabletSidewaysSide, SidewaysBottom);
        }

        return new SurfaceInsets(PhoneSidewaysLeft, SidewaysTop, rail ? 0 : PhoneSidewaysRight, SidewaysBottom);
    }

    /// <summary>Slice 234, mock Batch 45 frames 134 and 135: the picture panel is 48% of the height, the text 32 sp (36 sp in text only), the surface keeps 40 dp at each side.</summary>
    public const double StackedPictureShare = 0.48;
    public const double StackedTextSize = 32;
    public const double StackedTextOnlySize = 36;
    public const double StackedTextOnlyTopInset = 84;
    public const double StackedSide = 40;
    public const double StackedTop = 6;
    public const double StackedGap = 20;
    public const double StackedChipInset = 12;
    public const double StackedMinCard = 120;

    /// <summary>The controls row and the gap above it (play button 84 + 20), which the frame's 48% counts as part of the height.</summary>
    public const double StackedControlsBand = 104;

    /// <summary>The stacked surface's margins: 40 dp at each side, no bottom (the controls row sits right under it).</summary>
    public static SurfaceInsets StackedSurface => new(StackedSide, StackedTop, StackedSide, 0);

    /// <summary>The floating chip's margin: 12 dp in from the panel's (or the card's) top left corner, inside the surface margins.</summary>
    public static SurfaceInsets StackedChip => new(StackedSide + StackedChipInset, StackedTop + StackedChipInset, 0, 0);

    /// <summary>Whether a window this tall has room for the stacked shape: the surface (the window less the top margin and the controls band) must hold the gap and the 120 dp card with a picture panel above them.
    /// Otherwise the screen falls back to upright rather than draw a picture panel 0 high.</summary>
    public static bool StackedFits(double windowHeight) =>
        windowHeight - StackedTop - StackedControlsBand - StackedGap - StackedMinCard > 0;

    /// <summary>The picture panel's height: 48% of the surface plus the controls band, never leaving the text card under 120 dp (a short window).</summary>
    public static double StackedPictureHeight(double surfaceHeight)
    {
        double wanted = StackedPictureShare * (surfaceHeight + StackedControlsBand);
        return Math.Max(0, Math.Min(wanted, surfaceHeight - StackedGap - StackedMinCard));
    }

    /// <summary>The text size when stacked: 36 sp in text only, 32 sp beside a picture.</summary>
    public static double StackedTextSizeFor(ReadingMode mode) => mode == ReadingMode.Text ? StackedTextOnlySize : StackedTextSize;

    /// <summary>Frame 127: the title returns above the card when the controls are a row (room for it) and the page has a picture beside the card.
    /// The one decision for both the title and the card's lowering (the page renderer and ReadingPage both ask it): a text card must be drawn on the page as well, or the title would stand alone.</summary>
    public static bool ShowsTabletTitle(ReadingLayout layout, ControlsPlacement controls, bool pageHasPictureBesideCard, bool pageDrawsTextCard, bool titleHasText) =>
        layout == ReadingLayout.PictureOverlay && controls == ControlsPlacement.Row && pageHasPictureBesideCard && pageDrawsTextCard && titleHasText;

    /// <summary>Which visible title label carries the screen's level-1 heading (Slice 441): the header's own title when it is shown, else the tablet title, else none; never both.</summary>
    public static HeadingLabel HeadingLabelFor(bool headerTitleVisible, bool tabletTitleVisible) =>
        headerTitleVisible ? HeadingLabel.Title : tabletTitleVisible ? HeadingLabel.Side : HeadingLabel.None;

    /// <summary>The title's line in dp: the mock's 36, or the label's measured height when the system font scale makes it taller.</summary>
    public static double TitleLine(double measuredHeight) => Math.Max(TabletTitleLine, measuredHeight);

    /// <summary>How far the card is lowered: the title's line and the gap when the title is shown, else nothing.</summary>
    public static double CardTop(bool titleShown, double titleLine) => titleShown ? titleLine + TabletTitleGap : 0;

    /// <summary>Slice 810: the gap kept between the bottom of a button and the first line under it.</summary>
    public const double CardRoomGap = 6;

    /// <summary>Slice 810: a phone held sideways is short, so the room for the buttons never takes more than this share of the surface's height (whole lines stay visible).</summary>
    public const double CardRoomMaxShare = 0.35;

    /// <summary>The sizes <see cref="CardRoomFor"/> decides from, all in dp in the surface's own coordinates (its top left is 0, 0).</summary>
    /// <param name="ChipRight">The right end of the floating header chip (back, view switch, flag).</param>
    /// <param name="ChipBottom">The bottom of that chip.</param>
    /// <param name="CardLeft">The text card's left edge.</param>
    /// <param name="ControlShown">Whether the preview's language control (two-way switch or flag button) stands in the surface's top right corner.</param>
    /// <param name="ControlHeight">The control's height.</param>
    /// <param name="ControlInset">The control's distance from the surface's top.</param>
    /// <param name="AlreadyClear">Room above the first line that already exists outside the scrolled words (the tablet title's lowering).</param>
    /// <param name="SurfaceHeight">The surface's height.</param>
    public readonly record struct CardRoomInput(double ChipRight, double ChipBottom, double CardLeft, bool ControlShown, double ControlHeight, double ControlInset, double AlreadyClear, double SurfaceHeight);

    /// <summary>
    /// Slice 810: how far the text card is lowered more, so the first line (and the line at the top after the card scrolls itself) is never under the chip or the language control.
    /// It is taken where a button overlaps the card (the chip only when its right end passes the card's left edge; the control, which stands at the right, whenever it is shown), never where nothing overlaps,
    /// never more than <see cref="CardRoomMaxShare"/> of the surface, and the room that already exists above the card (the title's lowering) counts. The card is never mirrored, so the rule is the same for right-to-left text.
    /// </summary>
    public static double CardRoomFor(CardRoomInput input)
    {
        double chipNeeds = input.ChipRight > input.CardLeft + 0.5 ? input.ChipBottom : 0;
        double controlNeeds = input.ControlShown ? input.ControlInset + input.ControlHeight : 0;
        double needed = Math.Max(chipNeeds, controlNeeds);
        if (needed <= 0 || input.SurfaceHeight <= 0)
        {
            return 0;
        }

        double room = needed + CardRoomGap - Math.Max(0, input.AlreadyClear);
        return Math.Clamp(room, 0, input.SurfaceHeight * CardRoomMaxShare);
    }

    /// <summary>The "Reading page N" pill's distance from the edge it sits at: the reading surface's top, or the picture's bottom.</summary>
    public const double PagePillInset = 18;

    /// <summary>Where the "Reading page N" pill sits in the reading surface: centred in the width left of <see cref="Right"/>, at the bottom (over the picture) or at the top.</summary>
    public readonly record struct PagePillPlace(bool OverPicture, double Top, double Right, double Bottom);

    /// <summary>
    /// Slice 794: a text card beside the picture starts at the surface's top, so a pill centred at the top would hide the card's first words. It then sits centred over the picture, near the picture's bottom edge (its top holds Back and the view switch).
    /// <paramref name="pictureWidth"/> is the picture's pane, always at the left, in every language; 0 when no card stands beside a picture, and the pill keeps its place at the top centre. The picture is centred in its pane's height, so a pane
    /// taller than the picture (<paramref name="pictureAspect"/>, width over height; 0 or less: fills the pane) lifts the pill by the band under it.
    /// </summary>
    public static PagePillPlace PagePillFor(double surfaceWidth, double surfaceHeight, double pictureWidth, double pictureAspect)
    {
        if (pictureWidth <= 0 || pictureWidth >= surfaceWidth)
        {
            return new PagePillPlace(false, PagePillInset, 0, 0);
        }

        double pictureHeight = pictureAspect > 0 ? Math.Min(surfaceHeight, pictureWidth / pictureAspect) : surfaceHeight;
        return new PagePillPlace(true, 0, surfaceWidth - pictureWidth, (surfaceHeight - pictureHeight) / 2 + PagePillInset);
    }
}
