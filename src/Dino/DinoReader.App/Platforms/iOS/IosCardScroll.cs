using CoreGraphics;
using DinoReader.Core;
using UIKit;

namespace DinoReader;

/// <summary>iOS's part (Slice 706): the <c>UIScrollView</c> itself says whether a finger is on it (<c>Tracking</c>, true for a resting one too), drags it, or let go of it with speed.</summary>
public sealed class IosCardScroll : ICardScroll
{
	public bool IsTouched(ScrollView scroll) => Native(scroll) is { } view && (view.Tracking || view.Dragging || view.Decelerating);

	public void SettleTo(ScrollView scroll, double y) => MoveTo(scroll, view => new CGPoint(view.ContentOffset.X, y - view.AdjustedContentInset.Top), animated: true);

	public void Stop(ScrollView scroll) => MoveTo(scroll, view => view.ContentOffset, animated: false);

	private const double SwipePoints = 50; // about the length the picture's own swipe recogniser asks for (Apple gives no number)

	/// <summary>
	/// Slice 731: a pan of its own on the scroll view that begins only for a sideways drag. The scroll view's pan waits for it, so a slanted swipe does not scroll; an up or down drag fails it at its first move and scrolls as before.
	/// MAUI's swipe recognisers never run together with one that sits on a scroll view, so the reading surface's swipe and this pan cannot both turn the page.
	/// It is taken off again when the card leaves the window: the native view would otherwise keep the whole page alive through it.
	/// </summary>
	public void WatchSwipe(ScrollView scroll, Action<CaptionTurn> onTurn)
	{
		UIPanGestureRecognizer? sideways = null;
		scroll.Loaded += (_, _) =>
		{
			if (sideways is null && Native(scroll) is { } view)
			{
				sideways = SidewaysPan(turn => scroll.Dispatcher.Dispatch(() => onTurn(turn)));
				view.AddGestureRecognizer(sideways);
				view.PanGestureRecognizer.RequireGestureRecognizerToFail(sideways);
			}
		};
		scroll.Unloaded += (_, _) =>
		{
			sideways?.View?.RemoveGestureRecognizer(sideways);
			sideways?.Dispose();
			sideways = null;
		};
	}

	public bool BorderTakesSwipes => false;

	private static UIPanGestureRecognizer SidewaysPan(Action<CaptionTurn> onTurn)
	{
		var drag = new CaptionDrag(slop: 0, SwipePoints); // the recogniser has its own slop: it asks to begin only once the finger has moved
		return new UIPanGestureRecognizer(pan => Follow(pan, drag, onTurn))
		{
			ShouldBegin = asked =>
			{
				if (asked is not UIPanGestureRecognizer pan || pan.NumberOfTouches > 1)
				{
					return false;
				}

				CGPoint moved = pan.TranslationInView(pan.View);
				drag.Down(0, 0);
				return drag.Move(moved.X, moved.Y);
			},
		};
	}

	private static void Follow(UIPanGestureRecognizer pan, CaptionDrag drag, Action<CaptionTurn> onTurn)
	{
		switch (pan.State)
		{
			case UIGestureRecognizerState.Began:
				Log("holds the scroll");
				break;
			case UIGestureRecognizerState.Changed when pan.NumberOfTouches > 1 && drag.Kind == CaptionDragKind.Sideways:
				drag.Cancel();
				Log("dropped for a second finger");
				break;
			case UIGestureRecognizerState.Ended when drag.Lift(pan.TranslationInView(pan.View).X) is not CaptionTurn.None and var turn:
				onTurn(turn);
				break;
			case UIGestureRecognizerState.Cancelled:
				drag.Cancel();
				break;
		}
	}

	[System.Diagnostics.Conditional("DEBUG")]
	private static void Log(string what)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reading] text-card swipe {what}");
#endif
	}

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
