using DinoReader.Core;
using DinoReader.Resources.Strings;

namespace DinoReader;

/// <summary>Slice 648c: the words on the book page that are composed from the listing's numbers and names, in the app language (the backend returns data, the UI composes the copy).</summary>
public static class BookPageText
{
	private const string PartSeparator = " · ";
	private const string NameSeparator = ", ";

	/// <summary>"Ages 3–5 · 16 pages · 7 min": each part is left out when the listing gives none.</summary>
	public static string Info(StoreItem item)
	{
		string pages = item.PageCount is { } count ? AppResources.Format(AppResources.BookPage_Pages, count) : string.Empty;
		return string.Join(PartSeparator, new[] { StoreText.Ages(item), pages, StoreText.Length(item) }.Where(part => part.Length > 0));
	}

	/// <summary>The languages line ("English, فارسی"): the book's own language first, then the languages it has pre-made voices in; empty when the listing names none.</summary>
	public static string Languages(StoreItem item)
	{
		IEnumerable<string> codes = new[] { item.Language }.Concat((item.Audio ?? new Dictionary<string, AudioPackInfo>()).Keys.OrderBy(code => code, StringComparer.Ordinal));
		return string.Join(NameSeparator, codes.Where(code => !string.IsNullOrWhiteSpace(code)).Distinct().Select(NameOf));
	}

	private static string NameOf(string code) =>
		LanguageNames.All.Any(l => l.Code == code) ? LanguageNames.NativeName(code) : code;

	/// <summary>The Dino Plus button's words: "Every book with Dino Plus · from £1.99/month" with the store's own monthly price, or "Every book with Dino Plus" when there is none.</summary>
	public static string PlusButton(string? monthlyPrice) =>
		string.IsNullOrWhiteSpace(monthlyPrice) ? AppResources.DinoPlus_Button : AppResources.DinoPlus_Button + PartSeparator + AppResources.Format(AppResources.BookPage_FromMonth, monthlyPrice);
}
