using UIKit;

namespace DinoReader;

internal static partial class RecordSwipeBack
{
	private static bool? _before; // review 2 #2: the gesture's value from before this page switched it off; null while it is not switched off by us
	private static UINavigationController? _disabledOn; // review 3 #4: the controller the gesture was switched off on, so giving it back never depends on what is on top

	static partial void ApplyPlatform(bool allowed) => MainThread.BeginInvokeOnMainThread(() =>
	{
		UINavigationController? nav = allowed && _disabledOn is not null ? _disabledOn : FindNavigationController();
		if (nav?.InteractivePopGestureRecognizer is { } gesture)
		{
			Apply(nav, gesture, allowed);
		}
	});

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

	private static void Apply(UINavigationController nav, UIGestureRecognizer gesture, bool allowed)
	{
		if (!allowed)
		{
			_before ??= gesture.Enabled;
			_disabledOn = nav;
			gesture.Enabled = false;
		}
		else if (_before is { } before)
		{
			gesture.Enabled = before; // give back what was there, never force it on for other pages
			_before = null;
			_disabledOn = null;
		}
	}
}
