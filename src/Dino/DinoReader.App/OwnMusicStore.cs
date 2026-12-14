using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 619: the parent's own music on this phone: the app's own copy of each picked file in one folder, and one saved list of them, newest first. The picked file is only read, never
/// changed. A row whose copy is gone is not listed, and <see cref="Clean"/> removes such rows and any copy without a row. Plain .NET: the list is read and written through the two delegates.
/// <paramref name="emptied"/> is called when a saved change leaves no own track.
/// </summary>
public sealed class OwnMusicStore(string folder, Func<string?> load, Action<string> save, Action? emptied = null)
{
	private const string PartEnding = ".part";
	private const int CopyBufferBytes = 81920;

	private bool _adding; // a copy is under way, so Clean leaves the folder alone

	public IReadOnlyList<OwnTrack> Tracks => [.. OwnMusic.Decode(load()).Where(track => File.Exists(CopyOf(track)))];

	public OwnTrack? Track(string id) => Tracks.FirstOrDefault(track => track.Id == id);

	public string? PathOf(string id) => Track(id) is { } track ? CopyOf(track) : null;

	/// <summary>
	/// Copies a picked file in and lists it first. <paramref name="secondsOf"/> asks the platform's player whether it can open the copy and how long it is (null when it cannot).
	/// Null when it was added; else why not, and nothing of it is kept. Cancelling throws and keeps nothing.
	/// </summary>
	public async Task<OwnMusicRefusal?> AddAsync(string fileName, Func<Task<Stream>> open, Func<string, Task<int?>> secondsOf, CancellationToken cancellationToken)
	{
		if (OwnMusic.CheckNew(Tracks.Count, fileName) is { } refusal)
		{
			return refusal;
		}

		_adding = true;
		string id = OwnMusic.NewId();
		string file = id[OwnMusic.IdPrefix.Length..] + OwnMusic.ExtensionOf(fileName);
		string target = Path.Combine(folder, file);
		string part = target + PartEnding;
		bool kept = false;
		try
		{
			Directory.CreateDirectory(folder);
			if (!await CopyAsync(open, part, cancellationToken))
			{
				return OwnMusicRefusal.TooBig;
			}

			File.Move(part, target);
			int? seconds = await secondsOf(target);
			cancellationToken.ThrowIfCancellationRequested();
			if (seconds is not { } length)
			{
				return OwnMusicRefusal.CantPlay;
			}

			Write([new OwnTrack(id, OwnMusic.NameFrom(fileName), file, length), .. Tracks]);
			kept = true;
			return null;
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: the grown-up is told the file was not added; nothing of it is kept
			return OwnMusicRefusal.CantPlay;
		}
		finally
		{
			Delete(part);
			if (!kept)
			{
				Delete(target);
			}

			_adding = false;
		}
	}

	/// <summary>Takes the track off the list and deletes its copy. Stop what plays it first: Windows cannot delete an open file.</summary>
	public void Remove(string id)
	{
		IReadOnlyList<OwnTrack> tracks = Tracks;
		Write([.. tracks.Where(track => track.Id != id)]);
		foreach (OwnTrack track in tracks.Where(track => track.Id == id))
		{
			Delete(CopyOf(track));
		}
	}

	/// <summary>Drops rows whose copy is gone and deletes copies (and half copies) no row names.</summary>
	public void Clean()
	{
		if (_adding)
		{
			return;
		}

		IReadOnlyList<OwnTrack> tracks = Tracks;
		if (tracks.Count < OwnMusic.Decode(load()).Count)
		{
			Write(tracks);
		}

		if (!Directory.Exists(folder))
		{
			return;
		}

		HashSet<string> named = [.. tracks.Select(track => track.File)];
		foreach (string path in Directory.GetFiles(folder).Where(path => !named.Contains(Path.GetFileName(path))))
		{
			Delete(path);
		}
	}

	private string CopyOf(OwnTrack track) => Path.Combine(folder, track.File);

	private void Write(IReadOnlyList<OwnTrack> tracks)
	{
		save(OwnMusic.Encode(tracks));
		if (tracks.Count == 0)
		{
			emptied?.Invoke();
		}
	}

	// false when the file is larger than the cap: the copy stops there
	private static async Task<bool> CopyAsync(Func<Task<Stream>> open, string target, CancellationToken cancellationToken)
	{
		await using Stream source = await open();
		await using FileStream copy = File.Create(target);
		byte[] buffer = new byte[CopyBufferBytes];
		long copied = 0;
		int read;
		while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
		{
			copied += read;
			if (copied > OwnMusic.MaxBytes)
			{
				return false;
			}

			await copy.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
		}

		return true;
	}

	private static void Delete(string path)
	{
		try
		{
			File.Delete(path);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: a copy still open (or a folder gone) stays until the next Clean; nothing lists it
		}
	}
}
