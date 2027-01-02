namespace DinoReader.Core;

/// <summary>
/// Slice 819: runs work queued by an event that MAUI raises inside the Windows window's activation (<c>Window.Resumed</c>). MAUI's <c>MauiWinUIWindow.OnActivated</c> raises Resumed before it calls
/// <c>IWindow.Activated()</c>; work that lets Windows deliver a message there can let a deactivation reach <c>IWindow.Deactivated()</c> first, which throws "Window was already deactivated".
/// The work is posted to run after the activation has finished, and is skipped when the window has closed meanwhile.
/// </summary>
public static class AfterActivation
{
	/// <summary>Posts <paramref name="work"/> with <paramref name="post"/> (which must not run it inline); when it runs, it is skipped unless <paramref name="windowOpen"/> still says yes.</summary>
	public static void Run(Action<Action> post, Func<bool> windowOpen, Action work)
	{
		post(() =>
		{
			if (windowOpen())
			{
				work();
			}
		});
	}
}
