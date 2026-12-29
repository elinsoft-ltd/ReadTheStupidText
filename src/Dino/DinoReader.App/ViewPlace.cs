namespace DinoReader;

/// <summary>
/// Where one view sits inside another, in device-independent units (Android pixels are divided by the display density; iOS and Windows already report points), read from the native views (Slice 618 review): summing <c>X</c>/<c>Y</c> up the Parent chain misses a scrolled list's offset and
/// reads 0 for a recycled cell on Android and iOS, so the native screen position of both views is compared instead.
/// </summary>
internal static class ViewPlace
{
	/// <summary>The view's own top-left on the screen in dp (Slice 701 part D: the tour's layer is placed from this on Android, iOS and Windows); null while the view is not attached to a window. On iOS it is read in the screen's coordinate space, on Windows against the window's root element.</summary>
	internal static Point? ScreenOrigin(View view)
	{
#if ANDROID
		if (view.Handler?.PlatformView is not Android.Views.View native || !native.IsAttachedToWindow)
		{
			return null;
		}

		int[] at = new int[2];
		native.GetLocationOnScreen(at);
		double density = native.Resources?.DisplayMetrics?.Density ?? 1;
		return new Point(at[0] / density, at[1] / density);
#elif IOS || MACCATALYST
		if (view.Handler?.PlatformView is not UIKit.UIView native || native.Window?.Screen is not { } screen)
		{
			return null;
		}

		CoreGraphics.CGPoint at = native.ConvertPointToCoordinateSpace(CoreGraphics.CGPoint.Empty, screen.CoordinateSpace);
		return new Point(at.X, at.Y);
#elif WINDOWS
		if (view.Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement native || native.XamlRoot?.Content is not { } root)
		{
			return null;
		}

		try
		{
			Windows.Foundation.Point at = native.TransformToVisual(root).TransformPoint(new Windows.Foundation.Point(0, 0));
			return new Point(at.X, at.Y);
		}
		catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.Runtime.InteropServices.COMException)
		{
			// no-fallback: the element left the visual tree between the check and the call; the tour treats null as "cannot locate" and leaves no layer up
			return null;
		}
#else
		return null;
#endif
	}

	/// <summary>The top-left of <paramref name="child"/> in <paramref name="host"/>'s coordinates, or null while either has no native view yet or is not attached to a window.</summary>
	internal static Point? Of(View child, View host)
	{
#if ANDROID
		if (child.Handler?.PlatformView is not Android.Views.View nativeChild || host.Handler?.PlatformView is not Android.Views.View nativeHost
			|| !nativeChild.IsAttachedToWindow || !nativeHost.IsAttachedToWindow) // a detached view reports 0,0 on screen
		{
			return null;
		}

		int[] childAt = new int[2];
		int[] hostAt = new int[2];
		nativeChild.GetLocationOnScreen(childAt);
		nativeHost.GetLocationOnScreen(hostAt);
		double density = nativeChild.Resources?.DisplayMetrics?.Density ?? 1;
		return new Point((childAt[0] - hostAt[0]) / density, (childAt[1] - hostAt[1]) / density);
#elif IOS || MACCATALYST
		if (child.Handler?.PlatformView is not UIKit.UIView nativeChild || host.Handler?.PlatformView is not UIKit.UIView nativeHost
			|| nativeChild.Window is null || nativeHost.Window is null) // no common window: the conversion is undefined
		{
			return null;
		}

		CoreGraphics.CGPoint at = nativeChild.ConvertPointToView(CoreGraphics.CGPoint.Empty, nativeHost);
		return new Point(at.X, at.Y);
#elif WINDOWS
		if (child.Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement nativeChild || host.Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement nativeHost
			|| nativeChild.XamlRoot is null || nativeHost.XamlRoot is null) // not in a loaded visual tree
		{
			return null;
		}

		try
		{
			Windows.Foundation.Point at = nativeChild.TransformToVisual(nativeHost).TransformPoint(new Windows.Foundation.Point(0, 0));
			return new Point(at.X, at.Y);
		}
		catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.Runtime.InteropServices.COMException)
		{
			// no-fallback: the two elements left the shared visual tree (or a recycled cell failed the transform) between the check and the call; the caller treats null as "cannot locate" and closes the tip unread
			return null;
		}
#else
		return null;
#endif
	}
}
