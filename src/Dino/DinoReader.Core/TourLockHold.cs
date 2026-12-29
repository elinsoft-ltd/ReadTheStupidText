namespace DinoReader.Core;

/// <summary>The places where the tour holds the grown-up lock's clock (Slice 701 part D4).</summary>
public enum TourSurface
{
    /// <summary>A setup page is the app's root.</summary>
    Setup,

    /// <summary>The tour's dimming overlay is on screen with a measured, tappable target.</summary>
    Overlay,

    /// <summary>The surface a tour step opened itself (the menu T2 opens).</summary>
    StepSurface,

    /// <summary>Slice 596: T2 waits for its book, which is still downloading (<see cref="TourBookWait"/>).</summary>
    BookOnItsWay,

    /// <summary>Slice 750 Q1: the few quick looks after setup or a tapped step, while the next target is not measured yet; it ends with the first measured layer, or after <see cref="TourPoll.Bridges"/> runs out.</summary>
    Between,
}

/// <summary>
/// Which tour surfaces are really on screen, and so whether the lock's clock is held (Slice 701 part D4). The owner's rule: the grown-up lock is never left open. The hold is a function of this state alone
/// (<see cref="Held"/>): each surface enters when it appears and leaves when it goes, and <see cref="Clear"/> leaves them all, so there is no flag that can be forgotten. The app keeps one hold and
/// releases it in one place, whenever <see cref="Held"/> turns false.
/// </summary>
public sealed class TourLockHold
{
    private readonly HashSet<TourSurface> _on = [];

    /// <summary>True while any surface is on screen.</summary>
    public bool Held => _on.Count > 0;

    public bool IsOn(TourSurface surface) => _on.Contains(surface);

    /// <summary>A surface appeared. True when <see cref="Held"/> turned true because of it.</summary>
    public bool Enter(TourSurface surface)
    {
        bool before = Held;
        _on.Add(surface);
        return !before && Held;
    }

    /// <summary>A surface went (any way: finished, replaced, page disappeared, exception). True when <see cref="Held"/> turned false because of it.</summary>
    public bool Leave(TourSurface surface)
    {
        bool before = Held;
        _on.Remove(surface);
        return before && !Held;
    }

    /// <summary>Every surface is gone (the lock locked, the app left the foreground, the page went). True when <see cref="Held"/> turned false.</summary>
    public bool Clear()
    {
        bool before = Held;
        _on.Clear();
        return before;
    }
}
