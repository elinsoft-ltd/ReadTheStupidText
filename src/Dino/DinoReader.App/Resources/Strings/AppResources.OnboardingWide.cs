using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 701 part E: what the setup steps say more on Windows and an open foldable (Features/OnboardingWide.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager OnboardingWideSet = FeatureSet("OnboardingWide");

	public static string OnboardingWide_ListenLead => GetFrom(OnboardingWideSet);
	public static string OnboardingWide_FollowTitle => GetFrom(OnboardingWideSet);
	public static string OnboardingWide_FollowBody => GetFrom(OnboardingWideSet);
	public static string OnboardingWide_SpeakerTitle => GetFrom(OnboardingWideSet);
	public static string OnboardingWide_SpeakerBody => GetFrom(OnboardingWideSet);
	public static string OnboardingWide_SwitchTitle => GetFrom(OnboardingWideSet);
	public static string OnboardingWide_SwitchBody => GetFrom(OnboardingWideSet);
	public static string OnboardingWide_NotifyLead => GetFrom(OnboardingWideSet);
	public static string OnboardingWide_NotifyWhenTitle => GetFrom(OnboardingWideSet);
	public static string OnboardingWide_NotifyWhenBody => GetFrom(OnboardingWideSet);
	public static string OnboardingWide_NotifyChoiceTitle => GetFrom(OnboardingWideSet);
	public static string OnboardingWide_NotifyChoiceBody => GetFrom(OnboardingWideSet);
}
