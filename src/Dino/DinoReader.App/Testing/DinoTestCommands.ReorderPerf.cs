#if DEBUG
using DinoReader.Core;
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader.Testing;

/// <summary>
/// Slice 624 item 1 (Debug only, Android broadcast and iOS URL alike): <c>reorder-perf [wiggle=on|off] [shadow=on|off] [clip=on|off]</c> switches the reorder mode's per-tile costs off for the reorder opens that follow
/// (<see cref="ReorderPerfSwitches"/>): <c>wiggle=off</c> no tile rotates, <c>shadow=off</c> no lift-shadow border and no hard cover shadow, <c>clip=off</c> the cover's rounded clip is dropped (square corners). A missing argument is on, so the
/// call with none puts everything back. It holds until the next call or the end of the process. Outcome: <c>HOOK reorder-perf ok wiggle=on shadow=off clip=on</c>; the app also logs <c>[Reorder] perf switches ...</c> when a mode opens.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string ReorderPerfName = "reorder-perf";
	private const string WiggleKey = "wiggle";
	private const string ShadowKey = "shadow";
	private const string ClipKey = "clip";

	// Called from ChainBigShelfHooks (which MauiProgram.cs already calls inside #if DEBUG): chains onto the app's commands the same way.
	private static void ChainReorderPerfHooks()
	{
		Func<TestHookCommand, string?>? previous = TestHookDispatcher.AppCommands;
		TestHookDispatcher.AppCommands = command => ReorderPerfCommand(command) ?? previous?.Invoke(command);
		TestHookDispatcher.AppLaunchKeys = TestHookDispatcher.AppLaunchKeys.Concat([WiggleKey, ShadowKey, ClipKey]).Distinct().ToList();
	}

	private static string? ReorderPerfCommand(TestHookCommand command)
	{
		if (command.Name != ReorderPerfName)
		{
			return null;
		}

		ReorderPerfSwitches.Current = ReorderPerfSwitches.Parse(command.Get(WiggleKey, string.Empty), command.Get(ShadowKey, string.Empty), command.Get(ClipKey, string.Empty));
		return $"{TestHookDispatcher.Ok} {ReorderPerfSwitches.Current.Describe()}";
	}
}
#endif
