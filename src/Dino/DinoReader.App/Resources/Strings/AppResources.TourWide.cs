using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 701 part E: the words of the tour's card on an open foldable (Features/TourWide.resx and its language files); the titles and the words that are the same as the phone's stay in Tour_*.
public static partial class AppResources
{
	private static readonly ResourceManager TourWideSet = FeatureSet("TourWide");

	public static string TourWide_StepOf => GetFrom(TourWideSet);
	public static string TourWide_T1_Hint => GetFrom(TourWideSet);
	public static string TourWide_T2_Body => GetFrom(TourWideSet);
	public static string TourWide_T2_Hint => GetFrom(TourWideSet);
	public static string TourWide_T3_Body => GetFrom(TourWideSet);
	public static string TourWide_T4_Body => GetFrom(TourWideSet);
	public static string TourWide_T5_Body => GetFrom(TourWideSet);
	public static string TourWide_RecordTitle => GetFrom(TourWideSet);
	public static string TourWide_RecordLine => GetFrom(TourWideSet);
	public static string TourWide_MoveTitle => GetFrom(TourWideSet);
	public static string TourWide_MoveLine => GetFrom(TourWideSet);
	public static string TourWide_RemoveTitle => GetFrom(TourWideSet);
	public static string TourWide_RemoveLine => GetFrom(TourWideSet);
	public static string TourWide_BedtimeTitle => GetFrom(TourWideSet);
	public static string TourWide_BedtimeLine => GetFrom(TourWideSet);
	public static string TourWide_CarTitle => GetFrom(TourWideSet);
	public static string TourWide_CarLine => GetFrom(TourWideSet);
	public static string TourWide_InTurnTitle => GetFrom(TourWideSet);
	public static string TourWide_InTurnLine => GetFrom(TourWideSet);
	public static string TourWide_VoicesTitle => GetFrom(TourWideSet);
	public static string TourWide_VoicesLine => GetFrom(TourWideSet);
	public static string TourWide_LanguagesTitle => GetFrom(TourWideSet);
	public static string TourWide_LanguagesLine => GetFrom(TourWideSet);
	public static string TourWide_PlanTitle => GetFrom(TourWideSet);
	public static string TourWide_PlanLine => GetFrom(TourWideSet);
}
