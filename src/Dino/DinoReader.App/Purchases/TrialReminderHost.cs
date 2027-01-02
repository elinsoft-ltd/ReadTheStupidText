using System.Globalization;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;
using UsageEvent = DinoReader.Core.UsageEvent;
using UsageEventName = DinoReader.Core.UsageEventName;

namespace DinoReader;

/// <summary>The words of the notice: the title and the body (the first payment's date, how to cancel). Composed by the app from its own strings, never by a platform file.</summary>
internal sealed record ReminderText(string Title, string Body);

/// <summary>
/// Slice 777 part B: what each platform does for the day-5 reminder, one file per platform in <c>Platforms/</c>. Only scheduling, asking, removing and showing: every decision is <see cref="TrialReminder.Decide"/> in Core.
/// Nothing here ever asks for the notification permission (only the new-books page and the Settings switch do).
/// </summary>
internal static partial class TrialReminderPlatform
{
	/// <summary>The one identifier of the reminder on every platform: setting again replaces it, so it is never there twice.</summary>
	internal const string Id = "uk.sirous.dinoreader.trialreminder";

	/// <summary>The key of the tap's payload (Android extra, iOS user info); on Windows it is the toast's launch text.</summary>
	internal const string TapKey = "dino_trial_reminder";

	/// <summary>True when this platform really keeps a scheduled notice (Android, iOS and, proven by probe B1, Windows: all yes, Slice 777).</summary>
	public static partial bool CanPromise();

	/// <summary>True when the store's own end date is exact on this platform (Windows reads it locally); elsewhere the end counts after the Worker confirmed it.</summary>
	public static partial bool EndIsExact();

	/// <summary>True where the system shows a scheduled notice itself, without running the app (iOS): a reminder whose time came and that no longer waits was taken by it. Not on Android (the alarm's receiver posts and records it) or Windows (a toast due while the PC was off is dropped, so the late show stays).</summary>
	public static partial bool SystemTakesDue();

	/// <summary>True when the phone lets the app show notifications now. Never asks.</summary>
	public static partial Task<bool> PhoneAllowsAsync();

	/// <summary>True while the system holds the reminder as waiting to be shown.</summary>
	public static partial Task<bool> IsPendingAsync();

	/// <summary>True while the reminder's notice is in the system's list of shown notices (so it was shown and not swiped away).</summary>
	public static partial Task<bool> IsDeliveredAsync();

	/// <summary>Schedules (or replaces) the reminder for <paramref name="at"/>; throws when the system refused.</summary>
	public static partial Task ScheduleAsync(DateTimeOffset at, ReminderText text);

	/// <summary>Removes the scheduled reminder and a shown one.</summary>
	public static partial Task CancelAsync();

	/// <summary>Shows the notice now.</summary>
	public static partial Task ShowNowAsync(ReminderText text);

	/// <summary>Start-up set-up that never asks for anything (Android's channel, iOS's delegate).</summary>
	public static partial void Install();

	/// <summary>After a refresh: Android switches its restart receiver off when no alarm waits (an overdue notice shown after a restart, or nothing set again); the others have nothing to switch.</summary>
	public static void Settle() => SwitchOffIdleRestartReceiver();

	static partial void SwitchOffIdleRestartReceiver();
}

/// <summary>
/// Slice 777 part B: keeps the day-5 reminder right. <see cref="RefreshAsync"/> reads what the device holds (the subscription record, whether notifications are allowed, what the system has waiting) and does what <see cref="TrialReminder.Decide"/> says.
/// It runs at app start, after a store read changes the record, after a boot, clock or time-zone change (Android's receiver wakes the app, the others at the next start) and from the Debug hook. One run at a time. Counts (<c>trial_reminder</c>) are once per trial.
/// </summary>
internal static class TrialReminderHost
{
	private const string MarkKey = "dino.trialreminder.mark";
	private const string SetKey = "dino.trialreminder.set"; // what this app asked the system for (ScheduledReminder.Serialize)
	private const string FailedKey = "dino.trialreminder.failedline"; // the trial end the calm line was shown for
	private const string PostedKey = "dino.trialreminder.posted"; // the trial end the app itself posted the notice for; apart from the mark, which a run writes over with its own copy and which takes no count without a counter

	private static readonly SemaphoreSlim Gate = new(1, 1);
	private static readonly Lock MarkWrites = new(); // a tap is counted on the main thread while a run works on its own copy of the mark
	private static UsageCounter? _usage;
	private static string _lastSignature = string.Empty;

	/// <summary>Raised once per trial when scheduling failed with notifications allowed; the Store shows one calm line.</summary>
	public static event Action? ScheduleFailed;

	private static bool _openedWaiting;

	public static void Attach(UsageCounter usage)
	{
		_usage = usage;
		if (_openedWaiting)
		{
			_openedWaiting = false;
			CountOpened();
		}
	}

	/// <summary>The clock the logic reads; the Debug hook moves nothing here, it sets a reminder minutes ahead (<see cref="SetAheadAsync"/>).</summary>
	internal static Func<DateTimeOffset> Now { get; set; } = () => DateTimeOffset.UtcNow;

	/// <summary>The time zone the reminder is worked out in: the phone's. The Debug hook's <c>due-in</c> saves a made-up one in its place (<c>SaveDebugZone</c>).</summary>
	internal static TimeZoneInfo Zone
	{
		get
		{
#if DEBUG
			if (DebugZone() is { } made)
			{
				return made;
			}
#endif
			return TimeZoneInfo.Local;
		}
	}

	/// <summary>Works the reminder out again. <paramref name="force"/> ignores the "nothing changed" shortcut (a boot, a clock or zone change, a start).</summary>
	/// <remarks>Always on a worker thread: on Android the restart receiver's switch waits for the disk (<c>SetRestartReceiver</c>), and the callers (the app's start, a store change, a receiver) are on the main one.</remarks>
	public static Task<ReminderPlan?> RefreshAsync(bool force) => Task.Run(() => RefreshOnWorkerAsync(force));

	private static async Task<ReminderPlan?> RefreshOnWorkerAsync(bool force)
	{
		await Gate.WaitAsync();
		try
		{
			ReminderPlan? plan = await RunAsync(force);
			TrialReminderPlatform.Settle();
			return plan;
		}
		catch (Exception ex)
		{
			// no-fallback: the reminder is a courtesy; a failed run leaves what the system holds as it was and the next start works it out again
			TrialReminderLog.Write($"refresh failed {ex.GetType().Name}");
			return null;
		}
		finally
		{
			Gate.Release();
		}
	}

	private static async Task<ReminderPlan?> RunAsync(bool force)
	{
		SubscriptionRecord? record = SubscriptionStore.Shared.Record;
		bool allowed = await TrialReminderPlatform.PhoneAllowsAsync();
		TimeZoneInfo zone = Zone;
		string signature = $"{record?.State}|{record?.EndsAt?.UtcTicks}|{record?.Confirmed}|{record?.AutoRenewOff}|{allowed}|{zone.Id}";
		if (!force && signature == _lastSignature)
		{
			return null;
		}

		_lastSignature = signature;
		ReminderMark mark = SavedMark();
		ScheduledReminder? set = ReadSet();
		bool pending = await TrialReminderPlatform.IsPendingAsync();
		bool delivered = await TrialReminderPlatform.IsDeliveredAsync();
#if DEBUG
		if (await HoldSetAheadAsync(record, pending, delivered))
		{
			return null;
		}
#endif
		ScheduledReminder? taken = !pending && TrialReminderPlatform.SystemTakesDue() ? set : null;
		// The posted fact is read after the waiting list: the Android receiver saves it before it takes the alarm away.
		ReminderFacts facts = new(record, allowed, TrialReminderPlatform.EndIsExact(), AutoRenewOff: record?.AutoRenewOff ?? false, Now(), zone, pending ? set : null, delivered, mark, PostedEnd(), taken);
		ReminderPlan plan = TrialReminder.Decide(facts);
		TrialReminderLog.Write($"plan {plan.Action} why={plan.Why} at={plan.At:O}");
		mark = await ActAsync(plan, facts, record);
		lock (MarkWrites)
		{
			Preferences.Default.Set(MarkKey, mark.WithTapOf(SavedMark()).Serialize());
		}

		return plan;
	}

	private static ReminderMark SavedMark() => ReminderMark.Parse(Preferences.Default.Get(MarkKey, string.Empty));

	private static async Task<ReminderMark> ActAsync(ReminderPlan plan, ReminderFacts facts, SubscriptionRecord? record)
	{
		ReminderMark mark = facts.Mark;
		DateTimeOffset? trialEnd = TrialReminder.ConfirmedEnd(record, facts.EndIsExact, mark, facts.Now) ?? record?.EndsAt ?? mark.TrialEnd;
		if (trialEnd is { } known && TrialReminder.ShownWhileClosed(facts, known))
		{
			mark = Count(mark, TrialReminderDetail.Shown, known); // the system showed it while the app was closed; read honestly at this later start
			TrialReminderLog.Write("shown while closed");
		}

		switch (plan.Action)
		{
			case ReminderAction.Set or ReminderAction.Move:
				mark = await SetAsync(plan, mark);
				break;
			case ReminderAction.ShowLate:
				await TrialReminderPlatform.ShowNowAsync(TextOf(plan.FirstPayment!.Value));
				SaveNoticePosted(plan.FirstPayment.Value);
				mark = Count(mark, TrialReminderDetail.Shown, plan.FirstPayment.Value);
				break;
			case ReminderAction.Remove:
				await TrialReminderPlatform.CancelAsync();
				Preferences.Default.Remove(SetKey);
				bool cancelled = plan.Why == ReminderWhy.Cancelled || (plan.Why == ReminderWhy.NotATrial && record?.State == SubscriptionState.Expired);
				if (cancelled && mark.TrialEnd is { } armedFor)
				{
					mark = Count(mark, TrialReminderDetail.Cancelled, armedFor); // counted only for a trial a reminder was set for
				}

				break;
			case ReminderAction.None when plan.Why == ReminderWhy.NotAllowed && trialEnd is { } end:
				mark = Count(mark, TrialReminderDetail.NotAllowed, end); // a confirmed trial with notifications off: no promise was made, counted once
				break;
			default:
				break;
		}

		return mark.After(record);
	}

	private static async Task<ReminderMark> SetAsync(ReminderPlan plan, ReminderMark mark)
	{
		DateTimeOffset end = plan.FirstPayment!.Value;
		try
		{
			await TrialReminderPlatform.ScheduleAsync(plan.At!.Value, TextOf(end));
		}
		catch (Exception ex)
		{
			// no-fallback: the failure is counted by the calm line below (once per trial); the trial itself is not affected
			TrialReminderLog.Write($"schedule failed {ex.GetType().Name}");
			TellScheduleFailedOnce(end);
			await DropSavedSetIfSystemLostItAsync();
			return mark;
		}

		Preferences.Default.Set(SetKey, new ScheduledReminder(plan.At.Value, end).Serialize()); // plan.At has the offset of the zone it was worked out in
		return Count(mark.Arm(end), TrialReminderDetail.Set, end);
	}

	// Slice 829 B4: iOS removes the waiting notice before it adds the moved one; when the system refuses the new one, the old saved "set" would later be read as a notice the system showed. Only a set the system no longer holds is dropped, so the next refresh sets the reminder again.
	private static async Task DropSavedSetIfSystemLostItAsync()
	{
		if (!await TrialReminderPlatform.IsPendingAsync())
		{
			Preferences.Default.Remove(SetKey);
		}
	}

	private static void TellScheduleFailedOnce(DateTimeOffset end)
	{
		ReminderMark told = ReminderMark.Parse(Preferences.Default.Get(FailedKey, string.Empty));
		if (told.TrialEnd is { } before && TrialReminder.SameEnd(before, end))
		{
			return;
		}

		Preferences.Default.Set(FailedKey, ReminderMark.Empty.For(end).Serialize());
		ScheduleFailed?.Invoke();
	}

	/// <summary>The notice's words: the app's strings with the first payment's date in the app language's own culture.</summary>
	internal static ReminderText TextOf(DateTimeOffset firstPayment) =>
		new(AppResources.TrialReminder_Title, AppResources.Format(AppResources.TrialReminder_Body, TrialReminder.FirstPaymentDate(firstPayment, Zone, AppResources.Culture)));

	/// <summary>The first payment's moment the reminder was set for, for a platform that shows the notice itself (Android's alarm).</summary>
	internal static DateTimeOffset? SavedFirstPayment() => ReadSet()?.TrialEnd;

	/// <summary>The app itself posts the notice for the trial that ends at <paramref name="trialEnd"/> (Android's alarm receiver, a late show): kept so that a tap or a swipe never brings it back.</summary>
	internal static void SaveNoticePosted(DateTimeOffset trialEnd) => Preferences.Default.Set(PostedKey, ReminderMark.Empty.For(trialEnd).Serialize());

	private static DateTimeOffset? PostedEnd() => ReminderMark.Parse(Preferences.Default.Get(PostedKey, string.Empty)).TrialEnd;

	private static ScheduledReminder? ReadSet() => ReadReminder(SetKey);

	private static ScheduledReminder? ReadReminder(string key) => ScheduledReminder.Parse(Preferences.Default.Get(key, string.Empty));

	// Each count once per trial: the mark says which were sent; production-only filtering is the counter's own.
	private static ReminderMark Count(ReminderMark mark, string detail, DateTimeOffset trialEnd)
	{
		if (_usage is null)
		{
			return mark; // no counter yet (a receiver woke the process, or a tap started the app): not taken, so the next run that has one counts it
		}

		(ReminderMark next, bool count) = mark.Take(detail, trialEnd);
		if (count)
		{
			_usage?.RecordGeneral(UsageEventName.TrialReminder, UsageEvent.NoLanguage, detail);
			TrialReminderLog.Write($"count {detail}");
		}

		return next;
	}

	/// <summary>A tap on the reminder (Android intent, iOS response, Windows toast): counted once per trial, then the handler in the app opens the lock and the Dino Plus page.</summary>
	public static void CountOpened()
	{
		if (_usage is null)
		{
			_openedWaiting = true; // a tap that started the app: counted when the counter exists (Attach)
			return;
		}

		lock (MarkWrites)
		{
			ReminderMark mark = SavedMark();
			if (mark.TrialEnd is { } end)
			{
				Preferences.Default.Set(MarkKey, Count(mark, TrialReminderDetail.Opened, end).Serialize());
			}
		}
	}

	/// <summary>The Debug hook's way in: sets the reminder <paramref name="minutes"/> ahead for a trial that ends two days after it, through the same platform call as the real one.</summary>
	internal static async Task SetAheadAsync(int minutes)
	{
		DateTimeOffset at = Now().AddMinutes(minutes);
		await PutSetAheadAsync(at, at.AddDays(2));
	}

	private static async Task PutSetAheadAsync(DateTimeOffset at, DateTimeOffset end)
	{
		await TrialReminderPlatform.ScheduleAsync(at, TextOf(end));
		string saved = new ScheduledReminder(TimeZoneInfo.ConvertTime(at, Zone), end).Serialize(); // the zone's own offset, as the real one is saved with
		Preferences.Default.Set(SetKey, saved);
#if DEBUG
		Preferences.Default.Set(SetAheadKey, saved);
#endif
	}

	/// <summary>The hook's <c>cancel</c>: takes the reminder away and forgets the made-up one and that a notice was posted, so no later start or boot puts it back.</summary>
	internal static async Task CancelForTestAsync()
	{
		await TrialReminderPlatform.CancelAsync();
		Preferences.Default.Remove(SetKey);
		Preferences.Default.Remove(PostedKey);
#if DEBUG
		Preferences.Default.Remove(SetAheadKey);
		Preferences.Default.Remove(DebugZoneKey);
#endif
	}

#if DEBUG
	private const string SetAheadKey = "dino.trialreminder.setahead"; // the hook's made-up reminder (ScheduledReminder.Serialize); no such key, no change to a refresh
	private const string DebugZoneKey = "dino.trialreminder.debugzone"; // the made-up zone of `due-in`, as its offset in minutes; saved so an alarm's own process reads the same one

	internal static bool HasDebugZone => DebugZone() is not null;

	internal static void SaveDebugZone(TimeSpan offset) => Preferences.Default.Set(DebugZoneKey, ((int)offset.TotalMinutes).ToString(CultureInfo.InvariantCulture));

	private static TimeZoneInfo? DebugZone() =>
		int.TryParse(Preferences.Default.Get(DebugZoneKey, string.Empty), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int minutes)
			? Testing.TrialReminderDueIn.ZoneOf(TimeSpan.FromMinutes(minutes))
			: null;

	// True when this refresh was about the hook's made-up reminder and is over: a boot (or the alarm's own wake) starts the app without a trial record, and the real decision would take the reminder away. Put back through the same ScheduleAsync as the real one.
	private static async Task<bool> HoldSetAheadAsync(SubscriptionRecord? record, bool pending, bool delivered)
	{
		if (ReadReminder(SetAheadKey) is not { } ahead)
		{
			return false;
		}

		Testing.TrialReminderSetAheadStep step = Testing.TrialReminderSetAhead.Decide(ahead.At, Now(), record is { State: SubscriptionState.Trial }, pending, delivered);
		TrialReminderLog.Write($"set-ahead {step} at={ahead.At:O}");
		if (step == Testing.TrialReminderSetAheadStep.Drop)
		{
			Preferences.Default.Remove(SetAheadKey);
			return false;
		}

		if (step == Testing.TrialReminderSetAheadStep.PutBack)
		{
			await PutSetAheadAsync(ahead.At, ahead.TrialEnd);
		}

		return true;
	}
#endif

	/// <summary>What the app believes is scheduled, for the Debug hook's report.</summary>
	internal static async Task<string> StateAsync()
	{
		ScheduledReminder? held = ReadSet();
		bool pending = await TrialReminderPlatform.IsPendingAsync();
		bool delivered = await TrialReminderPlatform.IsDeliveredAsync();
		return $"pending={pending} delivered={delivered} at={(held is { } h ? h.At.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture) : "none")} canPromise={TrialReminderPlatform.CanPromise()}";
	}

	/// <summary>Whether the page's "In 5 days" row shows now (<see cref="TrialReminder.RowShown"/>).</summary>
	public static async Task<bool> RowShownAsync()
	{
		try
		{
			return TrialReminder.RowShown(await TrialReminderPlatform.PhoneAllowsAsync(), TrialReminderPlatform.CanPromise());
		}
		catch (Exception)
		{
			// no-fallback: a platform that cannot answer promises nothing, so the row stays hidden
			return false;
		}
	}
}

/// <summary>The tap's way into the app: like <see cref="NewBooksPushRouter"/>, a tap before a window exists waits.</summary>
internal static class TrialReminderRouter
{
	private static readonly object Gate = new();
	private static Func<Task>? _handler;
	private static bool _pending;
	private static bool _running;

	public static void Receive()
	{
		TrialReminderHost.CountOpened();
		lock (Gate)
		{
			_pending = true;
		}

		Deliver();
	}

	public static void Attach(Func<Task> handler)
	{
		lock (Gate)
		{
			_handler = handler;
		}

		Deliver();
	}

	public static void Detach(Func<Task> handler)
	{
		lock (Gate)
		{
			if (ReferenceEquals(_handler, handler))
			{
				_handler = null;
			}
		}
	}

	private static void Deliver()
	{
		Func<Task> handler;
		lock (Gate)
		{
			if (_handler is not { } attached || !_pending || _running)
			{
				return;
			}

			handler = attached;
			_pending = false;
			_running = true;
		}

		_ = BackgroundWork.Run(FallbackArea.Store, async () =>
		{
			try
			{
				await handler();
			}
			finally
			{
				lock (Gate)
				{
					_running = false;
				}

				Deliver();
			}
		}, FallbackReason.StoreFailed);
	}
}

internal static class TrialReminderLog
{
	[System.Diagnostics.Conditional("DEBUG")]
	internal static void Write(string text)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[TrialReminder] {text}");
#endif
	}
}
