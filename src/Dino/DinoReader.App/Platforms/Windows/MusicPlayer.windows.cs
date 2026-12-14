using Windows.Media.Core;
using Windows.Media.Playback;

namespace DinoReader;

internal sealed partial class MusicPlayer
{
	private static readonly TimeSpan OpenTimeout = TimeSpan.FromSeconds(15);

	private MediaPlayer? _player;

	// Slice 619: opens the source without playing it. A failed open raises MediaFailed (or completes with no duration); a source that never answers counts as one that cannot be played.
	internal static async partial Task<int?> SecondsOfAsync(string path)
	{
		using var player = new MediaPlayer();
		using MediaSource source = MediaSource.CreateFromUri(new Uri(path));
		var opened = new TaskCompletionSource<TimeSpan?>(TaskCreationOptions.RunContinuationsAsynchronously);
		source.OpenOperationCompleted += (sender, _) => opened.TrySetResult(sender.Duration);
		player.MediaFailed += (_, _) => opened.TrySetResult(null);
		player.Source = source;
		try
		{
			TimeSpan? duration = await opened.Task.WaitAsync(OpenTimeout);
			return duration is { } length ? WholeSeconds(length.TotalSeconds) : null;
		}
		catch (TimeoutException)
		{
			// no-fallback: the grown-up is told Dino cannot play the file
			return null;
		}
		finally
		{
			player.Source = null;
		}
	}

	private partial void PlatformPlay(string path, double volume, Action ended, Action failed)
	{
		var player = new MediaPlayer { Source = MediaSource.CreateFromUri(new Uri(path)), Volume = volume };
		player.MediaEnded += (_, _) => OnUiThread(player, ended);
		player.MediaFailed += (_, _) => OnUiThread(player, failed);
		_player = player;
		player.Play();
	}

	// MediaEnded and MediaFailed come on a worker thread: they are moved to the UI dispatcher here, before they reach the hand-off (Slice 270).
	private void OnUiThread(MediaPlayer player, Action native)
	{
		if (!Post(() =>
		{
			if (ReferenceEquals(_player, player))
			{
				native();
			}
		}))
		{
			AudioPackLog.Write("music player event dropped: no UI dispatcher");
		}
	}

	private partial void PlatformPost(Action action)
	{
		if (!Post(action))
		{
			AudioPackLog.Write("music hand-off dropped: no UI dispatcher");
		}
	}

	private static bool Post(Action action)
	{
		var dispatcher = Microsoft.Maui.Controls.Application.Current?.Dispatcher;
		return dispatcher is not null && dispatcher.Dispatch(action);
	}

	private partial void PlatformPause() => _player?.Pause();

	private partial void PlatformResume() => _player?.Play();

	private partial void PlatformSetVolume(double volume)
	{
		if (_player is { } player)
		{
			player.Volume = volume;
		}
	}

	// Slice 598: the preview bar's position and seek (MediaPlayer.PlaybackSession.Position, read and set).
	private partial TimeSpan PlatformPosition() => _player?.PlaybackSession.Position ?? TimeSpan.Zero;

	private partial void PlatformSeek(TimeSpan to)
	{
		if (_player is { } player)
		{
			player.PlaybackSession.Position = to;
		}
	}

	private partial void PlatformStop()
	{
		MediaPlayer? player = _player;
		_player = null;
		player?.Pause();
		player?.Dispose();
	}

	// Windows mixes the recorder and the player without changing a shared category.
	private partial IDisposable? PlatformWatchRecording(Action began, Action ended) => null;
}
