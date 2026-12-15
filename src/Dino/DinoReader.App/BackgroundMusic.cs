using DinoReader.Core;
using DinoReader.Core.Playlists;
using Microsoft.Maui.Dispatching;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>
/// Slice 484: the grown-up's music settings, kept under Dino's own keys (<c>dino.music.*</c>). Nothing stored means music on, the slider at Dino's level (its middle mark), Play the next one,
/// the owner's order with every track ticked. A stored value of another type counts as missing. Slice 598: the old on/off switch is gone (each playlist has its own); its saved value is ignored and deleted.
/// </summary>
public static class MusicSettings
{
	private const string RetiredOnKey = "dino.music.on";
	public const string LoudnessKey = "dino.music.loudness";
	public const string ModeKey = "dino.music.mode";
	public const string OrderKey = "dino.music.order";
	public const string OffTracksKey = "dino.music.off-tracks";
	public const string RepeatTrackKey = "dino.music.repeat-track";
	public const string ChoiceKey = "dino.music.choice";
	public const string OwnTracksKey = "dino.music.own-tracks";

	private const string ModeNext = "next";
	private const string ModeRepeat = "repeat";
	private const string ChoiceBoth = "both";
	private const string ChoiceOnlyMine = "mine";
	private const string OwnFolder = "own-music"; // not the music pack's folder: a new pack version deletes what is in there

	private static OwnMusicStore? _own;

	/// <summary>Slice 619: the parent's own tracks on this phone.</summary>
	public static OwnMusicStore Own => _own ??= new(Path.Combine(FileSystem.AppDataDirectory, OwnFolder), () => Read(OwnTracksKey, ""), list => Preferences.Default.Set(OwnTracksKey, list), () => Choice = MusicChoice.DinoAndMine); // decision 6: a saved "Only mine" does not outlive the last own track

	/// <summary>Slice 619: which music plays; "Only mine" only while there is an own track.</summary>
	public static MusicChoice Choice
	{
		get => OwnMusic.Effective(Read(ChoiceKey, ChoiceBoth) == ChoiceOnlyMine ? MusicChoice.OnlyMine : MusicChoice.DinoAndMine, Own.Tracks.Count);
		set => Preferences.Default.Set(ChoiceKey, value == MusicChoice.OnlyMine ? ChoiceOnlyMine : ChoiceBoth);
	}

	/// <summary>The file of a track: the app's copy of an own one, else the music pack's; null when it is not on the phone.</summary>
	public static string? PathOf(MusicPackStore pack, string id) => OwnMusic.IsOwn(id) ? Own.PathOf(id) : pack.Installed?.PathOf(id);

	/// <summary>Deletes the saved value of Slice 484's on/off switch, which nothing reads any more.</summary>
	public static void ForgetRetiredSwitch()
	{
		if (Preferences.Default.ContainsKey(RetiredOnKey))
		{
			Preferences.Default.Remove(RetiredOnKey);
		}
	}

	/// <summary>The slider position, 0 to 1; <see cref="MusicLoudness.Middle"/> (Dino's level) until a parent moves it.</summary>
	public static double Loudness
	{
		get => Math.Clamp(Read(LoudnessKey, MusicLoudness.Middle), 0, 1);
		set => Preferences.Default.Set(LoudnessKey, Math.Clamp(value, 0, 1));
	}

	/// <summary>The playlist as saved, reconciled with the pack's tracks (null: the pack is not on the phone) and the parent's own.</summary>
	public static MusicPlaylist Playlist(MusicPackManifest? manifest) =>
		new(manifest?.DefaultOrder ?? [], MusicPlaylist.Decode(Read(OrderKey, "")), MusicPlaylist.Decode(Read(OffTracksKey, "")), Read(RepeatTrackKey, "") is { Length: > 0 } repeat ? repeat : null, Read(ModeKey, ModeNext) == ModeRepeat ? MusicMode.RepeatSame : MusicMode.PlayNext, [.. Own.Tracks.Select(track => track.Id)], Choice);

	/// <summary>Slice 655: a saved order the parent never changed follows a newer pack's default order (see <see cref="MusicPlaylist.RebaseOnNewPack"/>); ticks, repeat track and mode stay.</summary>
	public static void RebaseOrder(MusicPackManifest replaced, MusicPackManifest installed)
	{
		IReadOnlyList<string> saved = MusicPlaylist.Decode(Read(OrderKey, ""));
		if (saved.Count > 0)
		{
			Preferences.Default.Set(OrderKey, MusicPlaylist.Encode(MusicPlaylist.RebaseOnNewPack(saved, replaced.DefaultOrder, installed.DefaultOrder)));
		}
	}

	public static void Save(MusicPlaylist playlist)
	{
		Preferences.Default.Set(OrderKey, MusicPlaylist.Encode(playlist.SavedOrder));
		Preferences.Default.Set(OffTracksKey, MusicPlaylist.Encode(playlist.OffTracks));
		Preferences.Default.Set(RepeatTrackKey, playlist.SavedRepeatTrack);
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

	/// <summary>Slice 598: how far the file has played; zero when nothing is loaded (also after the file ended, since the native player is released then).</summary>
	TimeSpan Position { get; }

	/// <summary>Slice 598: moves the playing (or paused) file to <paramref name="to"/>; nothing when no file is loaded.</summary>
	void SeekTo(TimeSpan to);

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

	public TimeSpan Position => PlatformPosition();

	public void SeekTo(TimeSpan to) => _handOff.RunUnlessFinishing(() => PlatformSeek(to));

	public IDisposable? WatchRecording(Action began, Action ended) => PlatformWatchRecording(began, ended);

	/// <summary>Slice 619: whether this platform's player can open the file, and how long it is in whole seconds; null when it cannot.</summary>
	internal static partial Task<int?> SecondsOfAsync(string path);

	private static int? WholeSeconds(double seconds) => seconds > 0 ? Math.Max(1, (int)Math.Round(seconds, MidpointRounding.AwayFromZero)) : null;

	/// <summary>Runs <paramref name="action"/> on a later turn of the platform's loop, never inside the native call that raised it.</summary>
	private partial void PlatformPost(Action action);

	private partial void PlatformPlay(string path, double volume, Action ended, Action failed);

	private partial void PlatformPause();

	private partial void PlatformResume();

	private partial void PlatformStop();

	private partial void PlatformSetVolume(double volume);

	private partial TimeSpan PlatformPosition();

	private partial void PlatformSeek(TimeSpan to);

	private partial IDisposable? PlatformWatchRecording(Action began, Action ended);
}

/// <summary>
/// Slice 484, moved onto playlists by Slice 598: the app's one background music. A singleton, so a page change or a new book never recreates the player. A playlist's start plays the music
/// (when that playlist's music switch is on and the pack is there), pause and resume pause and resume it, leaving the reading page stops it, and the end of the playlist fades it out.
/// A book opened from the shelf never starts it. A music error never reaches the book: a track that cannot be played stops the music and is logged.
/// The reading hooks are in <c>Reading/BackgroundMusic.cs</c>; the pack download is <see cref="MusicPackStore"/>.
/// </summary>
public sealed class BackgroundMusic(IMusicPlayer player, MusicPackStore pack)
{
	private static readonly TimeSpan FadeStep = TimeSpan.FromMilliseconds(500);

	private MusicPlaylist? _playlist;
	private string? _current;
	private string? _playlistId; // the playlist the music runs for
	private IDispatcherTimer? _fadeTimer;
	private double _fadeElapsed; // seconds of fade heard so far
	private double _gain = 1; // 1 normally, falling to 0 over the end-of-playlist fade
	private bool _started; // a playlist is being read and the music was started for it
	private bool _paused;
	private bool _updateAsked; // the catalog was checked for a newer pack during this visit
	private bool _fetchAsked; // the pack was asked for during this visit to the reading page
	private bool _waiting; // _current was due while paused or held: its path is resolved at the resume (never stored, a pack swap would leave it stale), so it never sounds before the pause
	private bool _recordingHold; // iOS: a recording took the audio session, so the music waits for it
	private IDisposable? _recordingWatch;

	/// <summary>True from a book's start until it is left or the music is stopped.</summary>
	public bool IsActive => _started;

	/// <summary>Slice 598 item 14: how far the music file has played (the playlist log line reads it at a book change, so a flow sees the position keep rising).</summary>
	public TimeSpan Position => player.Position;

	/// <summary>The track playing (or paused) now; null when none.</summary>
	public string? CurrentTrack => _current;

	/// <summary>
	/// Slice 598: starts the music for a playlist that just began playing (its music switch is on). It runs on its own from here: it is not stopped, faded or restarted at a book's end, and
	/// asking again for the playlist already running only resumes it. With no pack yet the playlist reads without music and the pack is fetched, so the next start has it.
	/// </summary>
	public void StartForPlaylist(string playlistId) => Safe("start", () => StartForPlaylistCore(playlistId));

	private void StartForPlaylistCore(string playlistId)
	{
		MusicSettings.ForgetRetiredSwitch();
		if (_started && _playlistId == playlistId)
		{
			Trace($"start {playlistId}: already running");
			if (_fadeTimer is not null)
			{
				EndFade(); // the same playlist plays again during its end fade: the fade stops and the volume comes back
				Safe("volume", () => player.SetVolume(VolumeFor(MusicSettings.Loudness)));
			}

			Resume();
			return;
		}

		StopPlayback();
		if (pack.Installed is null && MusicSettings.Choice == MusicChoice.DinoAndMine)
		{
			FetchPackOnce();
		}

		if (pack.Installed is not null && MusicSettings.Choice == MusicChoice.DinoAndMine)
		{
			UpdatePackOnce();
		}

		MusicPlaylist playlist = MusicSettings.Playlist(pack.Installed?.Manifest);
		if (playlist.First() is not { } first)
		{
			return;
		}

		_started = true;
		_paused = false;
		_playlistId = playlistId;
		_playlist = playlist;
		_recordingWatch ??= player.WatchRecording(OnRecordingBegan, OnRecordingEnded);
		pack.Changed -= OnPackChanged; // Slice 655: a pack swapped in by the background update rebuilds the running playlist
		pack.Changed += OnPackChanged;
		Trace($"start for playlist {playlistId}");
		PlayTrack(first);
	}

	/// <summary>
	/// Slice 598 decision 17: the playlist's last book ended, so the music fades to silence over <see cref="PlaylistMusicFade.FadeSeconds"/> and then stops. The fade clock runs only while the music
	/// is neither paused nor held by a recording. Does nothing when no music runs or a fade is already under way.
	/// </summary>
	public void BeginFade()
	{
		if (!_started || _fadeTimer is not null)
		{
			return;
		}

		var dispatcher = Microsoft.Maui.Controls.Application.Current?.Dispatcher;
		if (dispatcher is null)
		{
			Trace("fade: no dispatcher, music stops at once");
			Stop();
			return;
		}

		_fadeElapsed = 0;
		_fadeTimer = dispatcher.CreateTimer();
		_fadeTimer.Interval = FadeStep;
		_fadeTimer.Tick += OnFadeTick;
		_fadeTimer.Start();
		Trace($"fade begins over {PlaylistMusicFade.FadeSeconds:0} s");
	}

	private void OnFadeTick(object? sender, EventArgs e)
	{
		if (!_started)
		{
			EndFade();
			return;
		}

		if (_paused || _recordingHold)
		{
			return;
		}

		_fadeElapsed += FadeStep.TotalSeconds;
		_gain = PlaylistMusicFade.Gain(_fadeElapsed);
		Safe("volume", () => player.SetVolume(VolumeFor(MusicSettings.Loudness)));
		if (PlaylistMusicFade.IsDone(_fadeElapsed))
		{
			Trace("fade done, music stops");
			Stop();
		}
	}

	private void EndFade()
	{
		if (_fadeTimer is { } timer)
		{
			timer.Stop();
			timer.Tick -= OnFadeTick;
			_fadeTimer = null;
		}

		_gain = 1;
		_fadeElapsed = 0;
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

	// Slice 655: with a pack on the phone the catalog is checked once per visit in the background; a newer pack replaces it for the next start and the playing one is never waited on.
	private void UpdatePackOnce()
	{
		if (_updateAsked)
		{
			return;
		}

		_updateAsked = true;
		Trace("start: pack on the phone, checking the catalog for a newer one");
		_ = BackgroundWork.Run(FallbackArea.Pack, () => pack.UpdateAsync(CancellationToken.None), FallbackReason.PackFailed);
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
		if (_waiting)
		{
			_waiting = false;
			Safe("resume", () => PlayTrack(_current)); // resolved against the pack installed now; a track the update dropped moves on to the next playable one
			return;
		}

		Safe("resume", player.Resume);
	}

	/// <summary>The reading page was left (or the music was turned off): the music stops and forgets the book, and the next visit may fetch the pack again.</summary>
	public void Stop()
	{
		_fetchAsked = false;
		_updateAsked = false;
		StopPlayback();
	}

	private void StopPlayback()
	{
		if (_started || _current is not null)
		{
			Trace("stop");
		}

		EndFade();
		pack.Changed -= OnPackChanged;
		_started = false;
		_paused = false;
		_recordingHold = false;
		_current = null;
		_playlistId = null;
		_playlist = null;
		_waiting = false;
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
			_waiting = false;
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

	/// <summary>The music page changed a setting while a playlist is playing (the tests and a flow can do it): the loudness is applied at once, a changed list is read at the next track.</summary>
	public void SettingsChanged()
	{
		SetLoudness(MusicSettings.Loudness);
		if (_started)
		{
			_playlist = MusicSettings.Playlist(pack.Installed?.Manifest);
		}
	}

	/// <summary>Slice 619: removes an own track and its copy. When it is the one under the story, it stops first and the first ticked (or repeat) track takes over.</summary>
	public void RemoveOwn(string id)
	{
		bool playing = _current == id;
		if (playing)
		{
			_current = null;
			_waiting = false;
			Safe("stop", player.Stop);
		}

		MusicSettings.Own.Remove(id);
		SettingsChanged();
		Trace($"removed {id}");
		if (playing && _started)
		{
			PlayTrack(_playlist?.First());
		}
	}

	// Slice 655: the pack changes on a background thread; the playlist is rebuilt on the main loop against the new pack's tracks (saved order minus unknown ids), the track playing goes on.
	private void OnPackChanged()
	{
		if (Microsoft.Maui.Controls.Application.Current?.Dispatcher is { } dispatcher)
		{
			dispatcher.Dispatch(RebuildPlaylist);
			return;
		}

		RebuildPlaylist();
	}

	private void RebuildPlaylist() => Safe("rebuild", () =>
	{
		if (_started)
		{
			_playlist = MusicSettings.Playlist(pack.Installed?.Manifest);
			Trace("pack changed, playlist rebuilt");
		}
	});

	private double VolumeFor(double position) => MusicLoudness.VolumeFor(position, pack.Installed?.Manifest.DefaultLoudness ?? MusicLoudness.Middle) * _gain;

	private void PlayTrack(string? id)
	{
		_waiting = false;
		id = PlayableFrom(id);
		if (id is null || MusicSettings.PathOf(pack, id) is not { } path || !File.Exists(path))
		{
			Trace("no track to play, music stops");
			_current = null;
			return;
		}

		_current = id;
		if (_paused || _recordingHold)
		{
			_waiting = true; // not started now: it would sound before the pause lands; ResumePlayback resolves its path and starts it
			Trace($"play {id} waits for the resume");
			return;
		}

		Trace($"play {id}");
		Safe("play", () => StartPlayer(path));
	}

	// Slice 655: a track id whose file is gone (a pack update removed it) is skipped to the next track in the playlist, at most once round the list, so the music does not stop.
	private string? PlayableFrom(string? id)
	{
		if (_playlist is null || id is null)
		{
			return id;
		}

		for (int tries = _playlist.Order.Count; tries >= 0 && id is not null; tries--)
		{
			if (MusicSettings.PathOf(pack, id) is { } path && File.Exists(path))
			{
				return id;
			}

			Trace($"{id} is not on the phone, skipping it");
			id = _playlist.NextAfter(id);
		}

		return _playlist.Order.FirstOrDefault(track => _playlist.IsOn(track) && MusicSettings.PathOf(pack, track) is { } path && File.Exists(path)); // repeat-same on a dropped track: the first playable one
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
