using Microsoft.UI.Dispatching;

namespace DinoReader.WinUI;

/// <summary>
/// Slice 764 item 2: our own entry point (the project defines <c>DISABLE_XAML_GENERATED_MAIN</c>), so a second start can end before it builds anything.
/// It stays a synchronous <c>[STAThread]</c> method: after an <c>await</c> the rest would run on a thread-pool thread and the app would start off the STA thread.
/// The body after the check is what the generated Main did: <c>InitializeComWrappers</c>, then <c>Application.Start</c> with a <see cref="DispatcherQueueSynchronizationContext"/>.
/// </summary>
public static class Program
{
	[STAThread]
	public static void Main()
	{
		WinRT.ComWrappersSupport.InitializeComWrappers();
		if (!SingleInstanceHost.ShouldRun())
		{
			return;
		}

		Microsoft.UI.Xaml.Application.Start(_ =>
		{
			SingleInstanceHost.UiThreadReady();
			var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
			SynchronizationContext.SetSynchronizationContext(context);
			new App();
		});
	}
}
