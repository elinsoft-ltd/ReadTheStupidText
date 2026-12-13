using DinoReader.Resources.Strings;
#if DEBUG
using Sirous.Reading.Mobile.Shared.Testing;
#endif

namespace DinoReader;

/// <summary>
/// Slice 470 item 4: the Store's "Just arrived" group. After the new-books takeover's hand-off the Store shows those books first (newest first, the tapped cover first) under a NEW tag, each card edged in
/// warm gold, with "All books" over the rest; the same rows, so a Get, a price and a progress ring work as everywhere. The group is gone when the corner locks, and a Store opened any other way never shows one.
/// </summary>
public partial class StorePage
{
	private const double HeaderStackSpacing = 0;

	private IReadOnlyList<string> _justArrivedIds = [];
	private List<StoreRow>? _shownJustArrived; // the group last given to the header's list (null: none yet)
	private string? _shownJustArrivedLanguage; // the app language the header's list was last built in
	private bool _lockWatched;

	// The one header of the book list: the group, the subscription card, "All books".
	private VerticalStackLayout BuildHeader()
	{
		StoreRoot.Children.Remove(SubscriptionCard);
		StoreRoot.Children.Remove(JustArrivedGroup);
		StoreRoot.Children.Remove(AllBooksHeader);
		return new VerticalStackLayout { Spacing = HeaderStackSpacing, Children = { JustArrivedGroup, SubscriptionCard, AllBooksHeader } };
	}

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
			NewBooksFlow.Log($"store group ids={_justArrivedIds.Count}");
		}
	}

	private void ClearJustArrived()
	{
		if (_justArrivedIds.Count == 0)
		{
			return;
		}

		_justArrivedIds = [];
		RenderFilter();
		NewBooksFlow.Log("store group cleared");
	}

	private bool InJustArrived(StoreRow row) => _justArrivedIds.Contains(row.Item.Id);

	// The rows of the group in the takeover's order; ids the listing does not hold (a book gone since) are left out.
	private List<StoreRow> JustArrivedRows() =>
		_justArrivedIds.Select(id => _allRows.FirstOrDefault(r => r.Item.Id == id)).OfType<StoreRow>().ToList();

	// Draws the group and the "All books" head from _justArrivedIds; runs at the end of every filter pass.
	private void ApplyJustArrived()
	{
		List<StoreRow> group = JustArrivedRows();
		foreach (StoreRow row in _allRows)
		{
			row.IsJustArrived = group.Contains(row);
		}

		bool show = group.Count > 0;
		JustArrivedTag.Text = AppResources.NewBooks_Tag;
		JustArrivedTitle.Text = AppResources.Store_JustArrived;
		AllBooksHeader.Text = AppResources.Store_AllBooks;
		string language = LanguageChoice.Current(); // a row's Title and Credits read the language without a change notice, so a new language needs new item views
		if (_shownJustArrivedLanguage != language || !(_shownJustArrived ?? []).SequenceEqual(group))
		{
			_shownJustArrived = group;
			_shownJustArrivedLanguage = language;
			BindableLayout.SetItemsSource(JustArrivedList, show ? group : null); // Slice 606 part 2: a new list rebuilds every item view in the header (and so the list's header), so only when the group's rows changed
		}

		JustArrivedGroup.IsVisible = show;
		AllBooksHeader.IsVisible = show && _rows.Count > 0;
#if DEBUG
		if (show)
		{
			TestHookLog.Write($"[NewBooks] store group shown rows={group.Count} first={group[0].Item.Id} rest={_rows.Count}");
		}
#endif
	}
}
