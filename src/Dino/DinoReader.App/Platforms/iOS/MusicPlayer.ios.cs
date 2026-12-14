using AVFoundation;
using Foundation;
using Sirous.Reading.Mobile.Shared;

namespace DinoReader;

// Slice 484: the music rides the shared Playback session (same category as the voice, so it mixes with nothing else to set). A recording switches the category to PlayAndRecord:
// WatchRecording sees that change and pauses the music, and a switch back to Playback resumes it (BackgroundMusic only does that while a book is reading).
internal sealed partial class MusicPlayer
{
	private AVAudioPlayer? _player;

	private partial void PlatformPlay(string path, double volume, Action ended, Action failed)
	{
		IosAudioSession.Activate(this);
		AVAudioPlayer? player = AVAudioPlayer.FromUrl(NSUrl.FromFilename(path), out NSError? error);
		if (player is null || error is not null)
		{
			IosAudioSession.Deactivate(this);
			throw new IOException("The music could not be opened.");
		}

		player.Volume = (float)volume;
		player.FinishedPlaying += (_, e) =>
		{
			if (!ReferenceEquals(_player, player))
			{
				return;
			}

			// only queues the hand-off; the player is released after this delegate call has returned (disposing it in here throws ObjectDisposedException)
			if (e.Status)
			{
				ended();
			}
			else
			{
				failed();
			}
		};
		player.DecoderError += (_, _) =>
		{
			if (ReferenceEquals(_player, player))
			{
				failed();
			}
		};
		_player = player;
		player.Play();
	}

	// Slice 619: a player of its own, never started (no audio session is taken). FromUrl gives null or an error for a file the phone cannot open; Duration is in seconds.
	internal static partial Task<int?> SecondsOfAsync(string path) => Task.Run(() =>
	{
		using AVAudioPlayer? player = AVAudioPlayer.FromUrl(NSUrl.FromFilename(path), out NSError? error);
		return player is null || error is not null ? null : WholeSeconds(player.Duration);
	});

	private partial void PlatformPost(Action action) => CoreFoundation.DispatchQueue.MainQueue.DispatchAsync(action);

	private partial void PlatformPause() => _player?.Pause();

	private partial void PlatformResume()
	{
		if (_player is { } player)
		{
			IosAudioSession.Activate(this);
			player.Play();
		}
	}

	private partial void PlatformSetVolume(double volume)
	{
		if (_player is { } player)
		{
			player.Volume = (float)volume;
		}
	}

	// Slice 598: the preview bar's position and seek (AVAudioPlayer.CurrentTime, seconds, read and set).
	private partial TimeSpan PlatformPosition() => _player is { } player ? TimeSpan.FromSeconds(player.CurrentTime) : TimeSpan.Zero;

	private partial void PlatformSeek(TimeSpan to)
	{
		if (_player is { } player)
		{
			player.CurrentTime = to.TotalSeconds;
		}
	}

	private partial void PlatformStop()
	{
		AVAudioPlayer? player = _player;
		_player = null;
		player?.Stop();
		player?.Dispose();
		IosAudioSession.Deactivate(this);
	}

	private partial IDisposable? PlatformWatchRecording(Action began, Action ended)
	{
		NSObject token = AVAudioSession.Notifications.ObserveRouteChange((_, e) =>
		{
			if (e.Reason != AVAudioSessionRouteChangeReason.CategoryChange)
			{
				return;
			}

			bool recording = AVAudioSession.SharedInstance().Category == AVAudioSession.CategoryPlayAndRecord;
			CoreFoundation.DispatchQueue.MainQueue.DispatchAsync(recording ? began : ended);
		});
		return new Observer(token);
	}

	private sealed class Observer(NSObject token) : IDisposable
	{
		public void Dispose() => token.Dispose();
	}
}
