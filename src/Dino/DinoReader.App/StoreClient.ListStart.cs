using DinoReader.Core;
using Sirous.Reading.Application.Usage;
using BackgroundWork = Sirous.Reading.Application.BackgroundWork;

namespace DinoReader;

// Slice 789 C4: the start of the book list. It loads after the first page's first layout (Slice 775 C1d), and readers at the start (the sweep, the price read) wait for that moment.
// The load opens the database, moves the old list file into it once and deletes the old files (BookList); the shelf index of Slice 775 C1e is long gone.
public sealed partial class StoreClient
{
	private const string LegacyShelfIndexFile = "store-shelf.json"; // written by 1.152.x beside the saved list; deleted by the one-time move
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

	// Every listed book, with the few columns held in memory (ListedItem): read off the caller's thread, once, from the database (after the one-time move of the old file when there is one).
	private async Task<IReadOnlyList<StoreItem>> FullListAsync() => await _books.GetAsync();

	// The start's decision, once, in the background: the list loads now.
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
#if DEBUG
		Testing.StartupMarks.Mark("SavedList.LoadBegin");
#endif
		_books.Start();
	}
}
