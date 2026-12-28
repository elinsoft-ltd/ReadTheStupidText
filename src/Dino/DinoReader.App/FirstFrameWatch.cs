using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 750 P2: the first-frame helper every onboarding page that sits on <see cref="OnboardingShell"/> uses (one place, no copies). <see cref="PlaceFirst"/> lays a page out for the best size known as soon as it has a handler,
/// before the platform has given it one; the real size from <c>OnSizeAllocated</c> still wins (a page's own LayOut lays out again whenever the real size differs, and keeps the placement when it is the same). <see cref="Seen"/> writes the
/// Debug marker <c>[Start] first-frame page=&lt;name&gt; placed=&lt;True|False&gt;</c> once per page, when the first real size arrives: <c>placed=False</c> is the fault (the shell had no shape when it was first drawn), and the
/// sideways-start flow fails on it.
/// </summary>
internal sealed class FirstFrameWatch(string page)
{
	private bool _seen;

	/// <summary>The page's own name, as written in the marker (not its class's: the voice page shares the listen page's class).</summary>
	public string Page { get; } = page;

	/// <summary>
	/// Called from <c>OnHandlerChanged</c>: when the page has a handler but no shape yet, lays it out for the window's own size when known and above 0, else the display (Android, iOS) or the default window (Windows).
	/// </summary>
	public static void PlaceFirst(ContentPage page, bool hasShape, Action<double, double> layOut)
	{
		if (page.Handler is null || hasShape)
		{
			return;
		}

		DisplayInfo display = DeviceDisplay.Current.MainDisplayInfo;
		Window? window = page.Window;
		(double width, double height) = OnboardingFirstFrame.Guess(DesktopTips.IsWindows, display.Width, display.Height, display.Density, window?.Width ?? 0, window?.Height ?? 0);
		layOut(width, height);
	}

	/// <summary>Called with each size the platform gives; <paramref name="placed"/> is whether the page already has its shape.</summary>
	public void Seen(double width, double height, bool placed)
	{
		if (_seen || width <= 0 || height <= 0)
		{
			return;
		}

		_seen = true;
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Start] first-frame page={Page} placed={placed}");
#endif
	}
}
