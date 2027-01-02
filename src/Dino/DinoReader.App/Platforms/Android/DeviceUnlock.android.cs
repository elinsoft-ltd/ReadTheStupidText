using Android.App;
using Android.Content;
using Android.Hardware.Fingerprints;
using Android.OS;
using Android.Security.Keystore;
using AndroidX.Biometric;
using AndroidX.Core.Content;
using AndroidX.Fragment.App;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Java.Security;
using Javax.Crypto;

namespace DinoReader;

// Slice 826 part A: BiometricPrompt (androidx.biometric, direct) for face or fingerprint and, from Android 11, for the phone's own code;
// on Android 9 and 10 the older confirm-device-credential screen asks for the code (probe A1: the prompt's code mix breaks there).
// Android 9 and 10 cannot ask "the code only": that screen also takes a saved finger (slice file, A1 design).
internal sealed partial class DeviceUnlockService
{
	private const int ConfirmRequestCode = 4826;
	private const string KeyAlias = "dino.deviceunlock.trust";
	private const string OkStamp = "key-ok";
	private const string InvalidStamp = "key-invalid";

	private static TaskCompletionSource<int>? _confirmPending;

	/// <summary>Called by <see cref="MainActivity"/> with every activity result; only the confirm-credential screen's own completes.</summary>
#pragma warning disable CS0618
	public static void HandleActivityResult(int requestCode, Result resultCode)
#pragma warning restore CS0618
	{
		if (requestCode == ConfirmRequestCode)
		{
			_confirmPending?.TrySetResult(resultCode == Result.Ok ? -1 : 0);
		}
	}

	private static int Api => (int)Build.VERSION.SdkInt;

	private partial Task<DeviceUnlockState> PlatformStateAsync()
	{
		Context context = Android.App.Application.Context;
		int weak = BiometricManager.From(context).CanAuthenticate(BiometricManager.Authenticators.BiometricWeak);
		bool fingers = Api < DeviceUnlockRules.CanAuthenticateFromApi && HasFingerprintsOnApi28(context);
		bool saved = DeviceUnlockRules.AndroidBiometricSaved(Api, fingers, weak);
		bool hasCode = DeviceUnlockRules.AndroidHasCode(IsDeviceSecure(context));
		return Task.FromResult(new DeviceUnlockState(saved, DeviceUnlockRules.NameFor(DeviceUnlockPlatform.Android, saved), hasCode));
	}

	private static bool IsDeviceSecure(Context context) => (context.GetSystemService(Context.KeyguardService) as KeyguardManager)?.IsDeviceSecure ?? false;

#pragma warning disable CA1416, CA1422, CS0618 // FingerprintManager, obsoleted from API 28, is still the API 28 answer the probe chose; only called there
	private static bool HasFingerprintsOnApi28(Context context) =>
		(context.GetSystemService(Context.FingerprintService) as FingerprintManager)?.HasEnrolledFingerprints ?? false;
#pragma warning restore CA1416, CA1422, CS0618

	private partial Task<DeviceUnlockResult> PlatformAskBiometricAsync()
	{
		BiometricPrompt.PromptInfo info = new BiometricPrompt.PromptInfo.Builder()
			.SetTitle(FaceTitle)!
			.SetNegativeButtonText(AppResources.Common_Cancel)!
			.SetAllowedAuthenticators(BiometricManager.Authenticators.BiometricWeak)!
			.SetConfirmationRequired(false)!
			.Build();
		return PromptAsync(info);
	}

	private partial Task<DeviceUnlockResult> PlatformAskPhoneCodeAsync(string title)
	{
		if (DeviceUnlockRules.CodeCallFor(Api) == DeviceUnlockRules.AndroidCodeCall.ConfirmCredentialScreen)
		{
			return ConfirmCredentialAsync(title);
		}

		BiometricPrompt.PromptInfo info = new BiometricPrompt.PromptInfo.Builder()
			.SetTitle(title)!
			.SetSubtitle(CodeLine)!
			.SetAllowedAuthenticators(BiometricManager.Authenticators.DeviceCredential)!
			.Build();
		return PromptAsync(info);
	}

	private static Task<DeviceUnlockResult> PromptAsync(BiometricPrompt.PromptInfo info)
	{
		if (Platform.CurrentActivity is not FragmentActivity activity)
		{
			return Task.FromResult(DeviceUnlockResult.Error);
		}

		var done = new TaskCompletionSource<DeviceUnlockResult>(TaskCreationOptions.RunContinuationsAsynchronously);
		var callback = new PromptCallback(done);
		activity.RunOnUiThread(() => StartPrompt(activity, info, callback, done));
		return done.Task;
	}

	// A prompt that cannot start (the fragment manager already saved its state, or the library threw) ends the ask at once: a task no callback ever completes would hold the visit guard open for good.
	private static void StartPrompt(FragmentActivity activity, BiometricPrompt.PromptInfo info, PromptCallback callback, TaskCompletionSource<DeviceUnlockResult> done)
	{
		try
		{
			if (activity.SupportFragmentManager is not { IsStateSaved: false } || ContextCompat.GetMainExecutor(activity) is not { } executor)
			{
				done.TrySetResult(DeviceUnlockResult.Error);
				return;
			}

			new BiometricPrompt(activity, executor, callback).Authenticate(info);
		}
		catch (Java.Lang.Exception)
		{
			// no-fallback: the phone's box could not open; the caller gets Error and offers another way
			done.TrySetResult(DeviceUnlockResult.Error);
		}
	}

	private static async Task<DeviceUnlockResult> ConfirmCredentialAsync(string title)
	{
		Activity? activity = Platform.CurrentActivity;
#pragma warning disable CA1422 // obsoleted from API 29, but the probe chose this screen for the phone's code on API 28 and 29; only reached there
		Intent? intent = (activity?.GetSystemService(Context.KeyguardService) as KeyguardManager)?.CreateConfirmDeviceCredentialIntent(title, CodeLine);
#pragma warning restore CA1422
		if (activity is null || intent is null)
		{
			return DeviceUnlockResult.NotAvailable; // no phone code
		}

		_confirmPending?.TrySetResult(0);
		var pending = _confirmPending = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
#pragma warning disable CS0618
		activity.StartActivityForResult(intent, ConfirmRequestCode);
#pragma warning restore CS0618
		return DeviceUnlockRules.FromAndroidConfirmScreen(await pending.Task.ConfigureAwait(true));
	}

	// "A face or finger was added or changed": a Keystore key that needs a strong biometric and is invalidated by a new enrolment (slice file, A1). No key possible (no finger saved, a weak face only): null, trusted.
	private partial Task<string?> PlatformStampAsync() => Task.FromResult(KeyStamp());

	private partial Task<string?> PlatformTrustAsync()
	{
		DeleteKey();
		return Task.FromResult(CreateKey() ? OkStamp : null);
	}

	private static string? KeyStamp()
	{
		try
		{
			KeyStore store = OpenStore();
			if (!store.ContainsAlias(KeyAlias))
			{
				return null;
			}

			var key = store.GetKey(KeyAlias, null) as ISecretKey;
			Cipher cipher = Cipher.GetInstance("AES/CBC/PKCS7Padding")!;
			cipher.Init(CipherMode.EncryptMode, key); // throws KeyPermanentlyInvalidatedException once a finger was added or all were removed
			return OkStamp;
		}
		catch (KeyPermanentlyInvalidatedException)
		{
			// no-fallback: this is the expected answer "a face or finger was added", not a failure
			return InvalidStamp;
		}
		catch (Java.Lang.Exception)
		{
			// no-fallback: a key that cannot be read means the phone cannot tell, and an unknown change is trusted, never a lock-out
			return null;
		}
	}

	private static bool CreateKey()
	{
		if (Api < DeviceUnlockRules.CanAuthenticateFromApi && !HasFingerprintsOnApi28(Android.App.Application.Context))
		{
			return false; // creating the key with nothing saved throws (probe A1)
		}

		try
		{
			KeyGenerator generator = KeyGenerator.GetInstance(KeyProperties.KeyAlgorithmAes, "AndroidKeyStore")!;
			generator.Init(new KeyGenParameterSpec.Builder(KeyAlias, KeyStorePurpose.Encrypt | KeyStorePurpose.Decrypt)
				.SetBlockModes(KeyProperties.BlockModeCbc)!
				.SetEncryptionPaddings(KeyProperties.EncryptionPaddingPkcs7)!
				.SetUserAuthenticationRequired(true)!
				.SetInvalidatedByBiometricEnrollment(true)!
				.Build());
			generator.GenerateKey();
			return true;
		}
		catch (Java.Lang.Exception)
		{
			// no-fallback: no key possible (no finger saved, a weak face only) is "cannot tell", which is trusted
			return false;
		}
	}

	private static void DeleteKey()
	{
		try
		{
			OpenStore().DeleteEntry(KeyAlias);
		}
		catch (Java.Lang.Exception)
		{
			// no-fallback: nothing to delete, or the store is unreadable; a new key replaces it anyway
		}
	}

	private static KeyStore OpenStore()
	{
		KeyStore store = KeyStore.GetInstance("AndroidKeyStore")!;
		store.Load(null);
		return store;
	}

	private sealed class PromptCallback(TaskCompletionSource<DeviceUnlockResult> done) : BiometricPrompt.AuthenticationCallback
	{
		public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult result) => done.TrySetResult(DeviceUnlockResult.Matched);

		public override void OnAuthenticationError(int errorCode, Java.Lang.ICharSequence errString) => done.TrySetResult(DeviceUnlockRules.FromAndroidError(errorCode));

		// a wrong finger: the prompt stays open and keeps asking, so nothing ends here
		public override void OnAuthenticationFailed()
		{
		}
	}
}
