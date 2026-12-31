using DinoReader.Core;
using DinoReader.Resources.Strings;

namespace DinoReader;

/// <summary>Slice 648c: the words on the book page that are composed from the listing's numbers and names, in the app language (the backend returns data, the UI composes the copy).</summary>
public static class BookPageText
{
	private const string PartSeparator = " · ";

	/// <summary>"Ages 3–5 · 16 pages · 7 min": each part is left out when the listing gives none.</summary>
	public static string Info(StoreItem item)
	{
		string pages = item.PageCount is { } count ? AppResources.Format(AppResources.BookPage_Pages, count) : string.Empty;
		return string.Join(PartSeparator, new[] { StoreText.Ages(item), pages, StoreText.Length(item) }.Where(part => part.Length > 0));
	}

	/// <summary>The languages the book offers: its own language first, then the languages it has pre-made voices in; empty when the listing names none.</summary>
	public static IReadOnlyList<string> BookLanguages(StoreItem item) =>
		[.. new[] { item.Language }.Concat((item.Audio ?? new Dictionary<string, AudioPackInfo>()).Keys.OrderBy(code => code, StringComparer.Ordinal)).Where(code => !string.IsNullOrWhiteSpace(code)).Distinct()];

	/// <summary>Slice 698 B3 (board 5): the flags line, the shop's story language leading, then the family's other story languages, then the book's others; flags only, no names.</summary>
	public static ShopStoryLanguage.FlagsLine LanguageFlags(StoreItem item, string current) =>
		BookLanguages(item) is { Count: > 0 } book ? ShopStoryLanguage.Flags(StoryLanguages.Current().All, current, book) : new ShopStoryLanguage.FlagsLine([], 0);

	/// <summary>"+14 more": the count and the word the new-books card already has in every app language.</summary>
	public static string MoreFlags(int more) =>
		string.Join(' ', AppResources.Format(AppResources.NewBooks_MoreCount, more), AppResources.NewBooks_MoreWord);

	/// <summary>Slice 775 part D3: the Dino Plus card's line, with "First 7 days free." after it only when the store says this person can have a trial.</summary>
	public static string PlusCardLine(bool withTrial) =>
		withTrial ? string.Join(' ', AppResources.BookPage_PlusCardLine, AppResources.BookPage_PlusTrial) : AppResources.BookPage_PlusCardLine;

	/// <summary>The Dino Plus button's words: "Every book with Dino Plus · from £1.99/month" with the store's own monthly price, or "Every book with Dino Plus" when there is none.</summary>
	public static string PlusButton(string? monthlyPrice) =>
		string.IsNullOrWhiteSpace(monthlyPrice) ? AppResources.DinoPlus_Button : AppResources.DinoPlus_Button + PartSeparator + AppResources.Format(AppResources.BookPage_FromMonth, monthlyPrice);
}
