namespace DinoReader;

/// <summary>
/// The two things the caption card's settling scroll (Slice 706) needs from the platform's own scroll view: whether a finger is on it, also one that rests (MAUI's <c>Scrolled</c> goes quiet under it), and a short
/// animated scroll that a touch stops (on Android MAUI's own animated <c>ScrollToAsync</c> runs for a second and pulls against the finger). Nothing is attached to the view, so there is nothing to detach when the page is redrawn.
/// </summary>
public interface ICardScroll
{
	/// <summary>A finger is on the scroll view, or (iOS) its fling still runs. False when it has no native view.</summary>
	bool IsTouched(ScrollView scroll);

	/// <summary>Starts a short animated scroll to <paramref name="y"/> dp; a touch on the view stops it.</summary>
	void SettleTo(ScrollView scroll, double y);

	/// <summary>Ends a <see cref="SettleTo"/> that still runs, where it is.</summary>
	void Stop(ScrollView scroll);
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
}
#endif
