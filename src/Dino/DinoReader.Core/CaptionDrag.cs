namespace DinoReader.Core;

/// <summary>What the finger on the caption card is doing (<see cref="CaptionDrag"/>).</summary>
public enum CaptionDragKind
{
    /// <summary>No finger is followed: none went down, or a second finger or a cancelled gesture ended it.</summary>
    None,

    /// <summary>The finger is down and has not left the tap area: it may still be a tap.</summary>
    Undecided,

    /// <summary>A page turn: the card must not scroll under it.</summary>
    Sideways,

    /// <summary>The card's own scroll, until the finger lifts.</summary>
    Scroll,
}

/// <summary>The page turn a lifted finger asks for.</summary>
public enum CaptionTurn
{
    None,
    Next,
    Previous,
}

/// <summary>
/// Tells a sideways swipe on the caption card from a scroll of it (Slice 731), apart from any view so it can be tested. It decides once, when the finger leaves the tap area
/// (<paramref name="slop"/>), by the longer way it moved, and keeps to that; a lift then gives at most one page turn. Both lengths are in the unit of the points passed in.
/// </summary>
public sealed class CaptionDrag(double slop, double leastTravel)
{
    /// <summary>How far sideways a swipe on the card goes before it turns the page, the same on both phones: dp on Android, points on iOS. MAUI's own <c>SwipeGestureRecognizer.Threshold</c>, which the picture's swipe uses on Android.</summary>
    public const double SwipeLength = 100;

    private double _startX;
    private double _startY;

    public CaptionDragKind Kind { get; private set; }

    public void Down(double x, double y)
    {
        (_startX, _startY) = (x, y);
        Kind = CaptionDragKind.Undecided;
    }

    /// <summary>The finger moved. True only for the move that makes it a sideways swipe.</summary>
    public bool Move(double x, double y)
    {
        double across = Math.Abs(x - _startX);
        double along = Math.Abs(y - _startY);
        if (Kind != CaptionDragKind.Undecided || Math.Max(across, along) <= slop)
        {
            return false;
        }

        Kind = across > along ? CaptionDragKind.Sideways : CaptionDragKind.Scroll;
        return Kind == CaptionDragKind.Sideways;
    }

    /// <summary>
    /// The finger lifted at <paramref name="x"/>. Left is always the next page, in right-to-left books too, as on the picture (Slice 96); a finger that came back most of the way turns nothing.
    /// A touch no move decided is the text's tap, however far away it lifts (Android's tap detector looks at moves only), so one touch never both reads and turns.
    /// </summary>
    public CaptionTurn Lift(double x) => Lift(x, double.NaN); // no height known: a scroll stays a scroll

    /// <summary>
    /// The finger lifted at <paramref name="x"/>, <paramref name="y"/> (Slice 750 E3). A swipe that began upward or downward and was decided a scroll turns the page when it ended clearly sideways, as it does on the picture
    /// (a curved swipe): the way it went from where it began, sideways at least <see cref="SidewaysDominance"/> times as far as along and past the least travel. A scroll that stays mostly vertical never does.
    /// </summary>
    public CaptionTurn Lift(double x, double y)
    {
        CaptionDragKind kind = Kind;
        Kind = CaptionDragKind.None;
        double travel = x - _startX;
        bool clearlySideways = !double.IsNaN(y) && Math.Abs(travel) >= SidewaysDominance * Math.Abs(y - _startY);
        bool sideways = kind == CaptionDragKind.Sideways || (kind == CaptionDragKind.Scroll && clearlySideways);
        if (!sideways || Math.Abs(travel) <= leastTravel)
        {
            return CaptionTurn.None;
        }

        return travel < 0 ? CaptionTurn.Next : CaptionTurn.Previous;
    }

    /// <summary>How many times further sideways than along a scroll must end to count as a page turn (Slice 750 E3): clearly sideways, so a drag with a sideways drift stays a scroll.</summary>
    public const double SidewaysDominance = 2;

    /// <summary>The platform has already decided this touch is a sideways drag from its own start (iOS: the pan began), so the lift counts it.</summary>
    public void BeginSideways()
    {
        (_startX, _startY) = (0, 0);
        Kind = CaptionDragKind.Sideways;
    }

    /// <summary>
    /// Whether a pan that is just beginning goes sideways (Slice 750 E3, iOS <c>gestureRecognizerShouldBegin</c>). The finger's velocity says where it is going even when the translation is still near zero at that moment
    /// (UIKit: <c>velocityInView</c> is the pan's speed in points per second); the translation decides only when there is no velocity. Nothing known: not sideways.
    /// </summary>
    public static bool BeginsSideways(double translationX, double translationY, double velocityX, double velocityY)
    {
        bool moving = Math.Abs(velocityX) + Math.Abs(velocityY) > 0;
        (double across, double along) = moving ? (Math.Abs(velocityX), Math.Abs(velocityY)) : (Math.Abs(translationX), Math.Abs(translationY));
        return across > along;
    }

    /// <summary>A second finger landed or the system took the gesture: this touch turns nothing any more.</summary>
    public void Cancel() => Kind = CaptionDragKind.None;
}

/// <summary>
/// Where the window's one finger went down, for a view of the card that gets the press after the window saw it. Android splits touches: a second finger on the words gets a press of its own there,
/// while the noted place and the moves are another finger's, so there is no press to take.
/// </summary>
public sealed class WindowPress
{
    public (double X, double Y)? At { get; private set; }

    /// <summary>The pointer id of the finger that went down at <see cref="At"/> (Slice 750 E3), so the swipe follows that finger and not whichever is first in the event.</summary>
    public int Id { get; private set; }

    public void Down(double x, double y) => Down(0, x, y);

    public void Down(int id, double x, double y)
    {
        Id = id;
        At = (x, y);
    }

    /// <summary>A second finger landed: no card takes a press until a finger goes down on a window nothing else touches.</summary>
    public void AnotherFinger() => At = null;
}

/// <summary>
/// Whether a second finger came down beside the first (Slice 750 E3), apart from any view: a swipe by two fingers at once, through the card's padding or the picture, turns nothing. Only a finger that lands within
/// <paramref name="reach"/> of the first counts, so a thumb resting at the edge of the screen does not stop a swipe. Both are in the unit of the points passed in.
/// </summary>
public sealed class TouchTally(double reach)
{
    private (double X, double Y) _first;

    /// <summary>A second finger landed near the first since the first went down.</summary>
    public bool SecondFinger { get; private set; }

    public void Down(double x, double y)
    {
        _first = (x, y);
        SecondFinger = false;
    }

    public void PointerDown(double x, double y)
    {
        double dx = x - _first.X;
        double dy = y - _first.Y;
        SecondFinger |= dx * dx + dy * dy <= reach * reach;
    }
}

/// <summary>
/// One page turn for one swipe (Slice 750 E3): the recognisers on the container and the scroll inside it, or the card's and the picture's, may both answer the same swipe, and a second finger's swipe turns nothing.
/// The turn is asked for with the time; a second answer within <see cref="WindowMs"/> of a turn is the same swipe's.
/// </summary>
public sealed class SwipeTurnGuard
{
    /// <summary>Two answers to one swipe come within a few milliseconds of each other; two swipes by hand never.</summary>
    public const long WindowMs = 200;

    private long _turnedAt = long.MinValue / 2;
    private long _turnedTouch;

    /// <summary>
    /// A turn for the swipe by the touch <paramref name="touch"/> (a number that changes with every touch; 0 when the platform has none). With a touch number, a touch turns once however slowly the second recogniser answers;
    /// without one, only an answer within <see cref="WindowMs"/> of the first is taken for the same swipe.
    /// </summary>
    public bool Allow(long now, bool secondFinger, long touch = 0)
    {
        bool sameTouch = touch != 0 && touch == _turnedTouch;
        if (secondFinger || sameTouch || now - _turnedAt < WindowMs)
        {
            return false;
        }

        (_turnedAt, _turnedTouch) = (now, touch);
        return true;
    }

    /// <summary>The turn that was allowed turned nothing (the first or last page): the next swipe is not held back by it.</summary>
    public void Forget() => (_turnedAt, _turnedTouch) = (long.MinValue / 2, 0);
}
