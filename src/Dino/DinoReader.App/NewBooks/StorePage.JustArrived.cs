using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;
#if DEBUG
using Sirous.Reading.Mobile.Shared.Testing;
#endif

namespace DinoReader;

/// <summary>
/// Slice 470 item 4, Slice 648 D4: the books a new-books takeover or notification opened the store for. After the hand-off they lead the home's "Just arrived" row (StoreHome.Plan puts them first, then the other New books),
/// each card edged in warm gold, the same rows as everywhere so a price and a progress ring work as elsewhere. The edge is gone when the corner locks, and a Store opened any other way never shows one.
/// </summary>
public partial class StorePage
{
	private IReadOnlyList<string> _justArrivedIds = [];
	private bool _lockWatched;

	// Called first thing in Appearing: takes what the takeover left, once, and watches the lock so the group goes with it.
	private void AcceptNewBooksHandOff()
	{
		if (!_lockWatched)
		{
			_lockWatched = true;
			_mode.PropertyChanged += (_, _) =>
			{
				if (!_mode.IsGrownUp)
				{
					MainThread.BeginInvokeOnMainThread(ClearJustArrived);
				}
			};
		}

		if (NewBooksHandOff.Take() is { } books)
		{
			_justArrivedIds = books.Select(b => b.Id).ToList();
			CloseAllBooks(); // the books are on the home, at the top
			_ = BackgroundWork.Run(FallbackArea.Store, () => HomeScroll.ScrollToAsync(0, 0, false), FallbackReason.StoreFailed);
			NewBooksFlow.Log($"store group ids={_justArrivedIds.Count}");
		}
	}

	private void ClearJustArrived()
	{
		StoreOrigin.Hold.Clear(); // Slice 724 part A: the origin never outlives the group, also when the group is already empty
		if (_justArrivedIds.Count == 0)
		{
			return;
		}

		_justArrivedIds = [];
		RenderStore();
		NewBooksFlow.Log("store group cleared");
	}

	// The rows of the group in the takeover's order; ids the listing does not hold (a book gone since) are left out.
	private List<StoreRow> JustArrivedRows() =>
		_justArrivedIds.Select(id => _allRows.FirstOrDefault(r => r.Item.Id == id)).OfType<StoreRow>().ToList();

	// Gives the group's cards their gold edge; runs at the start of every render, before the home draws its rows.
	private void ApplyJustArrived()
	{
		List<StoreRow> group = JustArrivedRows();
		foreach (StoreRow row in _allRows)
		{
			row.IsJustArrived = group.Contains(row);
		}
#if DEBUG
		if (group.Count > 0)
		{
			TestHookLog.Write($"[NewBooks] store group shown rows={group.Count} first={group[0].Item.Id} rest={_allRows.Count - group.Count}");
		}
#endif
	}
}
