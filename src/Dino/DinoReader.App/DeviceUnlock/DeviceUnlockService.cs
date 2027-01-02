using DinoReader.Core;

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

	public Task<DeviceUnlockResult> AskBiometricAsync() => DeviceUnlockRunner.RunAsync(guard.RunSheetAsync, PlatformAskBiometricAsync);

	public Task<DeviceUnlockResult> AskPhoneCodeAsync() => DeviceUnlockRunner.RunAsync(guard.RunSheetAsync, PlatformAskPhoneCodeAsync);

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

	private partial Task<DeviceUnlockResult> PlatformAskPhoneCodeAsync();

	/// <summary>The phone's stamp of the saved faces and fingers now, or null when the phone cannot tell.</summary>
	private partial Task<string?> PlatformStampAsync();

	/// <summary>Makes the current set the trusted one (Android makes a fresh key) and returns its stamp, or null when the phone cannot tell.</summary>
	private partial Task<string?> PlatformTrustAsync();
}
