using DinoReader.Core;

namespace DinoReader;

// Slice 701 part E (E4, boards duo_T1 to duo_T5): while the tour runs on an open foldable the unlocked shelf has the narrow rail in place of the bottom bar, two covers on each screen and a title row beside the rail. The rules are Core's
// (CornerLayout.NarrowRailOf, TourWideLayout); every other window, and the same one once the tour is over, keeps its layout.
public partial class GalleryPage
{
	private TourRail? _tourRail;

	/// <summary>The two screens the tour's layout uses in this window now, or null when it has none.</summary>
	private BookPages? TourPages() =>
		TourSession.Current is null || DesktopTips.IsWindows ? null : TourWideLayout.PagesOf(FoldState.Screen, _windowSize.Width, _windowSize.Height, FoldState.Gutter);

	// The chrome of the unlocked shelf while the tour runs on an open foldable; null leaves the page its own.
	private ChromeShape? TourChrome(bool grownUp) =>
		grownUp && TourPages() is not null ? CornerLayout.NarrowRailOf(_windowSize.Width, SideInsets.Of(this).Left) : null;

	private WindowShapeSeam.ShelfGeometry TourShelf(ChromeShape chrome, WindowShapeSeam.ShelfGeometry own) =>
		chrome.Narrow && TourPages() is { } pages ? TourWideLayout.PairedShelf(pages, _windowSize.Width, chrome.RailWidth, SideInsets.Of(this).Right) : own;

	// The Reorder layer stands on the shelf's own paired geometry: its grid takes the fold gap between the middle columns (ShelfOrderGrid.FoldGap), so its cells sit on the covers.
	private WindowShapeSeam.ShelfGeometry TourReorder(ChromeShape chrome, WindowShapeSeam.ShelfGeometry own) =>
		chrome.Narrow && TourPages() is { } pages ? TourWideLayout.PairedShelf(pages, _windowSize.Width, chrome.RailWidth, SideInsets.Of(this).Right) : own;

	private bool _tourTilesPadded; // the shelf's tiles carry the fold's gap, so the pass after the tour takes it off again

	// The wide gap over the fold: the list's grid has one gap, so each tile keeps the rest free on its outer side (ShelfGeometry.PadOf). Without a fold gap nothing is touched.
	private void PadTourTiles()
	{
		bool pad = _shelfGeometry.FoldPad > 0;
		if (!pad && !_tourTilesPadded)
		{
			return;
		}

		_tourTilesPadded = pad;
		List<Layout> tiles = [.. ((IVisualTreeElement)StoryList).GetVisualChildren().OfType<Layout>()];
		tiles.ForEach(PadTourTile);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Tour] shelf gap={_shelfGeometry.GapX:0} foldGap={_shelfGeometry.FoldGap:0} padded={tiles.Count}");
#endif
	}

	// One tile, when it is bound (a recycled one takes its new column's room) and on every pass. The room follows the tile's place only, never its size, so it cannot feed a layout back.
	private void PadTourTile(Layout? tile)
	{
		if (tile is null || (_shelfGeometry.FoldPad <= 0 && tile.Padding == default))
		{
			return;
		}

		int index = tile.BindingContext is StoryTile { Story.Id: { } id } ? _items.ToList().FindIndex(item => item is StoryTile shown && shown.Story.Id == id) : -1;
		(double left, double right) = _shelfGeometry.PadOf(Math.Max(0, index));
		var room = index >= 0 ? new Thickness(left, 0, right, 0) : default; // a tile whose book is not found keeps no fold padding of the column it left (Slice 750 Q1)
		if (tile.Padding != room)
		{
			tile.Padding = room;
		}
	}

	// The covers' place follows the fold, so a pass at another width or fold is another shape.
	private string TourShapeKey(ChromeShape chrome) => chrome.Narrow ? $"{_windowSize.Width}|{FoldState.Gutter}" : string.Empty;

	private static ShelfSizes TourTiles(ChromeShape chrome, ShelfSizes own) => chrome.Narrow
		? own with { CoverRadius = TourWideLayout.ShelfCoverCorner, TileTitle = TourWideLayout.ShelfTitle, TileGap = TourWideLayout.ShelfTitleGap }
		: own;

	// The rail stands over the first column, on every row; it takes the menu while it shows. False leaves the menu to the page.
	private bool PlaceTourRail(ChromeShape chrome)
	{
		if (!chrome.Narrow)
		{
			if (_tourRail is { } gone)
			{
				gone.IsVisible = false;
			}

			return false;
		}

		if (_tourRail is null)
		{
			_tourRail = new TourRail(CornerLayout.SizesOf(chrome));
			Grid.SetRowSpan(_tourRail, GalleryRoot.RowDefinitions.Count);
			GalleryRoot.Children.Insert(GalleryRoot.Children.IndexOf(ContentHost) + 1, _tourRail); // over the list, whose empty outer room reaches under the rail (ShelfGeometry.ListSides) and would take its taps
		}

		_tourRail.IsVisible = true;
		_tourRail.Carry(_tabs);
		return true;
	}

	// The title row beside the rail: 24, in a row 44 high that starts 16 down and 20 from the rail.
	private void ApplyTourTitleRow(ChromeShape chrome)
	{
		CornerSizes sizes = CornerLayout.SizesOf(chrome);
		if (chrome.Narrow)
		{
			ContentHeader.Padding = new Thickness(sizes.Content.Left, sizes.Content.Top, sizes.Content.Right, sizes.ContentGap);
		}

		ContentTitle.MinimumHeightRequest = chrome.Narrow ? sizes.NameIcon : -1; // the title is level with the rail's icon
		ContentTitle.VerticalTextAlignment = chrome.Narrow ? TextAlignment.Center : TextAlignment.Start;
	}
}

/// <summary>What the system keeps free at a window's two sides, in dp (a camera strip, the notch of a phone held sideways); 0 while the view has no window and on Windows.</summary>
internal readonly record struct SideInsets(double Left, double Right)
{
	public static SideInsets Of(VisualElement view)
	{
#if IOS
		if (view.Handler?.PlatformView is UIKit.UIView { Window: { } window })
		{
			return new SideInsets(window.SafeAreaInsets.Left, window.SafeAreaInsets.Right);
		}
#elif ANDROID
		if (view.Handler?.PlatformView is Android.Views.View native && native.RootWindowInsets?.DisplayCutout is { } cutout)
		{
			double density = native.Resources?.DisplayMetrics?.Density ?? 1;
			return new SideInsets(cutout.SafeInsetLeft / density, cutout.SafeInsetRight / density);
		}
#endif
		return default;
	}
}
