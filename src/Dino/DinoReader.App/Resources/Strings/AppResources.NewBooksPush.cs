using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 470 P3-P5: the push part's strings (Features/NewBooksPush.resx and its language files): the Store's one-time offer, the Settings switch, the denied-permission help and the Android channel name.
public static partial class AppResources
{
	private static readonly ResourceManager NewBooksPushSet = FeatureSet("NewBooksPush");

	public static string NewBooksPush_OfferTitle => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_OfferBody => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_OfferYes => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_OfferNo => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_SwitchTitle => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_SwitchSub => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_DeniedTitle => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_DeniedBody => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_ChannelName => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_OpenSettings => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_AskExample => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_AskNow => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_AskCard => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_AskSampleTitle => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_StepName => GetFrom(NewBooksPushSet);
	public static string NewBooksPush_Waiting => GetFrom(NewBooksPushSet);
}
