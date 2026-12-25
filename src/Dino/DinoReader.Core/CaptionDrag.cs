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
    public CaptionTurn Lift(double x)
    {
        bool sideways = Kind == CaptionDragKind.Sideways;
        Kind = CaptionDragKind.None;
        double travel = x - _startX;
        if (!sideways || Math.Abs(travel) <= leastTravel)
        {
            return CaptionTurn.None;
        }

        return travel < 0 ? CaptionTurn.Next : CaptionTurn.Previous;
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

    public void Down(double x, double y) => At = (x, y);

    /// <summary>A second finger landed: no card takes a press until a finger goes down on a window nothing else touches.</summary>
    public void AnotherFinger() => At = null;
}
