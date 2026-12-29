using DinoReader.Core;

namespace DinoReader;

// Slice 701 part D: the gallery page carries the tour. It tells the tour what is on it (the real controls of each step, whether another layer is in the way) and what the person pressed; the tour decides the rest.
public partial class GalleryPage
{
	private TourHost? _tourHost;

	// The page appeared: it carries the tour from here to OnDisappearing.
	private void AttachTour()
	{
		_tourHost = new TourHost
		{
			Layer = GalleryRoot,
			Dispatcher = Dispatcher,
			IsGrownUp = () => _mode.IsGrownUp,
			IsBlocked = TourBlocked,
			TargetOf = TourTargetOf,
			BooksInFront = () => _mode.Tab == CornerTab.Books,
			AnyBookReady = () => _items.OfType<StoryTile>().Any(tile => tile.IsReady),
			Arrivals = () => Background.Arrivals(),
			StepSurfaceOpen = () => BookInfo.IsVisible,
			Prepare = PrepareTourStep,
			FreeShelf = () => _store?.TourFreeShelf() ?? new TourFreeShelf(0, false, false),
			ChipOf = () => _chip.IsVisible ? _chip : null,
			Relayout = RequestChrome,
		};
		GalleryRoot.SizeChanged -= OnTourLayerSizeChanged;
		GalleryRoot.SizeChanged += OnTourLayerSizeChanged;
		TourSession.Attach(_tourHost);
	}

	private void DetachTour()
	{
		GalleryRoot.SizeChanged -= OnTourLayerSizeChanged;
		if (_tourHost is { } host)
		{
			_tourHost = null;
			TourSession.Detach(host);
		}
	}

	private void OnTourLayerSizeChanged(object? sender, EventArgs e) => TourSession.Changed(); // a turn, a fold, a window size

	// Another layer on the shelf: the tour waits (no ring over a sheet) and comes back when it is gone.
	private bool TourBlocked() =>
		!_appeared || _busy.IsBusy || _reorder.IsVisible || BookInfo.IsVisible || _slowInternet.IsVisible || StoryLanguageMenu.IsOpenIn(GalleryRoot) || _wait.IsActive || _notifyAskOpen || Navigation.ModalStack.Count > 0;

	private View? TourTargetOf(TourStep step) => step switch
	{
		TourStep.FreeBook => _mode.Tab == CornerTab.Store ? _store?.TourFreeRow : null,
		TourStep.BookMenu => _mode.Tab == CornerTab.Books ? FirstBookMenuFace() : null,
		TourStep.Playlists => TourTab(CornerTab.Playlists),
		TourStep.Settings => TourTab(CornerTab.Settings),
		_ => TourTab(null),
	};

	// The real tab or lock item of the bar (or the rail), once the bar is shown and has its native side.
	private View? TourTab(CornerTab? tab) =>
		_tabs is { IsVisible: true, Handler: not null } ? (tab is { } wanted ? _tabs.TabView(wanted) : _tabs.LockView) : null;

	// Slice 596: the first book that is ready; while the tour's own book still downloads there is none, and the tour waits for it.
	private View? FirstBookMenuFace() =>
		_items.OfType<StoryTile>().FirstOrDefault(tile => tile.IsReady) is { } first ? TileOverlay.MoreFaceOf(first.Story.Id) : null;

	// T1 lives in the Store, T2 on the shelf; the others need no tab.
	private void PrepareTourStep(TourStep step)
	{
		CornerTab? tab = step switch
		{
			TourStep.FreeBook => CornerTab.Store,
			TourStep.BookMenu => CornerTab.Books,
			_ => null,
		};
		if (tab is { } wanted && _mode.Tab != wanted)
		{
			_mode.SelectTab(wanted);
		}
	}
}
