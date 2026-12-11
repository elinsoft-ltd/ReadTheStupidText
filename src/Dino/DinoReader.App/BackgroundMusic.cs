using DinoReader.Core;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>
/// Slice 484: the grown-up's music settings, kept under Dino's own keys (<c>dino.music.*</c>). Nothing stored means music on, the slider at Dino's level (its middle mark), Play the next one,
/// the owner's order with every track ticked. A stored value of another type counts as missing.
/// </summary>
public static class MusicSettings
{
	public const string OnKey = "dino.music.on";
	public const string LoudnessKey = "dino.music.loudness";
	public const string ModeKey = "dino.music.mode";
	public const string OrderKey = "dino.music.order";
	public const string OffTracksKey = "dino.music.off-tracks";
	public const string RepeatTrackKey = "dino.music.repeat-track";

	private const string ModeNext = "next";
	private const string ModeRepeat = "repeat";

	public static bool On
	{
		get => Read(OnKey, true);
		set => Preferences.Default.Set(OnKey, value);
	}

	/// <summary>The slider position, 0 to 1; <see cref="MusicLoudness.Middle"/> (Dino's level) until a parent moves it.</summary>
	public static double Loudness
	{
		get => Math.Clamp(Read(LoudnessKey, MusicLoudness.Middle), 0, 1);
		set => Preferences.Default.Set(LoudnessKey, Math.Clamp(value, 0, 1));
	}

	/// <summary>The playlist as saved, reconciled with the pack's tracks.</summary>
	public static MusicPlaylist Playlist(MusicPackManifest manifest) =>
		new(manifest.DefaultOrder, MusicPlaylist.Decode(Read(OrderKey, "")), MusicPlaylist.Decode(Read(OffTracksKey, "")), Read(RepeatTrackKey, "") is { Length: > 0 } repeat ? repeat : null, Read(ModeKey, ModeNext) == ModeRepeat ? MusicMode.RepeatSame : MusicMode.PlayNext);

	public static void Save(MusicPlaylist playlist)
	{
		Preferences.Default.Set(OrderKey, MusicPlaylist.Encode(playlist.Order));
		Preferences.Default.Set(OffTracksKey, MusicPlaylist.Encode(playlist.OffTracks));
		Preferences.Default.Set(RepeatTrackKey, playlist.RepeatTrack);
		Preferences.Default.Set(ModeKey, playlist.Mode == MusicMode.RepeatSame ? ModeRepeat : ModeNext);
	}

	private static T Read<T>(string key, T fallback)
	{
		try
		{
			return Preferences.Default.Get(key, fallback);
		}
		catch (InvalidCastException)
		{
			// no-fallback: a value of another type under this key is treated as missing, which is the normal default, not a degraded path.
			return fallback;
		}
	}
}

/// <summary>Slice 484: plays one music file at a time. <see cref="Play"/> calls <c>ended</c> once when the file played to its end, or <c>failed</c> once when it cannot be played, never after <see cref="Stop"/> or a newer play; both run after the native player was released, on the main loop.</summary>
public interface IMusicPlayer
{
	void Play(string path, double volume, Action ended, Action failed);

	void Pause();

	void Resume();

	void Stop();

	/// <summary>Changes the volume (0 to 1) of what is playing now and of the next play.</summary>
	void SetVolume(double volume);

	/// <summary>Calls <paramref name="began"/> when a recording takes the audio session and <paramref name="ended"/> when it gives it back (iOS only; elsewhere null). Dispose the result to stop watching.</summary>
	IDisposable? WatchRecording(Action began, Action ended);
}

/// <summary>The shared half of the music player (Slice 484); the platform half owns the native player. The finished and failed calls go through <see cref="PlayerHandOff"/> like every other player (Slice 270).</summary>
internal sealed partial class MusicPlayer : IMusicPlayer
{
	private readonly PlayerHandOff _handOff = new(ex => AudioPackLog.Write($"music player release failed: {ex.GetType().Name}"));
	private double _volume = MusicLoudness.Middle;

	public void Play(string path, double volume, Action ended, Action failed)
	{
		Stop();
		_volume = Math.Clamp(volume, 0, 1);
		int generation = _handOff.Begin();
		PlatformPlay(path, _volume, _handOff.Defer(generation, ended, PlatformPost, PlatformStop), _handOff.Defer(generation, failed, PlatformPost, PlatformStop));
	}

	public void Pause() => _handOff.RunUnlessFinishing(PlatformPause);

	public void Resume() => _handOff.RunUnlessFinishing(PlatformResume);

	public void Stop()
	{
		_handOff.Stop();
		PlatformStop();
	}

	public void SetVolume(double volume)
	{
		_volume = Math.Clamp(volume, 0, 1);
		PlatformSetVolume(_volume);
	}

	public IDisposable? WatchRecording(Action began, Action ended) => PlatformWatchRecording(began, ended);

	/// <summary>Runs <paramref name="action"/> on a later turn of the platform's loop, never inside the native call that raised it.</summary>
	private partial void PlatformPost(Action action);

	private partial void PlatformPlay(string path, double volume, Action ended, Action failed);

	private partial void PlatformPause();

	private partial void PlatformResume();

	private partial void PlatformStop();

	private partial void PlatformSetVolume(double volume);

	private partial IDisposable? PlatformWatchRecording(Action began, Action ended);
}

/// <summary>
/// Slice 484: the app's one background music. A singleton, so a page change or a new book never recreates the player. A book's start plays the music (when it is on and the pack is there),
/// the book's pause and resume pause and resume it, leaving the book stops it. A music error never reaches the book: a track that cannot be played stops the music and is logged.
/// The reading hooks are in <c>Reading/BackgroundMusic.cs</c>; the pack download is <see cref="MusicPackStore"/>.
/// </summary>
public sealed class BackgroundMusic(IMusicPlayer player, MusicPackStore pack)
{
	private MusicPlaylist? _playlist;
	private string? _current;
	private bool _started; // a book is being read and the music was started for it
	private bool _paused;
	private bool _fetchAsked; // the pack was asked for during this visit to the reading page
	private string? _waitingPath; // a track due while paused or held: started by the resume, so it never sounds before the pause
	private bool _recordingHold; // iOS: a recording took the audio session, so the music waits for it
	private IDisposable? _recordingWatch;

	/// <summary>True from a book's start until it is left or the music is stopped.</summary>
	public bool IsActive => _started;

	/// <summary>The track playing (or paused) now; null when none.</summary>
	public string? CurrentTrack => _current;

	/// <summary>Starts the music for a book that just began playing: nothing when the music is off; with no pack yet the book reads without it and the pack is fetched, so the next book start has it.</summary>
	public void StartWithBook() => Safe("start", StartWithBookCore);

	private void StartWithBookCore()
	{
		StopPlayback();
		if (!MusicSettings.On)
		{
			Trace("start: music is off");
			return;
		}

		if (pack.Installed is not { } installed)
		{
			FetchPackOnce();
			return;
		}

		_started = true;
		_paused = false;
		_playlist = MusicSettings.Playlist(installed.Manifest);
		_recordingWatch ??= player.WatchRecording(OnRecordingBegan, OnRecordingEnded);
		PlayTrack(_playlist.First());
	}

	/// <summary>The book was paused.</summary>
	public void Pause()
	{
		if (!_started)
		{
			return;
		}

		_paused = true;
		Safe("pause", player.Pause);
		Trace("pause");
	}

	// With no pack the book reads without music and the pack is fetched once per visit to the page: a pause and resume of the book never queues another catalog request.
	private void FetchPackOnce()
	{
		if (_fetchAsked)
		{
			return;
		}

		_fetchAsked = true;
		Trace("start: no pack yet, fetching it for the next book");
		_ = BackgroundWork.Run(FallbackArea.Pack, () => pack.EnsureAsync(CancellationToken.None), FallbackReason.PackFailed);
	}

	/// <summary>The book plays again.</summary>
	public void Resume()
	{
		if (!_started || !_paused)
		{
			return;
		}

		_paused = false;
		if (_current is not null && !_recordingHold)
		{
			ResumePlayback();
			Trace("resume");
		}
	}

	// A track that was due while the book was paused (or a recording held the audio) was not started, so it never sounds before the pause: it starts here.
	private void ResumePlayback()
	{
		if (_waitingPath is { } path)
		{
			_waitingPath = null;
			Safe("play", () => StartPlayer(path));
			return;
		}

		Safe("resume", player.Resume);
	}

	/// <summary>The reading page was left (or the music was turned off): the music stops and forgets the book, and the next visit may fetch the pack again.</summary>
	public void Stop()
	{
		_fetchAsked = false;
		StopPlayback();
	}

	private void StopPlayback()
	{
		if (_started || _current is not null)
		{
			Trace("stop");
		}

		_started = false;
		_paused = false;
		_recordingHold = false;
		_current = null;
		_playlist = null;
		_waitingPath = null;
		Safe("stop", player.Stop);
	}

	// A music error never reaches the book: it is logged, counted as a fallback and the music stops for this book.
	private void Safe(string what, Action action)
	{
		try
		{
			action();
		}
		catch (Exception ex)
		{
			AudioPackLog.Write($"music {what} failed: {ex.GetType().Name}");
			DinoFallbacks.Report(FallbackArea.Pack, FallbackReason.PackFailed);
			Trace($"{what} failed ({ex.GetType().Name}), music stops");
			_current = null;
			_waitingPath = null;
			StopAfterFailure();
		}
	}

	// A failed native call must not leave the track sounding (a failed pause under a recording); a failing stop is only logged.
	private void StopAfterFailure()
	{
		try
		{
			player.Stop();
		}
		catch (Exception ex)
		{
			// no-fallback: the first failure is already reported; this only makes sure nothing keeps playing
			AudioPackLog.Write($"music stop after failure failed: {ex.GetType().Name}");
		}
	}

	/// <summary>Applies the loudness slider (0 to 1) to what is playing now.</summary>
	public void SetLoudness(double position)
	{
		double volume = VolumeFor(position);
		Safe("volume", () => player.SetVolume(volume));
		Trace($"loudness {position:0.00} volume {volume:0.00}");
	}

	/// <summary>The music page changed a setting while a book is playing (the tests and a flow can do it): the loudness is applied at once, music turned off stops, a changed playlist is read at the next track.</summary>
	public void SettingsChanged()
	{
		if (!MusicSettings.On)
		{
			Stop();
			return;
		}

		SetLoudness(MusicSettings.Loudness);
		if (_started && pack.Installed is { } installed)
		{
			_playlist = MusicSettings.Playlist(installed.Manifest);
		}
	}

	private double VolumeFor(double position) => MusicLoudness.VolumeFor(position, pack.Installed?.Manifest.DefaultLoudness ?? MusicLoudness.Middle);

	private void PlayTrack(string? id)
	{
		if (id is null || pack.Installed?.PathOf(id) is not { } path || !File.Exists(path))
		{
			Trace("no track to play, music stops");
			_current = null;
			return;
		}

		_current = id;
		if (_paused || _recordingHold)
		{
			_waitingPath = path; // not started now: it would sound before the pause lands; ResumePlayback starts it
			Trace($"play {id} waits for the resume");
			return;
		}

		Trace($"play {id}");
		Safe("play", () => StartPlayer(path));
	}

	private void StartPlayer(string path) => player.Play(path, VolumeFor(MusicSettings.Loudness), OnTrackEnded, OnTrackFailed);

	private void OnTrackEnded()
	{
		if (!_started || _playlist is null)
		{
			return;
		}

		Trace($"ended {_current}, next by {_playlist.Mode}");
		PlayTrack(_playlist.NextAfter(_current));
	}

	// A track that cannot be played (a file gone, a decoder error) stops the music for this book: trying the next one could loop on a broken pack.
	private void OnTrackFailed()
	{
		AudioPackLog.Write($"music track failed: {_current}");
		Trace($"failed {_current}, music stops");
		_current = null;
	}

	private void OnRecordingBegan()
	{
		if (_started && !_recordingHold)
		{
			_recordingHold = true;
			Safe("pause", player.Pause);
			Trace("recording took the audio, music paused");
		}
	}

	private void OnRecordingEnded()
	{
		if (!_recordingHold)
		{
			return;
		}

		_recordingHold = false;
		if (_started && !_paused && _current is not null)
		{
			ResumePlayback(); // only while a book is reading: a recording that ends with no book playing leaves the music off
			Trace("recording ended, music resumed");
		}
	}

	[System.Diagnostics.Conditional("DEBUG")]
	private static void Trace(string line)
	{
		System.Diagnostics.Debug.WriteLine($"[Music] {line}");
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Music] {line}"); // Slice 484: a device check reads which branch ran (start, pause, resume, stop, next track)
#endif
	}
}
