using DinoReader.Core.Playlists;

namespace DinoReader.Tests;

// Slice 598 item 11: the lock-screen card's pure rules (mocks LockScreen and LockScreenHidden) and the queue's "previous story".
public class LockScreenCardRulesTests
{
    [Theory]
    [InlineData(false, true, LockScreenMode.ShelfBook)]
    [InlineData(false, false, LockScreenMode.ShelfBook)]
    [InlineData(true, true, LockScreenMode.Card)]
    [InlineData(true, false, LockScreenMode.Hidden)]
    public void Mode_OnlyAPlaylistHasTheChoice(bool inPlaylist, bool switchOn, LockScreenMode expected)
    {
        Assert.Equal(expected, LockScreenCardRules.ModeFor(inPlaylist, switchOn));
    }

    [Fact]
    public void Hidden_HasNoMediaCardAndNoQueueControls()
    {
        Assert.False(LockScreenCardRules.HasMediaCard(LockScreenMode.Hidden));
        Assert.False(LockScreenCardRules.ShowsQueueControls(LockScreenMode.Hidden));
    }

    [Fact]
    public void ShelfBook_KeepsTheOldCardWithoutQueueControls()
    {
        Assert.True(LockScreenCardRules.HasMediaCard(LockScreenMode.ShelfBook));
        Assert.False(LockScreenCardRules.ShowsQueueControls(LockScreenMode.ShelfBook));
    }

    [Fact]
    public void Card_HasQueueControls()
    {
        Assert.True(LockScreenCardRules.HasMediaCard(LockScreenMode.Card));
        Assert.True(LockScreenCardRules.ShowsQueueControls(LockScreenMode.Card));
    }

    [Theory]
    [InlineData(0, 12, 0L)]
    [InlineData(3, 12, 3000L)]
    [InlineData(99, 12, 12000L)]
    [InlineData(-4, 12, 0L)]
    public void Position_IsThePageReachedClampedIntoTheBook(int page, int count, long expected)
    {
        Assert.Equal(expected, LockScreenCardRules.PositionMs(page, count));
        Assert.Equal(count * LockScreenCardRules.PageMs, LockScreenCardRules.DurationMs(count));
    }

    [Fact]
    public void Queue_HasPreviousOnlyAfterTheFirstPlayableBook()
    {
        var queue = new PlayQueue(["a", "b", "c"]);
        queue.Start();
        Assert.False(queue.HasPrevious);

        queue.Next();
        Assert.True(queue.HasPrevious);
        Assert.True(queue.HasNext);

        queue.Next();
        Assert.True(queue.HasPrevious);
        Assert.False(queue.HasNext);
    }

    [Theory]
    [InlineData(LockScreenMode.Card, true, 0.0)]
    [InlineData(LockScreenMode.Card, false, 0.0)]
    [InlineData(LockScreenMode.ShelfBook, true, 1.0)]
    [InlineData(LockScreenMode.ShelfBook, false, 0.0)]
    public void NowPlayingRate_TheQueueCardBarNeverRunsByItself(LockScreenMode mode, bool playing, double expected)
    {
        Assert.Equal(expected, LockScreenCardRules.NowPlayingRate(mode, playing));
    }

    [Fact]
    public void CanSave_NeedsAValidNameExceptForTheBuiltInList()
    {
        var mine = new Playlist("p1", "Bedtime", true, [], 0);

        Assert.True(PlaylistRules.CanSave(mine));
        Assert.False(PlaylistRules.CanSave(mine with { Name = "  " }));
        Assert.True(PlaylistRules.CanSave(new Playlist(Playlist.AllBooksId, string.Empty, true, [], 0)));
    }

    [Fact]
    public void Queue_HasNoPreviousWhenEveryEarlierBookWasSkipped()
    {
        var queue = new PlayQueue(["a", "b", "c"]);
        queue.Start();
        queue.Skip("a");
        queue.Next();

        Assert.False(queue.HasPrevious);
    }
}
