using DinoReader.Core.Playlists;

namespace DinoReader.Tests;

// Slice 598 item 10: what answers a touch on the reading screen while a playlist plays.
public class PlaylistScreenRulesTests
{
    [Theory]
    [InlineData(false, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void Controls_AnswerOnlyOutsideAPlaylistOrWhileUnlocked(bool inPlaylist, bool grownUp, bool expected)
    {
        Assert.Equal(expected, PlaylistScreenRules.ControlsActive(inPlaylist, grownUp));
        Assert.Equal(!expected, PlaylistScreenRules.LeaveHeld(inPlaylist, grownUp));
    }

    [Fact]
    public void TheLockButton_LocksWhenUnlocked_AndAsksTheGateWhenLocked()
    {
        Assert.Equal(PlaylistLockTap.LockNow, PlaylistScreenRules.TapOnLock(grownUp: true));
        Assert.Equal(PlaylistLockTap.AskGate, PlaylistScreenRules.TapOnLock(grownUp: false));
    }
}
