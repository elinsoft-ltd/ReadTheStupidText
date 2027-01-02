using DinoReader.Core;
using DinoReader.Resources.Strings;

namespace DinoReader;

/// <summary>
/// Slice 826 part A: the phone's own box for face or fingerprint and for its own code. The shared part keeps the visit guard (every box runs in <see cref="ExternalActivityGuard.RunSheetAsync"/>, so it never counts as leaving the app)
/// and the remembered "trusted" stamp; each platform file answers the four <c>Platform*</c> calls. Dino never sees or stores a face or a fingerprint: the stamp is the phone's own opaque value for the set of saved faces and fingers.
/// </summary>
internal sealed partial class DeviceUnlockService(ExternalActivityGuard guard) : IDeviceUnlock
{
	/// <summary>Preferences key of the trusted stamp; a reinstall clears it (an uninstall clears Preferences), so a fresh install trusts whatever is saved.</summary>
	internal const string TrustedStampKey = "dino.deviceunlock.trusted";

	public Task<DeviceUnlockState> GetStateAsync() => PlatformStateAsync();

	public Task<DeviceUnlockResult> AskBiometricAsync() => DeviceUnlockRunner.RunAsync(guard.RunSheetAsync, PlatformAskBiometricAsync, TraceFault);

	public Task<DeviceUnlockResult> AskPhoneCodeAsync(bool newPasscode = false) => DeviceUnlockRunner.RunAsync(guard.RunSheetAsync, () => PlatformAskPhoneCodeAsync(CodeTitle(newPasscode)), TraceFault);

	// Slice 826 part D: the words Dino puts in the phone's own boxes, in the app's language.
	private static string FaceTitle => AppResources.Gate_UnlockDino;

	private static string CodeLine => AppResources.Gate_PhoneCodeAsk;

	private static string CodeTitle(bool newPasscode) => newPasscode ? AppResources.Gate_NewPasscode : AppResources.Gate_UnlockDino;

	// A box that threw shows only "Error" to the caller; the reason stays on this device, for whoever reads a Debug or test build (no personal data, not sent anywhere).
	private static void TraceFault(Exception ex)
	{
		string line = $"[DeviceUnlock] box fault {ex.GetType().Name} 0x{ex.HResult:X8}: {ex.Message.ReplaceLineEndings(" ")}";
#if WINDOWS
		WindowTrace.Write(line); // window-trace.log: the VM runs a Release test package, where Debug output is invisible
#elif DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(line); // tag RTST-TEST, beside the hook's answers
#endif
	}

	public async Task<bool> ChangedSinceTrustedAsync()
	{
		string? trusted = Preferences.Default.Get<string?>(TrustedStampKey, null);
		return DeviceUnlockRules.Changed(trusted, await PlatformStampAsync());
	}

	public async Task TrustCurrentAsync()
	{
		string? stamp = await PlatformTrustAsync();
		if (stamp is null)
		{
			Preferences.Default.Remove(TrustedStampKey); // the phone cannot tell: nothing to compare later
			return;
		}

		Preferences.Default.Set(TrustedStampKey, stamp);
	}

	private partial Task<DeviceUnlockState> PlatformStateAsync();

	private partial Task<DeviceUnlockResult> PlatformAskBiometricAsync();

	private partial Task<DeviceUnlockResult> PlatformAskPhoneCodeAsync(string title);

	/// <summary>The phone's stamp of the saved faces and fingers now, or null when the phone cannot tell.</summary>
	private partial Task<string?> PlatformStampAsync();

	/// <summary>Makes the current set the trusted one (Android makes a fresh key) and returns its stamp, or null when the phone cannot tell.</summary>
	private partial Task<string?> PlatformTrustAsync();
}
