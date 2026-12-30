using System.Runtime.CompilerServices;
using Microsoft.UI.Dispatching;

namespace DinoReader.WinUI;

/// <summary>
/// Slice 764 item 2: our own entry point (the project defines <c>DISABLE_XAML_GENERATED_MAIN</c>), so a second start can end before it builds anything.
/// It stays a synchronous <c>[STAThread]</c> method: after an <c>await</c> the rest would run on a thread-pool thread and the app would start off the STA thread.
/// The start picture comes first (item 6). The body after the check is what the generated Main did: <c>InitializeComWrappers</c>, then <c>Application.Start</c> with a <see cref="DispatcherQueueSynchronizationContext"/>.
/// </summary>
public static class Program
{
	[STAThread]
	public static void Main()
	{
		StartMarks.Mark("main");
		StartPicture.Show(); // Slice 764 item 6: before any type of the Windows App SDK is loaded, since that loading is the wait
		try
		{
			RunApp();
		}
		finally
		{
			StartPicture.Close();
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void RunApp()
	{
		// Its own method, never inlined: Main would otherwise load the app's own assemblies before its first line runs.
		WinRT.ComWrappersSupport.InitializeComWrappers();
		if (!SingleInstanceHost.ShouldRun())
		{
			return;
		}

		StartMarks.Mark("should-run");
		Microsoft.UI.Xaml.Application.Start(_ =>
		{
			StartMarks.Mark("app-start");
			SingleInstanceHost.UiThreadReady();
			var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
			SynchronizationContext.SetSynchronizationContext(context);
			new App();
		});
	}
}
