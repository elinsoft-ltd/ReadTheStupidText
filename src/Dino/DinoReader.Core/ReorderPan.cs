namespace DinoReader.Core;

/// <summary>
/// The numbers of a touch on a cover in the reorder mode (Slice 382, no MAUI). A touch becomes a drag only after it stays within <see cref="ThresholdDp"/> (the platform's slop) for <see cref="ReorderHold.HoldMs"/> (Slice 665,
/// decided by <see cref="ReorderHold"/>); a touch that moves further than that before the hold ends is a swipe and scrolls the shelf. Also where the finger is on the grid surface, so the view can place the dragged cover and the lit spot while the grid scrolls under the finger.
/// </summary>
public static class ReorderPan
{
    /// <summary>How far the finger moves, in dp, before the touch is a drag and not a tap. About the platforms' own touch slop (8 dp on Android, 10 pt on iOS).</summary>
    public const double ThresholdDp = 8;

    /// <summary>
    /// The drag threshold in dp: never below the platform's own touch slop, so by the time a drag starts the platform's tap detection (Android's GestureDetector under MAUI's tap recognizer)
    /// has already given up on a tap and no stray tap follows the drag. A slop of 0 (iOS, unknown) leaves <see cref="ThresholdDp"/>.
    /// </summary>
    public static double ThresholdFor(double platformSlopDp) => Math.Max(ThresholdDp, platformSlopDp);

    /// <summary>
    /// The finger's position on the grid surface: where the dragged cover sat on it (<paramref name="coverX"/>, <paramref name="coverY"/>) plus where inside the cover the finger touched,
    /// plus how far the finger has moved on screen since the drag began, plus how far the grid has scrolled since then (the surface moves up under a finger that stays put).
    /// </summary>
    public static (double X, double Y) FingerOnSurface(double coverX, double coverY, double touchInCoverX, double touchInCoverY, double dx, double dy, double scrolledY) =>
        (coverX + touchInCoverX + dx, coverY + touchInCoverY + dy + scrolledY);

    /// <summary>Slice 628: where a point on the grid surface is inside the scroll's visible part (the surface moves up by the scroll offset), for the edge-scroll bands.</summary>
    public static double ViewportY(double surfaceY, double scrollY) => surfaceY - scrollY;

    /// <summary>Slice 628: the point on the grid surface for a finger at <paramref name="viewportY"/> in the visible part of a grid scrolled by <paramref name="scrollY"/>; the inverse of <see cref="ViewportY"/>.</summary>
    public static double SurfaceY(double viewportY, double scrollY) => viewportY + scrollY;
}
