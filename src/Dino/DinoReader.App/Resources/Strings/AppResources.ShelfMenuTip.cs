using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 618: the first-unlock tip over the shelf (Features/ShelfMenuTip.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager ShelfMenuTipSet = FeatureSet("ShelfMenuTip");

	public static string ShelfMenuTip_Title => GetFrom(ShelfMenuTipSet);
	public static string ShelfMenuTip_Body => GetFrom(ShelfMenuTipSet);
	public static string ShelfMenuTip_GotIt => GetFrom(ShelfMenuTipSet);
}
