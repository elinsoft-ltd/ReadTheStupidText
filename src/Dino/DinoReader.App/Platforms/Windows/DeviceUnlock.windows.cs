using System.Runtime.InteropServices;
using DinoReader.Core;
using Windows.Security.Credentials.UI;
using WinRT.Interop;

namespace DinoReader;

// Slice 826 part A: Windows Hello (face, fingerprint or PIN). Windows does not tell an app which was used, so there is no "changed" answer (owner's answer 2027-01-01): the stamp is always null.
// The window-owned ask is the Windows SDK's own UserConsentVerifierInterop: a hand-written interop threw before any box opened (VM run, 2027-01-02).
internal sealed partial class DeviceUnlockService
{
	private const int FrontAttempts = 20;
	private const int FrontHeldChecks = 3; // the box may still be closing at the first check
	private const int FrontCheckMilliseconds = 100;
	private const int ClassNameLength = 256;

	private partial async Task<DeviceUnlockState> PlatformStateAsync()
	{
		UserConsentVerifierAvailability availability = await UserConsentVerifier.CheckAvailabilityAsync();
		return DeviceUnlockRules.WindowsState(availability.ToString());
	}

	private partial Task<DeviceUnlockResult> PlatformAskBiometricAsync() => AskHelloAsync(FaceTitle);

	private partial Task<DeviceUnlockResult> PlatformAskPhoneCodeAsync(string title) => AskHelloAsync(title); // the same Hello box: it takes the PIN too

	private partial Task<string?> PlatformStampAsync() => Task.FromResult<string?>(null);

	private partial Task<string?> PlatformTrustAsync() => Task.FromResult<string?>(null);

	private static async Task<DeviceUnlockResult> AskHelloAsync(string title)
	{
		if (Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView is not Microsoft.UI.Xaml.Window window)
		{
			return DeviceUnlockResult.Error;
		}

		IntPtr hwnd = WindowNative.GetWindowHandle(window);
		bool hadFront = GetForegroundWindow() == hwnd;
		UserConsentVerificationResult result = await UserConsentVerifierInterop.RequestVerificationForWindowAsync(hwnd, title);
		await BringBackToFrontAsync(window, hwnd, hadFront);
		return DeviceUnlockRules.FromWindowsVerification(result.ToString());
	}

	// The closed box leaves the desktop in front (VM run, 2027-01-02), and Windows refuses a plain SetForegroundWindow from a process that is not in front. Ends when the window has stayed in front, when another app
	// holds the front, or after FrontAttempts checks; a window that did not get there is one trace line, never a changed answer.
	private static async Task BringBackToFrontAsync(Microsoft.UI.Xaml.Window window, IntPtr hwnd, bool hadFront)
	{
		try
		{
			int held = 0;
			for (int attempt = 0; hadFront && attempt < FrontAttempts && held < FrontHeldChecks; attempt++)
			{
				IntPtr front = GetForegroundWindow();
				held = front == hwnd ? held + 1 : 0;
				if (front != hwnd)
				{
					if (!DeviceUnlockRules.WindowsTakesFrontBack(hadFront, ProcessNameOf(front), ClassNameOf(front)))
					{
						return; // the parent went to another app
					}

					TakeFront(window, hwnd, front);
				}

				await Task.Delay(FrontCheckMilliseconds);
			}

			if (hadFront && GetForegroundWindow() != hwnd)
			{
				WindowTrace.Write("[DeviceUnlock] the window could not be brought to the front after the Hello box");
			}
		}
		catch (Exception ex)
		{
			// no-fallback: the box's answer counts whether or not the window came to the front
			TraceFault(ex);
		}
	}

	private static void TakeFront(Microsoft.UI.Xaml.Window window, IntPtr hwnd, IntPtr front)
	{
		window.Activate();
		if (SetForegroundWindow(hwnd))
		{
			return;
		}

		// refused: share the front thread's input for this one call, so this thread counts as the one in front
		uint ours = GetCurrentThreadId();
		uint theirs = GetWindowThreadProcessId(front, out _);
		if (theirs != 0 && theirs != ours && AttachThreadInput(ours, theirs, true))
		{
			BringWindowToTop(hwnd);
			SetForegroundWindow(hwnd);
			AttachThreadInput(ours, theirs, false);
		}
	}

	private static string? ProcessNameOf(IntPtr front)
	{
		if (front == IntPtr.Zero)
		{
			return null;
		}

		GetWindowThreadProcessId(front, out uint processId);
		try
		{
			using var process = System.Diagnostics.Process.GetProcessById((int)processId);
			return process.ProcessName;
		}
		catch (ArgumentException)
		{
			// no-fallback: the front window's process is gone, which is "nobody in front"
			return null;
		}
	}

	private static string ClassNameOf(IntPtr window)
	{
		char[] name = new char[ClassNameLength];
		return new string(name, 0, GetClassName(window, name, name.Length));
	}

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool SetForegroundWindow(IntPtr hwnd);

	[DllImport("user32.dll")]
	private static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool BringWindowToTop(IntPtr hwnd);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool AttachThreadInput(uint attach, uint attachTo, [MarshalAs(UnmanagedType.Bool)] bool doAttach);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassName(IntPtr hwnd, [Out] char[] name, int length);

	[DllImport("kernel32.dll")]
	private static extern uint GetCurrentThreadId();
}
