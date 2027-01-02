using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 560: the rate reminder's strings, the first feature set (Features/RateReminder.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager RateReminderSet = FeatureSet("RateReminder");

	public static string RateReminder_Title => GetFrom(RateReminderSet);
	public static string RateReminder_Body => GetFrom(RateReminderSet);
	public static string RateReminder_Rate => GetFrom(RateReminderSet);
	public static string RateReminder_NotNow => GetFrom(RateReminderSet);
	public static string RateReminder_Never => GetFrom(RateReminderSet);
	public static string RateReminder_StoreGooglePlay => GetFrom(RateReminderSet);
	public static string RateReminder_StoreAppStore => GetFrom(RateReminderSet);
	public static string RateReminder_StoreMicrosoft => GetFrom(RateReminderSet);
	public static string RateReminder_SettingsLine => GetFrom(RateReminderSet); // Slice 827: "Opens {0}" under the Settings row
}
