#if DEBUG
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader.Testing;

/// <summary>
/// Slice 503 (Debug only): <c>rate-reminder mode=force|off|reset|state</c>. <c>force</c> makes the next grown-up unlock after a passed gate show the rate card whatever the 14 days and 10 opens say (once; the card
/// is still never shown in child mode or without the gate); <c>off</c> cancels a force; <c>reset</c> forgets the schedule (first day, last shown, opens, stopped); <c>state</c> only logs it. The app writes
/// <c>[RateReminder] open counted ...</c>, <c>shown</c>, <c>skipped ...</c> and <c>choice Rate|NotNow|Never ...</c> as RTST-TEST lines for the flows to expect. Outcome: <c>HOOK rate-reminder ok &lt;mode&gt;</c> or <c>failed ...</c>.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string RateReminderName = "rate-reminder";
	private const string RateOffMode = "off";
	private const string RateForceMode = "force";
	private const string RateResetMode = "reset";
	private const string RateStateMode = "state";

	private static void RateReminderHook(TestHookCommand command)
	{
		string mode = command.Get(ModeKey, string.Empty);
		switch (mode)
		{
			case RateForceMode:
				RateReminderHost.Force(true);
				break;
			case RateOffMode:
				RateReminderHost.Force(false);
				break;
			case RateResetMode:
				RateReminderHost.ResetSchedule();
				break;
			case RateStateMode:
				Log($"{RateReminderName} state {RateReminderHost.Describe()}");
				return;
			default:
				Log($"{RateReminderName} failed bad mode {mode}");
				return;
		}

		Log($"{RateReminderName} ok {mode}");
	}
}
#endif
