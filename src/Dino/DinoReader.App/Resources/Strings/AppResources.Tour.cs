using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 701 part D: the five-step tour after setup (Features/Tour.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager TourSet = FeatureSet("Tour");

	public static string Tour_T1_Title => GetFrom(TourSet);
	public static string Tour_T1_Body => GetFrom(TourSet);
	public static string Tour_T2_Title => GetFrom(TourSet);
	public static string Tour_T2_Body => GetFrom(TourSet);
	public static string Tour_T3_Body => GetFrom(TourSet);
	public static string Tour_T3_Hint => GetFrom(TourSet);
	public static string Tour_T4_Body => GetFrom(TourSet);
	public static string Tour_T4_Hint => GetFrom(TourSet);
	public static string Tour_T5_Title => GetFrom(TourSet);
	public static string Tour_T5_Body => GetFrom(TourSet);
	public static string Tour_T5_Hint => GetFrom(TourSet);
	public static string Tour_Loading => GetFrom(TourSet);
	public static string Tour_ChipLocksIn => GetFrom(TourSet);
}
