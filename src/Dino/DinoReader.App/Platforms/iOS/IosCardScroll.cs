using CoreGraphics;
using UIKit;

namespace DinoReader;

/// <summary>iOS's part (Slice 706): the <c>UIScrollView</c> itself says whether a finger is on it (<c>Tracking</c>, true for a resting one too), drags it, or let go of it with speed.</summary>
public sealed class IosCardScroll : ICardScroll
{
	public bool IsTouched(ScrollView scroll) => Native(scroll) is { } view && (view.Tracking || view.Dragging || view.Decelerating);

	public void SettleTo(ScrollView scroll, double y) => MoveTo(scroll, view => new CGPoint(view.ContentOffset.X, y - view.AdjustedContentInset.Top), animated: true);

	public void Stop(ScrollView scroll) => MoveTo(scroll, view => view.ContentOffset, animated: false);

	// MAUI's scroll positions start at 0 where the native offset starts at minus the top inset.
	private static void MoveTo(ScrollView scroll, Func<UIScrollView, CGPoint> offset, bool animated)
	{
		if (Native(scroll) is { } view)
		{
			view.SetContentOffset(offset(view), animated);
		}
	}

	private static UIScrollView? Native(ScrollView scroll) => scroll.Handler?.PlatformView as UIScrollView;
}
