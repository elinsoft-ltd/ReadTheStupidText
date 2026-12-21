namespace DinoReader.Core;

/// <summary>What a touch on a cover in the reorder mode is so far (Slice 665).</summary>
public enum ReorderHoldVerdict
{
    /// <summary>Still under the hold time and still within the slop: not yet known.</summary>
    Waiting,

    /// <summary>The finger moved past the slop before the hold time: a swipe, so the shelf scrolls and the cover stays.</summary>
    Swipe,

    /// <summary>The finger stayed within the slop for the whole hold time: the cover is picked up.</summary>
    Drag,
}

/// <summary>
/// The hold that starts a drag in the reorder mode (Slice 665, owner 2026-12-16): a press held still for <see cref="HoldMs"/> picks the cover up; a touch that moves first is a swipe. Plain .NET so the decision is unit-tested;
/// Android and Windows ask it, iOS gets the same rule from a long-press recogniser set to <see cref="HoldSeconds"/>.
/// </summary>
public static class ReorderHold
{
    /// <summary>How long a finger (or Space) must stay down before a cover is picked up, in milliseconds.</summary>
    public const int HoldMs = 500;

    /// <summary>The same hold in seconds, for the UIKit long-press recogniser's MinimumPressDuration.</summary>
    public const double HoldSeconds = HoldMs / 1000.0;

    /// <summary>The verdict for a touch down for <paramref name="heldMs"/> that has moved <paramref name="movedDp"/> from where it landed.</summary>
    public static ReorderHoldVerdict Decide(long heldMs, double movedDp, double slopDp = ReorderPan.ThresholdDp)
    {
        if (movedDp >= slopDp)
        {
            return ReorderHoldVerdict.Swipe;
        }

        return heldMs >= HoldMs ? ReorderHoldVerdict.Drag : ReorderHoldVerdict.Waiting;
    }
}
