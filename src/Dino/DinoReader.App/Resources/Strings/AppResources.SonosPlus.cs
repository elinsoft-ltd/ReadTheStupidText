using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 771 part C: the Sonos Connect page's Plus rule (Features/SonosPlus.resx and its language files): the offer, the store not reached, the time left on the plan and the 3-month reconnect.
public static partial class AppResources
{
	private static readonly ResourceManager SonosPlusSet = FeatureSet("SonosPlus");

	public static string SonosPlus_Offer => GetFrom(SonosPlusSet);
	public static string SonosPlus_SeePlans => GetFrom(SonosPlusSet);
	public static string SonosPlus_StoreNotReached => GetFrom(SonosPlusSet);
	public static string SonosPlus_DaysLeft => GetFrom(SonosPlusSet);
	public static string SonosPlus_DayLeft => GetFrom(SonosPlusSet);
	public static string SonosPlus_EndsToday => GetFrom(SonosPlusSet);
	public static string SonosPlus_Reconnect => GetFrom(SonosPlusSet);
	public static string SonosPlus_ReconnectOn => GetFrom(SonosPlusSet);
	public static string SonosPlus_ReconnectDue => GetFrom(SonosPlusSet);
	public static string SonosPlus_PhoneOnly => GetFrom(SonosPlusSet);
	public static string SonosPlus_NotOpened => GetFrom(SonosPlusSet);
	public static string SonosPlus_OwnSonos => GetFrom(SonosPlusSet);
}
