using Android.Media;

namespace DinoReader;

// Slice 484: a MediaPlayer never asks for audio focus on its own and this one does not either, so the book's voice (and a call) keep the focus and the music is only a second stream under it.
internal sealed partial class MusicPlayer
{
	private MediaPlayer? _player;

	private partial void PlatformPlay(string path, double volume, Action ended, Action failed)
	{
		var player = new MediaPlayer();
		try
		{
			player.SetAudioAttributes(new AudioAttributes.Builder()!.SetContentType(AudioContentType.Music)!.SetUsage(AudioUsageKind.Media)!.Build()!);
			player.SetDataSource(path);
			player.SetVolume((float)volume, (float)volume);
			player.Prepare();
			player.Error += (_, e) =>
			{
				e.Handled = true;
				if (ReferenceEquals(_player, player))
				{
					failed(); // only queues the hand-off; the player is released after this call has returned
				}
			};
			player.Completion += (_, _) =>
			{
				if (ReferenceEquals(_player, player))
				{
					ended();
				}
			};
			_player = player;
			player.Start();
		}
		catch
		{
			// no-fallback: releases the player and rethrows
			_player = null;
			player.Release();
			player.Dispose();
			throw;
		}
	}

	// Slice 619: a player of its own, never started, so what is playing is untouched. Prepare throws for a file the phone cannot open; Duration is in milliseconds, -1 when unknown.
	internal static partial Task<int?> SecondsOfAsync(string path) => Task.Run(() =>
	{
		var player = new MediaPlayer();
		try
		{
			player.SetDataSource(path);
			player.Prepare();
			return WholeSeconds(player.Duration / 1000.0);
		}
		catch (Exception)
		{
			// no-fallback: the grown-up is told Dino cannot play the file
			return null;
		}
		finally
		{
			player.Release();
			player.Dispose();
		}
	});

	private partial void PlatformPause()
	{
		if (_player is { IsPlaying: true } player)
		{
			player.Pause();
		}
	}

	private partial void PlatformResume() => _player?.Start();

	private partial void PlatformSetVolume(double volume) => _player?.SetVolume((float)volume, (float)volume);

	// Slice 598: the preview bar's position and seek (MediaPlayer.CurrentPosition and SeekTo, both in milliseconds).
	private partial TimeSpan PlatformPosition() => TimeSpan.FromMilliseconds(_player?.CurrentPosition ?? 0);

	private partial void PlatformSeek(TimeSpan to) => _player?.SeekTo((int)to.TotalMilliseconds);

	private partial void PlatformStop()
	{
		MediaPlayer? player = _player;
		_player = null;
		if (player is null)
		{
			return;
		}

		player.Release();
		player.Dispose();
	}

	private partial void PlatformPost(Action action) => new Android.OS.Handler(Android.OS.Looper.MainLooper!).Post(action);

	// Android has no shared audio-session category that a recording changes under the music: the recorder and the player coexist.
	private partial IDisposable? PlatformWatchRecording(Action began, Action ended) => null;
}
