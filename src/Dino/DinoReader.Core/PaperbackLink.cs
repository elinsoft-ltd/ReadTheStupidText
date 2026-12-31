using System.Text.RegularExpressions;

namespace DinoReader.Core;

/// <summary>Slice 775 part E: which paperback link a book page shows, and whether the app may open a link at all. Pure: the page only draws the answer and opens the address.</summary>
public static partial class PaperbackLink
{
    /// <summary>The Amazon shops a link may point at. Equal to <c>AMAZON_TOP_LEVELS</c> in <c>worker/paperbacks.ts</c> (a test reads both).</summary>
    public static readonly IReadOnlyList<string> AmazonTopLevels =
        ["com", "co.uk", "de", "fr", "it", "es", "nl", "pl", "se", "ca", "com.au", "co.jp", "in", "com.br", "com.mx", "com.tr", "com.be", "ae", "sa", "sg", "eg"];

    /// <summary>The longest link the app accepts (the Worker's limit).</summary>
    public const int MaxLength = 300;

    private const string EnglishKey = "en";

    /// <summary>What the page shows: the address to open and whether it is the English copy (the row then says "in English").</summary>
    public sealed record Choice(string Url, string Language, bool InEnglish);

    /// <summary>Whether <paramref name="link"/> is an https address on an Amazon shop, with no sign-in part and no port: the only kind the app opens, whatever the list says.</summary>
    public static bool IsAcceptable(string? link)
    {
        if (string.IsNullOrWhiteSpace(link) || link.Length > MaxLength || !Uri.TryCreate(link, UriKind.Absolute, out Uri? uri))
        {
            return false;
        }

        return uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(uri.UserInfo) && uri.IsDefaultPort && HostPattern().IsMatch(uri.Host);
    }

    /// <summary>
    /// The link for the language chosen at the top (the shop's story language): that language's link; without one, the English link, marked "in English"; without either, null (no row).
    /// A link the app does not accept is the same as none.
    /// </summary>
    public static Choice? Choose(IReadOnlyDictionary<string, string>? links, string language)
    {
        if (links is null || links.Count == 0)
        {
            return null;
        }

        string key = UiLanguage.Resolve(language);
        if (links.TryGetValue(key, out string? own) && IsAcceptable(own))
        {
            return new Choice(own, key, InEnglish: false);
        }

        return links.TryGetValue(EnglishKey, out string? english) && IsAcceptable(english) ? new Choice(english, EnglishKey, InEnglish: key != EnglishKey) : null;
    }

    [GeneratedRegex(@"^(www\.)?amazon\.(com|co\.uk|de|fr|it|es|nl|pl|se|ca|com\.au|co\.jp|in|com\.br|com\.mx|com\.tr|com\.be|ae|sa|sg|eg)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HostPattern();
}

/// <summary>Slice 775 E5: counts <c>paperback_shown</c> once for each link language a book page visit shows. A new visit (the page opened again) counts again; a redraw, or a story language that keeps the same link, counts nothing.</summary>
public sealed class PaperbackShownCounter
{
    private readonly HashSet<string> _counted = [];
    private int _visit = -1;

    /// <summary>The link language to count now, or null when this visit counted it already or the page has no link.</summary>
    public string? Take(int visit, PaperbackLink.Choice? shown)
    {
        if (visit != _visit)
        {
            _visit = visit;
            _counted.Clear();
        }

        return shown is not null && _counted.Add(shown.Language) ? shown.Language : null;
    }
}
