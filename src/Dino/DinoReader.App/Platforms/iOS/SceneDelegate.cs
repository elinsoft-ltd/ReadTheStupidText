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
		WatchTouches(scene);
	}

	// Slice 691: a passive recogniser on the scene's window, for the grown-up lock (see IosTouchWatcher). A presented controller (a modal page, an alert) shares this window, so its touches pass here too.
	// Called at WillConnect and again whenever the scene becomes active: a window MAUI put in place later is hooked too, and a window already watched is never hooked twice (a weak reference, so the watcher never keeps a window alive).
	private void WatchTouches(UIScene? scene)
	{
		UIWindow? window = Window ?? (scene as UIWindowScene)?.Windows.FirstOrDefault();
		if (window is null)
		{
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[Lock] touch watcher: no window yet");
#endif
			return;
		}

		if (_watchedWindow is { } known && known.TryGetTarget(out UIWindow? watched) && ReferenceEquals(watched, window))
		{
			return;
		}

		window.AddGestureRecognizer(new IosTouchWatcher());
		_watchedWindow = new WeakReference<UIWindow>(window);
	}

	private WeakReference<UIWindow>? _watchedWindow;

	// Review 1 #8: the scene's bounds can be zero or stale in WillConnect, and the old size callback is deprecated from iOS 26 (it may not fire there), so the size is read again whenever the scene becomes active or comes back.
	// A fold or unfold, a Split View change and a rotation each pass through one of these on every iOS version.
	private void ObserveSceneStates()
	{
		_observers =
		[
			UIScene.Notifications.ObserveDidActivate((_, e) => { IosFoldAdapter.Update(e.Notification.Object as UIScene); IosSystemTheme.Check(); WatchTouches(e.Notification.Object as UIScene); }),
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

/// <summary>
/// Slice 691: the window-level watcher of every touch for the grown-up lock. It never recognises anything (it stays Possible while fingers are down and fails when they lift), cancels nothing, delays nothing and
/// recognises alongside every other recogniser, so no scroll, tap or button changes. It only calls <see cref="GrownUpTouch.Observe"/>.
/// </summary>
internal sealed class IosTouchWatcher : UIGestureRecognizer
{
	public IosTouchWatcher()
	{
		CancelsTouchesInView = false;
		DelaysTouchesBegan = false;
		DelaysTouchesEnded = false;
		ShouldRecognizeSimultaneously = (_, _) => true;
	}

	public override void TouchesBegan(NSSet touches, UIEvent evt)
	{
		base.TouchesBegan(touches, evt);
		GrownUpTouch.Observe(LockTouchPhase.Down);
	}

	public override void TouchesMoved(NSSet touches, UIEvent evt)
	{
		base.TouchesMoved(touches, evt);
		GrownUpTouch.Observe(LockTouchPhase.Move);
	}

	public override void TouchesEnded(NSSet touches, UIEvent evt)
	{
		base.TouchesEnded(touches, evt);
		FinishWhenNoFingerRemains(evt);
	}

	public override void TouchesCancelled(NSSet touches, UIEvent evt)
	{
		base.TouchesCancelled(touches, evt);
		FinishWhenNoFingerRemains(evt);
	}

	// A lifted finger of a multi-touch gesture must not end the watching: the others' moves still count. Only when none is left on the screen is it an Up and does the recogniser fail, ready for the next gesture.
	private void FinishWhenNoFingerRemains(UIEvent evt)
	{
		bool fingerRemains = evt.AllTouches?.Cast<UITouch>().Any(t => t.Phase is UITouchPhase.Began or UITouchPhase.Moved or UITouchPhase.Stationary) ?? false;
		if (!fingerRemains)
		{
			GrownUpTouch.Observe(LockTouchPhase.Up);
			State = UIGestureRecognizerState.Failed;
		}
	}
}
