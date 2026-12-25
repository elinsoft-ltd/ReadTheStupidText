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
	private static readonly WindowPress Pressed = new();

	// Slice 731: the touch that went down on a caption card, from its press to its lift.
	private sealed record CardTouch(NestedScrollView Card, CaptionDrag Drag, Action<CaptionTurn> OnTurn);

	private static CardTouch? _onCard;

	/// <summary>Notes where each finger goes down, in window pixels, and forgets it when it lifts, and follows a sideways swipe on the caption card. The event itself goes on unchanged.</summary>
	public static void Watch(MotionEvent e)
	{
		FollowSwipe(e);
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

	/// <summary>
	/// The story's text takes the whole touch for its sentence taps, so no recogniser around it hears a swipe, and the scroll view takes a slanted one as soon as it drifts past the slop (both seen on the emulator, Slice 731).
	/// The press marks the card when its own views get it, so a card under another view is never swiped; the moves are read before the views see them, because the scroll view would decide first.
	/// </summary>
	public void WatchSwipe(Border card, ScrollView scroll, Action<CaptionTurn> onTurn)
	{
		scroll.HandlerChanged += (_, _) =>
		{
			if (Native(scroll) is { } card)
			{
				// Reached when the text did not take the press (its margins, a card that still flings); not handled, so the scroll view goes on as before.
				card.Touch += (_, e) =>
				{
					Press(scroll, onTurn, e.Event);
					e.Handled = false;
				};
			}
		};
		if (scroll.Content is { } words)
		{
			words.HandlerChanged += (_, _) =>
			{
				if (words.Handler?.PlatformView is global::Android.Views.View text)
				{
					text.Touch += (_, e) => Press(scroll, onTurn, e.Event); // MAUI's own listener on the same view says whether it is handled
				}
			};
		}
	}

	public bool BorderTakesSwipes => true;

	private static void Press(ScrollView scroll, Action<CaptionTurn> onTurn, MotionEvent? e)
	{
		if (_onCard is not null || e?.ActionMasked != MotionEventActions.Down || Pressed.At is not { } at || Native(scroll) is not { } card)
		{
			return;
		}

		float density = card.Resources?.DisplayMetrics?.Density ?? 1f;
		int slop = card.Context is { } context ? ViewConfiguration.Get(context)?.ScaledTouchSlop ?? 0 : 0;
		var drag = new CaptionDrag(slop, CaptionDrag.SwipeLength * density);
		drag.Down(at.X, at.Y);
		_onCard = new CardTouch(card, drag, turn => scroll.Dispatcher.Dispatch(() => onTurn(turn))); // after this touch is through the views the turn takes away
	}

	private static void FollowSwipe(MotionEvent e)
	{
		switch (e.ActionMasked)
		{
			case MotionEventActions.Down:
				_onCard = null;
				Pressed.Down(e.GetX(), e.GetY());
				break;
			case MotionEventActions.Move when _onCard is { } touch && touch.Drag.Move(e.GetX(), e.GetY()):
				touch.Card.RequestDisallowInterceptTouchEvent(true); // until the next press; asked on the card itself, because asking its parent leaves the card free to take the touch
				Log("holds the scroll");
				break;
			case MotionEventActions.PointerDown:
				Pressed.AnotherFinger(); // its own press on the words comes after this
				if (_onCard is { } held)
				{
					held.Drag.Cancel();
					Log("dropped for a second finger");
				}

				break;
			case MotionEventActions.Up when _onCard is { } touch:
				_onCard = null;
				if (touch.Drag.Lift(e.GetX()) is not CaptionTurn.None and var turn)
				{
					touch.OnTurn(turn);
				}

				break;
			case MotionEventActions.Cancel:
				_onCard = null;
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
