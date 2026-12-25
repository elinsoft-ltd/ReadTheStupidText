using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// The two things the caption card's settling scroll (Slice 706) needs from the platform's own scroll view: whether a finger is on it, also one that rests (MAUI's <c>Scrolled</c> goes quiet under it), and a short
/// animated scroll that a touch stops (on Android MAUI's own animated <c>ScrollToAsync</c> runs for a second and pulls against the finger); and the sideways swipe the scroll view would otherwise keep (Slice 731).
/// What <see cref="WatchSwipe"/> attaches lives on the card's own native views and goes with them when the page is redrawn.
/// </summary>
public interface ICardScroll
{
	/// <summary>A finger is on the scroll view, or (iOS) its fling still runs. False when it has no native view.</summary>
	bool IsTouched(ScrollView scroll);

	/// <summary>Starts a short animated scroll to <paramref name="y"/> dp; a touch on the view stops it.</summary>
	void SettleTo(ScrollView scroll, double y);

	/// <summary>Ends a <see cref="SettleTo"/> that still runs, where it is.</summary>
	void Stop(ScrollView scroll);

	/// <summary>Calls <paramref name="onTurn"/> once for each sideways swipe that starts on the scroll view or its text (<see cref="CaptionDrag"/>), after the touch is over. Call it before the view is shown.
	/// <paramref name="card"/> is the border around <paramref name="scroll"/>: whatever waits for the card to come on screen or leave it asks the border, never the scroll view (iOS crash, Slice 274).</summary>
	void WatchSwipe(Border card, ScrollView scroll, Action<CaptionTurn> onTurn);

	/// <summary>
	/// The card's border needs swipe recognisers of its own. Android: for its padding, the only part of it where a touch passes the scroll view. iOS: no, the reading surface's own recogniser hears the padding too, and with both one
	/// swipe would turn two pages. Windows: yes, and the first of the two to handle the swipe keeps it from the other.
	/// </summary>
	bool BorderTakesSwipes { get; }
}

/// <summary>This platform's part. Windows reads no line positions, so its card never settles.</summary>
public static class CardScrolls
{
	public static ICardScroll Platform { get; } =
#if ANDROID
		new AndroidCardScroll();
#elif IOS
		new IosCardScroll();
#else
		new NoCardScroll();
#endif
}

#if !ANDROID && !IOS
internal sealed class NoCardScroll : ICardScroll
{
	public bool IsTouched(ScrollView scroll) => false;

	public void SettleTo(ScrollView scroll, double y)
	{
	}

	public void Stop(ScrollView scroll)
	{
	}

	public void WatchSwipe(Border card, ScrollView scroll, Action<CaptionTurn> onTurn)
	{
	}

	public bool BorderTakesSwipes => true;
}
#endif
