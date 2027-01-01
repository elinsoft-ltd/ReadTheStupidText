using DinoReader.Core;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

// Slice 776 part C (board Main): the three rows on top of the store home, Free books, On offer and Paperbacks, each with "See all" (All books with that row's filter on). Which rows show and their books are Core's StoreHome.Plan;
// this file draws them and, when a late price read brings an offer (or ends one), draws or takes away that one row only: the other rows are not built again, each row keeps its sideways scroll position, and a row that appears above
// what the person is looking at moves the scroll by its own height so nothing on screen moves (StoreHome.ScrollAfterChange).
public partial class StorePage
{
	private sealed record TopRowView(IReadOnlyList<string> Ids, VerticalStackLayout Section, Layout Host, List<StoreCardView> Cards);

	private readonly Dictionary<StoreTopRow, TopRowView> _topRows = [];

	// Which books the filters and the rows call On offer and Paperback available: one rule for the home, All books and the sheet (StoreRow.IsOnOffer is the card's own; the paperback is the book page's).
	private StoreFilterContext FilterContext() => new(StoryLanguages.ShopContentLanguage(), _allRows.Where(row => row.IsOnOffer).Select(row => row.Item.Id).ToHashSet());

	private StoreHomePlan<StoreRow> HomePlan()
	{
		StoreFilterContext context = FilterContext();
		return StoreHome.Plan(_allRows, row => row.Item, _justArrivedIds, row => context.IsOnOffer(row.Item), row => StoreFilter.HasPaperback(row.Item, context.Language));
	}

	// While the tour arranges the rows on an open foldable it moves them out of HomeRows, so then the home is built again when these two rows change; otherwise they change on their own.
	private string TourRowsKey(StoreHomePlan<StoreRow> plan) =>
		_tourPages is null && _tourGrid is null ? string.Empty : string.Join(';', plan.OnOffer.Concat(plan.Paperbacks).Select(row => row.Item.Id));

	// A price read came (ApplyPurchaseChrome): once the home has been drawn, RenderHome finds the rows that changed. Nothing is drawn before the home was, and the filter sheet follows through RenderAllBooks.
	private void RenderHomeAfterPriceRead()
	{
		if (_homeKey.Length > 0)
		{
			RenderHome();
		}
	}

	private TopRowView DrawTopRow(StoreTopRow row, StoreHomePlan<StoreRow> plan, DuoPane? pane)
	{
		int firstCard = _homeCards.Count;
		IReadOnlyList<StoreRow> books = plan.BooksOf(row);
		string line = pane is null ? StoreHomeText.TopRowLine(row) : string.Empty; // the Duo boards draw no line under the heading
		VerticalStackLayout section = NewHomeRow(StoreHomeText.TopRowTitle(row), line, StoreHomeText.TopSeeAllId(row), StoreHomeText.TopRowId(row), books, () => OpenTopRow(row), pane);
		if (row == StoreTopRow.Free)
		{
			_tourFreeRow = section; // Slice 701 part D: the tour's T1 rings this row
			// The row's box ends at the "Free" badges, so its ring would cross them: room under them inside the box, taken back by the margin so nothing below moves.
			section.Padding = new Thickness(0, 0, 0, TourGeometry.FreeRowRoomBelow);
			section.Margin = new Thickness(0, 0, 0, -TourGeometry.FreeRowRoomBelow);
		}

		Layout host = pane switch { null => HomeRows, DuoPane.Left => HomeRowsLeft, _ => HomeRowsRight };
		var view = new TopRowView([.. books.Select(book => book.Item.Id)], section, host, [.. _homeCards.Skip(firstCard)]);
		_topRows[row] = view;
		return view;
	}

	// "See all" of a top row: counted (which row, never a book), then All books with that row's filter on.
	private void OpenTopRow(StoreTopRow row)
	{
		_usage.RecordGeneral(UsageEventName.StoreRowOpened, UsageEvent.NoLanguage, StoreHome.RowOpenedDetail(row));
		OpenAllBooks(StoreHome.FilterOf(row));
	}

	private int PaneIndexOf(StoreTopRow row) => _sizes.IsTwoPane ? (int)DuoShopRules.HomePaneOf(DuoRowOf(row)) : 0;

	private DuoPane? PaneOf(StoreTopRow row) => _sizes.IsTwoPane ? DuoShopRules.HomePaneOf(DuoRowOf(row)) : null;

	// The home is drawn and a price read, a new list or a shelf change came: On offer and Paperbacks are added, taken away or drawn again one at a time. Free books change only with the whole home (its key holds them).
	private void UpdateTopRows(StoreHomePlan<StoreRow> plan)
	{
		foreach (StoreTopRow row in new[] { StoreTopRow.OnOffer, StoreTopRow.Paperbacks })
		{
			_topRows.TryGetValue(row, out TopRowView? shown);
			IReadOnlyList<string> now = [.. plan.BooksOf(row).Select(book => book.Item.Id)];
			switch (StoreHome.ChangeOf(shown?.Ids, now))
			{
				case StoreHome.RowChange.Add:
					AddTopRow(row, plan);
					break;
				case StoreHome.RowChange.Remove:
					RemoveTopRow(row, shown!);
					break;
				case StoreHome.RowChange.Replace:
					ReplaceTopRow(row, plan, shown!);
					break;
			}
		}
	}

	private void AddTopRow(StoreTopRow row, StoreHomePlan<StoreRow> plan)
	{
		TopRowView view = DrawTopRow(row, plan, PaneOf(row));
		int slot = Math.Min(StoreHome.SlotOf(row, plan.TopRows, PaneIndexOf), view.Host.Children.Count);
		double top = TopAt(view.Host, slot);
		double height = HeightOf(view);
		view.Host.Children.Insert(slot, view.Section);
		DinoFonts.ApplyBoldTree(view.Section);
		KeepScroll(top, height);
		ScheduleDuoLog();
	}

	private void RemoveTopRow(StoreTopRow row, TopRowView view)
	{
		double top = OffsetInScroll(view.Section);
		double height = view.Section.Height > 0 ? view.Section.Height + SpacingOf(view.Host) : 0;
		view.Host.Children.Remove(view.Section);
		ReleaseCards(view);
		_topRows.Remove(row);
		KeepScroll(top, -height);
		ScheduleDuoLog();
	}

	// The same row with other books: only this row is built again, at the same place, and its sideways scroll keeps its position.
	private void ReplaceTopRow(StoreTopRow row, StoreHomePlan<StoreRow> plan, TopRowView old)
	{
		int slot = old.Host.Children.IndexOf(old.Section);
		double sideways = old.Section.Children.OfType<ScrollView>().FirstOrDefault()?.ScrollX ?? 0;
		ReleaseCards(old);
		TopRowView view = DrawTopRow(row, plan, PaneOf(row));
		old.Host.Children.Remove(old.Section);
		view.Host.Children.Insert(Math.Clamp(slot, 0, view.Host.Children.Count), view.Section);
		DinoFonts.ApplyBoldTree(view.Section);
		if (sideways > 0 && view.Section.Children.OfType<ScrollView>().FirstOrDefault() is { } scroll)
		{
			Dispatcher.Dispatch(() => BackgroundWork.Run(FallbackArea.Store, () => scroll.ScrollToAsync(sideways, 0, false), FallbackReason.StoreFailed));
		}
	}

	private void ReleaseCards(TopRowView view)
	{
		foreach (StoreCardView card in view.Cards)
		{
			card.Row = null; // its watch on the row ends
			_homeCards.Remove(card);
		}
	}

	// Where the place of a row lies in the page's scroll (its top), or far below the view when nothing is laid out yet, so nothing is moved for a row nobody can see.
	private double TopAt(Layout host, int slot)
	{
		if (slot < host.Children.Count && host.Children[slot] is VisualElement next && next.Height > 0)
		{
			return OffsetInScroll(next);
		}

		return host.Height > 0 ? OffsetInScroll(host) + host.Height : double.MaxValue;
	}

	private double OffsetInScroll(VisualElement view)
	{
		double y = 0;
		for (Element? at = view; at is VisualElement visual && !ReferenceEquals(visual, HomeScroll); at = visual.Parent)
		{
			y += Math.Max(0, visual.Y);
		}

		return y;
	}

	private double HeightOf(TopRowView view)
	{
		double width = view.Host.Width > 0 ? view.Host.Width : _contentWidth;
		return view.Section.Measure(width, double.PositiveInfinity).Height + SpacingOf(view.Host);
	}

	private static double SpacingOf(Layout host) => (host as StackBase)?.Spacing ?? 0;

	// A row that lies above what the person looks at moves that by its height: the scroll moves the same, so nothing on screen moves.
	private void KeepScroll(double top, double height)
	{
		double now = HomeScroll.ScrollY;
		double target = StoreHome.ScrollAfterChange(now, top, height);
		if (Math.Abs(target - now) > 0.5)
		{
			Dispatcher.Dispatch(() => BackgroundWork.Run(FallbackArea.Store, () => HomeScroll.ScrollToAsync(0, target, false), FallbackReason.StoreFailed));
		}
	}
}
