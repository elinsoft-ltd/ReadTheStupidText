using DinoReader.Core;
using DinoReader.Folding;
using Foundation;
using UIKit;

namespace DinoReader;

/// <summary>
/// The UIKit scene delegate (Slice 379 part B): apps built with the iOS 27 SDK must use the scene lifecycle (MT7199). MAUI forwards the scene
/// events to its cross-platform Window lifecycle itself; Slice 403 adds only the fold state (a size change keeps the MAUI pages and the reading session, as the scene stays). The registered name must equal the
/// <c>UISceneDelegateClassName</c> in <c>Info.plist</c>.
/// </summary>
[Register(SceneDelegate.RegisteredName)]
public class SceneDelegate : MauiUISceneDelegate
{
	public const string RegisteredName = "SceneDelegate";

	public override void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions connectionOptions)
	{
		base.WillConnect(scene, session, connectionOptions);
		IosFoldAdapter.Update(scene);
		IosSystemTheme.Check(); // Slice 646 item 7: a launch in the other style than the last one seen
		ObserveSceneStates();
	}

	// Review 1 #8: the scene's bounds can be zero or stale in WillConnect, and the old size callback is deprecated from iOS 26 (it may not fire there), so the size is read again whenever the scene becomes active or comes back.
	// A fold or unfold, a Split View change and a rotation each pass through one of these on every iOS version.
	private void ObserveSceneStates()
	{
		_observers =
		[
			UIScene.Notifications.ObserveDidActivate((_, e) => { IosFoldAdapter.Update(e.Notification.Object as UIScene); IosSystemTheme.Check(); }),
			UIScene.Notifications.ObserveWillEnterForeground((_, e) => { IosFoldAdapter.Update(e.Notification.Object as UIScene); IosSystemTheme.Check(); }),
		];
	}

	private NSObject[]? _observers;

	// iOS 26 and later: the replacement for the size callback below (UIWindowSceneDelegate.DidUpdateEffectiveGeometry).
	[Export("windowScene:didUpdateEffectiveGeometry:")]
	public void DidUpdateEffectiveGeometry(UIWindowScene windowScene, UIWindowSceneGeometry previousEffectiveGeometry) =>
		IosFoldAdapter.Update(windowScene);

	// iOS before 26: the size callback (deprecated from iOS 26, where the geometry callback above runs instead).
	// MauiUISceneDelegate already declares this callback (MAUI's own window handling), so it is overridden and the base runs first, never hidden by a second export.
	public override void DidUpdateCoordinateSpace(UIWindowScene windowScene, IUICoordinateSpace previousCoordinateSpace, UIInterfaceOrientation previousInterfaceOrientation, UITraitCollection previousTraitCollection)
	{
		base.DidUpdateCoordinateSpace(windowScene, previousCoordinateSpace, previousInterfaceOrientation, previousTraitCollection);
		IosFoldAdapter.Update(windowScene);
		IosSystemTheme.Check(); // Slice 646 item 7: the callback also reports a trait change, which is how a light/dark switch arrives while the app is open
	}
}
