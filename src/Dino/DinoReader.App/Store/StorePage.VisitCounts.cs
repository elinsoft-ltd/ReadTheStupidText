using DinoReader.Core;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

// Slice 754 E3: what this visit to the shop showed: `store_list` and `store_offer`, once per visit each, and `payments_blocked`, once per run. The rules are Core's (ShopVisitCounts, ShopUsage); this file only says when the shop is on
// screen and what its cards offer. Nothing here is waited for by the list, a price or a purchase.
public partial class StorePage
{
	private static readonly StoreCallFacts PageFailed = new(StoreCallSource.App, StoreCallSite.ShopPage); // E1: a failure of the page itself; a failed call reports its own facts where it is made

	private readonly ShopVisitCounts _visitCounts;
	private Window? _visitWindow;

	private void BeginVisitCounts()
	{
		_visitCounts.Begin();
		BeginCardUpdateCounts(); // Slice 806 D5
		WatchWindow(Window);
	}

	private void EndVisitCounts()
	{
		_visitCounts.End();
		_cardUpdates.End();
		WatchWindow(null);
		CloseAuthors(); // Slice 776 B: so does an author page
		CloseSearch(); // Slice 776 A3: a search belongs to the visit
	}

	// The phone may end an app in the background without a word: what the visit showed so far is counted then.
	private void WatchWindow(Window? window)
	{
		if (_visitWindow is { } old)
		{
			old.Stopped -= OnVisitWindowStopped;
		}

		_visitWindow = window;
		if (window is not null)
		{
			window.Stopped += OnVisitWindowStopped;
		}
	}

	private void OnVisitWindowStopped(object? sender, EventArgs e) => _visitCounts.Background();

	// The list is on screen: right after it was drawn, or at once on a visit that finds it there.
	private void CountListShown()
	{
		_visitCounts.ListShown(_savedShown ? ShopUsage.ListSaved : ShopUsage.ListLive);
		CountOffer();
	}

	// Slice 776 part C: the top rows drawn on the home, while nothing covers it: once per row per visit (the base of store_row_opened). Called after the home is drawn and when what covered it closes.
	private void CountTopRowsShown()
	{
		if (!_onScreen || SubPageOpen || _authorOpen)
		{
			return;
		}

		foreach (StoreTopRow row in _topRows.Keys)
		{
			_visitCounts.RowShown(StoreHome.RowOpenedDetail(row));
		}
	}

	// After every redraw of the cards; only the best state of the visit is sent.
	private void CountOffer() =>
		_visitCounts.Offer(ShopUsage.OfferOf([.. _allRows.Select(r => PlanHere(r.Item, r.State == StoreRowState.Downloaded).Action)], _client.Sales.Purchases.Answer));

	private void CountIfPaymentsBlocked(PriceNotice notice)
	{
		if (_onScreen && notice is (PriceNotice.PaymentsBlocked or PriceNotice.PaymentsNotAllowed))
		{
			_usage.RecordPaymentsBlocked();
		}
	}

	private void CountIfPaymentsBlocked(DinoPlusHold hold)
	{
		if (hold is DinoPlusHold.PaymentsBlocked or DinoPlusHold.PaymentsNotAllowed)
		{
			_usage.RecordPaymentsBlocked();
		}
	}

	private void CountIfPaymentsBlocked(BuyOutcome outcome)
	{
		if (outcome is BuyOutcome.PaymentsBlocked or BuyOutcome.PaymentsNotAllowed)
		{
			_usage.RecordPaymentsBlocked();
		}
	}
}
