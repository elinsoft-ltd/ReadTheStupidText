using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 777 part B: the day-5 reminder of the free trial: the notice's words, the Dino Plus page's "In 5 days" row, the calm line when scheduling failed (Features/TrialReminder.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager TrialReminderSet = FeatureSet("TrialReminder");

	public static string TrialReminder_Title => GetFrom(TrialReminderSet);
	public static string TrialReminder_Body => GetFrom(TrialReminderSet);
	public static string TrialReminder_InFiveDays => GetFrom(TrialReminderSet);
	public static string TrialReminder_RowText => GetFrom(TrialReminderSet);
	public static string TrialReminder_SetFailed => GetFrom(TrialReminderSet);
	public static string TrialReminder_ChannelName => GetFrom(TrialReminderSet);
}
