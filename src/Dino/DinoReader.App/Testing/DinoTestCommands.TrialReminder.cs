#if DEBUG
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Mobile.Shared.Testing;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader.Testing;

/// <summary>
/// Slice 777 part B (Debug builds only): the hook <c>trial-reminder mode=set-ahead|due-in minutes=&lt;n&gt;|state|cancel|tap|refresh</c>, so the PC can set the reminder a few minutes ahead through the same platform call as the real one, close the app, restart the device
/// and see whether it still comes. <c>set-ahead</c> schedules it <c>minutes</c> from now (default 2; the first payment in its text is two days after that). <c>state</c> logs <c>pending</c>, <c>delivered</c>, the time saved and whether this platform can promise.
/// Until <c>cancel</c> (or half an hour after its time) a start or a boot leaves it in place, and puts it back when a reboot lost it, unless a real trial record took over (<see cref="TrialReminderSetAhead"/>). <c>cancel</c> removes it. <c>tap</c> hands the app the reminder's tap exactly as the notification does (the lock, then the Dino Plus page). <c>refresh</c> works the reminder out again from the held record (as a start or a boot does).
/// <c>due-in</c> (the fake store on: <c>fake-purchases mode=on</c>) makes a pretend confirmed Google Play trial and saves a pretend time zone in which day 5 at 10:00 is <c>minutes</c> from now, so the app's own rule, alarm, receiver, mark and later start all run for real,
/// also after the process died (<see cref="TrialReminderDueIn"/>); <c>cancel</c> removes that trial and that zone too.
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
				"due-in" => TrialReminderDueInMinutes(command),
				"state" => $"{TestHookDispatcher.Ok} {Task.Run(TrialReminderHost.StateAsync).GetAwaiter().GetResult()}", // off the calling thread: a platform call that resumes on it would wait for itself
				"cancel" => TrialReminderCancel(),
				"tap" => TrialReminderTap(),
				"refresh" => $"{TestHookDispatcher.Ok} refresh {Task.Run(() => TrialReminderHost.RefreshAsync(force: true)).GetAwaiter().GetResult()?.Action}",
				_ => $"{TestHookDispatcher.Failed} bad mode '{mode}' (use set-ahead, due-in, state, cancel, tap or refresh)",
			};
		}
		catch (Exception ex)
		{
			// no-fallback: Debug-only test hook; the fault is returned to the hook log
			return $"{TestHookDispatcher.Failed} {TestHookLog.FaultSummary(ex)}";
		}
	}

	private static int TrialReminderMinutesOf(TestHookCommand command) =>
		int.TryParse(command.Get(TrialReminderMinutesKey, string.Empty), out int given) && given > 0 ? given : TrialReminderDefaultMinutes;

	private static string TrialReminderSetAhead(TestHookCommand command)
	{
		int minutes = TrialReminderMinutesOf(command);
		Task.Run(() => TrialReminderHost.SetAheadAsync(minutes)).GetAwaiter().GetResult();
		return $"{TestHookDispatcher.Ok} set-ahead {minutes} min";
	}

	// Started here and finished later: the pretend store's read raises Changed on this thread, so waiting for it here would wait for itself.
	private static string TrialReminderDueInMinutes(TestHookCommand command)
	{
		_ = BackgroundWork.Run(FallbackArea.Store, () => TrialReminderDueInAsync(TrialReminderMinutesOf(command)), FallbackReason.UpdateCheckFailed); // TrialReminderDueInAsync catches everything itself and logs it
		return StartedOutcome;
	}

	private static async Task TrialReminderDueInAsync(int minutes)
	{
		try
		{
			IServiceProvider services = IPlatformApplication.Current!.Services;
			if (services.GetRequiredService<SwitchablePurchases>().Override is not FakePurchases fake)
			{
				Log($"{TrialReminderName} {TestHookDispatcher.Failed} the fake store is off");
				return;
			}

			await TrialReminderHost.CancelForTestAsync();
			var due = TrialReminderDueIn.From(DateTimeOffset.UtcNow, minutes);
			TrialReminderHost.SaveDebugZone(due.Offset); // before the trial: its Changed already works the reminder out
			await StartPretendGoogleTrialAsync(services, fake, due.TrialEnd);
			ReminderPlan? plan = await TrialReminderHost.RefreshAsync(force: true);
			Log($"{TrialReminderName} {TestHookDispatcher.Ok} due-in {minutes} min plan={plan?.Action}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug-only test hook; the fault is written to the hook log
			Log($"{TrialReminderName} {TestHookDispatcher.Failed} {TestHookLog.FaultSummary(ex)}");
		}
	}

	// As fake-subscription state=trial store=google does it: the phone's read says "active" with no end, then the Worker's answer confirms a trial that renews. The record is a saved preference, so it outlives the process and the pretend store.
	private static async Task StartPretendGoogleTrialAsync(IServiceProvider services, FakePurchases fake, DateTimeOffset trialEnd)
	{
		BookPurchases purchases = services.GetRequiredService<BookSales>().Purchases;
		SubscriptionStatus? truth = FakeSubscriptionOf(PurchasesHookPlan.TrialState, trialEnd, SubscriptionProducts.Yearly);
		fake.Subscription = PurchasesHookPlan.DeviceReadOf(truth, google: true);
		ForgetLaterPretendEnd(purchases.Subscription, truth);
		long readBefore = purchases.Subscription.Record?.ReadNumber ?? 0;
		purchases.MarkStale();
		StoreListing listing = await services.GetRequiredService<StoreClient>().ListAsync(CancellationToken.None);
		await purchases.RefreshAsync(listing.Items, CancellationToken.None, interactive: true);
		await AnswerAsGooglesWorkerAsync(purchases, readBefore, truth, renew: true);
	}

	private static string TrialReminderCancel()
	{
		if (TrialReminderHost.HasDebugZone)
		{
			// the pretend trial of due-in goes too: its record is saved and would outlive the pretend store
			IPlatformApplication.Current!.Services.GetRequiredService<BookSales>().Purchases.Subscription.Merge(new SubscriptionAnswer.DeviceRead(null));
		}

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
