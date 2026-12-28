using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 750 P2: the first-frame helper every onboarding page that sits on <see cref="OnboardingShell"/> uses (one place, no copies). <see cref="Guess"/> is the size a page lays itself out for as soon as it has a handler, before
/// the platform has given it one; the real size from <c>OnSizeAllocated</c> still wins. <see cref="Seen"/> writes the Debug marker <c>[Start] first-frame page=&lt;name&gt; placed=&lt;True|False&gt;</c> once per page, when the
/// first real size arrives: <c>placed=False</c> is the fault (the shell had no shape when it was first drawn), and the sideways-start flow fails on it.
/// </summary>
internal sealed class FirstFrameWatch(string page)
{
	private bool _seen;

	/// <summary>The display as held now, in dp (Android, iOS), or the default window (Windows); (0, 0) when not known yet.</summary>
	public static Size Guess()
	{
		DisplayInfo display = DeviceDisplay.Current.MainDisplayInfo;
		(double width, double height) = OnboardingFirstFrame.Guess(DesktopTips.IsWindows, display.Width, display.Height, display.Density);
		return new Size(width, height);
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
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Start] first-frame page={page} placed={placed}");
#endif
	}
}
