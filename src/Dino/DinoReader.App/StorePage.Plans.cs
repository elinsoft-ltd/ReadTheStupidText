namespace DinoReader;

// Slice 621: "See plans in the Store" (and Subscribe again) shows the plans. The Store tab view outlives a visit, so without this it comes back where it was last scrolled.
public partial class StorePage
{
	private static bool _plansRequested; // consumed by the next Appearing. Main thread only.

	/// <summary>Asks the Store tab to show the plans. Call it before the tab switch, so the Store's Appearing finds the request however fast it runs.</summary>
	public static void RequestPlans() => _plansRequested = true;

	private void ShowPlansIfRequested()
	{
		if (!_plansRequested)
		{
			return;
		}

		_plansRequested = false;
		Dispatcher.Dispatch(ScrollToPlans); // after the tab is back in the layout
	}

	private void ScrollToPlans()
	{
		// The card sits in the list's header, under the "Just arrived" group when that shows.
		double cardTop = SubscriptionCard.IsVisible ? Math.Max(0, SubscriptionCard.Y) : 0;
		bool scrolled = StoryList.Handler?.PlatformView is { } list && ScrollList(list, cardTop);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Subscription] store scrolled to plans ok={scrolled} top={cardTop:0}");
#endif
	}

#if ANDROID
	private static bool ScrollList(object platformView, double top)
	{
		if (platformView is not AndroidX.RecyclerView.Widget.RecyclerView recycler || recycler.GetLayoutManager() is not AndroidX.RecyclerView.Widget.LinearLayoutManager layout)
		{
			return false;
		}

		float density = recycler.Resources?.DisplayMetrics?.Density ?? 1;
		layout.ScrollToPositionWithOffset(0, -(int)(top * density)); // position 0 is the header
		return true;
	}
#elif IOS || MACCATALYST
	private static bool ScrollList(object platformView, double top)
	{
		if (FindCollection(platformView as UIKit.UIView) is not { } collection)
		{
			return false;
		}

		nfloat y = (nfloat)top - collection.AdjustedContentInset.Top;
		collection.SetContentOffset(new CoreGraphics.CGPoint(collection.ContentOffset.X, y), false);
		return true;
	}

	private static UIKit.UICollectionView? FindCollection(UIKit.UIView? view) =>
		view as UIKit.UICollectionView ?? view?.Subviews.Select(FindCollection).FirstOrDefault(found => found is not null);
#elif WINDOWS
	private static bool ScrollList(object platformView, double top) =>
		platformView is Microsoft.UI.Xaml.DependencyObject root && FindScrollViewer(root) is { } viewer && viewer.ChangeView(null, top, null, true);

	private static Microsoft.UI.Xaml.Controls.ScrollViewer? FindScrollViewer(Microsoft.UI.Xaml.DependencyObject node)
	{
		if (node is Microsoft.UI.Xaml.Controls.ScrollViewer viewer)
		{
			return viewer;
		}

		int count = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(node);
		for (int i = 0; i < count; i++)
		{
			if (FindScrollViewer(Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(node, i)) is { } found)
			{
				return found;
			}
		}

		return null;
	}
#else
	private static bool ScrollList(object platformView, double top) => false;
#endif
}
