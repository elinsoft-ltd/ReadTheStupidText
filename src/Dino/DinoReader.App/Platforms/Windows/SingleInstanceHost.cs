using System.Diagnostics;
using System.Runtime.InteropServices;
using DinoReader.Core;
using Microsoft.UI.Dispatching;
using Microsoft.Windows.AppLifecycle;

namespace DinoReader;

/// <summary>
/// Slice 764 item 2 (Windows only): one Dino process and one window however often it is started. <see cref="DinoReader.WinUI.Program.Main"/> asks <see cref="ShouldRun"/> before it builds anything:
/// the first process registers the key and runs; a later one asks the owner to show its window, grants it the right to come to the front and ends, before it builds the MAUI app,
/// reads or saves a preference, writes a run marker or sends a count. The decisions are pure (<see cref="SingleInstanceRules"/>, <see cref="PendingActivation"/>); this class holds the platform calls.
/// Any failure here runs the app (a start that cannot be sure a window exists elsewhere must not end).
/// </summary>
internal static class SingleInstanceHost
{
	private const string Key = "uk.sirous.dinoreader.main-window";
	private const int RedirectWaitMilliseconds = 5000;
	private const int ShowRestore = 9; // SW_RESTORE

	private static readonly PendingActivation Pending = new();
	private static AppInstance? _owned;
	private static DispatcherQueue? _uiQueue;
	private static Microsoft.UI.Xaml.Window? _window;

	/// <summary>True when this process runs the app; false when it only handed the start to the owner and must end now. Called first thing in <c>Main</c>, on the STA thread.</summary>
	internal static bool ShouldRun()
	{
		try
		{
			AppInstance owner = AppInstance.FindOrRegisterForKey(Key);
			if (owner.IsCurrent)
			{
				Own(owner);
				return true;
			}

			return HandOver(owner) == SingleInstanceAction.Run && TakeOverFromGoneOwner();
		}
		catch (Exception)
		{
			// no-fallback: no counter exists yet at this point of the start, and a failed single-instance check must only ever open the app (SingleInstanceRules.AfterFailure)
			return SingleInstanceRules.AfterFailure() == SingleInstanceAction.Run;
		}
	}

	/// <summary>The UI thread's queue, set by <c>Main</c> inside <c>Application.Start</c>; a request that came earlier waits for the window.</summary>
	internal static void UiThreadReady() => _uiQueue = DispatcherQueue.GetForCurrentThread();

	/// <summary>Follows the MAUI window: shows a request that waited for it, and gives the key back when the window is destroyed so a start during the close still gets a window.</summary>
	internal static void Attach(Microsoft.Maui.Controls.Window window)
	{
		window.Created += (sender, _) => OnWindowCreated(sender);
		window.Destroying += (_, _) => OnWindowDestroying();
	}

	private static void Own(AppInstance owner)
	{
		_owned = owner;
		RouteToast(AppInstance.GetCurrent().GetActivatedEventArgs(), "start"); // Slice 777 part B: a start by a tap on the reminder toast
		owner.Activated += (_, e) => RouteToast(e, "redirected"); // a tap on the reminder toast that a second start handed over
		owner.Activated += (_, _) => TakeOverSecondStart(); // subscribed before Application.Start; the event's thread is not documented, so RequestShow moves to the UI queue
	}

	// Slice 777 part B: the reminder toast's launch text comes as a toast activation; it goes to the router, which waits for the window and the lock.
	private static void RouteToast(AppActivationArguments? arguments, string how)
	{
		if (arguments is null)
		{
			TraceActivation(how, "kind=null reminder=False"); // documented: null for a kind the Windows App SDK does not carry
			return;
		}

		try
		{
			bool reminder = arguments.Kind == ExtendedActivationKind.ToastNotification && arguments.Data is Windows.ApplicationModel.Activation.IToastNotificationActivatedEventArgs toast && toast.Argument == TrialReminderPlatform.TapKey;
			TraceActivation(how, $"kind={arguments.Kind} data={DataName(arguments.Data)} reminder={reminder}");
			if (reminder)
			{
				TrialReminderRouter.Receive();
			}
		}
		catch (Exception ex)
		{
			// no-fallback: an activation that cannot be read is just a start of the app; the reminder's tap is then not followed
			TraceActivation(how, $"unreadable {ex.GetType().Name} reminder=False");
		}
	}

	// Probe B1: which activation a press of the reminder really brings (no document says); only the test package writes it.
	[Conditional("DINO_TEST_BOOKS")]
	private static void TraceActivation(string how, string what) => WindowTrace.Write($"ACTIVATION {how} {what}");

	// The runtime class when the projection knows it, else the .NET type. A launch also says its text, which is where a toast press without a registered activator may end up.
	private static string DataName(object? data) => data switch
	{
		null => "none",
		Windows.ApplicationModel.Activation.ILaunchActivatedEventArgs launch => $"{data.GetType().Name} argument='{launch.Arguments}'",
		_ => data.GetType().FullName ?? "unknown",
	};

	// Activated is raised for a redirected start only, never for this process's own.
	private static void TakeOverSecondStart()
	{
		RequestShow();
		WindowTrace.Write(SingleInstanceRules.TakenOverLine); // after the request: the trace must never hold up the window
	}

	private static SingleInstanceAction HandOver(AppInstance owner)
	{
		bool redirected = false;
		try
		{
			AllowSetForegroundWindow(owner.ProcessId); // this process was just started by the user, so it may grant the owner the right to come to the front
			AppActivationArguments arguments = AppInstance.GetCurrent().GetActivatedEventArgs();
			Task redirect = Task.Run(() => owner.RedirectActivationToAsync(arguments).AsTask()); // never on the STA thread itself: it would wait for itself
			redirected = redirect.Wait(RedirectWaitMilliseconds) && !redirect.IsFaulted;
		}
		catch (Exception)
		{
			// no-fallback: a redirect that failed or timed out still ends this start while the owner lives (SingleInstanceRules.AfterRedirect); the owner shows its window when ready
		}

		return SingleInstanceRules.AfterRedirect(OwnerAlive(owner.ProcessId));
	}

	// The owner was killed or is gone: the key is released with its process, so this start registers it and runs.
	private static bool TakeOverFromGoneOwner()
	{
		AppInstance owner = AppInstance.FindOrRegisterForKey(Key);
		if (owner.IsCurrent)
		{
			Own(owner);
		}

		return true;
	}

	private static bool OwnerAlive(uint processId)
	{
		try
		{
			using Process process = Process.GetProcessById((int)processId);
			return !process.HasExited;
		}
		catch (ArgumentException)
		{
			// no-fallback: no such process any more is the answer "gone", not a failure
			return false;
		}
		catch (Exception)
		{
			// no-fallback: an owner that cannot be read counts as alive, so the second start ends rather than opening a second window
			return true;
		}
	}

	private static void RequestShow()
	{
		if (!Pending.Request())
		{
			return; // remembered: OnWindowCreated shows it
		}

		_uiQueue?.TryEnqueue(ShowWindow); // the window is ready, so the UI thread's queue exists; a queue that is shutting down has no window left to show
	}

	private static void OnWindowCreated(object? sender)
	{
		_window = (sender as Microsoft.Maui.Controls.Window)?.Handler?.PlatformView as Microsoft.UI.Xaml.Window;
		if (Pending.WindowReady())
		{
			ShowWindow();
		}
	}

	private static void OnWindowDestroying()
	{
		Pending.WindowGone();
		_window = null;
		try
		{
			_owned?.UnregisterKey(); // a start from now on is the owner of a new window, not a request to a closing process
		}
		catch (Exception)
		{
			// no-fallback: the process is closing and the key goes with it
		}
	}

	private static void ShowWindow()
	{
		if (_window is not { } window)
		{
			return;
		}

		IntPtr handle = WinRT.Interop.WindowNative.GetWindowHandle(window);
		if (IsIconic(handle))
		{
			NativeShowWindow(handle, ShowRestore);
		}

		window.Activate();
		SetForegroundWindow(handle);
	}

	[DllImport("user32.dll")]
	private static extern bool AllowSetForegroundWindow(uint processId);

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr window);

	[DllImport("user32.dll", EntryPoint = "ShowWindow")]
	private static extern bool NativeShowWindow(IntPtr window, int command);

	[DllImport("user32.dll")]
	private static extern bool IsIconic(IntPtr window);
}
