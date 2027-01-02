using System.Runtime.InteropServices;
using DinoReader.Core;
using Windows.Security.Credentials.UI;
using WinRT.Interop;

namespace DinoReader;

// Slice 826 part A: Windows Hello (face, fingerprint or PIN). Windows does not tell an app which was used, so there is no "changed" answer (owner's answer 2027-01-01): the stamp is always null.
// The window-owned ask is the Windows SDK's own UserConsentVerifierInterop: a hand-written interop threw before any box opened (VM run, 2027-01-02).
internal sealed partial class DeviceUnlockService
{
	private partial async Task<DeviceUnlockState> PlatformStateAsync()
	{
		UserConsentVerifierAvailability availability = await UserConsentVerifier.CheckAvailabilityAsync();
		return DeviceUnlockRules.WindowsState(availability.ToString());
	}

	private partial Task<DeviceUnlockResult> PlatformAskBiometricAsync() => AskHelloAsync();

	private partial Task<DeviceUnlockResult> PlatformAskPhoneCodeAsync() => AskHelloAsync(); // the same Hello box: it takes the PIN too

	private partial Task<string?> PlatformStampAsync() => Task.FromResult<string?>(null);

	private partial Task<string?> PlatformTrustAsync() => Task.FromResult<string?>(null);

	private static async Task<DeviceUnlockResult> AskHelloAsync()
	{
		if (Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView is not Microsoft.UI.Xaml.Window window)
		{
			return DeviceUnlockResult.Error;
		}

		IntPtr hwnd = WindowNative.GetWindowHandle(window);
		UserConsentVerificationResult result = await UserConsentVerifierInterop.RequestVerificationForWindowAsync(hwnd, "Unlock Dino");
		SetForegroundWindow(hwnd); // the box only deactivates the window; the probe saw it not regain focus within 4 seconds
		return DeviceUnlockRules.FromWindowsVerification(result.ToString());
	}

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool SetForegroundWindow(IntPtr hwnd);
}
