using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 666: the paid-shelf strings (Features/PaidShelf.resx and its language files): a locked book that never had a subscription must not say one ended; templates with {0} go through AppResources.Format.
public static partial class AppResources
{
	private static readonly ResourceManager PaidShelfSet = FeatureSet("PaidShelf");

	public static string PaidShelf_BannerTitle => GetFrom(PaidShelfSet);
	public static string PaidShelf_BannerBody_One => GetFrom(PaidShelfSet);
	public static string PaidShelf_BannerBody_Other => GetFrom(PaidShelfSet);
	public static string PaidShelf_Locked => GetFrom(PaidShelfSet);
	public static string PaidShelf_Subscribe => GetFrom(PaidShelfSet);
}
