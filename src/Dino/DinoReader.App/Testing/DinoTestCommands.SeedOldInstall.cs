#if DEBUG || DINO_TEST_BOOKS
using DinoReader.Core;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader.Testing;

/// <summary>
/// Slice 826 part G (Debug, and a Release test package built with <c>-p:DinoTestBooks=true</c>; never a store build): the page after the update (<see cref="LockWaysUpdatePage"/>) shows on any install that finished setup and saved no ways,
/// which is every scripted flow that skips the first run. So <c>skip-first-run</c> calls <see cref="LockWaysUpdateSuppress.Set"/> (the page stays away), and <c>seed-old-install</c> lifts it: it leaves an install that "already had the app"
/// (setup finished, no saved ways, no passcode, the page due at the next unlock). <c>seed-old-install mode=skip</c> suppresses the page on a test install again. Outcome: <c>HOOK seed-old-install ok old</c> or <c>ok skip</c> (after the stores are written), or <c>failed bad mode</c>.
/// Reached by an Android launch argument or broadcast, an iOS <c>dino-test://seed-old-install</c>, and on Windows through the lines of <c>passcode.request</c> (the same request file as <c>lock-ways</c>).
/// </summary>
internal static partial class DinoTestCommands
{
	private const string SeedOldInstallName = "seed-old-install";
	private const string SeedModeKey = "mode";
	private const string SeedModeSkip = "skip";

	private static string? RunSeedOldInstallRequest(string name, Func<string, string> get)
	{
		if (name != SeedOldInstallName)
		{
			return null;
		}

		string mode = Or(get(SeedModeKey), "old");
		if (mode is not ("old" or SeedModeSkip))
		{
			return "failed bad mode";
		}

		BackgroundWork.Run(FallbackArea.Ui, () => SeedOldInstallAsync(mode == SeedModeSkip));
		return HookOk;
	}

	private static async Task SeedOldInstallAsync(bool skip)
	{
		LockWaysUpdateSuppress.Set(skip);
		if (!skip)
		{
			await PasscodeStore.ClearAsync();
			LockWaysStore.Clear();
		}

		Log($"{SeedOldInstallName} ok {(skip ? SeedModeSkip : "old")}");
	}
}

/// <summary>The test-only switch that keeps the page after the update away (kept in the app's settings, so a relaunch in the same flow keeps it); a fresh install has it off.</summary>
internal static class LockWaysUpdateSuppress
{
	private const string Key = "dino.test.lockways.update.suppressed";

	public static bool IsSet => Preferences.Default.Get(Key, false);

	public static void Set(bool suppressed) => Preferences.Default.Set(Key, suppressed);
}
#endif
