using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 648d: the store home, All books and the filters (Features/StoreHome.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager StoreHomeSet = FeatureSet("StoreHome");

	public static string StoreHome_GettingBooks => GetFrom(StoreHomeSet); // Slice 754 B2: the wait while the shop's list is fetched
	public static string StoreHome_FreeBooks => GetFrom(StoreHomeSet);
	public static string StoreHome_FreeLine => GetFrom(StoreHomeSet);
	public static string StoreHome_Highlights => GetFrom(StoreHomeSet);
	public static string StoreHome_NewLine => GetFrom(StoreHomeSet);
	public static string StoreHome_KidsRow => GetFrom(StoreHomeSet);
	public static string StoreHome_KidsLine => GetFrom(StoreHomeSet);
	public static string StoreHome_PopularLine => GetFrom(StoreHomeSet);
	public static string StoreHome_ByTheme => GetFrom(StoreHomeSet);
	public static string StoreHome_ThemeBedtime => GetFrom(StoreHomeSet);
	public static string StoreHome_ThemeAnimals => GetFrom(StoreHomeSet);
	public static string StoreHome_ThemeFunny => GetFrom(StoreHomeSet);
	public static string StoreHome_ThemeFairyTales => GetFrom(StoreHomeSet);
	public static string StoreHome_ThemeShortReads => GetFrom(StoreHomeSet);
	public static string StoreHome_SeeAll => GetFrom(StoreHomeSet);
	public static string StoreHome_SeeAllOf => GetFrom(StoreHomeSet);
	public static string StoreHome_AddFilter => GetFrom(StoreHomeSet);
	public static string StoreHome_FilterBooks => GetFrom(StoreHomeSet);
	public static string StoreHome_FilterPanelTitle => GetFrom(StoreHomeSet);
	public static string StoreHome_ClearAll => GetFrom(StoreHomeSet);
	public static string StoreHome_GroupThemes => GetFrom(StoreHomeSet);
	public static string StoreHome_GroupAge => GetFrom(StoreHomeSet);
	public static string StoreHome_GroupPrice => GetFrom(StoreHomeSet);
	public static string StoreHome_ShowBooks => GetFrom(StoreHomeSet);
	public static string StoreHome_ShowOne => GetFrom(StoreHomeSet);
	public static string StoreHome_CountBooks => GetFrom(StoreHomeSet);
	public static string StoreHome_CountOne => GetFrom(StoreHomeSet);
	public static string StoreHome_NotOnShelf => GetFrom(StoreHomeSet);
	public static string StoreHome_NoMatch => GetFrom(StoreHomeSet);
	public static string StoreHome_RemoveFilter => GetFrom(StoreHomeSet);
	public static string StoreHome_ChipOn => GetFrom(StoreHomeSet);
	public static string StoreHome_ChipOff => GetFrom(StoreHomeSet);
	// Slice 776 part C: the top rows On offer and Paperbacks, the Paperback and Author filters and the author picker
	public static string StoreHome_OnOffer => GetFrom(StoreHomeSet);
	public static string StoreHome_OnOfferLine => GetFrom(StoreHomeSet);
	public static string StoreHome_Paperbacks => GetFrom(StoreHomeSet);
	public static string StoreHome_PaperbacksLine => GetFrom(StoreHomeSet);
	public static string StoreHome_GroupPaperback => GetFrom(StoreHomeSet);
	public static string StoreHome_PaperbackAvailable => GetFrom(StoreHomeSet);
	public static string StoreHome_GroupAuthor => GetFrom(StoreHomeSet);
	public static string StoreHome_AnyAuthor => GetFrom(StoreHomeSet);
	public static string StoreHome_PickAuthor => GetFrom(StoreHomeSet);
	public static string StoreHome_SearchAuthors => GetFrom(StoreHomeSet);
}
