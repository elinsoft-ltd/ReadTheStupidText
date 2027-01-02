using DinoReader.BookStorage;
using DinoReader.Core;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

// Slice 789 C2: the shop draws its rows from the book database and, when the list changes, draws again only the books that changed: a row whose book says the same is left alone, and a list that says the same draws nothing.
// The change may come from this page's own ask or from any other one (the update check, the shelf's sound): StoreClient.ListChanged tells of all of them. Everything here runs on the main thread.
public partial class StorePage
{
	private IReadOnlyList<StoreItem> _searchTexts = []; // what the search, the author picker and the author pages look in (StoreClient.ShopAsync), read with the rows
	private bool _listChangeOwed; // the list changed after the rows were read
	private readonly SemaphoreSlim _listDraws = new(1, 1); // one redraw at a time, so each one compares with rows that no other is changing

	// Told on a background thread. A hidden shop, or one that is loading, keeps the change for its next appearance or the end of its load.
	private void OnListChanged(ListChange change) => MainThread.BeginInvokeOnMainThread(() =>
	{
		_listChangeOwed = true;
		if (_onScreen && _loaded && !_loading)
		{
			DrawOwedListChange();
		}
	});

	private void DrawOwedListChange() => _ = BackgroundWork.Run(FallbackArea.Store, DrawOwedListChangeAsync, FallbackReason.StoreFailed);

	private async Task DrawOwedListChangeAsync()
	{
		if (!_listChangeOwed || _listFailed || _allRows.Count == 0)
		{
			return; // nothing to compare with: the error page and an empty shop ask again by themselves
		}

		if (await RedrawListAsync([.. _allRows.Select(row => row.Item)], _lifetime.Token, () => !_loading))
		{
			LogList($"list changed: redrawn books={_allRows.Count}");
			_ = StartSilentPriceRefresh(); // a book that came may have a price nobody asked for yet
		}
	}

	// Books that were added, removed or moved wait until All books is closed. False when the page was left or another load took over.
	private async Task<bool> RedrawListAsync(IReadOnlyList<StoreItem> answered, CancellationToken visit, Func<bool> wanted)
	{
		await _listDraws.WaitAsync(visit);
		bool drawn = false;
		try
		{
			_listChangeOwed = false; // the read below holds every change told so far
			ShopList shop = await _client.ShopAsync(answered);
			IReadOnlyList<StoreItem> ordered = InShopOrder(shop.Items);
			if (!ordered.Select(i => i.Id).SequenceEqual(_allRows.Select(r => r.Item.Id)))
			{
				await AllBooksClosedAsync(visit);
			}

			HashSet<string> onShelf = await _client.InstalledIdsAsync();
			StoreItem[] shown = [.. _allRows.Select(r => r.Listed)];
			IReadOnlyList<StoreItem> texts = _searchTexts;
			IReadOnlyList<StoreItem> newTexts = TextsInShopOrder(shop);
			(ListChange rows, ListChange words) = await Task.Run(() => (BookItemMap.DiffItems(shown, ordered), BookItemMap.DiffItems(texts, newTexts)));
			if (visit.IsCancellationRequested || !wanted())
			{
				return false;
			}

			_searchTexts = newTexts;
			DrawChangedRows(ordered, rows, onShelf, visit);
			DrawChangedWords(rows, words);
			drawn = true;
			return true;
		}
		finally
		{
			_listChangeOwed |= !drawn; // a page that was left during the read still owes it at its next appearance
			_listDraws.Release();
		}
	}

	// The rows of the same books are kept (only a changed one takes its new entry), so the open book page and the scroll stay. A cover that could not be fetched before is asked for again.
	private void DrawChangedRows(IReadOnlyList<StoreItem> ordered, ListChange change, HashSet<string> onShelf, CancellationToken visit)
	{
		var newCover = new HashSet<StoreRow>();
		if (!change.IsEmpty)
		{
			Dictionary<string, StoreRow> shown = _allRows.ToDictionary(r => r.Item.Id);
			HashSet<string> changed = [.. change.ChangedIds];
			DrawRows([.. ordered.Select(item => LiveRow(item, shown, changed, onShelf, newCover))]);
		}

		MarkReaders(); // Slice 806 D3: the shop's own columns hold nothing about the sound, so a change of it alone leaves every row "unchanged" and is asked for here
		StartCovers([.. _allRows.Where(row => row.Cover is null || newCover.Contains(row))], visit);
	}

	// The pages over the home that show the changed words: the search, the author picker, an author's page, the open book.
	private void DrawChangedWords(ListChange rows, ListChange words)
	{
		if (!words.IsEmpty)
		{
			RedrawSearchPages();
		}

		if (_authorOpen && (!rows.IsEmpty || !words.IsEmpty))
		{
			_authors.RememberPlace(_authorFirstIndex); // Slice 831 item 2: the open author page shows the new list, at the cover it was at
			RenderAuthor(keepPlace: true);
		}

		if (_bookOpen && _bookRow is { } open)
		{
			if (!rows.IsEmpty || !words.IsEmpty)
			{
				FillBookHeader(open);
				RefreshBookPage();
			}

			LoadBookDetails(open); // its description or sound may be what changed; the same ones draw nothing
		}
	}

	private void RedrawSearchPages()
	{
		if (_searchOpen)
		{
			RenderSearch();
		}

		if (_authorPickOpen)
		{
			RenderAuthorPick();
		}

	}

	private StoreRow LiveRow(StoreItem item, Dictionary<string, StoreRow> shown, HashSet<string> changed, HashSet<string> onShelf, HashSet<StoreRow> newCover)
	{
		if (!shown.TryGetValue(item.Id, out StoreRow? row))
		{
			return NewRow(item, onShelf);
		}

		if (!changed.Contains(item.Id))
		{
			return row;
		}

		if (row.Update(item))
		{
			newCover.Add(row);
		}

		row.Apply(PlanHere(row.Item, onShelf.Contains(item.Id)), IsIncludedHere(row.Item)); // a running or failed download is left as it is
		return row;
	}

	// The open book's description, pages and languages, read from the database for this one book; drawn when they differ from what the page shows.
	private void LoadBookDetails(StoreRow row) => _ = BackgroundWork.Run(FallbackArea.Store, () => LoadBookDetailsAsync(row), FallbackReason.StoreFailed);

	private async Task LoadBookDetailsAsync(StoreRow row)
	{
		if (await _client.DetailsAsync(row.Item.Id) is not { } details || !row.HoldDetails(details))
		{
			return;
		}

		if (_bookOpen && ReferenceEquals(_bookRow, row))
		{
			FillBookHeader(row);
			RefreshBookPage();
		}
	}
}
