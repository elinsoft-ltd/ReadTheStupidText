#if DEBUG
using DinoReader.Core;
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader.Testing;

/// <summary>
/// Slice 638: the Debug hook <c>gate-solve</c> arms the next grown-up gate to answer its own question once the flow has held the ring (see <see cref="GatePage.SolveNext"/>).
/// Slice 826: <c>way=face|passcode|sum|phone_code</c> says by which way (absent: the sum, as before). A gate that opens on another way is taken to that one first; the sum still needs the flow's real hold, the passcode is the one <c>lock-ways code=set</c> stored,
/// and the phone's boxes answer as <c>device-unlock</c> was told.
/// Outcome: <c>HOOK gate-solve ok armed</c>, then <c>HOOK gate-solve passed</c> when the gate takes the answer.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string GateSolveName = "gate-solve";
	private const string GateSolveWayKey = "way"; // a launch key: registered with the lock's other keys in ChainPasscodeHooks

	// Called once from MauiProgram.cs (inside #if DEBUG), after TestHooks.Install(): chains onto the app's commands, as ChainNewBooksHooks does.
	internal static void ChainGateSolveHooks()
	{
		Func<TestHookCommand, string?>? previous = TestHookDispatcher.AppCommands;
		TestHookDispatcher.AppCommands = command => GateSolveCommand(command) ?? previous?.Invoke(command);
	}

	private static string? GateSolveCommand(TestHookCommand command)
	{
		if (command.Name != GateSolveName)
		{
			return null;
		}

		string word = command.Get(GateSolveWayKey, string.Empty);
		int way = word.Length == 0 ? (int)LockDoor.Sum : Array.IndexOf(LockDoors.Names, word);
		if (way < 0)
		{
			return $"{TestHookDispatcher.Failed} bad way {word}";
		}

		GatePage.SolveNext = (LockDoor)way;
		return $"{TestHookDispatcher.Ok} armed";
	}
}
#endif
