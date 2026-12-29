namespace DinoReader.Core;

/// <summary>A rectangle in dp, in whichever space the caller says (the screen, or a layer's own).</summary>
public readonly record struct TourRect(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;

    public double Bottom => Y + Height;
}

/// <summary>
/// Where the first-run tour draws its copies (Slice 381). The real tabs and pills sit in a page that draws under the status bar and pads itself by the inset, so summing layout offsets up the parents
/// misses the inset and the copy lands a status-bar height below its target. Both the target and the tour's own layer are read in screen space; a copy's place in the layer is the difference.
/// </summary>
public static class TourGeometry
{
    /// <summary>The copy is drawn this many dp larger than its target on every side, so it reads as lifted.</summary>
    public const double LiftGrow = 6;

    /// <summary>How far (dp) a copy may sit from its target before the device check calls it misplaced.</summary>
    public const double Tolerance = 4;

    /// <summary>The target's rectangle in the layer's own coordinates, from both origins on the screen.</summary>
    public static TourRect InLayer(TourRect targetOnScreen, double layerScreenX, double layerScreenY) =>
        new(targetOnScreen.X - layerScreenX, targetOnScreen.Y - layerScreenY, targetOnScreen.Width, targetOnScreen.Height);

    /// <summary>The copy's rectangle for a target: <see cref="LiftGrow"/> larger on every side.</summary>
    public static TourRect LiftedCopy(TourRect target) =>
        new(target.X - LiftGrow, target.Y - LiftGrow, target.Width + (2 * LiftGrow), target.Height + (2 * LiftGrow));

    /// <summary>How far the lifted copy's centre is from the target's centre (dp): zero when it stands exactly over it.</summary>
    public static (double Dx, double Dy) CentreOffset(TourRect copyOnScreen, TourRect targetOnScreen) =>
        ((copyOnScreen.X + (copyOnScreen.Width / 2)) - (targetOnScreen.X + (targetOnScreen.Width / 2)),
         (copyOnScreen.Y + (copyOnScreen.Height / 2)) - (targetOnScreen.Y + (targetOnScreen.Height / 2)));

    /// <summary>True when the copy's centre is within <see cref="Tolerance"/> of the target's on both axes.</summary>
    public static bool IsAligned(TourRect copyOnScreen, TourRect targetOnScreen)
    {
        (double dx, double dy) = CentreOffset(copyOnScreen, targetOnScreen);
        return Math.Abs(dx) <= Tolerance && Math.Abs(dy) <= Tolerance;
    }

    /// <summary>The ring and the hole sit this far (dp) outside the measured target on every side (the mock's 3 dp amber band); the target's own size is always the measured one.</summary>
    public const double HoleGrow = 3;

    /// <summary>The least space (dp) kept between the ring and the layer's sides (px_T1: the free row's ring starts 8 in), so a full-width target's ring is not cut by the screen edges.</summary>
    public const double HoleSideMargin = 8;

    /// <summary>The space (dp) the Store's "Free books" row keeps under its cards inside its own measured bounds, so T1's ring passes below the "Free" badges (px_T1: the row's box ends 8 under them).</summary>
    public const double FreeRowRoomBelow = 8;

    /// <summary>The height (dp) of T5's 0:30 chip (px_T5); the real lock chip under it is lower.</summary>
    public const double ChipHeight = 36;

    /// <summary>The clear space (dp) between the hole and the pop-up, the pointer included.</summary>
    public const double CardGap = 16;

    /// <summary>The least margin (dp) between the pop-up and the layer's sides (the mock's 14).</summary>
    public const double CardMargin = 14;

    /// <summary>The widest pop-up (dp): the iPad boards' 420.</summary>
    public const double CardMaxWidth = 420;

    /// <summary>The pointer's diamond side (dp).</summary>
    public const double PointerSize = 18;

    /// <summary>How far (dp) the pointer's centre stays from the pop-up's corners.</summary>
    public const double PointerEdge = 24;

    /// <summary>The least margin (dp) kept free between a pop-up and the layer's top and bottom.</summary>
    public const double CardEdge = 12;

    /// <summary>True when <paramref name="target"/> is a real, finite rectangle that touches the layer: otherwise it cannot be ringed and the tour must not dim the screen.</summary>
    public static bool IsMeasurable(TourRect target, double layerWidth, double layerHeight) =>
        double.IsFinite(target.X) && double.IsFinite(target.Y) && double.IsFinite(target.Width) && double.IsFinite(target.Height)
        && target.Width > 0 && target.Height > 0 && layerWidth > 0 && layerHeight > 0
        && target.Right > 0 && target.Bottom > 0 && target.X < layerWidth && target.Y < layerHeight;

    /// <summary>The part of <paramref name="target"/> that lies inside the layer, or null when none of it, or less than <paramref name="least"/> dp of either side, does (a row scrolled nearly out of sight cannot be ringed).</summary>
    public static TourRect? Visible(TourRect target, double layerWidth, double layerHeight, double least = 8)
    {
        if (!IsMeasurable(target, layerWidth, layerHeight))
        {
            return null;
        }

        double x = Math.Max(0, target.X);
        double y = Math.Max(0, target.Y);
        double right = Math.Min(layerWidth, target.Right);
        double bottom = Math.Min(layerHeight, target.Bottom);
        return right - x < least || bottom - y < least ? null : new TourRect(x, y, right - x, bottom - y);
    }

    /// <summary>
    /// The square that rings a round face sitting off-centre in its tap area (the ⋮'s white circle): centred on the face, as large as the tap area allows once <see cref="Layout"/> has grown it by
    /// <see cref="HoleGrow"/>, so the tap-through hole never leaves the area. A face with no room for that is returned as it is.
    /// </summary>
    public static TourRect CentredWithin(TourRect face, TourRect area)
    {
        double centreX = face.X + (face.Width / 2);
        double centreY = face.Y + (face.Height / 2);
        double half = Math.Min(Math.Min(centreX - area.X, area.Right - centreX), Math.Min(centreY - area.Y, area.Bottom - centreY)) - HoleGrow;
        return 2 * half < Math.Max(face.Width, face.Height) ? face : new TourRect(centreX - half, centreY - half, 2 * half, 2 * half);
    }

    /// <summary>T5's 0:30 chip over the real lock chip: exactly as wide (so it never reaches over the title beside it), <see cref="ChipHeight"/> high (never lower than the real chip) and centred on it. Its label does not follow the system text size (the chip is a fixed picture), so "0:30" never clips.</summary>
    public static TourRect ChipOver(TourRect chip)
    {
        double height = Math.Max(chip.Height, ChipHeight);
        return new TourRect(chip.X, chip.Y - ((height - chip.Height) / 2), chip.Width, height);
    }

    // The hole keeps HoleSideMargin from both sides of the layer, cut by the same amount left and right so it stays centred on its target; a target only a few dp wide keeps at least half its hole.
    internal static TourRect KeptInside(TourRect hole, double layerWidth)
    {
        double over = Math.Max(HoleSideMargin - hole.X, hole.Right - (layerWidth - HoleSideMargin));
        double cut = Math.Clamp(over, 0, hole.Width / 4);
        return new TourRect(hole.X + cut, hole.Y, hole.Width - (2 * cut), hole.Height);
    }

    /// <summary>
    /// The tour's picture for one target, all in the layer's own coordinates (Slice 701 part D1/D6), or null when the target cannot be measured (the caller then leaves no dimming layer up). The hole is the
    /// measured target grown by <see cref="HoleGrow"/> and kept <see cref="HoleSideMargin"/> from the layer's sides; the pop-up is <see cref="CardGap"/> from it, on the side with room (below when the target is in the upper half, above otherwise), and is
    /// never over it: when neither side holds <paramref name="cardHeight"/> the card takes the side with more room and its <see cref="TourLayout.CardMaxHeight"/> is cut to it, so its words scroll.
    /// </summary>
    public static TourLayout? Layout(TourRect target, double layerWidth, double layerHeight, double cardHeight, bool circular)
    {
        if (!IsMeasurable(target, layerWidth, layerHeight))
        {
            return null;
        }

        TourRect hole = KeptInside(new TourRect(target.X - HoleGrow, target.Y - HoleGrow, target.Width + (2 * HoleGrow), target.Height + (2 * HoleGrow)), layerWidth);
        double radius = circular ? Math.Min(hole.Width, hole.Height) / 2 : Math.Min(20, Math.Min(hole.Width, hole.Height) / 2);
        double width = Math.Max(0, Math.Min(layerWidth - (2 * CardMargin), CardMaxWidth));
        double centreX = target.X + (target.Width / 2);
        double left = Math.Clamp(centreX - (width / 2), CardMargin, Math.Max(CardMargin, layerWidth - CardMargin - width));
        double roomAbove = Math.Max(0, hole.Y - CardGap - CardEdge);
        double roomBelow = Math.Max(0, layerHeight - CardEdge - (hole.Bottom + CardGap));
        bool preferBelow = target.Y + (target.Height / 2) < layerHeight / 2;
        bool below = preferBelow ? (roomBelow >= cardHeight || roomBelow >= roomAbove) : !(roomAbove >= cardHeight || roomAbove >= roomBelow);
        double room = below ? roomBelow : roomAbove;
        double height = Math.Min(cardHeight, room);
        double top = below ? hole.Bottom + CardGap : hole.Y - CardGap - height;
        double pointerX = Math.Clamp(centreX, left + PointerEdge, Math.Max(left + PointerEdge, left + width - PointerEdge));
        return new TourLayout(hole, radius, new TourRect(left, top, width, height), below ? TourSide.Below : TourSide.Above, pointerX, room);
    }
}

/// <summary>Which side of the hole the pop-up sits on.</summary>
public enum TourSide
{
    Below,
    Above,

    /// <summary>Right of the hole, the pointer on the pop-up's left edge (Windows' rail, <see cref="TourWideLayout"/>).</summary>
    Beside,

    /// <summary>On the other screen of an open foldable, with no pointer.</summary>
    Across,
}

/// <summary>The tour's picture, in the layer's own coordinates: the hole and its corner radius, the pop-up's rectangle (its height already cut to the room), the side, and the pointer's centre along the pop-up's edge facing the hole.</summary>
public sealed record TourLayout(TourRect Hole, double HoleRadius, TourRect Card, TourSide Side, double PointerX, double CardMaxHeight)
{
    /// <summary>The pointer's centre down the pop-up's left edge (<see cref="TourSide.Beside"/>); null when it sits on the top or bottom edge.</summary>
    public double? PointerY { get; init; }

    /// <summary>True when the hole and the pop-up share no area (always true for a layout <see cref="TourGeometry.Layout"/> returns).</summary>
    public bool CardClearOfHole => Card.Bottom <= Hole.Y + 0.0001 || Card.Y >= Hole.Bottom - 0.0001 || Card.X >= Hole.Right - 0.0001 || Card.Right <= Hole.X + 0.0001;
}
