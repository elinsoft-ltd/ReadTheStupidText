using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Mobile.Shared.Waiting;
using WaitStage = Sirous.Reading.Application.Reading.WaitStage;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

// Slice 701 part D (T1): the Store's "Free books" row is what the tour rings, and a tap on a free book in it puts the book on the shelf with no detail page, then opens the shelf.
public partial class StorePage
{
	private const int LoadingAfterMilliseconds = 500;
	private VerticalStackLayout? _tourFreeRow;
	private bool _tourGetting; // one add at a time: a second tap while the first book downloads does nothing

	/// <summary>The free row for the tour's ring, or null while it is not drawn (the Store offline or still loading, no free books).</summary>
	internal View? TourFreeRow => _tourFreeRow is { IsVisible: true, Handler: not null } row && IsVisible ? row : null;

	/// <summary>What T1 needs to know: free books on the shelf, a tappable free row, rows loaded. NoFreeRow is true only when this tab is in front and the drawn home has no free books (decided from the plan, not from the row's visibility).</summary>
	internal TourFreeShelf TourFreeShelf() => new(_allRows.Count(r => r.IsFree && r.IsOnShelf), IsVisible && _homeDrawnWithoutFree, _allRows.Count > 0);

	private void OnHomeCardOpened(object? sender, EventArgs e) // no-tap-count: opening a book is navigation (a free book's tap at T1 is counted by the shelf's own Book press, see below)
	{
		if (TourSession.Current == TourStep.FreeBook && (sender as StoreCardView)?.Row is { IsFree: true } row)
		{
			BackgroundWork.Run(FallbackArea.Store, () => TourGetAsync(row), FallbackReason.StoreFailed);
			return;
		}

		OnCardOpened(sender, e);
	}

	private async Task TourGetAsync(StoreRow row)
	{
		if (_tourGetting || row.State == StoreRowState.Downloading)
		{
			return;
		}

		_tourGetting = true;
		try
		{
			UiUsage.Tap(UiControls.Book); // the press the tap is, counted once, as every cover press is
			if (row.State != StoreRowState.Downloaded && !await GetBehindLoadingAsync(row))
			{
				return; // it failed or was cancelled: the row says why and offers Try again, the tour stays at T1
			}

			TourSession.Tapped(TourStep.FreeBook);
			IPlatformApplication.Current?.Services.GetService<GrownUpMode>()?.SelectTab(CornerTab.Books); // opens the shelf
		}
		finally
		{
			_tourGetting = false;
		}
	}

	// The download is the store's own (GetAsync); past 500 ms a loading state is shown over the page, never twice and never over another wait.
	private async Task<bool> GetBehindLoadingAsync(StoreRow row)
	{
		Task get = GetAsync(row);
		bool shown = false;
		if (await Task.WhenAny(get, Task.Delay(LoadingAfterMilliseconds)) != get && !_wait.IsActive)
		{
			_wait.Begin(WaitStage.GettingFile, AppResources.Tour_Loading, canCancel: false);
			shown = true;
		}

		try
		{
			await get;
		}
		finally
		{
			if (shown)
			{
				_wait.End();
			}
		}

		return row.State == StoreRowState.Downloaded;
	}
}
