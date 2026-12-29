using DinoReader.Core;
using UIKit;

namespace DinoReader.Folding;

/// <summary>
/// Slice 403 item 2 (iOS): Apple has published no fold geometry for the iPhone Duo (checked 2026-11-16), so the scene's size in points decides (<see cref="FoldLayout.IosScreenOf"/>) and the gutter is the middle of
/// an inner-screen window (<see cref="FoldLayout.IosGutterOf"/>), which every drawn inner screen shows. Xcode's Duo safe areas replace the guesses when it exists. Debug log: <c>[Fold] state</c>.
/// </summary>
internal static class IosFoldAdapter
{
	private static bool _reported;

	public static void Update(UIScene? scene)
	{
		if (scene is not UIWindowScene windowScene || UIDevice.CurrentDevice.UserInterfaceIdiom != UIUserInterfaceIdiom.Phone)
		{
			return;
		}

#pragma warning disable CA1422 // CoordinateSpace is obsoleted on iOS 26; EffectiveGeometry.CoordinateSpace is its replacement (compiler message), used from iOS 26 on
		CoreGraphics.CGRect bounds = OperatingSystem.IsIOSVersionAtLeast(26) ? windowScene.EffectiveGeometry.CoordinateSpace.Bounds : windowScene.CoordinateSpace.Bounds;
#pragma warning restore CA1422
		FoldScreen screen = FoldLayout.IosScreenOf(bounds.Width, bounds.Height);
		FoldGutter? gutter = FoldLayout.IosGutterOf(screen, bounds.Width);
		if (!screen.IsFoldable && _reported)
		{
			return; // review 2 #6, the twin of Android's SetNoneOnce: a plain screen is published once, so a later activate or foreground never overwrites what the Debug fold-state hook set on a plain simulator
		}

		_reported = true;
		FoldState.Set(screen, gutter, FillsDisplay(bounds));
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Fold] state device={screen.Device} inner={screen.IsInner} gutter={(gutter is { } g ? $"{g.X:0.#}/{g.Width:0.#}" : "none")}");
#endif
	}

	// Slice 714: a Split View half has the outer screen's shape, so only the display's size tells the two apart.
	private static bool FillsDisplay(CoreGraphics.CGRect bounds)
	{
		Microsoft.Maui.Devices.DisplayInfo display = Microsoft.Maui.Devices.DeviceDisplay.Current.MainDisplayInfo;
		return FoldLayout.FillsDisplay(bounds.Width, bounds.Height, display.Width / display.Density, display.Height / display.Density);
	}
}
