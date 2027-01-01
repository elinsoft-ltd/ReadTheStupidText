using Foundation;
using UserNotifications;

namespace DinoReader;

// Slice 777 part B, iOS: a local notification with a UNCalendarNotificationTrigger from the local year, month, day, hour and minute, not repeating, under one identifier (setting it again replaces it; removal is by that identifier).
// The tap needs a notification-centre delegate whether or not Firebase is there. NewBooksPushPlatform.Install sets its own only when Firebase configured, so this Install wraps whatever delegate is set then (or none) and forwards
// every notification that is not the reminder to it: the push delegate is never replaced or broken. AppDelegate calls Install right after the push one, before launch ends, so a tap that started the app is delivered.
internal static partial class TrialReminderPlatform
{
	private static UNUserNotificationCenter Center => UNUserNotificationCenter.Current;

	public static partial bool CanPromise() => true;

	public static partial bool EndIsExact() => false; // StoreKit 1 gives an estimate until the Worker confirms the end (Slice 384)

	public static partial void Install()
	{
		if (Center.Delegate is TrialReminderCenterDelegate)
		{
			return;
		}

		Center.Delegate = new TrialReminderCenterDelegate(Center.Delegate);
	}

	public static partial async Task<bool> PhoneAllowsAsync()
	{
		UNNotificationSettings settings = await Center.GetNotificationSettingsAsync();
		return settings.AuthorizationStatus is UNAuthorizationStatus.Authorized or UNAuthorizationStatus.Provisional;
	}

	public static partial async Task<bool> IsPendingAsync() =>
		(await Center.GetPendingNotificationRequestsAsync()).Any(r => r.Identifier == Id);

	public static partial async Task<bool> IsDeliveredAsync() =>
		(await Center.GetDeliveredNotificationsAsync()).Any(n => n.Request.Identifier == Id);

	public static partial async Task ScheduleAsync(DateTimeOffset at, ReminderText text)
	{
		DateTime local = at.ToLocalTime().DateTime;
		var parts = new NSDateComponents { Year = local.Year, Month = local.Month, Day = local.Day, Hour = local.Hour, Minute = local.Minute }; // no time zone set: the phone's own, at the time it comes
		var trigger = UNCalendarNotificationTrigger.CreateTrigger(parts, false);
		Center.RemovePendingNotificationRequests([Id]);
		NSError? error = await Center.AddNotificationRequestAsync(UNNotificationRequest.FromIdentifier(Id, Content(text), trigger));
		if (error is not null)
		{
			throw new InvalidOperationException($"UNUserNotificationCenter {error.Domain} {error.Code}");
		}
	}

	public static partial Task CancelAsync()
	{
		Center.RemovePendingNotificationRequests([Id]);
		Center.RemoveDeliveredNotifications([Id]);
		return Task.CompletedTask;
	}

	public static partial async Task ShowNowAsync(ReminderText text)
	{
		var trigger = UNTimeIntervalNotificationTrigger.CreateTrigger(1, false);
		NSError? error = await Center.AddNotificationRequestAsync(UNNotificationRequest.FromIdentifier(Id, Content(text), trigger));
		if (error is not null)
		{
			throw new InvalidOperationException($"UNUserNotificationCenter {error.Domain} {error.Code}");
		}
	}

	private static UNMutableNotificationContent Content(ReminderText text)
	{
		var content = new UNMutableNotificationContent { Title = text.Title, Body = text.Body, Sound = UNNotificationSound.Default };
		content.UserInfo = NSDictionary.FromObjectAndKey(new NSNumber(true), new NSString(TapKey));
		return content;
	}

	/// <summary>Takes the reminder's own taps and shows; hands every other notification to the delegate that was set before it (the push one).</summary>
	private sealed class TrialReminderCenterDelegate(IUNUserNotificationCenterDelegate? inner) : UNUserNotificationCenterDelegate
	{
		private static bool IsReminder(UNNotification notification) => notification.Request.Identifier == Id;

		public override void DidReceiveNotificationResponse(UNUserNotificationCenter center, UNNotificationResponse response, Action completionHandler)
		{
			if (IsReminder(response.Notification))
			{
				TrialReminderRouter.Receive();
				completionHandler();
				return;
			}

			if (inner is not null)
			{
				inner.DidReceiveNotificationResponse(center, response, completionHandler);
				return;
			}

			completionHandler();
		}

		// The app is open: the reminder is still shown (a banner), because the person may be in the store right now; any other notice follows the delegate before it, else is not shown (as the push one does).
		public override void WillPresentNotification(UNUserNotificationCenter center, UNNotification notification, Action<UNNotificationPresentationOptions> completionHandler)
		{
			if (IsReminder(notification))
			{
				completionHandler(UNNotificationPresentationOptions.Banner | UNNotificationPresentationOptions.List);
				return;
			}

			if (inner is not null)
			{
				inner.WillPresentNotification(center, notification, completionHandler);
				return;
			}

			completionHandler(UNNotificationPresentationOptions.None);
		}
	}
}
