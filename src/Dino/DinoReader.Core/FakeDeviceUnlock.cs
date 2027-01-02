namespace DinoReader.Core;

/// <summary>The answers a scripted flow can make the phone's box give (Slice 826 part A item A5, the Debug hook <c>device-unlock</c>).</summary>
public enum FakeUnlockMode
{
    /// <summary>The real phone answers (the hook is off).</summary>
    Off,

    /// <summary>A face or finger saved; every box matches.</summary>
    Matched,

    /// <summary>A face or finger saved; the face or finger does not match, the phone code does.</summary>
    NotMatched,

    /// <summary>A face or finger saved; every box is cancelled.</summary>
    Cancelled,

    /// <summary>No face or finger saved; the phone has a code.</summary>
    NoneSaved,

    /// <summary>A face or finger saved and then changed since last trusted; every box matches.</summary>
    Changed,

    /// <summary>A face or finger saved; the phone has no code, so the phone-code box is not available.</summary>
    NoPhoneCode,

    /// <summary>A face or finger saved; every box stays open and never answers, so a flow can take a picture of the lock under it.</summary>
    Waits,
}

/// <summary>Names of the hook's <c>mode</c> words and the parse of them.</summary>
public static class FakeUnlockModes
{
    public static FakeUnlockMode? Parse(string word) => word switch
    {
        "off" => FakeUnlockMode.Off,
        "matched" => FakeUnlockMode.Matched,
        "notmatched" => FakeUnlockMode.NotMatched,
        "cancelled" => FakeUnlockMode.Cancelled,
        "none" => FakeUnlockMode.NoneSaved,
        "changed" => FakeUnlockMode.Changed,
        "nocode" => FakeUnlockMode.NoPhoneCode,
        "waits" => FakeUnlockMode.Waits,
        _ => null,
    };
}

/// <summary>A pretend phone box for the scripted flows of the later parts of Slice 826: answers by <see cref="FakeUnlockMode"/>. Used only by the Debug hook; never in a release build.</summary>
public sealed class FakeDeviceUnlock(FakeUnlockMode mode, BiometricName name = BiometricName.FaceId) : IDeviceUnlock
{
    public Task<DeviceUnlockState> GetStateAsync() => Task.FromResult(mode switch
    {
        FakeUnlockMode.NoneSaved => new DeviceUnlockState(false, BiometricName.None, true),
        FakeUnlockMode.NoPhoneCode => new DeviceUnlockState(true, name, false),
        _ => new DeviceUnlockState(true, name, true),
    });

    public Task<DeviceUnlockResult> AskBiometricAsync() => mode == FakeUnlockMode.Waits ? Never() : Task.FromResult(mode switch
    {
        FakeUnlockMode.Matched or FakeUnlockMode.Changed or FakeUnlockMode.NoPhoneCode => DeviceUnlockResult.Matched,
        FakeUnlockMode.NotMatched => DeviceUnlockResult.NotMatched,
        FakeUnlockMode.Cancelled => DeviceUnlockResult.Cancelled,
        _ => DeviceUnlockResult.NotAvailable,
    });

    public Task<DeviceUnlockResult> AskPhoneCodeAsync(bool newPasscode = false) => mode == FakeUnlockMode.Waits ? Never() : Task.FromResult(mode switch
    {
        FakeUnlockMode.NoPhoneCode => DeviceUnlockResult.NotAvailable,
        FakeUnlockMode.Cancelled => DeviceUnlockResult.Cancelled,
        _ => DeviceUnlockResult.Matched,
    });

    public Task<bool> ChangedSinceTrustedAsync() => Task.FromResult(mode == FakeUnlockMode.Changed);

    public Task TrustCurrentAsync() => Task.CompletedTask;

    private static Task<DeviceUnlockResult> Never() => new TaskCompletionSource<DeviceUnlockResult>().Task;
}
