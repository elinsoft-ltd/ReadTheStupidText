#if DEBUG
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader.Testing;

/// <summary>
/// Slice 638: the Debug hook <c>gate-solve</c> (no arguments) arms the next grown-up gate to answer its own question once the flow has held the ring (see <see cref="GatePage.SolveNextSum"/>).
/// Outcome: <c>HOOK gate-solve ok armed</c>, then <c>HOOK gate-solve passed</c> when the gate takes the answer.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string GateSolveName = "gate-solve";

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

		GatePage.SolveNextSum = true;
		return $"{TestHookDispatcher.Ok} armed";
	}
}
#endif
