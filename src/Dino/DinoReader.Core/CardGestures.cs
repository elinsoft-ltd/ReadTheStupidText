namespace DinoReader.Core;

/// <summary>How a hand moved a caption card (<see cref="CardGestureWatch"/>).</summary>
public enum CardGesture
{
    /// <summary>No hand moved it since the last answer.</summary>
    None,

    /// <summary>The card followed a slow finger.</summary>
    Drag,

    /// <summary>The card ran on by itself after a fast swipe.</summary>
    Fling,
}

/// <summary>
/// Tells a drag from a fling by the fastest the card moved (Slice 794), so a device flow can require each one. The platform's own word is no use for it: iOS still says "touched" while a fling runs out and Windows never does.
/// Only the Debug log lines of <c>PictureTextPages</c> read it.
/// </summary>
public sealed class CardGestureWatch
{
    /// <summary>A movement after this long a rest is a new gesture; the card's log also waits this long before it calls the card still.</summary>
    public const long RestMs = 400;

    private const long SampleMs = 50; // scroll events come a frame apart and bunch up, so a speed is never taken over less
    private const double FlingSpeed = 0.2; // dp per ms; the flow's slow drag moves about 0.04, its fling about 0.7

    private long _movedAt = long.MinValue / 2;
    private long _sampleAt;
    private double _sampleY;
    private CardGesture _gesture;

    /// <summary>A hand moved the card to <paramref name="y"/> (dp).</summary>
    public void Moved(long now, double y)
    {
        if (now - _movedAt >= RestMs)
        {
            (_gesture, _sampleAt, _sampleY) = (CardGesture.Drag, now, y);
        }

        _movedAt = now;
        long since = now - _sampleAt;
        if (Math.Abs(y - _sampleY) / Math.Max(since, SampleMs) >= FlingSpeed)
        {
            _gesture = CardGesture.Fling;
        }

        if (since >= SampleMs)
        {
            (_sampleAt, _sampleY) = (now, y);
        }
    }

    /// <summary>What the hand did since the last call; then forgets it, so one gesture is told once.</summary>
    public CardGesture Take()
    {
        CardGesture gesture = _gesture;
        (_gesture, _movedAt) = (CardGesture.None, long.MinValue / 2);
        return gesture;
    }
}
