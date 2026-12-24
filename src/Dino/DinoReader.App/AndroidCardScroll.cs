#if ANDROID
using Android.Views;
using AndroidX.Core.Widget;

namespace DinoReader;

/// <summary>
/// Android's part (Slice 706). A <c>NestedScrollView</c> does not say whether a finger is on it, and its own touch event never sees the press its text takes, so the activity passes every touch of the window here
/// (<see cref="Watch"/>, beside <see cref="GrownUpTouch"/>) and the places where the fingers went down are kept until the last one lifts.
/// </summary>
public sealed class AndroidCardScroll : ICardScroll
{
	private const int SettleMs = 200;
	private static readonly List<(float X, float Y)> FingersDown = [];

	/// <summary>Notes where fingers go down, in window pixels, and forgets them when the last one lifts. Only looks; the event goes on unchanged.</summary>
	public static void Watch(MotionEvent e)
	{
		MotionEventActions action = e.ActionMasked;
		if (action is MotionEventActions.Down or MotionEventActions.Up or MotionEventActions.Cancel)
		{
			FingersDown.Clear();
		}

		if (action is MotionEventActions.Down or MotionEventActions.PointerDown)
		{
			FingersDown.Add((e.GetX(e.ActionIndex), e.GetY(e.ActionIndex)));
		}
	}

	public bool IsTouched(ScrollView scroll)
	{
		if (FingersDown.Count == 0 || Native(scroll) is not { } view)
		{
			return false;
		}

		int[] at = new int[2];
		view.GetLocationInWindow(at);
		return FingersDown.Exists(finger => finger.X >= at[0] && finger.X < at[0] + view.Width && finger.Y >= at[1] && finger.Y < at[1] + view.Height);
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
