using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 701 part D: the two-stop tour after setup (Features/Tour.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager TourSet = FeatureSet("Tour");

	public static string Tour_T1_Title => GetFrom(TourSet);
	public static string Tour_T1_Body => GetFrom(TourSet);
	public static string Tour_T2_Title => GetFrom(TourSet);
	public static string Tour_T2_Body => GetFrom(TourSet);
}
