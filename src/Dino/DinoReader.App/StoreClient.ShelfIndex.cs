using System.Diagnostics;
using System.Text.Json;
using DinoReader.Core;
using Sirous.Reading.Application.Usage;
using BackgroundWork = Sirous.Reading.Application.BackgroundWork;

namespace DinoReader;

// Slice 775 C1e (e): the shelf index. A small file beside the saved store list (ShelfListIndex, Core) holds what the child's shelf needs to choose, order and draw each book, so the shelf is drawn without parsing the
// whole list (2.8 MB for 200 books). With a valid index the full list loads once the shelf is whole (or after FirstLayoutGate.DefaultWait, or at the first real demand); without one it loads at the first layout, as before.
public sealed partial class StoreClient
{
	private readonly FirstLayoutGate _shelfWhole = new(); // opened by the gallery when the shelf is drawn whole (the rest added, or nothing was cut)
	private readonly object _indexGate = new();
	private Task<ShelfIndexRead>? _indexRead; // one read of the index file per launch
	private int _listStarted; // 1 once the start's list decision runs
	private int _indexMended; // 1 once a full list read checked the index
	private volatile bool _listMomentPassed; // the moment readers of the full list wait for has come

	private static string ShelfIndexPath => Path.Combine(FileSystem.AppDataDirectory, ShelfListIndex.FileName);

	/// <summary>Slice 775 C1e (e): the child's shelf is whole (or needs no more books); the full list may load now. Safe to call again.</summary>
	public void ShelfWhole() => _shelfWhole.Open();

	/// <summary>
	/// Slice 775 C1e (e): the books the child's shelf is built from: the full list when it is already in memory (a save of this launch included), else the shelf index when it is valid (its entries carry no download address,
	/// <see cref="ShelfListIndex.IsEntry"/>), else the full list. Empty when the listing is hidden (Debug) or there is none.
	/// </summary>
	public async Task<IReadOnlyList<StoreItem>> ShelfListAsync()
	{
		if (!ListIsHiddenOrTest() && !_savedList.IsLoaded && (await ShelfIndexAsync()).Items is { } entries)
		{
			return entries;
		}

		StoreListing? saved = await SavedListAsync();
		return saved?.Items ?? [];
	}

	/// <summary>Slice 775 C1e (e): a book's full entry from the full list (for a tap, which never acts on an index entry); null when the list no longer names the book.</summary>
	public async Task<StoreItem?> FullEntryAsync(string bookId) => (await FullListAsync()).GetValueOrDefault(bookId);

	/// <summary>Readers of the full list at the start (the sweep, the price read) wait for this: the first layout and, with a valid index, the shelf being whole, each at most <see cref="FirstLayoutGate.DefaultWait"/>.</summary>
	public async Task WaitForListMomentAsync()
	{
		if (_listMomentPassed)
		{
			return;
		}

		await _firstLayout.WaitAsync(FirstLayoutGate.DefaultWait);
		if ((await ShelfIndexAsync()).Items is not null)
		{
			await _shelfWhole.WaitAsync(FirstLayoutGate.DefaultWait);
		}

		_listMomentPassed = true;
	}

	private static bool ListIsHiddenOrTest()
	{
#if DEBUG
		if (HideListing)
		{
			return true;
		}
#endif
#if DINO_TEST_BOOKS
		if (Testing.TestStore.IsListing)
		{
			return true;
		}
#endif
		return false;
	}

	// The full list for every reader that needs more than the shelf: the one copy in memory, and the first time it is read the index is checked and written when it is missing or does not match.
	private async Task<IReadOnlyDictionary<string, StoreItem>> FullListAsync()
	{
		IReadOnlyDictionary<string, StoreItem> saved = await _savedList.GetAsync();
		if (saved.Count > 0 && Interlocked.Exchange(ref _indexMended, 1) == 0)
		{
			_ = BackgroundWork.Run(FallbackArea.Store, () => Task.Run(() => MendShelfIndex(saved)), FallbackReason.StoreFailed);
		}

		return saved;
	}

	// The start's decision, once, in the background: read the index; no valid index loads the full list now; a valid one lets the shelf draw first.
	private void StartListAfterIndex()
	{
		if (Interlocked.Exchange(ref _listStarted, 1) == 1)
		{
			return;
		}

		BackgroundWork.Run(FallbackArea.Store, StartListWhenShelfAllowsAsync, FallbackReason.StoreFailed);
	}

	private async Task StartListWhenShelfAllowsAsync()
	{
		await Task.Yield(); // never on the caller's thread (the main thread, at the first layout)
		if ((await ShelfIndexAsync()).Items is not null)
		{
			await _shelfWhole.WaitAsync(FirstLayoutGate.DefaultWait);
		}

		_listMomentPassed = true;
		_savedList.Start();
	}

	private Task<ShelfIndexRead> ShelfIndexAsync()
	{
		lock (_indexGate)
		{
			return _indexRead ??= Task.Run(ReadShelfIndexMarked);
		}
	}

	private static ShelfIndexRead ReadShelfIndexMarked()
	{
#if DEBUG
		Testing.StartupMarks.Mark("ShelfIndex.LoadBegin");
		ShelfIndexRead read = ReadShelfIndex();
		Testing.StartupMarks.Mark("ShelfIndex.LoadEnd");
		Testing.StartupMarks.Mark(read.Items is null ? $"ShelfIndex.NotUsed reason={read.Outcome}" : $"ShelfIndex.Used books={read.Items.Count}");
		return read;
#else
		return ReadShelfIndex();
#endif
	}

	private static ShelfIndexRead ReadShelfIndex()
	{
		try
		{
			if (!File.Exists(ShelfIndexPath) || !File.Exists(SavedListingPath))
			{
				return new ShelfIndexRead(null, ShelfIndexOutcome.Missing);
			}

			if (new FileInfo(ShelfIndexPath).Length > ShelfListIndex.MaxIndexBytes)
			{
				return new ShelfIndexRead(null, ShelfIndexOutcome.TooBig);
			}

			return ShelfListIndex.Read(File.ReadAllText(ShelfIndexPath), StampOf(new FileInfo(SavedListingPath)));
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
		{
			// no-fallback: an index that cannot be read is no index; the shelf uses the full list and a new index is written after it
			Debug.WriteLine($"Dino Reader could not read the shelf index: {ex.Message}");
			return new ShelfIndexRead(null, ShelfIndexOutcome.Missing);
		}
	}

	private static ShelfListStamp StampOf(FileInfo list) => new(list.Length, list.LastWriteTimeUtc.Ticks);

	// Called inside SavedListMemory.Save, right after the list file was moved into place: the stamp is read back from the disk, never from the clock. Temp file, then a move, as the list; any failure leaves a stamp that does not match.
	private static void WriteShelfIndex(IEnumerable<StoreItem> items)
	{
		string temp = $"{ShelfIndexPath}.{Guid.NewGuid():N}{PartExtension}";
		try
		{
			File.WriteAllText(temp, ShelfListIndex.Write(items, StampOf(new FileInfo(SavedListingPath))));
			File.Move(temp, ShelfIndexPath, overwrite: true);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: only a faster start is lost; the old index no longer matches the list, so the shelf reads the full list until the next write
			Debug.WriteLine($"Dino Reader could not write the shelf index: {ex.Message}");
			DeleteSavedListing(temp);
		}
	}

	// A full list was read from the file: when the index does not match it (missing, damaged, old, stale), write a fresh one, but only while that list is still the one in memory (a save meanwhile wrote both files itself).
	private void MendShelfIndex(IReadOnlyDictionary<string, StoreItem> saved)
	{
		if (ReadShelfIndex().Items is not null)
		{
			return;
		}

		_savedList.RunIfCurrent(saved, () =>
		{
			if (File.Exists(SavedListingPath))
			{
				WriteShelfIndex(saved.Values);
			}
		});
	}
}
