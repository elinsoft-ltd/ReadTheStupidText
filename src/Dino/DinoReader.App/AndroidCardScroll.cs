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
	private sealed record CardTouch(NestedScrollView Card, CaptionDrag Drag, Action<CaptionTurn> OnTurn, int Finger);

	private static CardTouch? _onCard;

	// Slice 750 E3: a second finger near the first (150 dp) turns no page, wherever the swipe is heard; one further away, a thumb resting at the edge, does not count.
	private static readonly TouchTally Tally = new(150 * (Android.Content.Res.Resources.System?.DisplayMetrics?.Density ?? 1f));

	/// <summary>A second finger came down near the first since the touch began: a swipe by two fingers turns nothing (the card's own swipe, the picture's, the padding's).</summary>
	public static bool SecondFinger => Tally.SecondFinger;

	/// <summary>Counts up with every touch that begins (the first finger down), so the surface turns one page per touch whenever its recognisers answer.</summary>
	public static long TouchNumber { get; private set; } = 1;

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
		// Down: the first finger on this view (a finger that lands while another rests elsewhere gets a Down of its own on a view the other is not on).
		if (_onCard is not null || e?.ActionMasked != MotionEventActions.Down || Pressed.At is not { } at || Native(scroll) is not { } card)
		{
			return;
		}

		float density = card.Resources?.DisplayMetrics?.Density ?? 1f;
		int slop = card.Context is { } context ? ViewConfiguration.Get(context)?.ScaledTouchSlop ?? 0 : 0;
		var drag = new CaptionDrag(slop, CaptionDrag.SwipeLength * density);
		drag.Down(at.X, at.Y);
		_onCard = new CardTouch(card, drag, turn => scroll.Dispatcher.Dispatch(() => onTurn(turn)), Pressed.Id); // after this touch is through the views the turn takes away
	}

	// The finger the card swipe follows is the one that went down on the card, whichever place it has in the event: a thumb resting elsewhere does not stop it (Slice 750 E3, as on iOS).
	private static bool TrackedMove(MotionEvent e, CardTouch touch)
	{
		int at = e.FindPointerIndex(touch.Finger);
		return at >= 0 && touch.Drag.Move(e.GetX(at), e.GetY(at));
	}

	private static bool LandedOnCard(MotionEvent e, CardTouch touch)
	{
		int[] origin = new int[2];
		touch.Card.GetLocationInWindow(origin);
		float x = e.GetX(e.ActionIndex);
		float y = e.GetY(e.ActionIndex);
		return x >= origin[0] && x < origin[0] + touch.Card.Width && y >= origin[1] && y < origin[1] + touch.Card.Height;
	}

	private static void LiftCard(MotionEvent e, CardTouch touch, int at)
	{
		_onCard = null;
		if (at >= 0 && touch.Drag.Lift(e.GetX(at), e.GetY(at)) is not CaptionTurn.None and var turn)
		{
			touch.OnTurn(turn);
		}
	}

	private static void FollowSwipe(MotionEvent e)
	{
		switch (e.ActionMasked)
		{
			case MotionEventActions.Down:
				_onCard = null;
				TouchNumber++;
				Pressed.Down(e.GetPointerId(0), e.GetX(), e.GetY());
				Tally.Down(e.GetX(), e.GetY());
				break;
			case MotionEventActions.Move when _onCard is { } touch && TrackedMove(e, touch):
				touch.Card.RequestDisallowInterceptTouchEvent(true); // until the next press; asked on the card itself, because asking its parent leaves the card free to take the touch
				Log("holds the scroll");
				break;
			case MotionEventActions.PointerDown:
				Tally.PointerDown(e.GetX(e.ActionIndex), e.GetY(e.ActionIndex));
				Pressed.Down(e.GetPointerId(e.ActionIndex), e.GetX(e.ActionIndex), e.GetY(e.ActionIndex)); // its own press on the words, if it lands on them, comes after this
				if (_onCard is { } held && LandedOnCard(e, held))
				{
					held.Drag.Cancel(); // two fingers on the card turn nothing; a thumb outside it does not matter
					Log("dropped for a second finger");
				}

				break;
			case MotionEventActions.PointerUp when _onCard is { } touch && e.GetPointerId(e.ActionIndex) == touch.Finger:
				LiftCard(e, touch, e.ActionIndex);
				break;
			case MotionEventActions.Up when _onCard is { } touch:
				LiftCard(e, touch, e.FindPointerIndex(touch.Finger));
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
