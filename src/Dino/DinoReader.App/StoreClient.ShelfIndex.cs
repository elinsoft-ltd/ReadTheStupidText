using System.Diagnostics;
using DinoReader.Core;
using Sirous.Reading.Application.Usage;
using BackgroundWork = Sirous.Reading.Application.BackgroundWork;

namespace DinoReader;

// Slice 805: the child's shelf no longer reads the store's list, so the shelf index of Slice 775 C1e (e) is gone; the file an update finds on a phone is deleted at the first start. What stays is the start of the full list:
// it loads after the first page's first layout (Slice 775 C1d), and readers at the start (the sweep, the price read) wait for that moment.
public sealed partial class StoreClient
{
	private const string LegacyShelfIndexFile = "store-shelf.json"; // written by 1.152.x beside the saved list; nothing reads it now
	private int _listStarted; // 1 once the start's list decision runs
	private volatile bool _listMomentPassed; // the moment readers of the full list wait for has come

	/// <summary>Readers of the full list at the start (the sweep, the price read) wait for this: the first layout, at most <see cref="FirstLayoutGate.DefaultWait"/>. Once it has passed this returns at once.</summary>
	public async Task WaitForListMomentAsync()
	{
		if (_listMomentPassed)
		{
			return;
		}

		await _firstLayout.WaitAsync(FirstLayoutGate.DefaultWait);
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

	// The full list for every reader: the one copy in memory.
	private async Task<IReadOnlyDictionary<string, StoreItem>> FullListAsync() => await _savedList.GetAsync();

	// The start's decision, once, in the background: the saved list loads now, and the old shelf index file is deleted.
	private void StartListAfterFirstLayout()
	{
		if (Interlocked.Exchange(ref _listStarted, 1) == 1)
		{
			return;
		}

		BackgroundWork.Run(FallbackArea.Store, StartListAsync, FallbackReason.StoreFailed);
	}

	private async Task StartListAsync()
	{
		await Task.Yield(); // never on the caller's thread (the main thread, at the first layout)
		_listMomentPassed = true;
		_savedList.Start();
		await Task.Run(DeleteLegacyShelfIndex);
	}

	// An update over 1.152.x leaves the shelf index beside the saved list: it is removed once; a file that cannot be removed stays and is tried at the next start.
	private static void DeleteLegacyShelfIndex()
	{
		string path = Path.Combine(FileSystem.AppDataDirectory, LegacyShelfIndexFile);
		try
		{
			File.Delete(path); // no error when the file is not there
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: only a few kilobytes stay on the phone; nothing reads the file and the next start tries again
			Debug.WriteLine($"Dino Reader could not delete the old shelf index: {ex.Message}");
		}
	}
}
