using System.Diagnostics;
using DinoReader.Core;
using Sirous.Reading.Application;

namespace DinoReader;

/// <summary>How a try at opening the free preview ended.</summary>
public enum PreviewOutcome
{
    /// <summary>The story is in the preview library (its sound too, when the list offered one that arrived).</summary>
    Ready,

    /// <summary>The download or the import did not work (no network, a stall, a wrong package): the book page says so with Try again.</summary>
    Failed,

    /// <summary>The server has no such preview (404): the same message, since a retry may find a newer one.</summary>
    Gone,

    /// <summary>The grown-up pressed Cancel (or left the page): nothing was kept half done.</summary>
    Cancelled,
}

/// <summary>What an open produced: the story from the preview library, the language to read it in and the file's own page count (never a constant).</summary>
public sealed record PreviewOpened(PreviewOutcome Outcome, Story? Story = null, string ReadingLanguage = "", int PageCount = 0, bool HasSound = false);

/// <summary>
/// Slice 648 E3: the free preview's own place in the cache folder. It has its own story library and its own sound-pack store (never the shelf's, so a preview that carries a shelf book's id can never be found as that
/// book, replace it, count as it or be swept with it), keeps exactly one preview, and counts nothing: its pack store has no outcome subscriber, so no <c>audio_pack_download</c> row is made for it.
/// The pure rules (what to fetch, what the cache holds) are <see cref="PreviewCache"/>.
/// </summary>
public sealed class PreviewStore
{
	public const string FolderName = "store-preview";
	private const string StoriesFolder = "stories";
	private const string PacksFolder = "packs";
	private const string PartsFolder = "parts";
	private const string RecordFile = "current.json";
	private const string PartExtension = ".part";

	private readonly string _root;
	private readonly FileStoryLibrary _library;
	private readonly AudioPackStore _packs;
	private readonly SemaphoreSlim _gate = new(1, 1);

	public PreviewStore(string cacheDirectory, StoryTranslator translator)
	{
		_root = Path.Combine(cacheDirectory, FolderName);
		_library = new FileStoryLibrary(Path.Combine(_root, StoriesFolder));
		_packs = new AudioPackStore(Path.Combine(_root, PacksFolder), Path.Combine(_root, PartsFolder), new StoreAudioPackFetcher());
		Voicing = new StoryVoicing(translator, _packs);
	}

	/// <summary>The preview's own library: the reading screen of a preview is built on it.</summary>
	public IStoryLibrary Library => _library;

	/// <summary>The voices of a preview: its own sound packs, found by the story's source id like a shelf book's.</summary>
	public StoryVoicing Voicing { get; }

	/// <summary>Rule 7: whether the cache holds the listed version of <paramref name="item"/>'s preview (it then opens with no network).</summary>
	public bool Holds(StoreItem item) => ReadRecord()?.HoldsStoryOf(item) == true;

	/// <summary>Opens the preview of <paramref name="item"/> read in <paramref name="language"/> (<see cref="PreviewCache.ReadingLanguage(StoreItem, string, string, IEnumerable{string})"/>): the kept copy when it is the listed version, else a download that replaces it; a second open in another language fetches only that language's sound (Slice 693 B3). <paramref name="keptOnly"/> (a kept copy the caller saw with <see cref="Holds"/>) fetches nothing at all (Slice 806 D1). Never throws.</summary>
	public async Task<PreviewOpened> OpenAsync(StoreItem item, string language, CancellationToken cancel, bool keptOnly = false)
	{
		try
		{
			await _gate.WaitAsync(cancel);
		}
		catch (OperationCanceledException)
		{
			// no-fallback: Cancel while waiting for an earlier open of the preview: nothing was started
			return new PreviewOpened(PreviewOutcome.Cancelled);
		}

		try
		{
			return await OpenLockedAsync(item, language, keptOnly, cancel);
		}
		finally
		{
			_gate.Release();
		}
	}

	private async Task<PreviewOpened> OpenLockedAsync(StoreItem item, string language, bool keptOnly, CancellationToken cancel)
	{
		SweepLeftParts(); // a download a kill cut short left its part file; nothing else uses the folder while the gate is held
		PreviewFetchPlan plan = PreviewCache.Plan(KeptFor(item, language), item, language, mayFetchSound: !keptOnly);
		Mark($"open id={item.Id} v={item.Version} story={(plan.FetchStory ? "download" : "kept")} sound={(plan.FetchPack is null ? "none" : "download")} language={language}");
		if (plan.FetchStory && await FetchStoryAsync(item, cancel) is { } stopped)
		{
			return new PreviewOpened(stopped);
		}

		Story? story = (await _library.ListAsync()).FirstOrDefault(s => string.Equals(s.SourceId, item.Id, StringComparison.OrdinalIgnoreCase));
		if (story is null)
		{
			Mark("open failed: the kept story is not there");
			DeleteRecord(); // the record promised a story the library does not hold: the next open fetches it
			return new PreviewOpened(PreviewOutcome.Failed);
		}

		if (plan.FetchPack is { } pack && await FetchSoundAsync(item, plan.PackLanguage!, pack, cancel) is { } soundStopped)
		{
			return new PreviewOpened(soundStopped);
		}

		bool hasSound = _packs.InstalledVersion(item.Id, BundledTranslations.Key(language)) is not null;
		Mark($"opened id={item.Id} pages={story.Pages.Count} language={language} sound={(hasSound ? "kept" : "none")}");
		return new PreviewOpened(PreviewOutcome.Ready, story, language, story.Pages.Count, hasSound);
	}

	// The record with the sound the pack store really holds for this language (the pack store is the truth; the record only names the story).
	private PreviewCacheRecord? KeptFor(StoreItem item, string language)
	{
		PreviewCacheRecord? kept = ReadRecord();
		if (kept is null)
		{
			return null;
		}

		string key = BundledTranslations.Key(language);
		int? installed = _packs.InstalledVersion(kept.BookId, key);
		return kept with { Packs = installed is { } version ? new Dictionary<string, int> { [key] = version } : new Dictionary<string, int>() };
	}

	// null when the story is now in the library; otherwise the outcome that stopped the open. The download goes to a part file that is removed however this ends, and the old preview is replaced only after the new one arrived whole.
	private async Task<PreviewOutcome?> FetchStoryAsync(StoreItem item, CancellationToken cancel)
	{
		string part = Path.Combine(_root, PartsFolder, Guid.NewGuid().ToString("N") + PartExtension);
		try
		{
			await StoreClient.FetchPreviewAsync(item.PreviewUrl!, part, new Progress<double>(), cancel);
			await ImportAsync(item, part);
			return null;
		}
		catch (OperationCanceledException) when (cancel.IsCancellationRequested)
		{
			// no-fallback: Cancel or leaving the page; the part file goes in the finally below and the kept preview (if any) is untouched
			Mark("download cancelled");
			return PreviewOutcome.Cancelled;
		}
		catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
		{
			// no-fallback: the book page says the preview did not load and offers Try again
			Mark("download failed: 404");
			return PreviewOutcome.Gone;
		}
		catch (Exception ex) when (ex is not OperationCanceledException || !cancel.IsCancellationRequested)
		{
			// no-fallback: the book page says the preview did not load and offers Try again; the reason goes to the Debug log
			Mark($"download failed: {ex.GetType().Name}");
			Debug.WriteLine($"Dino Reader could not get the free preview: {ex}");
			return PreviewOutcome.Failed;
		}
		finally
		{
			TryDelete(part);
		}
	}

	private async Task ImportAsync(StoreItem item, string part)
	{
		PreviewCacheRecord? old = ReadRecord();
		DeleteRecord();
		foreach (Story kept in await _library.ListAsync())
		{
			await _library.DeleteAsync(kept.Id); // one preview is kept: the new one replaces it
		}

		await _packs.DeleteBookAsync(old?.BookId ?? item.Id);
		await _packs.DeleteBookAsync(item.Id);
		await using FileStream package = File.OpenRead(part);
		Story story = await StoryPackageReader.ImportAsync(package, _library); // the shelf's install mark is never written: the preview is not on the shelf and leaves no catalogue mark
		if (!string.Equals(story.SourceId, item.Id, StringComparison.OrdinalIgnoreCase))
		{
			await _library.DeleteAsync(story.Id);
			throw new StoryPackageException("The preview package carries another book's id.");
		}

		WriteRecord(new PreviewCacheRecord(item.Id, item.Version, story.Pages.Count, new Dictionary<string, int>()));
	}

	// null when the open goes on (the sound arrived or did not: a preview with no sound still opens, silent beats); Cancelled when the grown-up cancelled; Failed when the record of the sound could not be written (the book page says so).
	private async Task<PreviewOutcome?> FetchSoundAsync(StoreItem item, string language, AudioPackInfo pack, CancellationToken cancel)
	{
		PackInstall result = await _packs.InstallAsync(item.Id, language, pack, null, cancel);
		Mark($"sound {language} v{pack.Version}: {result}");
		if (result == PackInstall.Cancelled)
		{
			return PreviewOutcome.Cancelled;
		}

		if (result is PackInstall.Installed or PackInstall.AlreadyInstalled && ReadRecord() is { } record)
		{
			try
			{
				WriteRecord(record with { Packs = new Dictionary<string, int>(record.Packs) { [language] = pack.Version } });
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
			{
				// no-fallback: the book page says the preview did not load and offers Try again; the reason goes to the Debug log
				Mark($"record write failed: {ex.GetType().Name}");
				Debug.WriteLine($"Dino Reader could not write the preview record: {ex}");
				return PreviewOutcome.Failed;
			}
		}

		return null; // Failed and NotFound: the preview opens without its sound
	}

	// Part files of a download a kill left behind (the finally in FetchStoryAsync removes them on every other end). Held under the gate, so none belongs to a running download.
	private void SweepLeftParts()
	{
		string parts = Path.Combine(_root, PartsFolder);
		try
		{
			foreach (string file in Directory.Exists(parts) ? Directory.GetFiles(parts, "*" + PartExtension) : [])
			{
				TryDelete(file);
			}
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: housekeeping sweep of a cache folder; the next open tries again
			Debug.WriteLine($"Dino Reader could not sweep the preview part files: {ex.Message}");
		}
	}

	private PreviewCacheRecord? ReadRecord()
	{
		string path = Path.Combine(_root, RecordFile);
		try
		{
			return File.Exists(path) ? PreviewCacheRecord.FromJson(File.ReadAllText(path)) : null;
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: an unreadable record reads as no preview kept; the next open fetches it
			Debug.WriteLine($"Dino Reader could not read the preview record: {ex.Message}");
			return null;
		}
	}

	private void WriteRecord(PreviewCacheRecord record)
	{
		Directory.CreateDirectory(_root);
		File.WriteAllText(Path.Combine(_root, RecordFile), record.ToJson());
	}

	private void DeleteRecord() => TryDelete(Path.Combine(_root, RecordFile));

	private static void TryDelete(string path)
	{
		try
		{
			File.Delete(path);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: housekeeping delete of a cache file; nothing depends on it
			Debug.WriteLine($"Dino Reader could not remove a preview cache file: {ex.Message}");
		}
	}

	/// <summary>The Debug-only log line of each branch (cache hit, download, replaced, sound failed, cancelled), so a device check proves which path ran.</summary>
	[Conditional("DEBUG")]
	internal static void Mark(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Preview] {line}");
#endif
	}
}
