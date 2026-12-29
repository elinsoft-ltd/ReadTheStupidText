using System.Globalization;
using DinoReader.Resources.Strings;

namespace DinoReader;

/// <summary>The upper-case form of a group heading, cased as the app's language writes it (Turkish i is İ, ı is I). Plain .NET, so the tests link this file.</summary>
public static class HeadingText
{
	// Turkish, Azerbaijani and Crimean Tatar share the dotted and dotless i pairs.
	private static readonly HashSet<string> DottedILanguages = ["tr", "az", "crh"];

	public static string Upper(string text)
	{
		CultureInfo culture = AppResources.Culture ?? CultureInfo.CurrentUICulture;
		// The i and ı pairs are mapped by hand: the device's culture data has put the dotless I on a Turkish heading three times.
		return DottedILanguages.Contains(culture.TwoLetterISOLanguageName)
			? text.Replace('i', 'İ').Replace('ı', 'I').ToUpperInvariant()
			: text.ToUpperInvariant();
	}
}
