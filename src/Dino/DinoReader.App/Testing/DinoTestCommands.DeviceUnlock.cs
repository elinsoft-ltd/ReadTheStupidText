#if DEBUG || DINO_TEST_BOOKS
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
#if DEBUG
using Sirous.Reading.Mobile.Shared.Testing;
#endif
using BackgroundWork = Sirous.Reading.Application.BackgroundWork;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader.Testing;

/// <summary>
/// Slice 826 part A item A5: the Debug hook <c>device-unlock mode=matched|notmatched|cancelled|none|changed|nocode|waits|off</c> drives <see cref="IDeviceUnlock"/> with a fake answer (<see cref="FakeDeviceUnlock"/>), for the scripted flows of the later parts.
/// <c>off</c> puts the real phone back. Outcome: <c>HOOK device-unlock ok &lt;mode&gt;</c>, or <c>failed bad mode &lt;word&gt;</c>. Every ask logs <c>[DeviceUnlock] ask biometric|code result=...</c> (RTST-TEST tag).
/// <c>mode=state|ask-face|ask-code|ask-changed|trust</c> calls the registered <see cref="IDeviceUnlock"/> (the real phone unless a fake is set): <c>ok</c> at once, then <c>[DeviceUnlock] &lt;mode&gt; ...</c> with the answer's values when the call ends, or <c>fault ...</c>.
/// These five are also reachable on Windows through the head's <c>device-unlock.request</c> file (<c>Platforms/Windows/FullShelfRequest.cs</c>), which writes the same lines to <c>window-trace.log</c>.
/// </summary>
internal static partial class DinoTestCommands
{
	internal const string DeviceUnlockName = "device-unlock";

	/// <summary>Starts one real mode on the UI thread and returns at once; <paramref name="write"/> gets the answer's line later. False when the word is not a real mode.</summary>
	internal static bool TryRunRealUnlock(string word, Action<string> write)
	{
		if (RealUnlockCall(word) is not { } call)
		{
			return false;
		}

		_ = BackgroundWork.Run(FallbackArea.Ui, () => MainThread.InvokeOnMainThreadAsync(() => WriteRealUnlockAsync(word, call, write)), FallbackReason.TapFailed); // WriteRealUnlockAsync catches everything itself and logs it
		return true;
	}

	/// <summary>A fake mode is set (<c>off</c>: the real phone again); false when the word is none. Slice 826 part D: also in the Windows test package, whose device checks have no camera and no PIN.</summary>
	internal static bool TrySetFakeUnlock(string word)
	{
		if (FakeUnlockModes.Parse(word) is not { } mode)
		{
			return false;
		}

		TestableDeviceUnlock.Fake = mode == FakeUnlockMode.Off ? null : new FakeDeviceUnlock(mode, FakeName);
		return true;
	}

	// The name the real phone would give, so a screenshot shows the words people see.
	private static BiometricName FakeName => DeviceInfo.Platform == DevicePlatform.Android ? BiometricName.FaceOrFingerprint : DeviceInfo.Platform == DevicePlatform.WinUI ? BiometricName.WindowsHello : BiometricName.FaceId;

	// Values only: never the trusted stamp, nothing about the person.
	private static Func<IDeviceUnlock, Task<string>>? RealUnlockCall(string word) => word switch
	{
		"state" => async unlock =>
		{
			DeviceUnlockState state = await unlock.GetStateAsync();
			return $"saved={state.BiometricSaved} name={state.Name} code={state.PhoneHasCode}";
		},
		"ask-face" => async unlock => $"result={await unlock.AskBiometricAsync()}",
		"ask-code" => async unlock => $"result={await unlock.AskPhoneCodeAsync()}",
		"ask-changed" => async unlock => $"changed={await unlock.ChangedSinceTrustedAsync()}", // not "changed": that word is a fake mode
		"trust" => async unlock =>
		{
			await unlock.TrustCurrentAsync();
			return "done";
		},
		_ => null,
	};

	private static async Task WriteRealUnlockAsync(string word, Func<IDeviceUnlock, Task<string>> call, Action<string> write)
	{
		try
		{
			IDeviceUnlock unlock = IPlatformApplication.Current!.Services.GetRequiredService<IDeviceUnlock>();
			write($"[DeviceUnlock] {word} {await call(unlock)}");
		}
		catch (Exception ex)
		{
			// no-fallback: test-only hook; the fault is the answer and goes to the log
			write($"[DeviceUnlock] {word} fault {ex.GetType().Name} 0x{ex.HResult:X8}: {ex.Message.ReplaceLineEndings(" ")}");
		}
	}

#if DEBUG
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
		if (TryRunRealUnlock(word, TestHookLog.Write))
		{
			return $"{TestHookDispatcher.Ok} {word}";
		}

		return TrySetFakeUnlock(word) ? $"{TestHookDispatcher.Ok} {word}" : $"{TestHookDispatcher.Failed} bad mode {word}";
	}
#endif

	/// <summary>One line with no HOOK prefix: the device log in Debug, window-trace.log in the Windows test package.</summary>
	internal static void LogLine(string line)
	{
#if DEBUG
		TestHookLog.Write(line);
#else
		ReleaseSink(line);
#endif
	}
}

/// <summary>The one <see cref="IDeviceUnlock"/> the app registers in a Debug build and in a test package: the fake while the hook has one set, else the real phone.</summary>
internal sealed class TestableDeviceUnlock(IDeviceUnlock real) : IDeviceUnlock
{
	internal static IDeviceUnlock? Fake { get; set; }

	private IDeviceUnlock Current => Fake ?? real;

	public Task<DeviceUnlockState> GetStateAsync() => Current.GetStateAsync();

	public Task<DeviceUnlockResult> AskBiometricAsync() => LogAsync("biometric", Current.AskBiometricAsync());

	public Task<DeviceUnlockResult> AskPhoneCodeAsync(bool newPasscode = false) => LogAsync("code", Current.AskPhoneCodeAsync(newPasscode));

	public Task<bool> ChangedSinceTrustedAsync() => Current.ChangedSinceTrustedAsync();

	public Task TrustCurrentAsync() => Current.TrustCurrentAsync();

	private static async Task<DeviceUnlockResult> LogAsync(string kind, Task<DeviceUnlockResult> ask)
	{
		DeviceUnlockResult result = await ask;
		DinoTestCommands.LogLine($"[DeviceUnlock] ask {kind} result={result}");
		return result;
	}
}
#endif
