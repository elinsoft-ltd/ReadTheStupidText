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
	public static string TourWide_RecordTitle => GetFrom(TourWideSet);
	public static string TourWide_RecordLine => GetFrom(TourWideSet);
	public static string TourWide_MoveTitle => GetFrom(TourWideSet);
	public static string TourWide_MoveLine => GetFrom(TourWideSet);
	public static string TourWide_RemoveTitle => GetFrom(TourWideSet);
	public static string TourWide_RemoveLine => GetFrom(TourWideSet);
	public static string TourWide_LanguagesTitle => GetFrom(TourWideSet); // still the title of the book page's languages row (StorePage.xaml)
}
