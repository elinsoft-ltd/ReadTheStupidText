using DinoReader.Core.Playlists;

namespace DinoReader.Tests;

// Slice 598 item 14: the music follows the read only inside a playlist (items 7 and 9).
public class PlaylistMusicRulesTests
{
    [Theory]
    [InlineData(MusicReadPhase.Playing)]
    [InlineData(MusicReadPhase.Paused)]
    [InlineData(MusicReadPhase.IdleAfterLastBook)]
    [InlineData(MusicReadPhase.Other)]
    public void A_book_from_the_shelf_never_plays_music_whatever_the_read_does(MusicReadPhase phase)
    {
        Assert.Equal(MusicStep.None, PlaylistMusicRules.StepFor(inPlaylist: false, playlistMusicOn: true, musicActive: true, phase));
        Assert.Equal(MusicStep.None, PlaylistMusicRules.StepFor(inPlaylist: false, playlistMusicOn: false, musicActive: false, phase));
    }

    [Fact]
    public void Playing_starts_the_music_once_when_the_playlist_has_it_on_then_resumes_it()
    {
        Assert.Equal(MusicStep.Start, PlaylistMusicRules.StepFor(true, playlistMusicOn: true, musicActive: false, MusicReadPhase.Playing));
        Assert.Equal(MusicStep.Resume, PlaylistMusicRules.StepFor(true, playlistMusicOn: true, musicActive: true, MusicReadPhase.Playing));
    }

    [Fact]
    public void A_playlist_with_its_music_off_starts_nothing()
    {
        Assert.Equal(MusicStep.None, PlaylistMusicRules.StepFor(true, playlistMusicOn: false, musicActive: false, MusicReadPhase.Playing));
    }

    [Fact]
    public void Pause_pauses_and_the_end_of_the_last_book_fades()
    {
        Assert.Equal(MusicStep.Pause, PlaylistMusicRules.StepFor(true, true, true, MusicReadPhase.Paused));
        Assert.Equal(MusicStep.Fade, PlaylistMusicRules.StepFor(true, true, true, MusicReadPhase.IdleAfterLastBook));
    }

    [Fact]
    public void The_gap_between_two_books_changes_nothing_so_the_music_runs_through_it()
    {
        Assert.Equal(MusicStep.None, PlaylistMusicRules.StepFor(true, true, true, MusicReadPhase.Other));
    }
}
