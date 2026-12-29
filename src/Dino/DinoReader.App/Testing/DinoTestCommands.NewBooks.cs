#if DEBUG
using System.Globalization;
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Mobile.Shared.Testing;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader.Testing;

/// <summary>
/// Slice 470 (the new-books takeover): the Debug hook <c>new-books mode=reset|setup|state|since</c>. <c>reset</c> forgets the saved times and the fake release times (the next cold start is a first launch of this version).
/// <c>setup [count=&lt;n&gt;] [days=&lt;d&gt;] [visit=&lt;days ago&gt;] [shown=&lt;days ago&gt;|none]</c> saves the fake: the first <c>count</c> Store books released <c>days</c> days ago, the last Store visit <c>visit</c> days ago and the takeover
/// last shown <c>shown</c> days ago (the newest shown release is set to the same day, so no book counts as shown); it also marks the times as migrated. <c>state</c> logs the saved times. <c>since days=&lt;d&gt;</c> is the
/// notification tap's entry point (Slice 471) over the shelf. <c>push-tap [days=&lt;d&gt;]</c> (Slice 470 P8) fakes the tap itself: it hands the release time to <see cref="NewBooksPushRouter"/> exactly as MainActivity or the iOS
/// notification delegate does, so a cold start with it skips the cold-start takeover and the tap opens the takeover even when the books were seen. <c>push-allow|push-deny|push-stall|push-off</c> (Slices 629, 709) set
/// the push stand-in and forget the saved answer (<c>push-stall</c>: allowed, but joining the topic never ends); <c>push-allow-keep|push-stall-keep</c> switch it and keep the answer. Every outcome is <c>HOOK new-books ok &lt;mode&gt;</c> or <c>failed &lt;reason&gt;</c>; the takeover itself writes <c>[NewBooks] ...</c> lines.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string NewBooksName = "new-books";
	private const string NewBooksCountKey = "count";
	private const string NewBooksDaysKey = "days";
	private const string NewBooksVisitKey = "visit";
	private const string NewBooksShownKey = "shown";
	private const string NewBooksStoreKey = "store";
	private const string NewBooksTestStorePref = "newbooks.test.store";
	private const string NewBooksValueKey = "value";
	private const string NewBooksNone = "none";

	// Called once from MauiProgram.cs (inside #if DEBUG), after TestHooks.Install(): chains onto the app's commands, as ChainUserReportHooks does.
	internal static void ChainNewBooksHooks()
	{
		Func<TestHookCommand, string?>? previous = TestHookDispatcher.AppCommands;
		TestHookDispatcher.AppCommands = command => NewBooksCommand(command) ?? previous?.Invoke(command);
		TestHookDispatcher.AppLaunchKeys = TestHookDispatcher.AppLaunchKeys.Concat([ModeKey, NewBooksCountKey, NewBooksDaysKey, NewBooksVisitKey, NewBooksShownKey, NewBooksStoreKey, NewBooksValueKey]).Distinct().ToList();
		if (Preferences.Default.Get(NewBooksTestStorePref, false))
		{
			TestStore.Mode = TestStoreMode.Ok; // a setup with store=ok keeps the Debug test store on for the cold starts after it (the hook only runs on a launch that carries it)
		}
	}

	private static string? NewBooksCommand(TestHookCommand command)
	{
		if (command.Name != NewBooksName)
		{
			return null;
		}

		string mode = command.Get(ModeKey, string.Empty);
		try
		{
			return mode switch
			{
				"reset" => NewBooksReset(),
				"setup" => NewBooksSetup(command),
				"state" => NewBooksState(),
				"since" => NewBooksSince(command),
				"push-tap" => NewBooksPushTap(command),
#if DEBUG
				"push-allow" => NewBooksPushStandIn(NewBooksPushFake.Allow),
				"push-deny" => NewBooksPushStandIn(NewBooksPushFake.Deny),
				"push-stall" => NewBooksPushStandIn(NewBooksPushFake.Stall),
				"push-allow-keep" => NewBooksPushKeep(NewBooksPushFake.Allow),
				"push-stall-keep" => NewBooksPushKeep(NewBooksPushFake.Stall),
				"push-off" => NewBooksPushStandIn(null),
				"old-asked" => NewBooksOldAsked(command),
#endif
				_ => $"{TestHookDispatcher.Failed} bad mode '{mode}' (use reset, setup, state, since, push-tap, push-allow, push-deny, push-stall, push-allow-keep, push-stall-keep, push-off or old-asked)",
			};
		}
		catch (Exception ex)
		{
			// no-fallback: Debug-only test hook; the fault is returned to the hook log
			return $"{TestHookDispatcher.Failed} {TestHookLog.FaultSummary(ex)}";
		}
	}

#if DEBUG
	// Slice 629: the push stand-in for the ask page and the switch (null turns it off); the saved answer is forgotten so the question is due again.
	private static string NewBooksPushStandIn(string? answer)
	{
		if (answer is null)
		{
			NewBooksPushFake.Off();
		}
		else
		{
			NewBooksPushFake.Set(answer);
		}

		NewBooksPushController.Prefs.Choice = PushChoice.Unasked;
		NewBooksPushController.Prefs.Topic = null; // Slice 709: a topic an earlier stand-in joined would leave nothing to join after the next yes
		NewBooksPushController.Prefs.CleanupPending = false;
		NewBooksPushController.Prefs.OldPlayAsked = false; // Slice 692: the old play-time answer is forgotten too, so the question stays due
		return $"{TestHookDispatcher.Ok} push stand-in {answer ?? NewBooksNone}";
	}

	// Slice 709: switches the stand-in and keeps the saved yes and topic state. allow is the connection back after push-stall (a stalled join still holds this run's push calls, so restart the app to see the topic joined);
	// stall is a phone that now allows notifications, after push-deny, while joining the topic never ends.
	private static string NewBooksPushKeep(string answer)
	{
		NewBooksPushFake.Set(answer);
		return $"{TestHookDispatcher.Ok} push stand-in {answer}, choice kept {NewBooksPushController.Prefs.Choice}";
	}

	// Slice 692: <c>new-books mode=old-asked [value=true|false]</c> sets or clears the old play-time pop-up's saved mark (an updater who answered it).
	private static string NewBooksOldAsked(TestHookCommand command)
	{
		bool value = command.Get(NewBooksValueKey, "true") != "false";
		NewBooksPushController.Prefs.OldPlayAsked = value;
		return $"{TestHookDispatcher.Ok} old-asked {value}";
	}

#endif
	private static string NewBooksReset()
	{
#if DEBUG
		NewBooksPushFake.Off();
		NewBooksPushController.Prefs.OldPlayAsked = false; // Slice 692
#endif
		NewBooksFlow.Times.Clear();
		NewBooksTestCatalogue.Clear();
		Preferences.Default.Remove(NewBooksTestStorePref);
		TestStore.Mode = TestStoreMode.Off;
		return $"{TestHookDispatcher.Ok} reset";
	}

	private static string NewBooksSetup(TestHookCommand command)
	{
		if (!TryDays(command, NewBooksDaysKey, 0, out double releaseDays) || !TryDays(command, NewBooksVisitKey, 3650, out double visitDays))
		{
			return $"{TestHookDispatcher.Failed} days and visit must be numbers";
		}

		DateTimeOffset now = DateTimeOffset.UtcNow;
		PreferencesNewBooksTimes times = NewBooksFlow.Times;
		times.Migrated = true;
		times.LastVisit = now.AddDays(-visitDays);
		string shown = command.Get(NewBooksShownKey, NewBooksNone);
		SetShown(times, shown, now);
		if (int.TryParse(command.Get(NewBooksCountKey, string.Empty), CultureInfo.InvariantCulture, out int count))
		{
			NewBooksTestCatalogue.Save(count, releaseDays);
		}

		bool testStore = command.Get(NewBooksStoreKey, string.Empty) == "ok";
		Preferences.Default.Set(NewBooksTestStorePref, testStore);
		TestStore.Mode = testStore ? TestStoreMode.Ok : TestStoreMode.Off;

		return $"{TestHookDispatcher.Ok} setup count={count} days={releaseDays:0.##} visit={visitDays:0.##} shown={shown}";
	}

	private static void SetShown(PreferencesNewBooksTimes times, string shown, DateTimeOffset now)
	{
		if (!double.TryParse(shown, NumberStyles.Float, CultureInfo.InvariantCulture, out double shownDays))
		{
			times.LastShownAt = null; // "none": the takeover never showed
			times.NewestShown = null;
			return;
		}

		times.LastShownAt = now.AddDays(-shownDays);
		times.NewestShown = now.AddDays(-shownDays);
	}

	private static bool TryDays(TestHookCommand command, string key, double fallback, out double days)
	{
		string text = command.Get(key, string.Empty);
		days = fallback;
		return text.Length == 0 || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out days);
	}

	private static string NewBooksState()
	{
		PreferencesNewBooksTimes times = NewBooksFlow.Times;
		return $"{TestHookDispatcher.Ok} state visit={times.LastVisit?.ToString("O", CultureInfo.InvariantCulture) ?? NewBooksNone} newestShown={times.NewestShown?.ToString("O", CultureInfo.InvariantCulture) ?? NewBooksNone} lastShownAt={times.LastShownAt?.ToString("O", CultureInfo.InvariantCulture) ?? NewBooksNone} migrated={times.Migrated}";
	}

	// Slice 470 P8: the same hand-off a real notification tap makes (the router logs [NewBooksPush] lines for each branch).
	private static string NewBooksPushTap(TestHookCommand command)
	{
		if (!TryDays(command, NewBooksDaysKey, 0, out double days))
		{
			return $"{TestHookDispatcher.Failed} days must be a number";
		}

		NewBooksPushRouter.Receive(DateTimeOffset.UtcNow.AddDays(-days));
		return $"{TestHookDispatcher.Ok} push-tap days={days:0.##}";
	}

	// The notification tap's entry point, started and left running; its own [NewBooks] lines say what it did.
	private static string NewBooksSince(TestHookCommand command)
	{
		if (!TryDays(command, NewBooksDaysKey, 0, out double days))
		{
			return $"{TestHookDispatcher.Failed} days must be a number";
		}

		IServiceProvider services = IPlatformApplication.Current!.Services;
		var flow = new NewBooksFlow(services.GetRequiredService<StoreClient>(), services.GetRequiredService<GrownUpGate>(), services.GetRequiredService<GrownUpMode>());
		NavigationPage? navigation = (Application.Current?.Windows.FirstOrDefault()?.Page) as NavigationPage;
		DateTimeOffset since = DateTimeOffset.UtcNow.AddDays(-days);
		_ = BackgroundWork.Run(FallbackArea.Store, () => MainThread.InvokeOnMainThreadAsync(() => flow.ShowSinceAsync(navigation, since)), FallbackReason.UpdateCheckFailed);
		return $"{TestHookDispatcher.Ok} since days={days:0.##}";
	}
}
#endif
