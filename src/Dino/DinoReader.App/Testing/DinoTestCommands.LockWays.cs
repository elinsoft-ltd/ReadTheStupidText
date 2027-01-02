#if DEBUG || DINO_TEST_BOOKS
using DinoReader.Core;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader.Testing;

/// <summary>
/// Slice 826 part D (Debug, and a Release test package built with <c>-p:DinoTestBooks=true</c>; never a store build): nothing a user can reach saves the ways to open the lock until part E, so this hook does, for the scripted flows.
/// <c>lock-ways on=face,passcode,sum default=face [code=set|clear]</c> saves the ways (<c>on=none</c> removes them: the hold and the sum, as before); <c>code=set</c> also stores the test passcode, the numbers 1 2 3 4, with no wrong tries.
/// Outcome: <c>HOOK lock-ways ok</c>, then <c>HOOK lock-ways saved &lt;ways&gt; code=set|none</c> when everything is stored (never the numbers), or <c>failed &lt;reason&gt;</c>.
/// On Windows the same words go into <c>passcode.request</c>, and the phone's answer is set with <c>device-unlock.request</c>.
/// </summary>
internal static partial class DinoTestCommands
{
	/// <summary>The passcode the hook stores; the flows press these keys.</summary>
	internal const string TestPasscode = "1234";

	private const string LockWaysName = "lock-ways";
	private const string WaysOnKey = "on";
	private const string WaysDefaultKey = "default";
	private const string WaysCodeKey = "code";
	private const string WaysNone = "none";

	private static string? RunLockWaysRequest(string name, Func<string, string> get)
	{
		if (name != LockWaysName)
		{
			return RunSeedOldInstallRequest(name, get); // Slice 826 part G: seed-old-install
		}

		string on = Or(get(WaysOnKey), WaysNone);
		LockWays? ways = on == WaysNone ? null : LockWays.Read($"v1|{on}|{Or(get(WaysDefaultKey), on.Split(',')[0])}");
		if (ways is null && on != WaysNone)
		{
			return "failed bad ways";
		}

		BackgroundWork.Run(FallbackArea.Ui, () => SaveWaysAsync(ways, get(WaysCodeKey)));
		return HookOk;
	}

	private static async Task SaveWaysAsync(LockWays? ways, string code)
	{
		if (code is "set" or "clear")
		{
			await PasscodeStore.ClearAsync();
		}

		if (code == "set")
		{
			await PasscodeStore.SaveAsync(TestPasscode);
		}

		if (ways is null)
		{
			LockWaysStore.Clear();
		}
		else
		{
			LockWaysStore.Save(ways);
		}

		Log($"{LockWaysName} saved {ways?.Write() ?? WaysNone} code={(await PasscodeStore.ExistsAsync() ? "set" : "none")}");
	}
}
#endif
