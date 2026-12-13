using DinoReader.Core.Playlists;

namespace DinoReader.Playlists;

/// <summary>
/// Slice 598: the playlists on disk. One JSON file (<see cref="PlaylistFile.FileName"/>) in the app data folder, read once and kept, written to a temp file and moved over the old one (the way the shelf order is),
/// so a write that stops half way never leaves a half file. Every change goes through <see cref="UpdateAsync"/>, one at a time.
/// </summary>
public sealed class PlaylistStore
{
	private const string TempSuffix = ".tmp";
	private const string BadSuffix = ".bad";

	private readonly string _path;
	private readonly SemaphoreSlim _gate = new(1, 1);
	private PlaylistState? _state;

	public PlaylistStore(string folder) => _path = Path.Combine(folder, PlaylistFile.FileName);

	/// <summary>Raised after a change was saved (the Playlists tab and the reading screen redraw from it).</summary>
	public event Action? Changed;

	public async Task<PlaylistState> LoadAsync()
	{
		await _gate.WaitAsync().ConfigureAwait(false);
		try
		{
			return _state ??= await ReadAsync().ConfigureAwait(false);
		}
		finally
		{
			_gate.Release();
		}
	}

	/// <summary>Applies <paramref name="change"/> to the saved state and saves the result; returns the new state.</summary>
	public async Task<PlaylistState> UpdateAsync(Func<PlaylistState, PlaylistState> change)
	{
		PlaylistState next;
		await _gate.WaitAsync().ConfigureAwait(false);
		try
		{
			next = change(_state ??= await ReadAsync().ConfigureAwait(false));
			await WriteAsync(next).ConfigureAwait(false);
			_state = next;
		}
		finally
		{
			_gate.Release();
		}

		Changed?.Invoke();
		return next;
	}

	private async Task<PlaylistState> ReadAsync()
	{
		try
		{
			if (!File.Exists(_path))
			{
				return PlaylistState.Empty;
			}

			PlaylistRead read = PlaylistFile.Read(await File.ReadAllTextAsync(_path).ConfigureAwait(false));
			if (read.Damaged)
			{
				KeepDamagedCopy();
			}

			return read.State;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			// no-fallback: an unreadable file reads as no playlists; the built-in one still plays and the next save writes a fresh file
			KeepDamagedCopy();
			return PlaylistState.Empty;
		}
	}

	// The next save writes over the file, so what could not be read is copied to playlists.json.bad first (the first copy is kept; a later damaged read does not replace it).
	private void KeepDamagedCopy()
	{
		try
		{
			File.Copy(_path, _path + BadSuffix, overwrite: false);
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			// no-fallback: the copy is a best effort; the file is still read as far as it can be
		}
	}

	private async Task WriteAsync(PlaylistState state)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
		string temp = _path + TempSuffix;
		await File.WriteAllTextAsync(temp, PlaylistFile.Serialize(state)).ConfigureAwait(false);
		File.Move(temp, _path, overwrite: true);
	}
}
