namespace DinoReader.Core.Playlists;

/// <summary>What the phone's lock screen shows for the read in front (Slice 598 item 11).</summary>
public enum LockScreenMode
{
    /// <summary>A book opened from the shelf: the Slice 477 card (title, Pause or Play), whatever the switch says.</summary>
    ShelfBook,

    /// <summary>A playlist with "Show on the phone's lock screen" on (mock LockScreen): previous, pause or play, next, cover, title, the playlist line and the position in the book.</summary>
    Card,

    /// <summary>A playlist with the switch off (mock LockScreenHidden): no media session, no media card, a silent lowest-importance secret notification with no actions; no Now Playing and no remote commands on iOS.</summary>
    Hidden,
}

/// <summary>Slice 598 item 11: the pure rules of the lock-screen card, apart from the platform code so a unit test can drive them.</summary>
public static class LockScreenCardRules
{
    /// <summary>Milliseconds one page stands for on the lock screen's progress bar: the read has no clock, so the position in the book is the page reached.</summary>
    public const long PageMs = 1000;

    /// <summary>Only a playlist read has the choice; a shelf book keeps the old card.</summary>
    public static LockScreenMode ModeFor(bool inPlaylist, bool cardSwitchOn) => !inPlaylist ? LockScreenMode.ShelfBook : cardSwitchOn ? LockScreenMode.Card : LockScreenMode.Hidden;

    /// <summary>True when the card carries the previous, next and progress parts.</summary>
    public static bool ShowsQueueControls(LockScreenMode mode) => mode == LockScreenMode.Card;

    /// <summary>The Now Playing rate (iOS): the card's bar shows the page reached, so it must not run by itself (1.0 would make iOS extrapolate it in real time); Android uses speed 0 the same way. Other cards keep 1 while playing.</summary>
    public static double NowPlayingRate(LockScreenMode mode, bool playing) => ShowsQueueControls(mode) ? 0.0 : playing ? 1.0 : 0.0;

    /// <summary>True when the platform keeps a media session (Android) or Now Playing info and remote commands (iOS).</summary>
    public static bool HasMediaCard(LockScreenMode mode) => mode != LockScreenMode.Hidden;

    /// <summary>The position in the book, in milliseconds, for a progress bar: the page reached (0-based, clamped into the book).</summary>
    public static long PositionMs(int pageIndex, int pageCount) => Math.Clamp(pageIndex, 0, Math.Max(0, pageCount)) * PageMs;

    /// <summary>The length of the book, in milliseconds, for a progress bar: every page counts the same.</summary>
    public static long DurationMs(int pageCount) => Math.Max(0, pageCount) * PageMs;
}
