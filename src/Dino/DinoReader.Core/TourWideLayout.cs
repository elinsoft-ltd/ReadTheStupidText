namespace DinoReader.Core;

/// <summary>Which boards the tour's layer is drawn after (Slice 701 part E).</summary>
public enum TourLook
{
    /// <summary>Phones, iPad and every other window: <see cref="TourGeometry.Layout"/>, boards i8, px and pad.</summary>
    Phone,

    /// <summary>A Windows window: the pop-up beside the rail's item, or under the row or button it speaks of (boards win_T1 to win_T5).</summary>
    Windows,

    /// <summary>An open foldable: the card stands on the screen opposite the ring (boards duo_T1 to duo_T5).</summary>
    Paired,
}

/// <summary>What the layer stands on for one step: its look, its size and, on an open foldable, the two screens and the width of the rail on the left one. Dp, in the layer's own space (the window's).</summary>
public readonly record struct TourStage(TourLook Look, TourStep Step, double Width, double Height, BookPages? Pages, double Rail);

/// <summary>The four covers of the Duo tour's shelf row: their width and the left edge of each, in the window's space.</summary>
public readonly record struct TourShelfCovers(double Cover, double First, double Second, double Third, double Fourth)
{
    /// <summary>The space between the two covers of one screen.</summary>
    public double PairGap => Second - First - Cover;

    /// <summary>The space between the second cover and the third, over the fold.</summary>
    public double FoldGap => Third - Second - Cover;
}

/// <summary>
/// The tour on Windows and on an open foldable (Slice 701 part E, items E2 and E4), pure: the ring and the pop-up for a measured target, and the narrow rail, the shelf's 2 + 2 covers and the Store's two rows per screen that an open
/// foldable shows while the tour runs. Everything follows the window's width and the fold in it, never a device's name; every other window keeps <see cref="TourGeometry.Layout"/>.
/// </summary>
public static class TourWideLayout
{
    // The Windows boards: the pop-up is 380 wide (400 under the free row), 24 right of the ring with its pointer 33 under its top (31 over its bottom at the lock), or under the target with the pointer 60 (69) in from its left.
    public const double WindowsCard = 380;
    public const double WindowsFreeCard = 400;
    public const double BesideGap = 24;
    public const double FreeRowGap = 14;
    private const double FreeCardIndent = 12;
    private const double FreePointer = 69;
    private const double UnderPointer = 60;
    private const double PointerFromTop = 33;
    private const double PointerFromBottom = 31;

    /// <summary>With less room than this beside the rail the phone's pop-up is drawn (no Dino window on Windows is that narrow: <see cref="WindowLayout.MinimumWindowWidth"/>).</summary>
    public const double BesideMinimum = 240;

    /// <summary>The corner of a ring that is not round on these boards: 16 on Windows' rail, 18 everywhere else.</summary>
    public const double RailRingCorner = 16;
    public const double RingCorner = 18;

    // The Duo boards: the card 385 wide, 24 or more from its screen's sides, in the middle of its height; the ring stays 6 clear of the fold and the rail.
    public const double PairedCard = 385;
    public const double PairedMargin = 24;
    public const double PairedRingClear = 6;

    /// <summary>The Duo boards' tab rail (84 wide), the shelf's and the title's side beside it.</summary>
    public const double ShelfSide = 20;

    /// <summary>The columns of the shelf while the tour runs: two covers on each screen.</summary>
    public const int ShelfColumns = 4;

    /// <summary>The space between two covers: with it the covers are 148 wide on the boards' 867, as drawn. The list has one gap for all its columns, so the one on the fold is as wide.</summary>
    public const double ShelfGap = 22;
    public const double ShelfRowGap = 14;
    public const double ShelfCoverCorner = 14;
    public const double ShelfTitle = 14;
    public const double ShelfTitleGap = 6;

    /// <summary>The rows of books on one screen of the Store.</summary>
    public const int StoreRowsPerScreen = 2;
    public const double StoreRowGap = 10;
    public const double StoreFoldClear = 16;

    /// <summary>The two screens the tour uses, or null when it keeps the phone's or the tablet's layout: a fold inside a window as wide as the Store's two panes need (<see cref="StoreLayout.TwoPaneFromWidth"/>).</summary>
    public static BookPages? PagesOf(FoldScreen screen, double width, double height, FoldGutter? fold) =>
        width >= StoreLayout.TwoPaneFromWidth ? FoldLayout.OpenBookOf(screen, width, height, fold) : null;

    /// <summary>The stage of <paramref name="step"/> in a layer of this size. <paramref name="rail"/> is the tab rail's width on an open foldable.</summary>
    public static TourStage StageOf(TourStep step, bool windows, FoldScreen screen, double width, double height, FoldGutter? fold, double rail)
    {
        BookPages? pages = windows ? null : PagesOf(screen, width, height, fold);
        TourLook look = windows ? TourLook.Windows : pages is null ? TourLook.Phone : TourLook.Paired;
        return new TourStage(look, step, width, height, pages, rail);
    }

    /// <summary>The pop-up's width for a measured <paramref name="target"/>; its height is measured by the page at this width and handed to <see cref="Layout"/>.</summary>
    public static double CardWidth(TourStage stage, TourRect target) => LookFor(stage, target) switch
    {
        TourLook.Paired => Math.Min(PairedCard, Math.Max(0, CardScreen(stage, target).Width - (2 * PairedMargin))),
        TourLook.Windows when IsRailStep(stage.Step) => Math.Min(WindowsCard, RoomBeside(stage, target)),
        TourLook.Windows => Math.Min(stage.Step == TourStep.FreeBook ? WindowsFreeCard : WindowsCard, Math.Max(0, stage.Width - (2 * TourGeometry.CardMargin))),
        _ => Math.Max(0, Math.Min(stage.Width - (2 * TourGeometry.CardMargin), TourGeometry.CardMaxWidth)),
    };

    /// <summary>The ring, the pop-up and its pointer for a measured target, or null when the target cannot be measured (no layer then, as in <see cref="TourGeometry.Layout"/>).</summary>
    public static TourLayout? Layout(TourStage stage, TourRect target, double cardHeight)
    {
        if (!TourGeometry.IsMeasurable(target, stage.Width, stage.Height))
        {
            return null;
        }

        return LookFor(stage, target) switch
        {
            TourLook.Paired => Across(stage, target, cardHeight),
            TourLook.Windows when IsRailStep(stage.Step) => Beside(stage, target, cardHeight),
            TourLook.Windows => Under(stage, target, cardHeight),
            _ => TourGeometry.Layout(target, stage.Width, stage.Height, cardHeight, circular: stage.Step == TourStep.BookMenu),
        };
    }

    /// <summary>The height a card on the opposite screen may take; a taller one leaves out its rows' second lines.</summary>
    public static double PairedRoom(TourStage stage) => Math.Max(0, stage.Height - (2 * TourGeometry.CardEdge));

    private static bool IsRailStep(TourStep step) => step is TourStep.Playlists or TourStep.Settings or TourStep.Lock;

    // A look that has no room (or no screens) for its own picture takes the phone's.
    private static TourLook LookFor(TourStage stage, TourRect target) => stage.Look switch
    {
        TourLook.Paired when stage.Pages is null => TourLook.Phone,
        TourLook.Windows when IsRailStep(stage.Step) && RoomBeside(stage, target) < BesideMinimum => TourLook.Phone,
        _ => stage.Look,
    };

    private static double RoomBeside(TourStage stage, TourRect target) =>
        stage.Width - TourGeometry.CardMargin - (target.Right + TourGeometry.HoleGrow + BesideGap);

    private static TourRect Grown(TourRect target) =>
        new(target.X - TourGeometry.HoleGrow, target.Y - TourGeometry.HoleGrow, target.Width + (2 * TourGeometry.HoleGrow), target.Height + (2 * TourGeometry.HoleGrow));

    private static double RadiusOf(TourStep step, TourRect hole, double corner)
    {
        double half = Math.Min(hole.Width, hole.Height) / 2;
        return step == TourStep.BookMenu ? half : Math.Min(corner, half);
    }

    // Boards win_T3 to win_T5: right of the rail's item, level with its top; where that would leave the window (the lock at the rail's foot) level with its bottom.
    private static TourLayout Beside(TourStage stage, TourRect target, double cardHeight)
    {
        TourRect hole = Grown(target);
        double room = Math.Max(0, stage.Height - (2 * TourGeometry.CardEdge));
        double height = Math.Min(cardHeight, room);
        bool fromTop = hole.Y + height <= stage.Height - TourGeometry.CardMargin;
        double lowest = Math.Max(TourGeometry.CardEdge, stage.Height - TourGeometry.CardEdge - height);
        double y = Math.Clamp(fromTop ? hole.Y : hole.Bottom - height, TourGeometry.CardEdge, lowest);
        var card = new TourRect(hole.Right + BesideGap, y, CardWidth(stage, target), height);
        double pointerY = Within(fromTop ? hole.Y + PointerFromTop : hole.Bottom - PointerFromBottom, card.Y, card.Bottom);
        return new TourLayout(hole, RadiusOf(stage.Step, hole, RailRingCorner), card, TourSide.Beside, card.X, room) { PointerY = pointerY };
    }

    // Boards win_T1 and win_T2: under the free row near its start, or under the button with the pointer at its centre; over it where there is no room under.
    private static TourLayout Under(TourStage stage, TourRect target, double cardHeight)
    {
        TourRect hole = TourGeometry.KeptInside(Grown(target), stage.Width);
        bool row = stage.Step == TourStep.FreeBook;
        double gap = row ? FreeRowGap : TourGeometry.CardGap;
        double width = CardWidth(stage, target);
        double centre = hole.X + (hole.Width / 2);
        double left = Math.Clamp(row ? hole.X + FreeCardIndent : centre - UnderPointer, TourGeometry.CardMargin, Math.Max(TourGeometry.CardMargin, stage.Width - TourGeometry.CardMargin - width));
        double above = Math.Max(0, hole.Y - gap - TourGeometry.CardEdge);
        double below = Math.Max(0, stage.Height - TourGeometry.CardEdge - hole.Bottom - gap);
        bool under = below >= cardHeight || below >= above;
        double room = under ? below : above;
        double height = Math.Min(cardHeight, room);
        var card = new TourRect(left, under ? hole.Bottom + gap : hole.Y - gap - height, width, height);
        return new TourLayout(hole, RadiusOf(stage.Step, hole, RingCorner), card, under ? TourSide.Below : TourSide.Above, Within(row ? left + FreePointer : centre, card.X, card.Right), room);
    }

    // Boards duo_T1 to duo_T5: the card in the middle of the other screen, with no pointer.
    private static TourLayout Across(TourStage stage, TourRect target, double cardHeight)
    {
        TourRect hole = OffTheFold(stage, Grown(target));
        PageRect screen = CardScreen(stage, target);
        double width = CardWidth(stage, target);
        double room = PairedRoom(stage);
        double height = Math.Min(cardHeight, room);
        var card = new TourRect(screen.X + ((screen.Width - width) / 2), (stage.Height - height) / 2, width, height);
        return new TourLayout(hole, RadiusOf(stage.Step, hole, RingCorner), card, TourSide.Across, card.X, room);
    }

    private static double Within(double at, double from, double to) =>
        Math.Clamp(at, from + TourGeometry.PointerEdge, Math.Max(from + TourGeometry.PointerEdge, to - TourGeometry.PointerEdge));

    private static bool IsOnRightScreen(BookPages pages, TourRect target) => target.X + (target.Width / 2) >= pages.Right.X;

    // The screen opposite the target; the left one without its rail.
    private static PageRect CardScreen(TourStage stage, TourRect target)
    {
        BookPages pages = stage.Pages!.Value;
        return IsOnRightScreen(pages, target)
            ? pages.Left with { X = pages.Left.X + stage.Rail, Width = Math.Max(0, pages.Left.Width - stage.Rail) }
            : pages.Right;
    }

    // The ring keeps to its own screen, clear of the fold, and a row that starts at the rail is clear of the rail too (board duo_T1: 90 to 427); the rail's own items keep their full ring.
    private static TourRect OffTheFold(TourStage stage, TourRect hole)
    {
        BookPages pages = stage.Pages!.Value;
        bool right = IsOnRightScreen(pages, hole);
        double from = right ? pages.Right.X : hole.Right > stage.Rail + (2 * PairedRingClear) ? stage.Rail : double.NegativeInfinity;
        double to = right ? stage.Width : pages.Left.X + pages.Left.Width;
        double left = Math.Max(hole.X, from + PairedRingClear);
        double end = Math.Max(left, Math.Min(hole.Right, to - PairedRingClear));
        return hole with { X = left, Width = end - left };
    }

    /// <summary>
    /// The shelf's grid while the tour runs on an open foldable (boards duo_T2 to duo_T5): four columns in the list right of the rail, two covers on each screen with the middle gap on the fold, so no cover lies on it.
    /// <paramref name="rail"/> is the rail's width and <paramref name="rightInset"/> what the system keeps free at the right, which the list does not reach.
    /// This is the even grid, which the Duo shop's Reorder layer keeps; the tour's shelf and its Reorder layer stand as the boards draw it, <see cref="PairedShelf"/>.
    /// </summary>
    public static WindowShapeSeam.ShelfGeometry Shelf(BookPages pages, double windowWidth, double rail, double rightInset)
    {
        double foldLeft = pages.Left.X + pages.Left.Width;
        double fold = (foldLeft + pages.Right.X) / 2;
        double gap = Math.Max(ShelfGap, pages.Right.X - foldLeft + (2 * FoldLayout.CreaseMargin));
        double end = windowWidth - Math.Max(0, rightInset);
        double half = Math.Max(0, Math.Min(fold - rail - ShelfSide, end - fold - ShelfSide));
        return new WindowShapeSeam.ShelfGeometry(fold - half - rail, 0, end - fold - half, ShelfColumns, gap, ShelfRowGap);
    }

    /// <summary>The space between the two covers on one screen on the Duo boards (duo_T2 to duo_T5: 104 and 266 are 148 wide, so 14 apart).</summary>
    public const double ShelfPairGap = 14;

    /// <summary>
    /// Where the four covers stand on the Duo boards (duo_T2 to duo_T5), from the fold and not from a device: each screen holds one pair, <see cref="ShelfPairGap"/> apart, centred in its screen's room (the left one
    /// right of the rail, the right one up to <paramref name="rightInset"/>), so the gap over the fold is the two screens' rests together (82 on the boards' 867). The covers are as wide as the narrower screen allows with
    /// <see cref="ShelfSide"/> clear at each end of its pair (148 on 867). X is in the window's space, the rail included.
    /// </summary>
    public static TourShelfCovers ShelfCovers(BookPages pages, double windowWidth, double rail, double rightInset)
    {
        double foldLeft = pages.Left.X + pages.Left.Width;
        double foldRight = pages.Right.X;
        double end = windowWidth - Math.Max(0, rightInset);
        double leftRoom = Math.Max(0, foldLeft - rail);
        double rightRoom = Math.Max(0, end - foldRight);
        double cover = Math.Max(0, (Math.Min(leftRoom, rightRoom) - (2 * ShelfSide) - ShelfPairGap) / 2);
        double pair = (2 * cover) + ShelfPairGap;
        double first = rail + ((leftRoom - pair) / 2);
        double third = foldRight + ((rightRoom - pair) / 2);
        return new TourShelfCovers(cover, first, first + cover + ShelfPairGap, third, third + cover + ShelfPairGap);
    }

    /// <summary>The shelf list's geometry that puts its covers where <see cref="ShelfCovers"/> says: two gaps, one inside a screen and one over the fold.</summary>
    public static WindowShapeSeam.ShelfGeometry PairedShelf(BookPages pages, double windowWidth, double rail, double rightInset)
    {
        TourShelfCovers covers = ShelfCovers(pages, windowWidth, rail, rightInset);
        double right = windowWidth - Math.Max(0, rightInset) - covers.Fourth - covers.Cover;
        return new WindowShapeSeam.ShelfGeometry(covers.First - rail, 0, right, ShelfColumns, ShelfPairGap, ShelfRowGap, covers.FoldGap);
    }

    /// <summary>The Store's numbers while the tour runs on an open foldable (board duo_T1): covers 92 wide and 12 apart, 16 at the sides, titles of 19. The rest are a tablet's.</summary>
    public static StoreSizes StoreSizesOf(double windowWidth, double rail) =>
        StoreLayout.SizesOf(StoreShape.Tablet, Math.Max(0, windowWidth - rail)) with { SidePad = 16, CardWidth = 92, CardGap = 12, RowTitle = 19, ThemeColumns = 2 };

    /// <summary>
    /// The width of a row's sideways scroll view that shows whole covers only (Slice 757, board duo_T1): the side pad, then as many covers with their gaps as fit in <paramref name="room"/> (three in the boards' 349), so no
    /// cover peeks in from the edge under the ring. A room that holds less than one cover is returned whole.
    /// </summary>
    public static double WholeCoversWidth(double room, double sidePad, double cover, double gap)
    {
        double step = cover + gap;
        if (step <= 0 || room < sidePad + cover)
        {
            return Math.Max(0, room);
        }

        int count = (int)Math.Floor((room - sidePad + gap) / step);
        return sidePad + (count * cover) + ((count - 1) * gap);
    }

    /// <summary>The Store's columns right of the rail: the left screen's rest, and the space over the fold before the right screen's rows.</summary>
    public static (double Left, double Fold) StoreColumns(BookPages pages, double rail)
    {
        double foldLeft = pages.Left.X + pages.Left.Width;
        return (Math.Max(0, foldLeft - rail), pages.Right.X - foldLeft + StoreFoldClear);
    }

    /// <summary>Where row <paramref name="index"/> of books stands: two on the left screen, two on the right one, then two more under each.</summary>
    public static (int Screen, int Line) StoreCell(int index)
    {
        int group = index / StoreRowsPerScreen;
        return (group % 2, (index % StoreRowsPerScreen) + (group / 2 * StoreRowsPerScreen));
    }
}
