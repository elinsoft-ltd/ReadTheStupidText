#if DEBUG
using DinoReader.Core;
using Sirous.Reading.Application;
using Sirous.Reading.Mobile.Shared.Testing;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader.Testing;

/// <summary>
/// Slice 826 part B (Debug only): nothing a user can reach opens "Make a passcode" yet, so these hooks do, for the scripted flows and the screenshots on Android, the iPhone simulator and Windows.
/// <c>passcode-make [where=setup|update|settings] [how=made|changed|reset] [step=5 steps=6]</c> opens the page over the current page (<c>step</c> and <c>steps</c> above 0 show the setup step bar) and logs
/// <c>HOOK passcode-make ok</c>, then <c>HOOK passcode-make ended made|skipped|left|failed</c>. <c>passcode-state</c> logs <c>HOOK passcode-state set|none</c> (never the numbers); <c>passcode-clear</c> removes the passcode and its try count.
/// The page's ids: <c>PasscodeTitle</c>, <c>PasscodeSub</c>, <c>PasscodeMessage</c>, <c>PasscodeDots</c>, <c>PasscodeKey0</c> to <c>PasscodeKey9</c>, <c>PasscodeDelete</c>, <c>PasscodeContinue</c>, <c>PasscodeSkip</c>.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string PasscodeMakeName = "passcode-make";
	private const string PasscodeStateName = "passcode-state";
	private const string PasscodeClearName = "passcode-clear";
	private const string WhereKey = "where";
	private const string HowKey = "how";
	private const string StepKey = "step";
	private const string StepsKey = "steps";

	// Called once from DinoApp's constructor (inside #if DEBUG): chains onto the app's commands, as ChainGateSolveHooks does.
	internal static void ChainPasscodeHooks()
	{
		TestHookDispatcher.AppLaunchKeys = TestHookDispatcher.AppLaunchKeys.Concat([WhereKey, HowKey, StepKey, StepsKey]).Distinct().ToList();
		Func<TestHookCommand, string?>? previous = TestHookDispatcher.AppCommands;
		TestHookDispatcher.AppCommands = command => PasscodeCommand(command) ?? previous?.Invoke(command);
	}

	private static string? PasscodeCommand(TestHookCommand command)
	{
		switch (command.Name)
		{
			case PasscodeMakeName:
				BackgroundWork.Run(FallbackArea.Ui, () => OpenPasscodePageSafelyAsync(command));
				return $"{TestHookDispatcher.Ok} opening";
			case PasscodeStateName:
				BackgroundWork.Run(FallbackArea.Ui, LogPasscodeStateAsync);
				return $"{TestHookDispatcher.Ok} asked";
			case PasscodeClearName:
				BackgroundWork.Run(FallbackArea.Ui, PasscodeStore.ClearAsync);
				return $"{TestHookDispatcher.Ok} cleared";
			default:
				return null;
		}
	}

	private static async Task OpenPasscodePageSafelyAsync(TestHookCommand command)
	{
		try
		{
			await MainThread.InvokeOnMainThreadAsync(() => OpenPasscodePage(command));
		}
		catch (Exception ex)
		{
			// no-fallback: a Debug hook reports the failure as its outcome line
			Log($"{PasscodeMakeName} failed {ex.GetType().Name}");
		}
	}

	private static async Task LogPasscodeStateAsync() => Log($"{PasscodeStateName} {(await PasscodeStore.ExistsAsync() ? "set" : "none")}");

	private static async Task OpenPasscodePage(TestHookCommand command)
	{
		PasscodeWhere where = command.Get(WhereKey, "settings") switch { "setup" => PasscodeWhere.Setup, "update" => PasscodeWhere.Update, _ => PasscodeWhere.Settings };
		PasscodeHow how = command.Get(HowKey, "made") switch { "changed" => PasscodeHow.Changed, "reset" => PasscodeHow.Reset, _ => PasscodeHow.Made };
		_ = int.TryParse(command.Get(StepKey, "0"), out int step);
		_ = int.TryParse(command.Get(StepsKey, "0"), out int steps);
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
