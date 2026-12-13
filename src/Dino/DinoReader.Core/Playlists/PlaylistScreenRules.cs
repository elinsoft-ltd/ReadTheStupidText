namespace DinoReader.Core.Playlists;

/// <summary>What a tap on the reading screen's lock button does (Slice 598 item 10).</summary>
public enum PlaylistLockTap
{
    /// <summary>Unlocked: lock now.</summary>
    LockNow,

    /// <summary>Locked: ask the grown-up gate, then unlock.</summary>
    AskGate,
}

/// <summary>
/// Slice 598 item 10 (mocks Playing and Locked): which parts of the reading screen answer a touch while a playlist plays.
/// A book opened from the shelf is never locked; in a playlist, a locked screen shows only the line, the title, the text card and the lock.
/// </summary>
public static class PlaylistScreenRules
{
    /// <summary>Back, the view switch, the language button, the transport row, swipes and sentence taps: shown and answering only outside a playlist, or while a grown-up has it unlocked.</summary>
    public static bool ControlsActive(bool inPlaylist, bool grownUp) => !inPlaylist || grownUp;

    /// <summary>The Android back button, the Windows Esc key and the iOS edge swipe are held while the playlist screen is locked.</summary>
    public static bool LeaveHeld(bool inPlaylist, bool grownUp) => !ControlsActive(inPlaylist, grownUp);

    public static PlaylistLockTap TapOnLock(bool grownUp) => grownUp ? PlaylistLockTap.LockNow : PlaylistLockTap.AskGate;
}
