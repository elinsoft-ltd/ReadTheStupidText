using System.Runtime.InteropServices;
using DinoReader.Core;
using Windows.Security.Credentials.UI;
using WinRT;
using WinRT.Interop;

namespace DinoReader;

// Slice 826 part A: Windows Hello (face, fingerprint or PIN). Windows does not tell an app which was used, so there is no "changed" answer (owner's answer 2027-01-01): the stamp is always null.
// The window-owned ask is the classic COM-style interop interface (IUnknown, raw pointers), the shape CsWinRT's own interop samples use; it is written without a build or run here and is checked on the Windows VM.
internal sealed partial class DeviceUnlockService
{
	private const string VerifierClass = "Windows.Security.Credentials.UI.UserConsentVerifier";

	private static readonly Guid InteropIid = new("39E050C3-4E74-441A-8DC0-B81104DF949C");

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
		UserConsentVerificationResult result = await RequestForWindowAsync(hwnd, "Unlock Dino");
		SetForegroundWindow(hwnd); // the box only deactivates the window; the probe saw it not regain focus within 4 seconds
		return DeviceUnlockRules.FromWindowsVerification(result.ToString());
	}

	private static Windows.Foundation.IAsyncOperation<UserConsentVerificationResult> RequestForWindowAsync(IntPtr hwnd, string message)
	{
		IntPtr factory = GetFactory();
		IntPtr hstring = IntPtr.Zero;
		try
		{
			Marshal.ThrowExceptionForHR(WindowsCreateString(message, message.Length, out hstring));
			var interop = (IUserConsentVerifierInterop)Marshal.GetTypedObjectForIUnknown(factory, typeof(IUserConsentVerifierInterop));
			Guid operationIid = GuidGenerator.GetIID(typeof(Windows.Foundation.IAsyncOperation<UserConsentVerificationResult>));
			Marshal.ThrowExceptionForHR(interop.RequestVerificationForWindowAsync(hwnd, hstring, ref operationIid, out IntPtr operation));
			return MarshalInterface<Windows.Foundation.IAsyncOperation<UserConsentVerificationResult>>.FromAbi(operation);
		}
		finally
		{
			if (hstring != IntPtr.Zero)
			{
				WindowsDeleteString(hstring);
			}

			Marshal.Release(factory);
		}
	}

	private static IntPtr GetFactory()
	{
		IntPtr classId = IntPtr.Zero;
		try
		{
			Marshal.ThrowExceptionForHR(WindowsCreateString(VerifierClass, VerifierClass.Length, out classId));
			Guid iid = InteropIid;
			Marshal.ThrowExceptionForHR(RoGetActivationFactory(classId, ref iid, out IntPtr factory));
			return factory;
		}
		finally
		{
			if (classId != IntPtr.Zero)
			{
				WindowsDeleteString(classId);
			}
		}
	}

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool SetForegroundWindow(IntPtr hwnd);

	[DllImport("combase.dll", ExactSpelling = true)]
	private static extern int WindowsCreateString([MarshalAs(UnmanagedType.LPWStr)] string source, int length, out IntPtr hstring);

	[DllImport("combase.dll", ExactSpelling = true)]
	private static extern int WindowsDeleteString(IntPtr hstring);

	[DllImport("combase.dll", ExactSpelling = true)]
	private static extern int RoGetActivationFactory(IntPtr activatableClassId, ref Guid iid, out IntPtr factory);

	[ComImport]
	[Guid("39E050C3-4E74-441A-8DC0-B81104DF949C")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IUserConsentVerifierInterop
	{
		// The three IInspectable methods (GetIids, GetRuntimeClassName, GetTrustLevel) come first in the table.
		[PreserveSig]
		int GetIids(out int count, out IntPtr iids);

		[PreserveSig]
		int GetRuntimeClassName(out IntPtr className);

		[PreserveSig]
		int GetTrustLevel(out int trustLevel);

		[PreserveSig]
		int RequestVerificationForWindowAsync(IntPtr appWindow, IntPtr message, ref Guid riid, out IntPtr asyncOperation);
	}
}
