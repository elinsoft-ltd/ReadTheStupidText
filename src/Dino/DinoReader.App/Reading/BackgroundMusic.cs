using DinoReader.Core;
using DinoReader.Core.Playlists;
using Microsoft.Extensions.DependencyInjection;

namespace DinoReader;

// Slice 484, moved onto playlists by Slice 598 (item 9): the reading page's hooks for the background music. Only a playlist starts it (a book opened from the shelf never does), when that playlist's
// music switch is on. It then follows the read: Play resumes and Pause pauses it, and leaving the reading page stops it. A book's end, the spoken lines and the next book's start never touch it:
// the next book is a new page, so the old page's leave is ignored while it is only moving on. After the last book the music fades out over 60 s. Everything else (the list, the volume, the
// pack, the fade) is in BackgroundMusic.cs; the page only raises moments and state changes.
public partial class ReadingPage
{
	// Called once by the constructor.
	private void WireMusic()
	{
		_moments.Subscribe(ReadingMoment.PageLeft, StopMusic);
	}

	// Called from OnSessionStateChanged. Playing starts the playlist's music (once) or resumes it, Paused pauses it, and an Idle that is the end of the last book starts the fade.
	// Any other Idle (the gap between two books, a spoken line) and Loading change nothing, so the music runs straight through a book change.
	private void FollowReadWithMusic()
	{
		if (!_onStack || PlaylistMode is not { } playlist)
		{
			return;
		}

		BackgroundMusic music = _services.GetRequiredService<BackgroundMusic>();
		switch (PlaylistMusicRules.StepFor(true, playlist.Playlist.MusicOn, music.IsActive, MusicPhase(playlist)))
		{
			case MusicStep.Resume:
				music.Resume();
				break;
			case MusicStep.Start:
				music.StartForPlaylist(playlist.Playlist.Id);
				break;
			case MusicStep.Pause:
				music.Pause();
				break;
			case MusicStep.Fade:
				music.BeginFade();
				break;
		}
	}

	private MusicReadPhase MusicPhase(PlaylistReading playlist) => _session.State switch
	{
		SessionState.Playing => MusicReadPhase.Playing,
		SessionState.Paused => MusicReadPhase.Paused,
		SessionState.Idle when _session.Finished && !playlist.Queue.HasNext && !_playlistMoving => MusicReadPhase.IdleAfterLastBook,
		_ => MusicReadPhase.Other,
	};

	// A page that is only moving on to the next book of the playlist does not stop the music; leaving the playlist for good does.
	private void StopMusic()
	{
		if (_playlistMoving)
		{
			PlaylistLog.Write("page left to open the next book, music keeps playing");
			return;
		}

		_services.GetRequiredService<BackgroundMusic>().Stop();
	}
}
