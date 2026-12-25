using DinoReader.Core;
using UIKit;

namespace DinoReader;

internal static partial class RecordSwipeBack
{
	private static bool? _edgeBefore; // review 2 #2: each gesture's value from before this page switched it off; null while it is not switched off by us
	private static bool? _contentBefore;
	private static readonly SwipeBackHolds _holds = new();
	private static UINavigationController? _disabledOn; // review 3 #4: the controller the gestures were switched off on, so giving them back never depends on what is on top

	static partial void ApplyPlatform(bool allowed) => MainThread.BeginInvokeOnMainThread(() =>
	{
		_holds.SetFull(!allowed);
		Sync();
	});

	static partial void ApplyContentPlatform(object page, bool held) => MainThread.BeginInvokeOnMainThread(() =>
	{
		_holds.SetContent(page, held);
		Sync();
	});

	private static void Sync()
	{
		UINavigationController? current = FindNavigationController();
		if (SwipeBackHolds.MovedAway(_disabledOn, current, _holds.AnyHeld))
		{
			ApplyTo(_disabledOn!, allowEdge: true, allowContent: true); // review 4 #1: the root was replaced, the old controller gets its values back
		}

		UINavigationController? nav = SwipeBackHolds.Target(_disabledOn, current, _holds.AnyHeld);
		if (nav is null)
		{
			return;
		}

		ApplyTo(nav, !_holds.EdgeOff, !_holds.ContentOff);
	}

	private static void ApplyTo(UINavigationController nav, bool allowEdge, bool allowContent)
	{
		Apply(nav.InteractivePopGestureRecognizer, ref _edgeBefore, allowEdge);
		if (OperatingSystem.IsIOSVersionAtLeast(26) || OperatingSystem.IsMacCatalystVersionAtLeast(26))
		{
			Apply(nav.InteractiveContentPopGestureRecognizer, ref _contentBefore, allowContent); // iOS 26 also pops on a swipe from the middle of the screen
		}

		_disabledOn = _edgeBefore is null && _contentBefore is null ? null : nav;
	}

	// Walks the key window's root and everything presented over it, and takes the first navigation controller on the way (an alert or a modal on top does not hide it).
	private static UINavigationController? FindNavigationController()
	{
		UIViewController? current = UIApplication.SharedApplication.ConnectedScenes
			.OfType<UIWindowScene>()
			.SelectMany(scene => scene.Windows)
			.FirstOrDefault(w => w.IsKeyWindow)?.RootViewController;
		UINavigationController? found = null;
		while (current is not null)
		{
			found ??= current as UINavigationController ?? current.ChildViewControllers.OfType<UINavigationController>().FirstOrDefault();
			current = current.PresentedViewController;
		}

		return found;
	}

	private static void Apply(UIGestureRecognizer? gesture, ref bool? before, bool allowed)
	{
		if (gesture is null)
		{
			return;
		}

		if (!allowed)
		{
			before ??= gesture.Enabled;
			gesture.Enabled = false;
		}
		else if (before is { } was)
		{
			gesture.Enabled = was; // give back what was there, never force it on for other pages
			before = null;
		}
	}
}
