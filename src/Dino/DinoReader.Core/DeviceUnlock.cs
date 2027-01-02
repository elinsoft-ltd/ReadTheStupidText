namespace DinoReader.Core;

/// <summary>Which phone system asks (Slice 826 part A).</summary>
public enum DeviceUnlockPlatform
{
    Android,
    Ios,
    Windows,
}

/// <summary>The phone's own name for face or fingerprint, for the card and the buttons: "Face ID" or "Touch ID" on Apple, "Face or fingerprint" on Android, "Windows Hello" on Windows. <see cref="None"/> when nothing is saved.</summary>
public enum BiometricName
{
    None,
    FaceId,
    TouchId,
    OpticId,
    FaceOrFingerprint,
    WindowsHello,
}

/// <summary>How one box of the phone ended. Dino never sees a face or a fingerprint: only this word.</summary>
public enum DeviceUnlockResult
{
    /// <summary>The phone said yes.</summary>
    Matched,

    /// <summary>The face or finger did not match, and the box closed (or the code was wrong and the box closed).</summary>
    NotMatched,

    /// <summary>The person cancelled or went Back.</summary>
    Cancelled,

    /// <summary>Too many wrong tries: the phone locked the way out for a while.</summary>
    LockedOut,

    /// <summary>The phone cannot ask: nothing saved, no phone code, no reader, or turned off by a policy.</summary>
    NotAvailable,

    /// <summary>The box failed in some other way, or threw.</summary>
    Error,
}

/// <summary>What the phone can do now: the answer of <see cref="IDeviceUnlock.GetStateAsync"/>.</summary>
/// <param name="BiometricSaved">A face or finger is saved on this phone (Windows: Hello is set up, the PIN counts too).</param>
/// <param name="Name">The phone's own name for it; <see cref="BiometricName.None"/> when <paramref name="BiometricSaved"/> is false.</param>
/// <param name="PhoneHasCode">The phone has its own screen code (PIN, pattern, password, Hello PIN).</param>
public sealed record DeviceUnlockState(bool BiometricSaved, BiometricName Name, bool PhoneHasCode)
{
    public static readonly DeviceUnlockState Nothing = new(false, BiometricName.None, false);
}

/// <summary>
/// The phone's own box for face or fingerprint and for its own code (Slice 826 part A). LocalAuthentication on Apple, BiometricPrompt on Android, Windows Hello on Windows; Dino never sees or stores a face or a fingerprint.
/// Every ask runs inside the visit guard (<see cref="DeviceUnlockRunner"/>), so a box never counts as leaving the app.
/// </summary>
public interface IDeviceUnlock
{
    /// <summary>Is a face or finger saved, its name, and does the phone have its own code.</summary>
    Task<DeviceUnlockState> GetStateAsync();

    /// <summary>Asks for a face or fingerprint (no phone-code button in the box).</summary>
    Task<DeviceUnlockResult> AskBiometricAsync();

    /// <summary>Asks for the phone's own code only (on Android 9 and 10 the phone's screen also takes a saved finger).</summary>
    /// <param name="newPasscode">"Forgot the passcode?" asks: the box then says that a new Dino passcode comes next (the board PassForgot).</param>
    Task<DeviceUnlockResult> AskPhoneCodeAsync(bool newPasscode = false);

    /// <summary>True when a face or finger was added or changed since <see cref="TrustCurrentAsync"/>. Always false where the phone cannot tell (Windows, a weak Android face unlock, nothing trusted yet).</summary>
    Task<bool> ChangedSinceTrustedAsync();

    /// <summary>Remembers the faces and fingers saved now as the trusted set.</summary>
    Task TrustCurrentAsync();
}

/// <summary>The pure rules behind <see cref="IDeviceUnlock"/>: which call each Android version needs, how each system's codes map to <see cref="DeviceUnlockResult"/>, and when "a face or finger was changed" holds (Slice 826 part A).</summary>
public static class DeviceUnlockRules
{
    /// <summary>The Android version from which the prompt takes <c>DEVICE_CREDENTIAL</c> alone (probe, Slice 826 A1: it throws on 28 and 29).</summary>
    public const int PromptCredentialFromApi = 30;

    /// <summary>The Android version from which <c>canAuthenticate(BIOMETRIC_WEAK)</c> tells whether a finger is saved (on 28 it never does).</summary>
    public const int CanAuthenticateFromApi = 29;

    /// <summary>The Android <c>BiometricManager.BIOMETRIC_SUCCESS</c> answer.</summary>
    public const int AndroidBiometricSuccess = 0;

    /// <summary>The Android call that asks for the phone's own code.</summary>
    public enum AndroidCodeCall
    {
        /// <summary>API 28 and 29: the older confirm-device-credential screen (the prompt's mix breaks there).</summary>
        ConfirmCredentialScreen,

        /// <summary>API 30 and newer: the prompt with <c>DEVICE_CREDENTIAL</c> alone.</summary>
        PromptDeviceCredential,
    }

    public static AndroidCodeCall CodeCallFor(int apiLevel) => apiLevel >= PromptCredentialFromApi ? AndroidCodeCall.PromptDeviceCredential : AndroidCodeCall.ConfirmCredentialScreen;

    /// <summary>Is a face or finger saved on Android: on 28 the fingerprint manager says, from 29 <c>canAuthenticate(BIOMETRIC_WEAK)</c> answering success.</summary>
    public static bool AndroidBiometricSaved(int apiLevel, bool hasEnrolledFingerprints, int canAuthenticateWeak) =>
        apiLevel >= CanAuthenticateFromApi ? canAuthenticateWeak == AndroidBiometricSuccess : hasEnrolledFingerprints;

    /// <summary>"No phone code" on Android is a phone that is not secure.</summary>
    public static bool AndroidHasCode(bool isDeviceSecure) => isDeviceSecure;

    /// <summary>The phone's own name for the card. Nothing saved: <see cref="BiometricName.None"/>.</summary>
    public static BiometricName NameFor(DeviceUnlockPlatform platform, bool saved, BiometricName appleType = BiometricName.None)
    {
        if (!saved)
        {
            return BiometricName.None;
        }

        return platform switch
        {
            DeviceUnlockPlatform.Android => BiometricName.FaceOrFingerprint,
            DeviceUnlockPlatform.Windows => BiometricName.WindowsHello,
            _ => appleType is BiometricName.FaceId or BiometricName.TouchId or BiometricName.OpticId ? appleType : BiometricName.FaceId,
        };
    }

    // Android BiometricPrompt error codes (androidx.biometric BiometricPrompt.ERROR_*).
    private const int AndroidErrorHwUnavailable = 1;
    private const int AndroidErrorTimeout = 3;
    private const int AndroidErrorCanceled = 5;
    private const int AndroidErrorLockout = 7;
    private const int AndroidErrorLockoutPermanent = 9;
    private const int AndroidErrorUserCanceled = 10;
    private const int AndroidErrorNoBiometrics = 11;
    private const int AndroidErrorHwNotPresent = 12;
    private const int AndroidErrorNegativeButton = 13;
    private const int AndroidErrorNoDeviceCredential = 14;

    /// <summary>
    /// An Android prompt error code as a result: Back or the Cancel button is cancelled, and so is an interruption (the box timed out, or the phone took it away: the screen locked, another ask was pending), which says nothing against the box.
    /// A lockout is locked out, nothing saved or no reader or no phone code is not available.
    /// </summary>
    public static DeviceUnlockResult FromAndroidError(int code) => code switch
    {
        AndroidErrorUserCanceled or AndroidErrorNegativeButton or AndroidErrorTimeout or AndroidErrorCanceled => DeviceUnlockResult.Cancelled,
        AndroidErrorLockout or AndroidErrorLockoutPermanent => DeviceUnlockResult.LockedOut,
        AndroidErrorHwUnavailable or AndroidErrorNoBiometrics or AndroidErrorHwNotPresent or AndroidErrorNoDeviceCredential => DeviceUnlockResult.NotAvailable,
        _ => DeviceUnlockResult.Error,
    };

    /// <summary>The confirm-device-credential screen (API 28 and 29) answered: -1 (<c>RESULT_OK</c>) is a match, 0 (<c>RESULT_CANCELED</c>) is Back.</summary>
    public static DeviceUnlockResult FromAndroidConfirmScreen(int resultCode) => resultCode == -1 ? DeviceUnlockResult.Matched : DeviceUnlockResult.Cancelled;

    // Apple LAError codes (LocalAuthentication).
    private const int AppleAuthenticationFailed = -1;
    private const int AppleUserCancel = -2;
    private const int AppleSystemCancel = -4;
    private const int ApplePasscodeNotSet = -5;
    private const int AppleBiometryNotAvailable = -6;
    private const int AppleBiometryNotEnrolled = -7;
    private const int AppleBiometryLockout = -8;
    private const int AppleAppCancel = -9;
    private const int AppleInvalidContext = -10;
    private const int AppleBoxLeftAlone = -1003; // probe (A1): the box left alone, after about 5 minutes
    private const int AppleNotInteractive = -1004;

    /// <summary>An Apple <c>LAError</c> code as a result. Probe (A1): a non-matching face gives no answer at all (the box offers "Try Face ID Again" and Cancel), so <c>NotMatched</c> comes only from the code's own failure.</summary>
    public static DeviceUnlockResult FromAppleError(int code) => code switch
    {
        AppleUserCancel or AppleSystemCancel or AppleAppCancel or AppleBoxLeftAlone => DeviceUnlockResult.Cancelled,
        AppleAuthenticationFailed => DeviceUnlockResult.NotMatched,
        AppleBiometryLockout => DeviceUnlockResult.LockedOut,
        ApplePasscodeNotSet or AppleBiometryNotAvailable or AppleBiometryNotEnrolled or AppleNotInteractive => DeviceUnlockResult.NotAvailable,
        AppleInvalidContext => DeviceUnlockResult.Error,
        _ => DeviceUnlockResult.Error,
    };

    /// <summary>The Windows Hello verification answer (by name, so Core needs no Windows type).</summary>
    public static DeviceUnlockResult FromWindowsVerification(string result) => result switch
    {
        "Verified" => DeviceUnlockResult.Matched,
        "Canceled" => DeviceUnlockResult.Cancelled,
        "RetriesExhausted" => DeviceUnlockResult.LockedOut,
        "DeviceNotPresent" or "NotConfiguredForUser" or "DisabledByPolicy" or "DeviceBusy" => DeviceUnlockResult.NotAvailable,
        _ => DeviceUnlockResult.Error,
    };

    /// <summary>Windows: Hello <c>Available</c> means saved and "has a code" (the PIN counts); the phone cannot tell which was used.</summary>
    public static DeviceUnlockState WindowsState(string availability) =>
        availability == "Available" ? new DeviceUnlockState(true, BiometricName.WindowsHello, true) : DeviceUnlockState.Nothing;

    private const string WindowsBoxProcess = "CredentialUIBroker";
    private const string WindowsShellProcess = "explorer";
    private const string WindowsFolderWindowClass = "CabinetWClass";

    /// <summary>
    /// Windows: may the app take the front back after the Hello box? Only when it had the front before the box (so the box took it) and what holds it now is what the box left behind: nobody (<paramref name="frontProcess"/> null),
    /// the box's own process, or the desktop and taskbar. A folder window or another app the parent went to meanwhile keeps it.
    /// </summary>
    public static bool WindowsTakesFrontBack(bool hadFront, string? frontProcess, string frontWindowClass)
    {
        if (!hadFront)
        {
            return false;
        }

        bool shell = string.Equals(frontProcess, WindowsShellProcess, StringComparison.OrdinalIgnoreCase) && frontWindowClass != WindowsFolderWindowClass;
        return frontProcess is null || shell || string.Equals(frontProcess, WindowsBoxProcess, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// "A face or finger was added or changed since last trusted". <paramref name="trusted"/> is what was remembered, <paramref name="current"/> what the phone says now; a null on either side means the phone cannot tell
    /// (nothing trusted yet, no key possible, Windows, a weak face unlock) and is trusted: never a reason to lock anyone out. <paramref name="invalidated"/> is the Android key answering that it was invalidated.
    /// </summary>
    public static bool Changed(string? trusted, string? current, bool invalidated = false) =>
        invalidated || (trusted is not null && current is not null && !string.Equals(trusted, current, StringComparison.Ordinal));
}

/// <summary>
/// Runs one box of the phone inside the visit guard (Slice 826 part A item A3): the window stopping while the box is open never counts as leaving the app, whatever the box does (matches, fails, is cancelled, throws).
/// The guard is <c>ExternalActivityGuard.RunSheetAsync</c> in the app; a throw becomes <see cref="DeviceUnlockResult.Error"/>, never an exception to the page.
/// </summary>
public static class DeviceUnlockRunner
{
    public static async Task<DeviceUnlockResult> RunAsync(
        Func<Func<Task<DeviceUnlockResult>>, Task<DeviceUnlockResult>> guard,
        Func<Task<DeviceUnlockResult>> ask,
        Action<Exception>? onFault = null)
    {
        try
        {
            return await guard(ask);
        }
        catch (OperationCanceledException)
        {
            // no-fallback: a cancelled box is the person's own choice, returned as Cancelled
            return DeviceUnlockResult.Cancelled;
        }
        catch (Exception ex)
        {
            // no-fallback: a box that threw is reported to the caller as Error, and the caller then offers another way
            onFault?.Invoke(ex); // Core writes no log of its own: the app says where the exception goes
            return DeviceUnlockResult.Error;
        }
    }
}
