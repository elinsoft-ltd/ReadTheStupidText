using DinoReader.Core;
using UIKit;

namespace DinoReader.Folding;

/// <summary>
/// Slice 403 item 2 (iOS): Apple has published no fold geometry for the iPhone Duo (checked 2026-11-16), so the scene's size in points decides (<see cref="FoldLayout.IosScreenOf"/>) and the gutter is the middle of
/// an inner-screen window (<see cref="FoldLayout.IosGutterOf"/>), which every drawn inner screen shows. Xcode's Duo safe areas replace the guesses when it exists. Debug log: <c>[Fold] state</c>.
/// </summary>
internal static class IosFoldAdapter
{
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
		FoldState.Set(screen, gutter);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Fold] state device={screen.Device} inner={screen.IsInner} gutter={(gutter is { } g ? $"{g.X:0.#}/{g.Width:0.#}" : "none")}");
#endif
	}
}
