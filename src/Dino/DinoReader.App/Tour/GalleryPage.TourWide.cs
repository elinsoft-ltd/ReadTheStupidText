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
		chrome.Narrow && TourPages() is { } pages ? TourWideLayout.Shelf(pages, _windowSize.Width, chrome.RailWidth, SideInsets.Of(this).Right) : own;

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
			GalleryRoot.Children.Insert(0, _tourRail);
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
	public static SideInsets Of(View view)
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
