using System.IO.Compression;
using System.Security.Cryptography;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader;

/// <summary>Slice 484: how a music pack install ended (the words match <see cref="PackInstall"/>, which is for book packs).</summary>
public enum MusicInstall
{
	Installed,
	AlreadyInstalled,
	NotFound,
	Failed,
	Cancelled,
}

/// <summary>
/// Slice 484 item 5: the one owner of the background-music pack on disk, <c>&lt;root&gt;/dino-music-v&lt;version&gt;/</c> (music.json and the tracks). Fetched like an audio pack: the catalog says where
/// (<c>kind: music</c>, found by <see cref="MusicPackEntry"/>), the zip goes to <c>&lt;cache&gt;/music/*.part</c> through the same guarded fetcher, its hash is checked against the catalog, it is
/// extracted into <c>.tmp</c>, every track the manifest names is checked, then the folder is renamed to its final name and older versions are deleted. A folder with the final name exists only
/// when complete; a kill leaves only <c>.part</c> files and <c>.tmp</c> folders, which the next install deletes. One install at a time (the pack's own <see cref="PackDownloadGate"/>); an error
/// never reaches a book, it is returned and logged. Plain .NET (no MAUI), so it is unit-testable.
/// </summary>
public sealed class MusicPackStore(string root, string cacheRoot, IAudioPackFetcher fetcher, Func<CancellationToken, Task<string>> readCatalog, Action<string> log)
{
	private const string FolderPrefix = "dino-music-v";
	private const string PartExtension = ".part";
	private const string TmpExtension = ".tmp";
	private const string CacheFolder = "music";
	private const int MaxEntries = 100;
	private const long MaxUnpackedBytes = 200L * 1024 * 1024;

	private readonly string _partFolder = Path.Combine(cacheRoot, CacheFolder);
	private MusicInstalled? _installed;
	private bool _loaded;
	private readonly object _cacheLock = new();

	/// <summary>Raised after the installed pack changed (a pack installed), on the thread that finished the install.</summary>
	public event Action? Changed;

	/// <summary>Slice 655: raised once the new pack is in place and before <see cref="Changed"/>, with the replaced pack's manifest and the new one's; not raised for a first install.</summary>
	public event Action<MusicPackManifest, MusicPackManifest>? Replaced;

	/// <summary>The installed pack, or null while there is none (or its folder is not complete). Read from disk once, then kept until an install changes it.</summary>
	public MusicInstalled? Installed
	{
		get
		{
			lock (_cacheLock)
			{
				if (!_loaded)
				{
					_installed = ReadInstalled();
					_loaded = true;
				}

				return _installed;
			}
		}
	}

	// The install resets the cache under the same lock the reader fills it under, so a read that began before the publish can never leave "not installed" behind.
	private void ForgetInstalled()
	{
		lock (_cacheLock)
		{
			_loaded = false;
		}
	}

	// dino-music-v10 ranks above dino-music-v9: the number after the prefix, newest first (a name with no number ranks last).
	private static int VersionOf(string folder) => int.TryParse(System.IO.Path.GetFileName(folder).AsSpan(FolderPrefix.Length), out int version) ? version : -1;

	/// <summary>Installs the pack when it is not on the phone yet. Never throws except for a cancel's own exception; a failure is the returned value and a log line.</summary>
	public Task<MusicInstall> EnsureAsync(CancellationToken cancel) => RunAsync(update: false, cancel);

	/// <summary>
	/// Slice 655: installs the pack when it is not on the phone, and replaces the installed one when the catalog's version is higher (the old pack folder goes, the own-music folder is a
	/// different one and stays). A failed check or download keeps the installed pack playing and returns the failure. Never throws except for a cancel's own exception.
	/// </summary>
	public Task<MusicInstall> UpdateAsync(CancellationToken cancel) => RunAsync(update: true, cancel);

	private async Task<MusicInstall> RunAsync(bool update, CancellationToken cancel)
	{
		if (Installed is not null && !update)
		{
			return MusicInstall.AlreadyInstalled;
		}

		using IDisposable gate = await PackDownloadGate.EnterAsync(MusicPackManifest.PackId, cancel);
		if (Installed is not null && !update)
		{
			return MusicInstall.AlreadyInstalled; // another caller finished it while this one waited
		}

		try
		{
			return await InstallAsync(update ? Installed : null, cancel);
		}
		catch (OperationCanceledException) when (cancel.IsCancellationRequested)
		{
			// no-fallback: the listener asked for the cancel, so it is no failure
			log("music pack: cancelled, nothing kept");
			return MusicInstall.Cancelled;
		}
		catch (Exception ex) when (ex is IOException or HttpRequestException or InvalidDataException or UnauthorizedAccessException or TaskCanceledException or AudioPackNotFoundException)
		{
			// no-fallback: the pack store reports it as a returned value and a log line; a book never fails for music
			log($"music pack: failed ({ex.GetType().Name}: {ex.Message})");
			return ex is AudioPackNotFoundException ? MusicInstall.NotFound : MusicInstall.Failed;
		}
	}

	private async Task<MusicInstall> InstallAsync(MusicInstalled? replacing, CancellationToken cancel)
	{
		DeleteLeftovers();
		MusicPackEntry? entry = MusicPackEntry.Find(await readCatalog(cancel));
		if (entry is null)
		{
			log("music pack: the catalog lists no music pack");
			return MusicInstall.NotFound;
		}

		if (replacing is not null && !IsNewer(entry.Version, replacing.Manifest.Version))
		{
			log($"music pack: version {replacing.Manifest.Version} is current (catalog {entry.Version})");
			return MusicInstall.AlreadyInstalled;
		}

		log($"music pack: fetching version {entry.Version}");
		Directory.CreateDirectory(_partFolder);
		string part = Path.Combine(_partFolder, $"{Guid.NewGuid():N}{PartExtension}");
		string tmp = Path.Combine(root, $"{FolderPrefix}{entry.Version}{TmpExtension}");
		try
		{
			await fetcher.FetchAsync(entry.Url, part, new SyncProgress<long>(_ => { }), cancel);
			if (!await HashMatchesAsync(part, entry.Sha256, cancel))
			{
				log("music pack: the download does not match the catalog's hash");
				return MusicInstall.Failed;
			}

			Directory.CreateDirectory(root);
			await Task.Run(() => Unpack(part, tmp), cancel);
			MusicPackManifest? manifest = MusicPackManifest.Parse(await File.ReadAllTextAsync(Path.Combine(tmp, MusicPackManifest.FileName), cancel));
			if (manifest is null || !await TracksMatchAsync(tmp, manifest, cancel))
			{
				log("music pack: the unpacked pack is incomplete");
				return MusicInstall.Failed;
			}

			Publish(tmp, entry.Version);
			if (replacing is not null)
			{
				Replaced?.Invoke(replacing.Manifest, manifest);
			}
		}
		finally
		{
			TryDelete(part);
			TryDeleteFolder(tmp);
		}

		ForgetInstalled();
		log($"music pack: installed version {entry.Version}");
		Changed?.Invoke();
		return MusicInstall.Installed;
	}

	// The catalog's version is digits only (MusicPackEntry); an installed manifest whose version is not a number counts as older, so the catalog's pack replaces it.
	private static bool IsNewer(string catalog, string installed) =>
		int.TryParse(catalog, out int c) && (!int.TryParse(installed, out int i) || c > i);

	private MusicInstalled? ReadInstalled()
	{
		if (!Directory.Exists(root))
		{
			return null;
		}

		foreach (string folder in Directory.GetDirectories(root, FolderPrefix + "*").Where(f => !f.EndsWith(TmpExtension, StringComparison.Ordinal)).OrderByDescending(VersionOf))
		{
			string manifestPath = Path.Combine(folder, MusicPackManifest.FileName);
			MusicPackManifest? manifest = File.Exists(manifestPath) ? MusicPackManifest.Parse(File.ReadAllText(manifestPath)) : null;
			if (manifest is not null && manifest.Tracks.All(t => File.Exists(Path.Combine(folder, t.File))))
			{
				return new MusicInstalled(folder, manifest);
			}
		}

		return null;
	}

	private static async Task<bool> HashMatchesAsync(string path, string expected, CancellationToken cancel)
	{
		await using FileStream stream = File.OpenRead(path);
		return string.Equals(Convert.ToHexString(await SHA256.HashDataAsync(stream, cancel)), expected, StringComparison.OrdinalIgnoreCase);
	}

	private static async Task<bool> TracksMatchAsync(string folder, MusicPackManifest manifest, CancellationToken cancel)
	{
		foreach (MusicTrack track in manifest.Tracks)
		{
			string path = Path.Combine(folder, track.File);
			if (!File.Exists(path) || (track.Sha256.Length > 0 && !await HashMatchesAsync(path, track.Sha256, cancel)))
			{
				return false;
			}
		}

		return true;
	}

	// The zip holds one top folder (dino-music/); its files land flat in the pack folder. Any name that would leave the folder, and any zip bigger than the caps, is refused.
	private static void Unpack(string zipPath, string toFolder)
	{
		TryDeleteFolder(toFolder);
		Directory.CreateDirectory(toFolder);
		string full = Path.GetFullPath(toFolder) + Path.DirectorySeparatorChar;
		using ZipArchive zip = ZipFile.OpenRead(zipPath);
		if (zip.Entries.Count > MaxEntries || zip.Entries.Sum(e => e.Length) > MaxUnpackedBytes)
		{
			throw new InvalidDataException("The music pack is larger than expected.");
		}

		foreach (ZipArchiveEntry entry in zip.Entries.Where(e => e.Name.Length > 0))
		{
			string target = Path.GetFullPath(Path.Combine(toFolder, entry.Name));
			if (!target.StartsWith(full, StringComparison.Ordinal))
			{
				throw new InvalidDataException("The music pack names a file outside its folder.");
			}

			entry.ExtractToFile(target, overwrite: true);
		}
	}

	private void Publish(string tmp, string version)
	{
		string final = Path.Combine(root, FolderPrefix + version);
		TryDeleteFolder(final);
		Directory.Move(tmp, final);
		foreach (string older in Directory.GetDirectories(root, FolderPrefix + "*").Where(f => !string.Equals(f, final, StringComparison.Ordinal)))
		{
			TryDeleteFolder(older);
		}
	}

	private void DeleteLeftovers()
	{
		if (Directory.Exists(_partFolder))
		{
			foreach (string file in Directory.GetFiles(_partFolder, "*" + PartExtension))
			{
				TryDelete(file);
			}
		}

		if (Directory.Exists(root))
		{
			foreach (string folder in Directory.GetDirectories(root, "*" + TmpExtension))
			{
				TryDeleteFolder(folder);
			}
		}
	}

	private static void TryDelete(string path)
	{
		try
		{
			File.Delete(path);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: a leftover part file is swept by the next install; nothing the person sees changes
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
			// no-fallback: a leftover folder is swept by the next install; nothing the person sees changes
			System.Diagnostics.Debug.WriteLine($"Dino Reader could not delete {path}: {ex.Message}");
		}
	}
}

/// <summary>Slice 484: the installed music pack: its folder and the manifest read from it.</summary>
public sealed record MusicInstalled(string Folder, MusicPackManifest Manifest)
{
	/// <summary>The file of a track on disk, or null when the id is not in the pack.</summary>
	public string? PathOf(string trackId) => Manifest.Tracks.FirstOrDefault(t => t.Id == trackId) is { } track ? Path.Combine(Folder, track.File) : null;

	public MusicTrack? Track(string trackId) => Manifest.Tracks.FirstOrDefault(t => t.Id == trackId);
}
