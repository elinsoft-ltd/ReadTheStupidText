using DinoReader.Core;
using DinoReader.Resources.Strings;
using Foundation;
using LocalAuthentication;
using Security;

namespace DinoReader;

// Slice 826 part A: LocalAuthentication. Face or fingerprint asks with deviceOwnerAuthenticationWithBiometrics and no fallback button;
// the phone's own code asks with a DevicePasscode access control, so a newly added face cannot stand in for the code (slice file, A1 design).
internal sealed partial class DeviceUnlockService
{
	private partial Task<DeviceUnlockState> PlatformStateAsync()
	{
		using var context = new LAContext();
		bool canNow = context.CanEvaluatePolicy(LAPolicy.DeviceOwnerAuthenticationWithBiometrics, out NSError? error);
		// A locked-out face or finger is still saved: the phone says -8, and the phone's own code unlocks it again.
		bool saved = canNow || (error is not null && DeviceUnlockRules.FromAppleError((int)error.Code) == DeviceUnlockResult.LockedOut);

		using var codeContext = new LAContext();
		bool hasCode = codeContext.CanEvaluatePolicy(LAPolicy.DeviceOwnerAuthentication, out _);
		BiometricName apple = context.BiometryType switch
		{
			LABiometryType.TouchId => BiometricName.TouchId,
			var type when OperatingSystem.IsIOSVersionAtLeast(17) && type == LABiometryType.OpticId => BiometricName.OpticId,
			_ => BiometricName.FaceId,
		};
		return Task.FromResult(new DeviceUnlockState(saved, DeviceUnlockRules.NameFor(DeviceUnlockPlatform.Ios, saved, apple), hasCode));
	}

	private partial async Task<DeviceUnlockResult> PlatformAskBiometricAsync()
	{
		using var context = new LAContext { LocalizedFallbackTitle = string.Empty, LocalizedCancelTitle = AppResources.Common_Cancel };
		if (!context.CanEvaluatePolicy(LAPolicy.DeviceOwnerAuthenticationWithBiometrics, out NSError? error))
		{
			return DeviceUnlockRules.FromAppleError((int)(error?.Code ?? (nint)(-6)));
		}

		(bool ok, NSError? failure) = await context.EvaluatePolicyAsync(LAPolicy.DeviceOwnerAuthenticationWithBiometrics, FaceTitle);
		return ok ? DeviceUnlockResult.Matched : DeviceUnlockRules.FromAppleError((int)(failure?.Code ?? (nint)(-1000)));
	}

	private partial async Task<DeviceUnlockResult> PlatformAskPhoneCodeAsync(string title)
	{
		using var control = new SecAccessControl(SecAccessible.WhenPasscodeSetThisDeviceOnly, SecAccessControlCreateFlags.DevicePasscode);
		using var context = new LAContext();
		if (!context.CanEvaluatePolicy(LAPolicy.DeviceOwnerAuthentication, out NSError? error))
		{
			return DeviceUnlockRules.FromAppleError((int)(error?.Code ?? (nint)(-5)));
		}

		// the binding has no Async form of this call; the reply comes on a queue of the framework's own
		var done = new TaskCompletionSource<DeviceUnlockResult>(TaskCreationOptions.RunContinuationsAsynchronously);
		context.EvaluateAccessControl(control, LAAccessControlOperation.UseItem, title, (ok, failure) =>
			done.TrySetResult(ok ? DeviceUnlockResult.Matched : DeviceUnlockRules.FromAppleError((int)(failure?.Code ?? (nint)(-1000)))));
		return await done.Task;
	}

	// "A face or finger was added or changed": the phone's opaque state of the saved faces and fingers (domainState.biometry.stateHash from iOS 18, else evaluatedPolicyDomainState). Dino keeps only its base64 text.
	private partial Task<string?> PlatformStampAsync()
	{
		using var context = new LAContext();
		if (!context.CanEvaluatePolicy(LAPolicy.DeviceOwnerAuthenticationWithBiometrics, out _))
		{
			return Task.FromResult<string?>(null);
		}

		NSData? state = OperatingSystem.IsIOSVersionAtLeast(18) ? context.DomainState?.Biometry?.StateHash : context.EvaluatedPolicyDomainState;
		return Task.FromResult(state?.GetBase64EncodedString(NSDataBase64EncodingOptions.None));
	}

	private partial Task<string?> PlatformTrustAsync() => PlatformStampAsync();
}
