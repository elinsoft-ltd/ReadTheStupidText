using System.Security;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace DinoReader;

// Slice 777 part B, Windows: a ScheduledToastNotification through ToastNotificationManager.CreateToastNotifier().AddToSchedule, with a Tag and a Group (both the one identifier), found again with GetScheduledToastNotifications and removed with
// RemoveFromSchedule. AppNotificationManager cannot schedule. Probe B1 proved it on the test VM on 2027-01-01: the toast came with the app closed and after a restart with the app never opened, and the press worked with the app closed and
// running. So CanPromise is true; the page's "In 5 days" row also needs the store to offer the trial, which WindowsPurchases does not say yet (its TrialAvailable stays null). Windows drops a toast that came due while the PC was off for more than about 5 minutes (Microsoft's docs, not tried here); the app then shows the reminder late, once,
// at its next start while the first payment is still ahead.
// The tap: a packaged app's toast starts (or reaches) the app through AppInstance activation (ExtendedActivationKind.ToastNotification, the toast's launch text as the argument); SingleInstanceHost reads it. No manifest entry is needed for that.
internal static partial class TrialReminderPlatform
{
	private static ToastNotifier Notifier => ToastNotificationManager.CreateToastNotifier();

	public static partial bool CanPromise() => true; // proven by probe B1 (Slice 777 part B)

	public static partial bool EndIsExact() => true; // Windows reads the store's own end date locally (Slice 384)

	public static partial bool SystemTakesDue() => false; // a toast that came due while the PC was off is dropped: the late show stays; a waiting tap is counted before the refresh

	public static partial void Install()
	{
		// nothing to set up: no channel, no delegate
	}

	public static partial Task<bool> PhoneAllowsAsync() => Task.FromResult(Notifier.Setting == NotificationSetting.Enabled);

	public static partial Task<bool> IsPendingAsync() => Task.FromResult(Notifier.GetScheduledToastNotifications().Any(s => s.Tag == Id && s.Group == Id));

	public static partial Task<bool> IsDeliveredAsync() => Task.FromResult(ToastNotificationManager.History.GetHistory().Any(t => t.Tag == Id && t.Group == Id));

	public static partial Task ScheduleAsync(DateTimeOffset at, ReminderText text)
	{
		ToastNotifier notifier = Notifier;
		foreach (ScheduledToastNotification held in notifier.GetScheduledToastNotifications().Where(s => s.Tag == Id && s.Group == Id).ToList())
		{
			notifier.RemoveFromSchedule(held); // the same identifier again replaces it: never two
		}

		notifier.AddToSchedule(new ScheduledToastNotification(ToastXml(text), at) { Tag = Id, Group = Id });
		return Task.CompletedTask;
	}

	public static partial Task CancelAsync()
	{
		ToastNotifier notifier = Notifier;
		foreach (ScheduledToastNotification held in notifier.GetScheduledToastNotifications().Where(s => s.Tag == Id && s.Group == Id).ToList())
		{
			notifier.RemoveFromSchedule(held);
		}

		ToastNotificationManager.History.Remove(Id, Id);
		return Task.CompletedTask;
	}

	public static partial Task ShowNowAsync(ReminderText text)
	{
		Notifier.Show(new ToastNotification(ToastXml(text)) { Tag = Id, Group = Id });
		return Task.CompletedTask;
	}

	private static XmlDocument ToastXml(ReminderText text)
	{
		var xml = new XmlDocument();
		xml.LoadXml($"<toast launch=\"{TapKey}\" activationType=\"foreground\"><visual><binding template=\"ToastGeneric\"><text>{SecurityElement.Escape(text.Title)}</text><text>{SecurityElement.Escape(text.Body)}</text></binding></visual></toast>");
		return xml;
	}
}
