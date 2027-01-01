using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

// Slice 777 part B, Android: an inexact AlarmManager alarm (SetAndAllowWhileIdle, no exact-alarm permission) with an immutable broadcast PendingIntent. An alarm does not survive a reboot, so BOOT_COMPLETED, TIME_SET and
// TIMEZONE_CHANGED wake TrialReminderBootReceiver, which works the reminder out again, and so does every app start. Notifications are never asked for here; the switch and the new-books page own the permission.
// That receiver is off by default and on only while an alarm waits: an enabled one would start the app on every install at each phone restart, which goes online and adds to the launch count.
internal static partial class TrialReminderPlatform
{
	private const string ChannelId = "trial_reminder";
	private const int NoticeId = 7770;
	private const int RequestCode = 7771;

	private static Context Context => global::Android.App.Application.Context;

	public static partial bool CanPromise() => true;

	public static partial bool EndIsExact() => false; // Android has no on-device end date: the Worker's answer confirms it (Slice 384)

	public static partial bool SystemTakesDue() => false; // the alarm only wakes the app; the receiver posts the notice and records it

	public static partial void Install() => EnsureChannel();

	private static void EnsureChannel()
	{
		var channel = new NotificationChannel(ChannelId, AppResources.TrialReminder_ChannelName, NotificationImportance.Default);
		Manager.CreateNotificationChannel(channel);
	}

	private static NotificationManager Manager => (NotificationManager)Context.GetSystemService(Context.NotificationService)!;

	private static AlarmManager Alarms => (AlarmManager)Context.GetSystemService(Context.AlarmService)!;

	// AreNotificationsEnabled is false when the person refused the permission (Android 13 and up) or switched the app's notifications off; it never asks (only the new-books page and the Settings switch do).
	public static partial Task<bool> PhoneAllowsAsync() => Task.FromResult(NotificationsOn());

	internal static bool NotificationsOn() => Manager.AreNotificationsEnabled();

	private static PendingIntent? AlarmIntent(PendingIntentFlags extra)
	{
		var intent = new Intent(Context, typeof(TrialReminderReceiver)).SetAction(Id);
		return PendingIntent.GetBroadcast(Context, RequestCode, intent, PendingIntentFlags.Immutable | extra);
	}

	/// <summary>The alarm fired: its PendingIntent is cancelled, so <see cref="IsPendingAsync"/> answers false from now on (a fired one-shot alarm leaves its PendingIntent registered).</summary>
	internal static void ClearFired()
	{
		AlarmIntent(PendingIntentFlags.NoCreate)?.Cancel();
		SetRestartReceiver(waits: false);
	}

	// Default is the manifest's "off". The setting outlives a restart and an app update, but the system writes it to disk seconds later: a phone restarted right after the reminder was set lost it (S21, 2027-01-01) and the reminder with it.
	// Synchronous (Android 11 and up) returns only once it is written, so never call this on the main thread (the refresh and the alarm's receiver run on a worker).
	private static void SetRestartReceiver(bool waits)
	{
		var receiver = new ComponentName(Context, Java.Lang.Class.FromType(typeof(TrialReminderBootReceiver)));
		ComponentEnabledState state = waits ? ComponentEnabledState.Enabled : ComponentEnabledState.Default;
		if (Context.PackageManager!.GetComponentEnabledSetting(receiver) != state)
		{
			ComponentEnableOption how = OperatingSystem.IsAndroidVersionAtLeast(30) ? ComponentEnableOption.DontKillApp | ComponentEnableOption.Synchronous : ComponentEnableOption.DontKillApp;
			Context.PackageManager.SetComponentEnabledSetting(receiver, state, how);
		}
	}

	static partial void SwitchOffIdleRestartReceiver()
	{
		if (AlarmIntent(PendingIntentFlags.NoCreate) is null)
		{
			SetRestartReceiver(waits: false);
		}
	}

	public static partial Task<bool> IsPendingAsync() => Task.FromResult(AlarmIntent(PendingIntentFlags.NoCreate) is not null);

	public static partial Task<bool> IsDeliveredAsync() => Task.FromResult(Manager.GetActiveNotifications()?.Any(n => n.Id == NoticeId) == true);

	public static partial Task ScheduleAsync(DateTimeOffset at, ReminderText text)
	{
		EnsureChannel();
		PendingIntent pending = AlarmIntent(PendingIntentFlags.UpdateCurrent)!;
		Alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, at.ToUnixTimeMilliseconds(), pending); // replaces the one with the same intent: never two
		SetRestartReceiver(waits: true);
		return Task.CompletedTask;
	}

	public static partial Task CancelAsync()
	{
		if (AlarmIntent(PendingIntentFlags.NoCreate) is { } pending)
		{
			Alarms.Cancel(pending);
			pending.Cancel();
		}

		Manager.Cancel(NoticeId);
		SetRestartReceiver(waits: false);
		return Task.CompletedTask;
	}

	public static partial Task ShowNowAsync(ReminderText text)
	{
		Show(Context, text);
		return Task.CompletedTask;
	}

	/// <summary>Builds and posts the notice; the tap starts MainActivity with <see cref="TapKey"/> set (immutable content intent).</summary>
	internal static void Show(Context context, ReminderText text)
	{
		EnsureChannel();
		Intent open = context.PackageManager!.GetLaunchIntentForPackage(context.PackageName!)!.PutExtra(TapKey, true).SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);
		PendingIntent tap = PendingIntent.GetActivity(context, RequestCode, open, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)!;
		Notification notice = new Notification.Builder(context, ChannelId)
			.SetSmallIcon(global::Android.Resource.Drawable.IcDialogInfo)!
			.SetContentTitle(text.Title)!
			.SetContentText(text.Body)!
			.SetStyle(new Notification.BigTextStyle().BigText(text.Body))!
			.SetContentIntent(tap)!
			.SetAutoCancel(true)!
			.Build()!;
		Manager.Notify(NoticeId, notice);
	}
}

/// <summary>The alarm fired: shows the reminder with the words of the saved first-payment date.</summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
internal sealed class TrialReminderReceiver : BroadcastReceiver
{
	public override void OnReceive(Context? context, Intent? intent)
	{
		if (context is null)
		{
			return;
		}

		PendingResult? pending = GoAsync();
		_ = BackgroundWork.Run(FallbackArea.Store, () => Task.Run(() =>
		{
			try
			{
				DateTimeOffset? end = TrialReminderHost.SavedFirstPayment();
				// Saved before the alarm is cleared and the notice shows: a refresh that finds no alarm, and the start a tap makes, then know it was posted.
				if (end is { } posted && TrialReminderPlatform.NotificationsOn())
				{
					TrialReminderHost.SaveNoticePosted(posted);
				}

				TrialReminderPlatform.ClearFired();
				if (end is { } payment)
				{
					TrialReminderPlatform.Show(context, TrialReminderHost.TextOf(payment));
				}
			}
			finally
			{
				pending?.Finish();
			}
		}), FallbackReason.StoreFailed);
	}
}

/// <summary>After a reboot, a clock change or a time-zone change: the alarm is gone or wrong, so the reminder is worked out again.</summary>
[BroadcastReceiver(Enabled = false, Exported = true)]
[IntentFilter([Intent.ActionBootCompleted, Intent.ActionTimeChanged, Intent.ActionTimezoneChanged])]
internal sealed class TrialReminderBootReceiver : BroadcastReceiver
{
	public override void OnReceive(Context? context, Intent? intent)
	{
		PendingResult? pending = GoAsync();
		_ = BackgroundWork.Run(FallbackArea.Store, async () =>
		{
			try
			{
				await TrialReminderHost.RefreshAsync(force: true);
			}
			finally
			{
				pending?.Finish();
			}
		}, FallbackReason.StoreFailed);
	}
}
