namespace DinoReader.Core;

/// <summary>
/// When the one-time "See what you can do on a story" tip over the unlocked shelf shows (Slice 618, decisions 2, 4 and 5): right after the shelf was unlocked, once at least one book is on it,
/// and only while the key <see cref="ShownKey"/> is not set. Closing the tip in any way sets the key, so it shows once, to everyone, at their next unlock.
/// </summary>
public static class ShelfMenuTipRule
{
    /// <summary>The Preferences key that says the tip was shown (and closed).</summary>
    public const string ShownKey = "dino.shelf.menu-tip.shown.v1";

    public static bool ShouldShow(bool justUnlocked, int bookCount, bool alreadyShown) =>
        justUnlocked && bookCount > 0 && !alreadyShown;

    /// <summary>
    /// True when the ringed button (centre <paramref name="centerY"/>, ring radius <paramref name="radius"/>) lies wholly inside the shelf's visible band, in one coordinate space. A first book scrolled
    /// above the fold, or under the header, is not: the tip scrolls it into view first instead of ringing something off screen.
    /// </summary>
    public static bool ButtonInViewport(double centerY, double radius, double viewportTop, double viewportHeight) =>
        centerY - radius >= viewportTop && centerY + radius <= viewportTop + viewportHeight;

    /// <summary>
    /// Where the pop-up card starts and how tall it may be, so it never leaves the host (large font, long translation, sideways phone). It starts at <paramref name="preferredTop"/> (under the ring)
    /// and moves up only when less than <paramref name="minHeight"/> is left below it; <paramref name="margin"/> is kept free at the host's top and bottom.
    /// </summary>
    public static (double Top, double MaxHeight) CardSpan(double preferredTop, double hostHeight, double margin, double minHeight)
    {
        double bottom = hostHeight - margin;
        double top = preferredTop;
        if (bottom - top < minHeight)
        {
            top = Math.Max(margin, bottom - minHeight);
        }

        return (top, Math.Max(0, bottom - top));
    }
}
