using DinoReader.Core;
using Windows.Security.Credentials.UI;
using WinRT;
using WinRT.Interop;

namespace DinoReader;

// Slice 826 part A: Windows Hello (face, fingerprint or PIN). Windows does not tell an app which was used, so there is no "changed" answer (owner's answer 2027-01-01): the stamp is always null.
internal sealed partial class DeviceUnlockService
{
	// IUserConsentVerifierInterop (below) is the window-owned variant of UserConsentVerifier.RequestVerificationAsync, for a desktop app; the riid names the async operation it returns.
	private static readonly Guid AsyncOperationIid = typeof(Windows.Foundation.IAsyncOperation<UserConsentVerificationResult>).GUID;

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
		IntPtr hwnd = WindowNative.GetWindowHandle(Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView as Microsoft.UI.Xaml.Window ?? throw new InvalidOperationException("no window for Hello"));
		IUserConsentVerifierInterop interop = UserConsentVerifier.As<IUserConsentVerifierInterop>();
		var operation = interop.RequestVerificationForWindowAsync(hwnd, "Unlock Dino", AsyncOperationIid);
		UserConsentVerificationResult result = await operation;
		BringWindowBack(hwnd);
		return DeviceUnlockRules.FromWindowsVerification(result.ToString());
	}

	// The box only deactivates the window; the probe saw it not regain focus within 4 seconds, so put it back in front.
	private static void BringWindowBack(IntPtr hwnd) => SetForegroundWindow(hwnd);

	[System.Runtime.InteropServices.DllImport("user32.dll")]
	[return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
	private static extern bool SetForegroundWindow(IntPtr hwnd);

	[System.Runtime.InteropServices.Guid("39E050C3-4E74-441A-8DC0-B81104DF949C")]
	[System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIInspectable)]
	private interface IUserConsentVerifierInterop
	{
		Windows.Foundation.IAsyncOperation<UserConsentVerificationResult> RequestVerificationForWindowAsync(IntPtr appWindow, [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.HString)] string message, in Guid riid);
	}
}
