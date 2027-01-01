#if DEBUG
using DinoReader.Core;
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader.Testing;

/// <summary>
/// Slice 777 part B (Debug builds only): the hook <c>trial-reminder mode=set-ahead minutes=&lt;n&gt;|state|cancel|tap|refresh</c>, so the PC can set the reminder a few minutes ahead through the same platform call as the real one, close the app, restart the device
/// and see whether it still comes. <c>set-ahead</c> schedules it <c>minutes</c> from now (default 2; the first payment in its text is two days after that). <c>state</c> logs <c>pending</c>, <c>delivered</c>, the time saved and whether this platform can promise.
/// Until <c>cancel</c> (or half an hour after its time) a start or a boot leaves it in place, and puts it back when a reboot lost it, unless a real trial record took over (<see cref="TrialReminderSetAhead"/>). <c>cancel</c> removes it. <c>tap</c> hands the app the reminder's tap exactly as the notification does (the lock, then the Dino Plus page). <c>refresh</c> works the reminder out again from the held record (as a start or a boot does).
/// Every outcome is <c>HOOK trial-reminder ok ...</c> or <c>failed ...</c>, and the host writes <c>[TrialReminder] ...</c> lines to the hook log for a flow to expect.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string TrialReminderName = "trial-reminder";
	private const string TrialReminderMinutesKey = "minutes";
	private const int TrialReminderDefaultMinutes = 2;

	// Called once from MauiProgram.cs (inside #if DEBUG), after TestHooks.Install(): chains onto the app's commands, as ChainNewBooksHooks does.
	internal static void ChainTrialReminderHooks()
	{
		Func<TestHookCommand, string?>? previous = TestHookDispatcher.AppCommands;
		TestHookDispatcher.AppCommands = command => TrialReminderCommand(command) ?? previous?.Invoke(command);
		TestHookDispatcher.AppLaunchKeys = TestHookDispatcher.AppLaunchKeys.Concat([ModeKey, TrialReminderMinutesKey]).Distinct().ToList();
	}

	private static string? TrialReminderCommand(TestHookCommand command)
	{
		if (command.Name != TrialReminderName)
		{
			return null;
		}

		string mode = command.Get(ModeKey, string.Empty);
		try
		{
			return mode switch
			{
				"set-ahead" => TrialReminderSetAhead(command),
				"state" => $"{TestHookDispatcher.Ok} {Task.Run(TrialReminderHost.StateAsync).GetAwaiter().GetResult()}", // off the calling thread: a platform call that resumes on it would wait for itself
				"cancel" => TrialReminderCancel(),
				"tap" => TrialReminderTap(),
				"refresh" => $"{TestHookDispatcher.Ok} refresh {Task.Run(() => TrialReminderHost.RefreshAsync(force: true)).GetAwaiter().GetResult()?.Action}",
				_ => $"{TestHookDispatcher.Failed} bad mode '{mode}' (use set-ahead, state, cancel, tap or refresh)",
			};
		}
		catch (Exception ex)
		{
			// no-fallback: Debug-only test hook; the fault is returned to the hook log
			return $"{TestHookDispatcher.Failed} {TestHookLog.FaultSummary(ex)}";
		}
	}

	private static string TrialReminderSetAhead(TestHookCommand command)
	{
		int minutes = int.TryParse(command.Get(TrialReminderMinutesKey, string.Empty), out int given) && given > 0 ? given : TrialReminderDefaultMinutes;
		Task.Run(() => TrialReminderHost.SetAheadAsync(minutes)).GetAwaiter().GetResult();
		return $"{TestHookDispatcher.Ok} set-ahead {minutes} min";
	}

	private static string TrialReminderCancel()
	{
		Task.Run(TrialReminderHost.CancelForTestAsync).GetAwaiter().GetResult();
		return $"{TestHookDispatcher.Ok} cancelled";
	}

	private static string TrialReminderTap()
	{
		TrialReminderRouter.Receive();
		return $"{TestHookDispatcher.Ok} tap handed over";
	}
}
#endif
