namespace DinoReader.Core;

/// <summary>
/// Slice 750 P2: the size an onboarding page lays itself out for before the platform has given it one. A page built with no size is drawn as bare stacked views until its first size arrives (seen for about 2.8 s on a
/// phone started sideways), so each page places its shell once at construction from the best size known then. The real size from the platform always wins: it lays the page out again whenever it differs from this one.
/// </summary>
public static class OnboardingFirstFrame
{
    /// <summary>A Windows window's size before it has one: a desktop window, never the monitor's.</summary>
    public const double WindowsDefaultWidth = 1280;

    /// <summary>See <see cref="WindowsDefaultWidth"/>.</summary>
    public const double WindowsDefaultHeight = 720;

    /// <summary>
    /// The size to place a page for. The window's own size in dp when it is known and above 0 (a page made mid-session in a split screen or a resized window). Else on Windows the default window. On Android and iOS the display in dp as it is held now (the display size is the window's, less the insets, which the real size corrects). (0, 0)
    /// when the display is not known yet (a density of 0 or less): the page then waits for its first real size.
    /// </summary>
    public static (double Width, double Height) Guess(bool windows, double displayWidthPixels, double displayHeightPixels, double density, double windowWidth = 0, double windowHeight = 0)
    {
        if (windowWidth > 0 && windowHeight > 0)
        {
            return (windowWidth, windowHeight);
        }

        if (windows)
        {
            return (WindowsDefaultWidth, WindowsDefaultHeight);
        }

        if (density <= 0 || displayWidthPixels <= 0 || displayHeightPixels <= 0)
        {
            return (0, 0);
        }

        return (displayWidthPixels / density, displayHeightPixels / density);
    }
}
