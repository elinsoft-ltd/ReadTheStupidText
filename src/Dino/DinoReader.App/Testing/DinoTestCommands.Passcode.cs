#if DEBUG || DINO_TEST_BOOKS
using DinoReader.Core;
using Sirous.Reading.Application;
#if DEBUG
using Sirous.Reading.Mobile.Shared.Testing;
#endif
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader.Testing;

/// <summary>
/// Slice 826 part B (Debug, and a Release test package built with <c>-p:DinoTestBooks=true</c>; never a store build): nothing a user can reach opens "Make a passcode" yet, so these hooks do, for the scripted flows and the screenshots on Android, the iPhone simulator and Windows.
/// <c>passcode-make [where=setup|update|settings] [how=made|changed|reset] [step=5 steps=6]</c> opens the page over the current page (<c>step</c> and <c>steps</c> above 0 show the setup step bar) and logs
/// <c>HOOK passcode-make ok</c>, then <c>HOOK passcode-make ended made|skipped|left|failed</c>. <c>passcode-state</c> logs <c>HOOK passcode-state set|none</c> (never the numbers); <c>passcode-clear</c> removes the passcode and its try count.
/// The Windows VM package has no dispatcher: its head reads <c>passcode.request</c> (<c>Platforms/Windows/FullShelfRequest.cs</c>) whose text is the same command and keys (<c>passcode-make where=setup step=5 steps=6</c>, <c>passcode-state</c>, <c>passcode-clear</c>), through <see cref="RunPasscodeRequest"/>.
/// The page's ids: <c>PasscodeTitle</c>, <c>PasscodeSub</c>, <c>PasscodeMessage</c>, <c>PasscodeDots</c>, <c>PasscodeKey0</c> to <c>PasscodeKey9</c>, <c>PasscodeDelete</c>, <c>PasscodeContinue</c>, <c>PasscodeSkip</c>.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string PasscodeMakeName = "passcode-make";
	private const string PasscodeStateName = "passcode-state";
	private const string PasscodeClearName = "passcode-clear";
	private const string HookOk = "ok";
	private const string WhereKey = "where";
	private const string HowKey = "how";
	private const string StepKey = "step";
	private const string StepsKey = "steps";

#if DEBUG
	// Called once from DinoApp's constructor (inside #if DEBUG): chains onto the app's commands, as ChainGateSolveHooks does.
	internal static void ChainPasscodeHooks()
	{
		TestHookDispatcher.AppLaunchKeys = TestHookDispatcher.AppLaunchKeys.Concat([WhereKey, HowKey, StepKey, StepsKey, WaysOnKey, WaysDefaultKey, WaysCodeKey, GateSolveWayKey]).Distinct().ToList();
		Func<TestHookCommand, string?>? previous = TestHookDispatcher.AppCommands;
		TestHookDispatcher.AppCommands = command => RunPasscodeRequest(command.Name, key => command.Get(key, string.Empty)) ?? previous?.Invoke(command);
	}
#endif

	/// <summary>Runs one passcode hook by name (<c>passcode-make</c>, <c>passcode-state</c>, <c>passcode-clear</c>), its keys read through <paramref name="get"/> (an absent key is empty); null when the name is not ours.</summary>
	internal static string? RunPasscodeRequest(string name, Func<string, string> get)
	{
		switch (name)
		{
			case PasscodeMakeName:
				BackgroundWork.Run(FallbackArea.Ui, () => OpenPasscodePageSafelyAsync(get));
				return $"{HookOk} opening";
			case PasscodeStateName:
				BackgroundWork.Run(FallbackArea.Ui, LogPasscodeStateAsync);
				return $"{HookOk} asked";
			case PasscodeClearName:
				BackgroundWork.Run(FallbackArea.Ui, PasscodeStore.ClearAsync);
				return $"{HookOk} cleared";
			default:
				return RunLockWaysRequest(name, get); // Slice 826 part D: lock-ways
		}
	}

	/// <summary>The Windows request file's text as (hook name, key reader): the first word is the name, each later <c>key=value</c> word a key; a word with no <c>=</c> is ignored.</summary>
	internal static (string Name, Func<string, string> Get) ParsePasscodeRequest(string text)
	{
		string[] words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
		var keys = words.Skip(1).Select(word => word.Split('=', 2)).Where(pair => pair.Length == 2).ToDictionary(pair => pair[0], pair => pair[1]);
		return (words.Length == 0 ? string.Empty : words[0], key => keys.GetValueOrDefault(key, string.Empty));
	}

	private static string Or(string value, string fallback) => value.Length == 0 ? fallback : value;

	private static async Task OpenPasscodePageSafelyAsync(Func<string, string> get)
	{
		try
		{
			await MainThread.InvokeOnMainThreadAsync(() => OpenPasscodePage(get));
		}
		catch (Exception ex)
		{
			// no-fallback: a Debug hook reports the failure as its outcome line
			Log($"{PasscodeMakeName} failed {ex.GetType().Name}");
		}
	}

	private static async Task LogPasscodeStateAsync() => Log($"{PasscodeStateName} {(await PasscodeStore.ExistsAsync() ? "set" : "none")}");

	private static async Task OpenPasscodePage(Func<string, string> get)
	{
		PasscodeWhere where = Or(get(WhereKey), "settings") switch { "setup" => PasscodeWhere.Setup, "update" => PasscodeWhere.Update, _ => PasscodeWhere.Settings };
		PasscodeHow how = Or(get(HowKey), "made") switch { "changed" => PasscodeHow.Changed, "reset" => PasscodeHow.Reset, _ => PasscodeHow.Made };
		_ = int.TryParse(get(StepKey), out int step);
		_ = int.TryParse(get(StepsKey), out int steps);
		if ((Application.Current?.Windows.FirstOrDefault()?.Page) is not { } page)
		{
			Log($"{PasscodeMakeName} failed no page");
			return;
		}

		var make = new PasscodeMakePage(how, where, step, steps);
		await page.Navigation.PushModalAsync(make, false);
		Log($"{PasscodeMakeName} ok");
		Log($"{PasscodeMakeName} ended {await EndOfPasscodePage(make)}");
	}

	private static async Task<string> EndOfPasscodePage(PasscodeMakePage make)
	{
		try
		{
			return (await make.Result).ToString().ToLowerInvariant();
		}
		catch (Exception)
		{
			// no-fallback: a Debug hook reports the failure as its outcome line
			return "failed";
		}
	}
}
#endif
