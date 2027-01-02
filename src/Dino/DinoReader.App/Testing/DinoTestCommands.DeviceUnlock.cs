#if DEBUG
using DinoReader.Core;
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader.Testing;

/// <summary>
/// Slice 826 part A item A5: the Debug hook <c>device-unlock mode=matched|notmatched|cancelled|none|changed|nocode|off</c> drives <see cref="IDeviceUnlock"/> with a fake answer (<see cref="FakeDeviceUnlock"/>), for the scripted flows of the later parts.
/// <c>off</c> puts the real phone back. Outcome: <c>HOOK device-unlock ok &lt;mode&gt;</c>, or <c>failed bad mode &lt;word&gt;</c>. Every ask logs <c>[DeviceUnlock] ask biometric|code result=...</c> (RTST-TEST tag).
/// </summary>
internal static partial class DinoTestCommands
{
	private const string DeviceUnlockName = "device-unlock";

	// Called once from MauiProgram.cs (inside #if DEBUG), after TestHooks.Install(): chains onto the app's commands, as ChainGateSolveHooks does.
	internal static void ChainDeviceUnlockHooks()
	{
		Func<TestHookCommand, string?>? previous = TestHookDispatcher.AppCommands;
		TestHookDispatcher.AppCommands = command => DeviceUnlockCommand(command) ?? previous?.Invoke(command);
	}

	private static string? DeviceUnlockCommand(TestHookCommand command)
	{
		if (command.Name != DeviceUnlockName)
		{
			return null;
		}

		string word = command.Get(ModeKey, string.Empty);
		if (FakeUnlockModes.Parse(word) is not { } mode)
		{
			return $"{TestHookDispatcher.Failed} bad mode {word}";
		}

		TestableDeviceUnlock.Fake = mode == FakeUnlockMode.Off ? null : new FakeDeviceUnlock(mode);
		return $"{TestHookDispatcher.Ok} {word}";
	}
}

/// <summary>The one <see cref="IDeviceUnlock"/> the app registers in a Debug build: the fake while the hook has one set, else the real phone.</summary>
internal sealed class TestableDeviceUnlock(IDeviceUnlock real) : IDeviceUnlock
{
	internal static IDeviceUnlock? Fake { get; set; }

	private IDeviceUnlock Current => Fake ?? real;

	public Task<DeviceUnlockState> GetStateAsync() => Current.GetStateAsync();

	public Task<DeviceUnlockResult> AskBiometricAsync() => LogAsync("biometric", Current.AskBiometricAsync());

	public Task<DeviceUnlockResult> AskPhoneCodeAsync() => LogAsync("code", Current.AskPhoneCodeAsync());

	public Task<bool> ChangedSinceTrustedAsync() => Current.ChangedSinceTrustedAsync();

	public Task TrustCurrentAsync() => Current.TrustCurrentAsync();

	private static async Task<DeviceUnlockResult> LogAsync(string kind, Task<DeviceUnlockResult> ask)
	{
		DeviceUnlockResult result = await ask;
		TestHookLog.Write($"[DeviceUnlock] ask {kind} result={result}");
		return result;
	}
}
#endif
