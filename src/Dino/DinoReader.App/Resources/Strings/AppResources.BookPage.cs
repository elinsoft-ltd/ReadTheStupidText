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
	public static string BookPage_SameAuthor => GetFrom(BookPageSet);
	public static string BookPage_IfYouLike => GetFrom(BookPageSet);
	public static string BookPage_Pages => GetFrom(BookPageSet);
	public static string BookPage_OnYourShelf => GetFrom(BookPageSet);
	public static string BookPage_LoadingPicture => GetFrom(BookPageSet);
	public static string BookPage_About => GetFrom(BookPageSet);
}
