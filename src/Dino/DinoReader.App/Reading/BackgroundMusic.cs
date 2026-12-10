using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;

namespace DinoReader;

// Slice 484: the reading page's hooks for the background music. The music follows the read: a read that plays starts it (or resumes it), a read that pauses or ends pauses it,
// and leaving the page stops it. Everything else (the playlist, the volume, the pack) is in BackgroundMusic.cs; the page only raises moments and state changes.
public partial class ReadingPage
{
	// Called once by the constructor.
	private void WireMusic()
	{
		_moments.Subscribe(ReadingMoment.PageLeft, StopMusic);
	}

	// Called from OnSessionStateChanged: Playing starts the music for this book (once) or resumes it, Paused and Idle (a book that read to its end) pause it, Loading changes nothing.
	private void FollowReadWithMusic()
	{
		if (!_onStack)
		{
			return;
		}

		BackgroundMusic music = _services.GetRequiredService<BackgroundMusic>();
		switch (_session.State)
		{
			case SessionState.Playing when music.IsActive:
				music.Resume();
				break;
			case SessionState.Playing:
				music.StartWithBook();
				break;
			case SessionState.Paused or SessionState.Idle:
				music.Pause();
				break;
		}
	}

	private void StopMusic() => _services.GetRequiredService<BackgroundMusic>().Stop();
}
