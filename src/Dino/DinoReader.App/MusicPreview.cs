using DinoReader.Core;
using DinoReader.Core.Playlists;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

/// <summary>
/// Slice 598 item 8 (decisions 24-31): the music page's preview player. It owns its own native player, so it never goes through the playlist music's start and stop path;
/// starting a preview stops any music playing. It plays any track, ticked or not, at the page's loudness. Previous and next skip unticked tracks; back and ahead 10 s and the bar work on any track.
/// A track that ends stops on that track and its button goes back to play. The page calls <see cref="Stop"/> when it is left or the app goes to the background.
/// </summary>
public sealed class MusicPreview(IMusicPlayer player, MusicPackStore pack, BackgroundMusic music)
{
	private string? _track; // the track shown in the bar: playing, paused or ended
	private bool _loaded; // the native player holds the track (false after it ended or was stopped)
	private bool _playing;

	/// <summary>Raised after any change of the track or of play and pause.</summary>
	public event Action? Changed;

	public string? Track => _track;

	public bool IsPlaying => _playing;

	/// <summary>The track's length in seconds (Slice 619: an own track's as read when it was added, else from the pack's music.json); 0 with no track.</summary>
	public double LengthSeconds => _track is { } id ? SecondsOf(id) : 0;

	/// <summary>How far the track has played; a track that ended shows its full length until it is played again.</summary>
	public double PositionSeconds => _loaded ? Math.Min(player.Position.TotalSeconds, LengthSeconds) : _track is not null && !_atStart ? LengthSeconds : 0;

	private bool _atStart = true; // the track was picked but not yet played, or was stopped by a seek-less restart

	/// <summary>A row's play button: plays that track from its start, or pauses and resumes it when it is the one in the bar.</summary>
	public void PlayOrToggle(string id)
	{
		if (_track == id && _loaded)
		{
			Toggle();
			return;
		}

		Start(id, 0);
	}

	/// <summary>The bar's play and pause button: with no track yet it starts the first ticked one.</summary>
	public void Toggle()
	{
		if (_track is null)
		{
			StartFirstTicked();
		}
		else if (!_loaded)
		{
			Start(_track, 0); // the track ended or was stopped: play it again from its start
		}
		else if (_playing)
		{
			Safe("pause", player.Pause);
			SetPlaying(false);
		}
		else
		{
			SetPlaying(Safe("resume", player.Resume));
		}
	}

	/// <summary>Previous (-1) or next (+1) ticked track; keeps playing or paused as it was, and plays when it was stopped.</summary>
	public void Step(int direction)
	{
		MusicPlaylist playlist = Playlist();
		if (MusicPreviewRules.Step(playlist.Order, playlist.IsPlayable, _track, direction) is { } id)
		{
			Start(id, 0);
		}
	}

	/// <summary>Back (negative) or ahead (positive) by seconds, on any track.</summary>
	public void Jump(double deltaSeconds) => SeekTo(MusicPreviewRules.Jump(PositionSeconds, deltaSeconds, LengthSeconds));

	/// <summary>A drag of the bar to <paramref name="fraction"/> of the track.</summary>
	public void SeekFraction(double fraction) => SeekTo(MusicPreviewRules.AtFraction(fraction, LengthSeconds));

	private void SeekTo(double seconds)
	{
		if (_track is null)
		{
			return;
		}

		if (!_loaded)
		{
			Start(_track, seconds);
			return;
		}

		Trace($"seek {_track} to {seconds:0}s");
		Safe("seek", () => player.SeekTo(TimeSpan.FromSeconds(seconds)));
	}

	/// <summary>The loudness slider moved: what plays now follows it.</summary>
	public void SetLoudness(double position) => Safe("volume", () => player.SetVolume(VolumeFor(position)));

	/// <summary>Stops the preview (the page was left or the app went to the background); the track stays in the bar.</summary>
	public void Stop()
	{
		if (!_loaded && !_playing)
		{
			return;
		}

		Trace($"stop {_track}");
		Safe("stop", player.Stop);
		_loaded = false;
		_atStart = true;
		SetPlaying(false);
	}

	/// <summary>Slice 619: forgets the track in the bar when the list no longer shows it (removed, or hidden by "Only mine").</summary>
	public void DropUnlessListed(IReadOnlyList<string> listed)
	{
		if (_track is null || listed.Contains(_track))
		{
			return;
		}

		Trace($"drop {_track}, not in the list");
		Stop();
		_track = null;
		_atStart = true;
		Changed?.Invoke();
	}

	private void StartFirstTicked()
	{
		MusicPlaylist playlist = Playlist();
		if (MusicPreviewRules.Step(playlist.Order, playlist.IsPlayable, null, 1) is { } id)
		{
			Start(id, 0);
		}
	}

	private void Start(string id, double fromSeconds)
	{
		if (MusicSettings.PathOf(pack, id) is not { } path || !File.Exists(path))
		{
			Trace($"no file for {id}");
			return;
		}

		music.Stop(); // decision 26: starting a preview stops any music playing
		_track = id;
		Trace($"play {id} from {fromSeconds:0}s");
		_loaded = Safe("play", () =>
		{
			player.Play(path, VolumeFor(MusicSettings.Loudness), OnEnded, OnFailed);
			if (fromSeconds > 0)
			{
				player.SeekTo(TimeSpan.FromSeconds(fromSeconds));
			}
		});
		_atStart = fromSeconds <= 0;
		SetPlaying(_loaded);
	}

	private void OnEnded()
	{
		Trace($"ended {_track}, stays on it");
		_loaded = false;
		_atStart = false;
		SetPlaying(false);
	}

	private void OnFailed()
	{
		AudioPackLog.Write($"music preview track failed: {_track}");
		Trace($"failed {_track}");
		_loaded = false;
		_atStart = true;
		SetPlaying(false);
	}

	private MusicPlaylist Playlist() => MusicSettings.Playlist(pack.Installed);

	private int SecondsOf(string id) => (OwnMusic.IsOwn(id) ? MusicSettings.Own.Track(id)?.Seconds : pack.Installed?.Track(id)?.Seconds) ?? 0;

	private double VolumeFor(double position) => MusicLoudness.VolumeFor(position, pack.Installed?.Manifest.DefaultLoudness ?? MusicLoudness.Middle);

	private void SetPlaying(bool playing)
	{
		_playing = playing;
		Changed?.Invoke();
	}

	// A preview error never reaches the page: it is logged, counted as a fallback and the preview stops. Returns whether the action ran.
	private bool Safe(string what, Action action)
	{
		try
		{
			action();
			return true;
		}
		catch (Exception ex)
		{
			AudioPackLog.Write($"music preview {what} failed: {ex.GetType().Name}");
			DinoFallbacks.Report(FallbackArea.Pack, FallbackReason.PackFailed);
			Trace($"{what} failed ({ex.GetType().Name}), preview stops");
			_loaded = false;
			_playing = false;
			return false;
		}
	}

	[System.Diagnostics.Conditional("DEBUG")]
	private static void Trace(string line)
	{
		System.Diagnostics.Debug.WriteLine($"[MusicPreview] {line}");
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[MusicPreview] {line}"); // Slice 598: a device check reads which branch ran (play, pause, seek, ended, stop)
#endif
	}
}
