using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 776 part A: the store search (Features/StoreSearch.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager StoreSearchSet = FeatureSet("StoreSearch");

	public static string StoreSearch_Field => GetFrom(StoreSearchSet);
	public static string StoreSearch_Title => GetFrom(StoreSearchSet);
	public static string StoreSearch_Clear => GetFrom(StoreSearchSet);
	public static string StoreSearch_Authors => GetFrom(StoreSearchSet);
	public static string StoreSearch_Stories => GetFrom(StoreSearchSet);
	public static string StoreSearch_BooksOne => GetFrom(StoreSearchSet);
	public static string StoreSearch_BooksMany => GetFrom(StoreSearchSet);
	public static string StoreSearch_Nothing => GetFrom(StoreSearchSet);
	public static string StoreSearch_Hint => GetFrom(StoreSearchSet);
	public static string StoreSearch_Languages => GetFrom(StoreSearchSet);
}
