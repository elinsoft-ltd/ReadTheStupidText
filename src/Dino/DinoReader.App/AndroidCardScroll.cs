#if ANDROID
using Android.Views;
using AndroidX.Core.Widget;
using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Android's part (Slice 706). A <c>NestedScrollView</c> does not say whether a finger is on it, and its own touch event never sees the press its text takes, so the activity passes every touch of the window here
/// (<see cref="Watch"/>, beside <see cref="GrownUpTouch"/>) and the place where each finger went down is kept until that finger lifts.
/// </summary>
public sealed class AndroidCardScroll : ICardScroll
{
	private const int SettleMs = 200;
	private static readonly FingersOnScreen Fingers = new();

	/// <summary>Notes where each finger goes down, in window pixels, and forgets it when it lifts. Only looks; the event goes on unchanged.</summary>
	public static void Watch(MotionEvent e)
	{
		MotionEventActions action = e.ActionMasked;
		if (action is MotionEventActions.Down or MotionEventActions.Up or MotionEventActions.Cancel)
		{
			Fingers.Clear();
		}

		if (action is MotionEventActions.Down or MotionEventActions.PointerDown)
		{
			Fingers.Down(e.GetPointerId(e.ActionIndex), e.GetX(e.ActionIndex), e.GetY(e.ActionIndex));
		}
		else if (action == MotionEventActions.PointerUp)
		{
			Fingers.Lift(e.GetPointerId(e.ActionIndex));
		}
	}

	public bool IsTouched(ScrollView scroll)
	{
		if (!Fingers.Any || Native(scroll) is not { } view)
		{
			return false;
		}

		int[] at = new int[2];
		view.GetLocationInWindow(at);
		return Fingers.AnyIn(at[0], at[1], view.Width, view.Height);
	}

	public void SettleTo(ScrollView scroll, double y)
	{
		if (Native(scroll) is { } view)
		{
			float density = view.Resources?.DisplayMetrics?.Density ?? 1f;
			view.SmoothScrollTo(view.ScrollX, (int)Math.Round(y * density), SettleMs);
		}
	}

	// A smooth scroll by nothing replaces the running one.
	public void Stop(ScrollView scroll) => Native(scroll)?.SmoothScrollBy(0, 0);

	private static NestedScrollView? Native(ScrollView scroll) => scroll.Handler?.PlatformView as NestedScrollView;
}
#endif
