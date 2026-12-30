using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 648e: the free preview (Features/Preview.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager PreviewSet = FeatureSet("Preview");

	public static string Preview_Button => GetFrom(PreviewSet);
	public static string Preview_Chip => GetFrom(PreviewSet);
	public static string Preview_EndTitle => GetFrom(PreviewSet);
	public static string Preview_EndBody => GetFrom(PreviewSet);
	public static string Preview_BackToBooks => GetFrom(PreviewSet);
	public static string Preview_ForGrownUps => GetFrom(PreviewSet);
	public static string Preview_Unavailable => GetFrom(PreviewSet);
	public static string Preview_Close => GetFrom(PreviewSet);
	public static string Preview_Waiting => GetFrom(PreviewSet);
	public static string Preview_Failed => GetFrom(PreviewSet);
}
