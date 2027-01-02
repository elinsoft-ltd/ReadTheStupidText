using System.Diagnostics;
using DinoReader.Core;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

// Slice 806 part D: what the app's reader schema means for the store. Every address carries it (Resolve, StoreSchema.On); a book whose sound only a newer app can read is never fetched, by any path; and a list an older app
// saved is read again before anything is downloaded from it. The rules are Core's (StoreItem, StoreSchema, BookListPlan).
public sealed partial class StoreClient
{
	private volatile bool _listOfThisReader; // once known it never changes back: only an update of the app, so a new start, makes the saved list another reader's

	/// <summary>
	/// Slice 806 D2: whether only a newer app can read <paramref name="shown"/> in the language it would open in. Answered from memory; a page's own row can lack the sound's facts, so the list's entry answers when there is one.
	/// </summary>
	public bool NeedsNewerApp(StoreItem shown)
	{
		StoreItem? entry = _books.Find(shown.Id);
		if ((entry ?? shown).EverySoundReadable && (entry is null || !string.IsNullOrWhiteSpace(entry.DownloadUrl)))
		{
			return false; // nearly every book: no language is looked up, so a whole shop of rows costs nothing
		}

		string pick = StoryLanguages.Pick();
		string main = StoryLanguages.Current().Main;
		return entry?.EntryNeedsNewerApp(pick, main) ?? shown.SoundNeedsNewerApp(pick, main);
	}

	/// <summary>Slice 806 D5: the language <paramref name="shown"/> would open in, for the two counts.</summary>
	public string OpeningLanguageOf(StoreItem shown) => EntryToFetch(shown).OpeningLanguage(StoryLanguages.Pick(), StoryLanguages.Current().Main);

	/// <summary>Slice 806 D1: false while the saved list may be an older app's, so <see cref="ReadOwnListAsync"/> is worth a wait first.</summary>
	public bool ListIsOwn => _listOfThisReader || _liveListingRead;

	/// <summary>Slice 806 D1: makes sure the list was read by this app's reader: one an older app saved is read from the server again. Done when it is, Failed when the server could not be asked (counted here), Cancelled when the caller stopped.</summary>
	public async Task<DownloadOutcome> ReadOwnListAsync(CancellationToken cancel, string? bookId = null)
	{
		long asked = Stopwatch.GetTimestamp();
		try
		{
			await ReadAgainIfOlderAsync(cancel);
			return DownloadOutcome.Done;
		}
		catch (OperationCanceledException) when (cancel.IsCancellationRequested)
		{
			// no-fallback: the grown-up cancelled while the list was read
			return DownloadOutcome.Cancelled;
		}
		catch (Exception ex) when (IsNetworkFailure(ex))
		{
			// no-fallback: ReportFallback counts it, as a book file that could not be had
			if (bookId is not null)
			{
				RecordDownloadError(bookId, ex);
			}

			ReportFallback(ex, StoreCallSite.BookFile, asked);
			return DownloadOutcome.Failed;
		}
	}

	// True when the saved list was an older app's and was read again now: whatever was planned from it is out of date.
	private async Task<bool> ReadAgainIfOlderAsync(CancellationToken cancel)
	{
		if (ListIsOwn)
		{
			return false;
		}

#if DINO_TEST_BOOKS
		if (Testing.TestStore.IsListing)
		{
			return false; // a fixture list is never another reader's, and is never read from the server
		}
#endif
		bool older = BookListPlan.IsOfAnotherReader(await Task.Run(SavedStateOrNone, cancel), ReaderSchema.Version);
		if (older)
		{
			LogSchema("the saved list is an older app's: read again before the download");
			await Sync.ReadAsync(cancel);
		}

		_listOfThisReader = true;
		return older;
	}

	private BookListState? SavedStateOrNone()
	{
		try
		{
			return _store.Database.ReadState();
		}
		catch (Exception ex)
		{
			// no-fallback: BookList reports a database that cannot be read (its DatabaseFailed hook); with no rows to read there is no older list to download from
			LogSchema($"the list's state could not be read: {ex.Message}");
			return null;
		}
	}

	// The last guard of every whole-book download (the page's Get, the automatic one, the one after buying, the first books): null when the book may be fetched, else how the run ends with nothing asked for.
	private async Task<DownloadOutcome?> KeepFromFetchingAsync(StoreItem item, CancellationToken cancel)
	{
		DownloadOutcome read = await ReadOwnListAsync(cancel, item.Id);
		if (read != DownloadOutcome.Done)
		{
			return read;
		}

		if (!NeedsNewerApp(item))
		{
			return null;
		}

		LogSchema($"book={item.Id} needs a newer app: nothing fetched");
		return DownloadOutcome.Cancelled;
	}

	// The list's entry stands in for the caller's item, which may have been planned from an older app's list. A test build's own address (full-shelf's package file for a paid book) is no list's, so that item stays as given.
	private StoreItem ItemToDownload(StoreItem item)
	{
#if DINO_TEST_BOOKS
		if (Testing.TestStore.Serves(item.DownloadUrl))
		{
			return item;
		}
#endif
		return EntryToFetch(item);
	}

	private static void LogSchema(string what)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StoreSchema] {what}");
#endif
	}
}
