using System.Text.Json;

namespace DinoReader.Core;

/// <summary>
/// The pure part of linking a Sonos home to Dino (Slice 438): reading the link Sonos opens, the languages the link screen offers, the
/// message the app sends to the Worker and the Sonos address the Worker answers with. No UI and no network, so it is unit-tested.
/// </summary>
public static class SonosLink
{
    public const string Scheme = "dinoreader";
    public const string LinkHost = "sonos-link";
    public const string CodeParameter = "code";
    public const int CodeLength = 32;

    // Slice 766 item 4: the extras the Sonos app on Android reads from the result (docs.sonos.com/docs/add-app-authentication).
    public const string CallbackPathExtra = "com.sonos.MusicServicesWizard.extras.callbackPath";
    public const string CodeExtra = "com.sonos.MusicServicesWizard.extras.code";
    public const string StateExtra = "com.sonos.MusicServicesWizard.extras.state";
    private const string StateParameter = "state";
    private const string SonosPackagePrefix = "com.sonos.";

    private const string SiteHost = "dinoreader.sirous.uk";
    // Slice 479 A4: Sonos now gets the Elinsoft host (Slice 467), links already handed out carry the old one; the app's own calls keep SiteHost.
    private const string ElinsoftSiteHost = "dino.elinsoft.co.uk";
    private static readonly string[] LinkPageHosts = [SiteHost, ElinsoftSiteHost];
    private const string SonosHost = "sonos.com";
    private const string SonosSchemePrefix = "sonos";
    private const string OperationField = "op";
    private const string ConfirmOperation = "confirm";
    private const string LanguageField = "language";
    private const string ProofField = "proof";
    private const string ClaimField = "claim";
    private const string VersionField = "version";
    private const int ClaimBytes = 16;
    private const string CallbackField = "callback";
    private const string ProofStoredField = "proofStored";
    private const string ClaimStoredField = "claimStored";

    /// <summary>
    /// The link code of a link the app was opened with (<c>dinoreader://sonos-link?code=...</c>, or the same query on the Dino site's
    /// <c>sonos-link.html</c> page), or null for any other link or a code that is not 32 lower-case hex digits.
    /// </summary>
    public static string? CodeOf(string? link)
    {
        if (!Uri.TryCreate(link, UriKind.Absolute, out Uri? uri) || !IsLinkAddress(uri))
        {
            return null;
        }

        return QueryValueOf(uri, CodeParameter) is { } code && IsCode(code) ? code : null;
    }

    // The first value of a query parameter, percent-decoded once (a plus stays a plus), or null when the query has none.
    private static string? QueryValueOf(Uri uri, string name)
    {
        foreach (string part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int equals = part.IndexOf('=');
            if (equals > 0 && part[..equals] == name)
            {
                return Uri.UnescapeDataString(part[(equals + 1)..]);
            }
        }

        return null;
    }

    private static bool IsLinkAddress(Uri uri) =>
        (uri.Scheme == Scheme && uri.Host == LinkHost)
        || (uri.Scheme == Uri.UriSchemeHttps && LinkPageHosts.Contains(uri.Host) && uri.AbsolutePath.EndsWith("/sonos-link.html", StringComparison.Ordinal));

    private static bool IsCode(string value) =>
        value.Length == CodeLength && value.All(c => c is (>= '0' and <= '9') or (>= 'a' and <= 'f'));

    /// <summary>The story languages the link screen offers: the app's reading language first (English when it is not one of the fifteen), then the rest in the app's order.</summary>
    public static IReadOnlyList<string> LanguagesFor(string? readingLanguage)
    {
        string first = UiLanguage.Resolve(readingLanguage);
        return [first, .. UiLanguage.Supported.Where(code => code != first)];
    }

    /// <summary>A new random claim for one link (Slice 466 item 1): 32 lower-case hex digits, the shape the Worker accepts. The app keeps it in SecureStorage; the Worker keeps only its hash.</summary>
    public static string NewClaim() => Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(ClaimBytes)).ToLowerInvariant();

    /// <summary>The JSON the app posts to the Worker when the grown-up presses Connect. <paramref name="proof"/> is the subscription proof key (Slice 439), null until then.</summary>
    public static string ConfirmBody(string code, string language, string? proof = null, string? claim = null, string? version = null)
    {
        var fields = new Dictionary<string, string>
        {
            [OperationField] = ConfirmOperation,
            [CodeParameter] = code,
            [LanguageField] = language,
        };
        if (!string.IsNullOrEmpty(proof))
        {
            fields[ProofField] = proof;
        }

        if (!string.IsNullOrEmpty(claim))
        {
            fields[ClaimField] = claim;
        }

        if (!string.IsNullOrEmpty(version))
        {
            fields[VersionField] = version; // Slice 479 B2: the Worker counts it on the confirm row, so a stuck link ties to an app build
        }

        return JsonSerializer.Serialize(fields);
    }

    /// <summary>
    /// The Sonos address the Worker's answer names, which the app opens to hand control back to Sonos; null when the answer has none or the address is not
    /// Sonos's own (a <c>sonos...:</c> app scheme, or https on sonos.com), so the app never opens anything else.
    /// </summary>
    public static Uri? CallbackOf(string? answerJson)
    {
        if (string.IsNullOrEmpty(answerJson))
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(answerJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty(CallbackField, out JsonElement value)
                || value.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            return Uri.TryCreate(value.GetString(), UriKind.Absolute, out Uri? callback) && IsSonosAddress(callback) ? callback : null;
        }
        catch (JsonException)
        {
            // no-fallback: not JSON, so there is no address to open
            return null;
        }
    }

    /// <summary>
    /// True only when the Worker's answer says it kept the subscription proof (<c>proofStored: true</c>); an answer without the field, or one that is not JSON, counts as not kept, so the app
    /// remembers a proof for renewal only when the Worker holds one to replace (review 3, finding 1).
    /// </summary>
    public static bool ProofStoredOf(string? answerJson) => FlagOf(answerJson, ProofStoredField);

    /// <summary>True only when the Worker's answer says it kept the link's claim (<c>claimStored: true</c>); a database without the claim column answers false, so the app does not remember a claim nothing can match.</summary>
    public static bool ClaimStoredOf(string? answerJson) => FlagOf(answerJson, ClaimStoredField);

    private static bool FlagOf(string? answerJson, string field)
    {
        if (string.IsNullOrEmpty(answerJson))
        {
            return false;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(answerJson);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty(field, out JsonElement value)
                && value.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            // no-fallback: not JSON, so no proof was reported as kept
            return false;
        }
    }

    private static bool IsSonosAddress(Uri uri) =>
        uri.Scheme == Uri.UriSchemeHttps
            ? uri.Host == SonosHost || uri.Host.EndsWith("." + SonosHost, StringComparison.Ordinal)
            : uri.Scheme.StartsWith(SonosSchemePrefix, StringComparison.Ordinal);

    /// <summary>
    /// The three values the Sonos app on Android reads from the activity result (Slice 766 item 4), split from the Worker's callback address; null when the address
    /// has no path, state or code, so the app opens the address instead.
    /// </summary>
    public static SonosHandBack? HandBackOf(Uri callback)
    {
        string path = callback.AbsolutePath;
        string? code = QueryValueOf(callback, CodeParameter);
        string? state = QueryValueOf(callback, StateParameter);
        return path.Length <= 1 || string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state) ? null : new SonosHandBack(path, code, state);
    }

    /// <summary>True for the package of a Sonos app (<c>com.sonos.acr2</c>, ...): only such a caller waits for the link's result.</summary>
    public static bool IsSonosApp(string? package) => package?.StartsWith(SonosPackagePrefix, StringComparison.Ordinal) == true;
}

/// <summary>
/// Which handler a link code goes to, and the one code that waits while there is none (Slice 766): the handler attached last wins, and only that one can be detached.
/// Not thread-safe: the app's <c>SonosLinkRouter</c> calls it on the main thread.
/// </summary>
public sealed class SonosLinkSlot
{
    private Action<string>? _open;
    private string? _pending;

    public void Offer(string code)
    {
        if (_open is { } open)
        {
            open(code);
        }
        else
        {
            _pending = code;
        }
    }

    public void Attach(Action<string> open)
    {
        _open = open;
        if (_pending is { } code)
        {
            _pending = null;
            open(code);
        }
    }

    public void Detach(Action<string> open)
    {
        if (_open == open)
        {
            _open = null;
        }
    }
}

/// <summary>The link's result for the Sonos app on Android: the callback address's path, the link code and the state Sonos gave, decoded once.</summary>
public sealed record SonosHandBack(string CallbackPath, string Code, string State);
