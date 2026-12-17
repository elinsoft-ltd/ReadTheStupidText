using System.Security.Cryptography;
using System.Text.Json;
using DinoReader.Core;
using DinoReader.Core.MusicDownloads;

namespace DinoReader;

/// <summary>
/// Slice 656c: the one owner of the background-music tracks on disk, one file per track in <c>&lt;root&gt;/music-tracks/</c>, replacing Slice 484's whole-pack install. The track list the catalog names
/// (<see cref="MusicTrackList"/>) is cached there as <c>tracks.json</c>; <c>files.json</c> says which sha256 each file holds, written only after the file was hashed, so a file in the index is a
/// whole checked track. A track downloads into <c>&lt;file&gt;.partial</c> (the queue resumes it) and is renamed into place only when its sha256 matches, so a half-downloaded track never plays.
/// The packs-13 folder (<c>dino-music-v&lt;n&gt;/</c>, installed by the old app) is adopted once: its files are moved in and indexed by their manifest sha256 (decision 8), so no track downloads again.
/// Plain .NET (no MAUI), so it is unit-testable. A failed read of the catalog or list never throws: it is a log line and the cached list stays.
/// </summary>
public sealed class MusicPackStore(string root, Func<string, CancellationToken, Task<string>> readText, string catalogUrl, Action<string> log)
{
	private const string LegacyPrefix = "dino-music-v";
	private const string TracksFolder = "music-tracks";
	private const string ListFile = "tracks.json";
	private const string ListUrlFile = "tracks.url";
	private const string IndexFile = "files.json";
	private const string PartialExtension = ".partial";
	private const string TmpExtension = ".tmp";

	private readonly string _folder = Path.Combine(root, TracksFolder);
	private readonly object _lock = new();
	private Loaded? _loaded;

	/// <summary>Raised on the thread that did it, after a track arrived, the list changed or a file was deleted.</summary>
	public event Action? Changed;

	/// <summary>Slice 655, kept by Slice 656c: raised with the old list and the new one when the catalog names a list of another version, so a saved order the parent never changed follows the new default order; not raised for a first list.</summary>
	public event Action<MusicPackManifest, MusicPackManifest>? Replaced;

	private sealed record Loaded(MusicPackManifest? Manifest, MusicTrackList? List, Dictionary<string, string> NameBySha, IReadOnlyList<PhoneMusicFile> Files);

	/// <summary>The folder that holds the track files.</summary>
	public string Folder => _folder;

	/// <summary>The track list as last read (the catalog's, cached), or null before any list was known.</summary>
	public MusicTrackList? List => Load().List;

	/// <summary>The tracks the phone knows about, ready or not (the list, or the adopted packs-13 manifest); null while neither is known.</summary>
	public MusicPackManifest? Known => Load().Manifest;

	/// <summary>The music on the phone: every known track, of which <see cref="MusicInstalled.ReadyIds"/> are playable. Null until at least one track is on the phone.</summary>
	public MusicInstalled? Installed
	{
		get
		{
			Loaded loaded = Load();
			if (loaded.Manifest is not { } manifest)
			{
				return null;
			}

			HashSet<string> ready = [.. manifest.Tracks.Where(t => loaded.NameBySha.ContainsKey(t.Sha256)).Select(t => t.Id)];
			return ready.Count == 0 ? null : new MusicInstalled(_folder, manifest, ready, [.. manifest.Tracks.Where(t => ready.Contains(t.Id)).Select(t => (t.Id, loaded.NameBySha[t.Sha256]))]);
		}
	}

	/// <summary>The credit lines of the known tracks; empty before any list is known, and shown even when no track has downloaded yet.</summary>
	public IReadOnlyList<string> Credits => Load().Manifest?.Credits ?? [];

	/// <summary>The files on the phone with the sha256 each was checked against.</summary>
	public IReadOnlyList<PhoneMusicFile> FilesOnPhone() => Load().Files;

	/// <summary>Where a track's partial download lives; the queue resumes it.</summary>
	public string PartialPath(MusicListedTrack track) => Path.Combine(_folder, track.File + PartialExtension);

	/// <summary>
	/// Reads the catalog and the track list it names. A newer or first list is cached and raises <see cref="Replaced"/> (when an older one was known) and <see cref="Changed"/>. Returns the list now
	/// in use (the cached one when the catalog or the list could not be read), or null when none was ever read. Never throws except for a cancel's own exception.
	/// </summary>
	public async Task<MusicTrackList?> RefreshListAsync(CancellationToken cancel)
	{
		try
		{
			string catalog = await readText(catalogUrl, cancel);
			if (MusicPackEntry.Find(catalog, MusicPackManifest.TracksId) is not { } entry)
			{
				log("music: the catalog has no track list");
				return List;
			}

			string text = await readText(entry.Url, cancel);
			if (MusicTrackList.Parse(text, entry.Url) is not { } list)
			{
				log("music: the track list could not be read");
				return List;
			}

			Accept(text, entry.Url, list);
			return list;
		}
		catch (Exception ex) when (ex is IOException or HttpRequestException or UnauthorizedAccessException or TaskCanceledException && !cancel.IsCancellationRequested)
		{
			// no-fallback: the queue reports a failed list read as a retry at the next trigger; music never fails a book
			log($"music: the track list could not be fetched ({ex.GetType().Name}: {ex.Message})");
			return List;
		}
	}

	private bool SameAsCached(string text, string url)
	{
		string listPath = Path.Combine(_folder, ListFile);
		string urlPath = Path.Combine(_folder, ListUrlFile);
		return File.Exists(listPath) && File.Exists(urlPath) && File.ReadAllText(listPath) == text && File.ReadAllText(urlPath) == url;
	}

	private void Accept(string text, string url, MusicTrackList list)
	{
		if (SameAsCached(text, url))
		{
			return; // the same list again: no writes, no Changed (a re-render and a playlist rebuild at every pass)
		}

		MusicPackManifest? before = Known;
		MusicPackManifest after = AsManifest(list);
		Directory.CreateDirectory(_folder);
		File.WriteAllText(Path.Combine(_folder, ListFile), text);
		File.WriteAllText(Path.Combine(_folder, ListUrlFile), url);
		Forget();
		if (before is not null && before.Version != after.Version)
		{
			Replaced?.Invoke(before, after);
		}

		Changed?.Invoke();
	}

	/// <summary>
	/// Moves the files of the packs-13 folder into the track folder and indexes them by the sha256 its music.json names, then deletes that folder (decision 8). Does nothing when there is no such folder.
	/// Safe to run at every start. A file whose manifest names no sha256 is left out and downloads again.
	/// </summary>
	public void AdoptLegacyFolder()
	{
		if (!Directory.Exists(root))
		{
			return;
		}

		foreach (string folder in Directory.GetDirectories(root, LegacyPrefix + "*").Where(f => !f.EndsWith(TmpExtension, StringComparison.Ordinal)))
		{
			AdoptOne(folder);
		}

		Forget();
	}

	private void AdoptOne(string folder)
	{
		string manifestPath = Path.Combine(folder, MusicPackManifest.FileName);
		MusicPackManifest? manifest = File.Exists(manifestPath) ? MusicPackManifest.Parse(File.ReadAllText(manifestPath)) : null;
		Directory.CreateDirectory(_folder);
		Dictionary<string, string> index = ReadIndex();
		int adopted = 0;
		foreach (MusicTrack track in manifest?.Tracks ?? [])
		{
			string from = Path.Combine(folder, track.File);
			if (track.Sha256.Length > 0 && File.Exists(from) && !index.ContainsValue(track.Sha256))
			{
				File.Move(from, Path.Combine(_folder, track.File), overwrite: true);
				index[track.File] = track.Sha256;
				adopted++;
			}
		}

		WriteIndex(index);
		if (manifest is not null && !File.Exists(Path.Combine(_folder, ListFile)))
		{
			File.WriteAllText(Path.Combine(_folder, MusicPackManifest.FileName), File.ReadAllText(manifestPath)); // the known tracks until the list is read
		}

		TryDeleteFolder(folder);
		log($"music: adopted {adopted} track(s) from {Path.GetFileName(folder)}");
	}

	/// <summary>Checks a finished partial file against the track's sha256 and moves it into place. False (and the partial deleted) when it does not match; the queue then fetches it again from zero.</summary>
	public async Task<bool> PublishAsync(MusicListedTrack track, CancellationToken cancel)
	{
		string partial = PartialPath(track);
		if (!File.Exists(partial) || !await HashMatchesAsync(partial, track.Sha256, cancel))
		{
			TryDelete(partial);
			log($"music: {track.Id} does not match its hash, fetching it again");
			return false;
		}

		File.Move(partial, Path.Combine(_folder, track.File), overwrite: true);
		Dictionary<string, string> index = ReadIndex();
		index[track.File] = track.Sha256;
		WriteIndex(index);
		Forget();
		Changed?.Invoke();
		return true;
	}

	/// <summary>Deletes track files no track wants any more (and their partial files); Changed is raised once when any went.</summary>
	public void Delete(IEnumerable<string> names)
	{
		Dictionary<string, string> index = ReadIndex();
		bool any = false;
		foreach (string name in names.Where(IsPlainName))
		{
			any |= index.Remove(name);
			TryDelete(Path.Combine(_folder, name));
		}

		if (any)
		{
			WriteIndex(index);
			Forget();
			Changed?.Invoke();
		}
	}

	/// <summary>Deletes the partial files no track of the list names any more.</summary>
	public void DeleteStalePartials(MusicTrackList list)
	{
		if (!Directory.Exists(_folder))
		{
			return;
		}

		HashSet<string> wanted = [.. list.Tracks.Select(t => t.File + PartialExtension)];
		foreach (string file in Directory.GetFiles(_folder, "*" + PartialExtension).Where(f => !wanted.Contains(Path.GetFileName(f))))
		{
			TryDelete(file);
		}
	}

	private Loaded Load()
	{
		lock (_lock)
		{
			return _loaded ??= Read();
		}
	}

	private void Forget()
	{
		lock (_lock)
		{
			_loaded = null;
		}
	}

	private Loaded Read()
	{
		MusicTrackList? list = ReadList();
		MusicPackManifest? manifest = list is null ? ReadLegacyManifest() : AsManifest(list);
		Dictionary<string, string> index = ReadIndex();
		Dictionary<string, string> nameBySha = new(StringComparer.OrdinalIgnoreCase);
		List<PhoneMusicFile> files = [];
		foreach ((string name, string sha) in index.Where(pair => File.Exists(Path.Combine(_folder, pair.Key))))
		{
			nameBySha.TryAdd(sha, name);
			files.Add(new PhoneMusicFile(name, sha));
		}

		return new Loaded(manifest, list, nameBySha, files);
	}

	private MusicTrackList? ReadList()
	{
		string path = Path.Combine(_folder, ListFile);
		string urlPath = Path.Combine(_folder, ListUrlFile);
		return File.Exists(path) && File.Exists(urlPath) ? MusicTrackList.Parse(File.ReadAllText(path), File.ReadAllText(urlPath)) : null;
	}

	private MusicPackManifest? ReadLegacyManifest()
	{
		string path = Path.Combine(_folder, MusicPackManifest.FileName);
		return File.Exists(path) ? MusicPackManifest.Parse(File.ReadAllText(path)) : null;
	}

	private static MusicPackManifest AsManifest(MusicTrackList list) => new(list.Version, list.DefaultLoudness, [.. list.Tracks.Select(t => t.ToTrack())], list.Credits);

	private Dictionary<string, string> ReadIndex()
	{
		string path = Path.Combine(_folder, IndexFile);
		if (!File.Exists(path))
		{
			return [];
		}

		try
		{
			return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? [];
		}
		catch (JsonException)
		{
			// no-fallback: an unreadable index means no file is trusted; every track is fetched and checked again
			log("music: the file index could not be read, tracks are checked again");
			return [];
		}
	}

	private void WriteIndex(Dictionary<string, string> index)
	{
		Directory.CreateDirectory(_folder);
		File.WriteAllText(Path.Combine(_folder, IndexFile), JsonSerializer.Serialize(index));
	}

	private static bool IsPlainName(string name) => name.Length > 0 && name == Path.GetFileName(name);

	private static async Task<bool> HashMatchesAsync(string path, string expected, CancellationToken cancel)
	{
		await using FileStream stream = File.OpenRead(path);
		return string.Equals(Convert.ToHexString(await SHA256.HashDataAsync(stream, cancel)), expected, StringComparison.OrdinalIgnoreCase);
	}

	private static void TryDelete(string path)
	{
		try
		{
			File.Delete(path);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: a leftover file is swept by the next plan; nothing the person sees changes
			System.Diagnostics.Debug.WriteLine($"Dino Reader could not delete {path}: {ex.Message}");
		}
	}

	private static void TryDeleteFolder(string path)
	{
		try
		{
			if (Directory.Exists(path))
			{
				Directory.Delete(path, recursive: true);
			}
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: a leftover folder is swept by the next start; nothing the person sees changes
			System.Diagnostics.Debug.WriteLine($"Dino Reader could not delete {path}: {ex.Message}");
		}
	}
}

/// <summary>
/// Slice 484, reshaped by Slice 656c: the music on the phone. <see cref="Manifest"/> lists every known track; only the <see cref="ReadyIds"/> are on the phone and play (decision 6), the others are skipped.
/// </summary>
public sealed record MusicInstalled(string Folder, MusicPackManifest Manifest, IReadOnlySet<string> ReadyIds, IReadOnlyList<(string Id, string File)> Files)
{
	/// <summary>The file of a ready track on disk, or null when it is not on the phone (or not in the list).</summary>
	public string? PathOf(string trackId) => Files.FirstOrDefault(f => f.Id == trackId) is { File: { } file } ? Path.Combine(Folder, file) : null;

	/// <summary>A ready track; null when it is not on the phone yet (the music page shows only these until Slice 656d).</summary>
	public MusicTrack? Track(string trackId) => ReadyIds.Contains(trackId) ? Manifest.Tracks.FirstOrDefault(t => t.Id == trackId) : null;
}
