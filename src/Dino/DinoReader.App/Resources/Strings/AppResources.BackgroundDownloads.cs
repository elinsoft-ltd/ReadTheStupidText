using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 596: the shelf's dark covers, the updating bar, the failure banner and the slow-internet pop-up (Features/BackgroundDownloads.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager BackgroundDownloadsSet = FeatureSet("BackgroundDownloads");

	public static string Shelf_DownloadFailed_One => GetFrom(BackgroundDownloadsSet);
	public static string Shelf_DownloadFailed_Other => GetFrom(BackgroundDownloadsSet);
	public static string Shelf_Updating => GetFrom(BackgroundDownloadsSet);
	public static string Shelf_Downloading_A11y => GetFrom(BackgroundDownloadsSet);
	public static string Shelf_DownloadFailed_A11y => GetFrom(BackgroundDownloadsSet);
	public static string Shelf_Updating_A11y => GetFrom(BackgroundDownloadsSet);
	public static string SlowInternet_Body => GetFrom(BackgroundDownloadsSet);
	public static string SlowInternet_OnlyHigh => GetFrom(BackgroundDownloadsSet);
}
