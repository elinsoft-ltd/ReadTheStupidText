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
}
