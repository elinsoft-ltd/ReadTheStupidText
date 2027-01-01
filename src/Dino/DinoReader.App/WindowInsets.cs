namespace DinoReader;

/// <summary>The room the system's bars and a notch take at the window's four sides, in dp (Slice 794). Read from the window itself, so the answer is the same whether or not a page keeps clear of them.</summary>
internal static class WindowInsets
{
	/// <summary>The insets of the window <paramref name="view"/> is in; zero while it is in none, and on Windows.</summary>
	public static Thickness Of(VisualElement view)
	{
#if IOS
		return (view.Handler?.PlatformView as UIKit.UIView)?.Window?.SafeAreaInsets is { } sides
			? new Thickness((double)sides.Left, (double)sides.Top, (double)sides.Right, (double)sides.Bottom)
			: Thickness.Zero;
#elif ANDROID
		if (view.Handler?.PlatformView is not Android.Views.View native)
		{
			return Thickness.Zero;
		}

		int bars = AndroidX.Core.View.WindowInsetsCompat.Type.SystemBars() | AndroidX.Core.View.WindowInsetsCompat.Type.DisplayCutout();
		double density = native.Resources?.DisplayMetrics?.Density ?? 1;
		return AndroidX.Core.View.ViewCompat.GetRootWindowInsets(native)?.GetInsets(bars) is { } sides
			? new Thickness(sides.Left / density, sides.Top / density, sides.Right / density, sides.Bottom / density)
			: Thickness.Zero;
#else
		return Thickness.Zero;
#endif
	}
}
