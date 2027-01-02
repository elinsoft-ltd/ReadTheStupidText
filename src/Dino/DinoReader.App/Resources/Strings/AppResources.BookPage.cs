using System.Resources;

namespace DinoReader.Resources.Strings;

// Slice 648c: the book page (Features/BookPage.resx and its language files).
public static partial class AppResources
{
	private static readonly ResourceManager BookPageSet = FeatureSet("BookPage");

	public static string BookPage_Buy => GetFrom(BookPageSet);
	public static string BookPage_GetForFree => GetFrom(BookPageSet);
	public static string BookPage_Included => GetFrom(BookPageSet);
	public static string BookPage_FromMonth => GetFrom(BookPageSet);
	public static string BookPage_Inside => GetFrom(BookPageSet);
	public static string BookPage_MoreBy => GetFrom(BookPageSet);

	// Slice 776 part B (board Author): the writer's page and its links.
	public static string BookPage_AuthorOpen => GetFrom(BookPageSet);
	public static string BookPage_Author => GetFrom(BookPageSet);
	public static string BookPage_SortPopular => GetFrom(BookPageSet);
	public static string BookPage_SortNewest => GetFrom(BookPageSet);
	public static string BookPage_SortAZ => GetFrom(BookPageSet);
	public static string BookPage_SortBy => GetFrom(BookPageSet);
	public static string BookPage_IfYouLike => GetFrom(BookPageSet);
	public static string BookPage_Pages => GetFrom(BookPageSet);
	public static string BookPage_OnYourShelf => GetFrom(BookPageSet);
	public static string BookPage_LoadingPicture => GetFrom(BookPageSet);
	public static string BookPage_About => GetFrom(BookPageSet);
	public static string BookPage_NeedsUpdate => GetFrom(BookPageSet); // Slice 806 D2: the owner's words beside a Get that only a newer app can do
	public static string BookPage_UpdateApp => GetFrom(BookPageSet); // Slice 806 D3: the words on such a book's cover in the Store

	// Slice 775 part D (mocks Book, Offer, Thanks): the "This book" and Dino Plus cards, the offer tag, and "Thank you!" after a purchase.
	public static string BookPage_KeepGoing => GetFrom(BookPageSet);
	public static string BookPage_ThisBook => GetFrom(BookPageSet);
	public static string BookPage_PayOnce => GetFrom(BookPageSet);
	public static string BookPage_BuyThisBook => GetFrom(BookPageSet);
	public static string BookPage_Offer => GetFrom(BookPageSet);
	public static string BookPage_PlusName => GetFrom(BookPageSet);
	public static string BookPage_PlusCardLine => GetFrom(BookPageSet);
	public static string BookPage_PlusTrial => GetFrom(BookPageSet);
	public static string BookPage_SeePlus => GetFrom(BookPageSet);
	public static string BookPage_PlusOnlyNote => GetFrom(BookPageSet);
	public static string BookPage_ThankYou => GetFrom(BookPageSet);
	public static string BookPage_ThankYouBody => GetFrom(BookPageSet);
	public static string BookPage_ThankYouShelf => GetFrom(BookPageSet);
	public static string BookPage_ThankYouStore => GetFrom(BookPageSet);
	public static string BookPage_ThankYouHint => GetFrom(BookPageSet);
	public static string BookPage_Paperback => GetFrom(BookPageSet);
	public static string BookPage_PaperbackShop => GetFrom(BookPageSet);
	public static string BookPage_PaperbackShopEnglish => GetFrom(BookPageSet);
	public static string BookPage_PaperbackSpoken => GetFrom(BookPageSet);
	public static string BookPage_PaperbackSpokenEnglish => GetFrom(BookPageSet);
}
