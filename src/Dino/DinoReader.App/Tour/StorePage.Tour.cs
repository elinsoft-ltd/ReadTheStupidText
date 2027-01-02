using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

// Slice 701 part D (T1): the Store's "Free books" row is what the tour rings, and a tap on a free book in it puts the book on the shelf with no detail page, then opens the shelf.
public partial class StorePage
{
	private VerticalStackLayout? _tourFreeRow;
	private bool _tourHomeTopPending;

	/// <summary>The free row for the tour's ring, or null while it is not drawn (the Store offline or still loading, no free books).</summary>
	internal View? TourFreeRow => _tourFreeRow is { IsVisible: true, Handler: not null } row && _onScreen ? row : null;

	/// <summary>What T1 needs to know: free books on the shelf, a tappable free row, rows loaded. NoFreeRow is true only when this tab is in front and the drawn home has no free books (decided from the plan, not from the row's visibility).</summary>
	internal TourFreeShelf TourFreeShelf() => new(_allRows.Count(r => r.IsFree && r.IsOnShelf), _onScreen && _homeDrawnWithoutFree, _allRows.Count > 0);

	/// <summary>Slice 778: the tour's first stop is about to ring the Free books row, so the Store shows its home from the top (All books closed, the scroll back at the start); a home left scrolled down hid the row and the tour waited with no card. Called once per prepare of that stop, on the UI thread, so a person who scrolls on purpose afterwards is not pulled back. "In front" is _onScreen (Appearing to Disappearing), not IsVisible, which stays true on a hidden tab because it is the tab's host that is hidden.</summary>
	internal void TourShowHomeTop()
	{
		CloseAllBooks(); // does nothing while All books is not open
		CloseBookPage(); // nor while no book page is open: a page or the Dino Plus page over the home hid the row too
		ClosePlusPage();
		_tourHomeTopPending = true;
		if (_onScreen)
		{
			ApplyTourHomeTop();
		}
	}

	// Carries the request out once: at once when the Store is in front, else early in the next Appearing, so no scroll is sent to a hidden Store.
	private void ApplyTourHomeTop()
	{
		if (_tourHomeTopPending)
		{
			_tourHomeTopPending = false;
			ScrollHomeToTop();
		}
	}

	private void ScrollHomeToTop() =>
		_ = BackgroundWork.Run(FallbackArea.Store, () => HomeScroll.ScrollToAsync(0, 0, false), FallbackReason.StoreFailed);

	private void OnHomeCardOpened(object? sender, EventArgs e) // no-tap-count: opening a book is navigation (a free book's tap at T1 is counted by the shelf's own Book press, see below)
	{
		if (TourSession.Current == TourStep.FreeBook && (sender as StoreCardView)?.Row is { IsFree: true } row && !_client.NeedsNewerApp(row.Item)) // Slice 806 D4: a book only a newer app reads opens its page, which says so, and the tour waits for another
		{
			TourGet(row);
			return;
		}

		OnCardOpened(sender, e);
	}

	// Slice 596: no waiting. The book goes in the background queue and the shelf opens at once, where its dark cover shows how far it is; a failed one waits there with its Try again.
	// The purchase read is not waited for here (the Store is hidden at once, and the book would not be on the shelf until it ended): the download itself waits for it.
	private void TourGet(StoreRow row)
	{
		UiUsage.Tap(UiControls.Book); // the press the tap is, counted once, as every cover press is
		if (row.State is not (StoreRowState.Downloaded or StoreRowState.Downloading)) // one on its way already is not asked for twice
		{
			BackgroundWork.Run(FallbackArea.Store, () => GetAsync(row, settleFirst: false), FallbackReason.StoreFailed); // queued before the tab switch below
		}

		TourSession.Tapped(TourStep.FreeBook);
		IPlatformApplication.Current?.Services.GetService<GrownUpMode>()?.SelectTab(CornerTab.Books); // opens the shelf
	}
}
