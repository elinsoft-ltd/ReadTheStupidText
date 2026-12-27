using System.Text.RegularExpressions;

namespace DinoReader.Core;

/// <summary>
/// Slice 756: where an install came from, as one value from a closed set: a campaign name of our own short links, or one of five fixed words. The store's text itself
/// (with its click ids) goes in here and never comes out, so nothing else of it can be stored, logged or sent. <c>worker/events/lists.ts</c> holds the same words and
/// <c>worker/campaign-links.ts</c> the same name pattern; <c>UsageContextTests</c> compares them.
/// </summary>
public static partial class InstallCampaign
{
    public const string GoogleAds = "google-ads";
    public const string AppleAds = "apple-ads";
    public const string Organic = "organic";
    public const string Other = "other";

    /// <summary>The store never answered (<see cref="Other"/> is an answer that names no campaign of ours).</summary>
    public const string Unavailable = "unavailable";

    public static IReadOnlyList<string> Words { get; } = [GoogleAds, AppleAds, Organic, Other, Unavailable];

    /// <summary>The longest campaign name (<c>MAX_SLUG_LENGTH</c> of the Worker).</summary>
    public const int MaxNameLength = 64;

    /// <summary>The Worker's <c>SLUG</c>: <c>channel-audience-lang-yymm[-n]</c>.</summary>
    public const string NamePattern = "^([a-z0-9]+)-([a-z0-9]+)-([a-z0-9]+)-([0-9]{4})(?:-([0-9]+))?\\z";

    private const string CampaignKey = "utm_campaign";
    private const string MediumKey = "utm_medium";
    private static readonly string[] GoogleClickKeys = ["gclid", "gbraid", "wbraid"];

    /// <summary>The value for the text Google Play returned: our campaign name when it carries one, else a fixed word. No text at all is <see cref="Organic"/>: Play answered and named nothing.</summary>
    public static string Of(string? referrer)
    {
        if (string.IsNullOrWhiteSpace(referrer))
        {
            return Organic;
        }

        Dictionary<string, string> fields = FieldsOf(referrer);
        string campaign = fields.GetValueOrDefault(CampaignKey, string.Empty).ToLowerInvariant();
        if (IsName(campaign))
        {
            return campaign;
        }

        if (GoogleClickKeys.Any(key => fields.GetValueOrDefault(key, string.Empty).Length > 0))
        {
            return GoogleAds;
        }

        return fields.GetValueOrDefault(MediumKey) == Organic ? Organic : Other;
    }

    /// <summary>Whether <paramref name="value"/> may be stored, stamped and sent.</summary>
    public static bool IsValue(string? value) => value is not null && (Words.Contains(value) || IsName(value));

    private static bool IsName(string text) => text.Length <= MaxNameLength && NameRegex().IsMatch(text);

    // "a=1&b=2"; a text that arrives encoded as a whole ("a%3D1%26b%3D2") is decoded once first. The first of a repeated key wins.
    private static Dictionary<string, string> FieldsOf(string referrer)
    {
        string text = referrer.Contains('=') ? referrer : Uri.UnescapeDataString(referrer);
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string pair in text.Split('&'))
        {
            string[] parts = pair.Split('=', 2);
            if (parts.Length == 2)
            {
                fields.TryAdd(parts[0].Trim().ToLowerInvariant(), Uri.UnescapeDataString(parts[1]).Trim());
            }
        }

        return fields;
    }

    [GeneratedRegex(NamePattern, RegexOptions.CultureInvariant)]
    private static partial Regex NameRegex();
}
