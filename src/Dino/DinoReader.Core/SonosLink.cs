using System.Globalization;
using System.Text.Json;
using Sirous.Reading.Application.Reading;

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
    /// has no path or code, so the app opens the address instead. Sonos's "Reauthorize account" sends no state (Slice 771 G1): the values then have none, and so does a state sent empty.
    /// </summary>
    public static SonosHandBack? HandBackOf(Uri callback)
    {
        string path = callback.AbsolutePath;
        string? code = QueryValueOf(callback, CodeParameter);
        string? state = QueryValueOf(callback, StateParameter);
        return path.Length <= 1 || string.IsNullOrEmpty(code) ? null : new SonosHandBack(path, code, string.IsNullOrEmpty(state) ? null : state);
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

/// <summary>The link's result for the Sonos app on Android: the callback address's path, the link code and the state Sonos gave, decoded once; null when Sonos gave none.</summary>
public sealed record SonosHandBack(string CallbackPath, string Code, string? State);

/// <summary>What the store said about the plan when the Connect page asked (Slice 771 C): three answers kept apart, so an answer that is not known yet is never treated as "no Plus".</summary>
public enum SonosPlanAnswer
{
    /// <summary>A running plan (a trial and a grace period count) with its proof in hand: the link can be sent.</summary>
    Plus,

    /// <summary>The store was reached and says the account has no running plan: Plus is offered, nothing is linked.</summary>
    NoPlus,

    /// <summary>The store was not reached, has not said what the account owns yet, or a running plan has no proof yet: the grown-up tries again, nothing is linked and Plus is not offered.</summary>
    NotKnown,
}

/// <summary>What the Connect press does next, from the store's answer and the paid-books switch.</summary>
public enum SonosConnectStep
{
    /// <summary>Send the confirm call (with the proof when there is one).</summary>
    Send,

    /// <summary>Offer Dino Plus and link nothing.</summary>
    OfferPlus,

    /// <summary>Say the store was not reached and offer Try again.</summary>
    TryAgain,
}

/// <summary>What the Worker's answer to the confirm call means for the page.</summary>
public enum SonosConnectAnswer
{
    Linked,
    Expired,
    PlusNeeded,
    StoreBusy,
    Failed,
}

/// <summary>The line about the time left on the plan: nothing, a number of days, or "ends today" (never "0 days left").</summary>
public enum SonosTimeLeftKind
{
    None,
    Days,
    EndsToday,
}

/// <summary>The plan's time left as the page shows it. <paramref name="Ends"/> is the real end the store gave. The app holds no auto-renew flag, so nothing here says whether the plan renews.</summary>
public sealed record SonosTimeLeft(SonosTimeLeftKind Kind, int Days, DateTimeOffset? Ends)
{
    public static SonosTimeLeft None { get; } = new(SonosTimeLeftKind.None, 0, null);
}

/// <summary>The store read of the Connect page: the answer, the proof to send (only with <see cref="SonosPlanAnswer.Plus"/>) and the plan's real end (no end: null, never a guess).</summary>
public sealed record SonosPlanRead(SonosPlanAnswer Answer, string? Proof, DateTimeOffset? Ends)
{
    public static SonosPlanRead Unknown { get; } = new(SonosPlanAnswer.NotKnown, null, null);
}

/// <summary>The two dates the Worker's Connect answer may carry (Slice 771 B3); an older Worker answer has neither, so nothing is shown for it.</summary>
public sealed record SonosConnectDates(DateTimeOffset? PlanEndsAt, DateTimeOffset? NextReconnectAt);

/// <summary>
/// The pure decisions of the Connect page's Plus rule (Slice 771 part C): the three store answers, what each leads to, what the Worker's answer means, and the time-left and reconnect dates. The page only draws them,
/// so Linux tests cover every branch.
/// </summary>
public static class SonosPlus
{
    private const int StatusOk = 200;
    private const int StatusForbidden = 403;
    private const int StatusNotFound = 404;
    private const int StatusTooManyRequests = 429;
    private const int StatusUnavailable = 503;
    private const string PlanEndsField = "planEndsAt";
    private const string NextReconnectField = "nextReconnectAt";

    // Day first, as the store card writes a date; Japanese, Chinese and Korean write the year first.
    private const string DayFirstDate = "d MMM yyyy";
    private const string CjkDate = "yyyy年M月d日";
    private const string KoreanDate = "yyyy년 M월 d일";
    private const char PersianZero = '۰';

    // Held here, not read from the platform: .NET's Farsi month names follow the Persian calendar on Windows, and what an iPhone or Android gives is its own data.
    private static readonly string[] PersianGregorianMonths = ["ژانویه", "فوریه", "مارس", "آوریل", "مه", "ژوئن", "ژوئیه", "اوت", "سپتامبر", "اکتبر", "نوامبر", "دسامبر"];

    /// <summary>A date as the Connect page writes it (Slice 771c): always Gregorian, as the stores' dates are, with the app language's month names and digits; nothing comes from the device's culture.</summary>
    public static string ShownDate(DateTimeOffset date, CultureInfo culture, TimeZoneInfo zone)
    {
        DateTime day = TimeZoneInfo.ConvertTime(date, zone).DateTime;
        AppLanguage language = LanguageOf(culture);
        string written = language == AppLanguage.Persian
            ? string.Create(CultureInfo.InvariantCulture, $"{day.Day} {PersianGregorianMonths[day.Month - 1]} {day.Year}")
            : day.ToString(DateFormatOf(language), GregorianOf(culture));
        return InDigitsOf(written, culture);
    }

    // The culture's own default calendar is not used: it is Persian, Hijri or Buddhist for some cultures and differs between platforms.
    private static DateTimeFormatInfo GregorianOf(CultureInfo culture)
    {
        DateTimeFormatInfo format = (DateTimeFormatInfo)culture.DateTimeFormat.Clone();
        if (culture.OptionalCalendars.OfType<GregorianCalendar>().FirstOrDefault() is { } gregorian)
        {
            format.Calendar = gregorian;
        }

        return format;
    }

    /// <summary>A day count with the digits of the app's other lines in that language: Farsi writes Persian digits, every other language (Arabic too) 0 to 9.</summary>
    public static string ShownCount(int count, CultureInfo culture) => InDigitsOf(count.ToString(culture), culture);

    private static AppLanguage LanguageOf(CultureInfo culture) =>
        AppLanguages.TryParse(RuleSets.PrimaryCode(culture.Name), out AppLanguage language) ? language : AppLanguage.English;

    private static string DateFormatOf(AppLanguage language) => language switch
    {
        AppLanguage.Japanese or AppLanguage.Chinese => CjkDate,
        AppLanguage.Korean => KoreanDate,
        _ => DayFirstDate,
    };

    private static string InDigitsOf(string text, CultureInfo culture) =>
        LanguageOf(culture) == AppLanguage.Persian ? new string([.. text.Select(c => char.IsAsciiDigit(c) ? (char)(PersianZero + (c - '0')) : c)]) : text;

    /// <summary>
    /// The store's answer: <paramref name="reached"/> is true when the read reached the store and the device has internet; <paramref name="state"/> is its answer about the subscription (null when the read did not answer about it, which
    /// includes a read that ended once the prices were in, before ownership was known). An entitled answer without a proof yet is not known, so the link is never sent without one.
    /// </summary>
    public static SonosPlanAnswer AnswerOf(bool reached, SubscriptionState? state, bool hasProof)
    {
        if (!reached || state is not { } answered)
        {
            return SonosPlanAnswer.NotKnown; // Unknown inside an answer is the store saying "nothing at all" (iOS, Slice 466 item 10): it is no plan, not a missing answer
        }

        if (SubscriptionAccess.IsEntitled(answered))
        {
            return hasProof ? SonosPlanAnswer.Plus : SonosPlanAnswer.NotKnown;
        }

        return SonosPlanAnswer.NoPlus;
    }

    /// <summary>True unless the remote config is known and says the paid books are off: a config not read yet counts as on, so nothing is linked without a proof meanwhile.</summary>
    public static bool PaidBooksOn(bool configKnown, bool enabled) => !(configKnown && !enabled);

    /// <summary>What a Connect press does. While the paid-books switch is off (<paramref name="paidBooksOn"/> false) everything is free and the confirm is always sent; a switch that is not known yet counts as on.</summary>
    public static SonosConnectStep StepFor(bool paidBooksOn, SonosPlanAnswer answer) => !paidBooksOn ? SonosConnectStep.Send : answer switch
    {
        SonosPlanAnswer.Plus => SonosConnectStep.Send,
        SonosPlanAnswer.NoPlus => SonosConnectStep.OfferPlus,
        _ => SonosConnectStep.TryAgain,
    };

    /// <summary>What the Worker's answer to the confirm call means. Only a 200 with a Sonos address is a link; 403 says the Worker has no Plus for this home (the store or the rule said so); 429 and 503 say the store could not be asked.</summary>
    public static SonosConnectAnswer AnswerOf(int? status, string? body) => status switch
    {
        StatusOk when SonosLink.CallbackOf(body) is not null => SonosConnectAnswer.Linked,
        StatusNotFound => SonosConnectAnswer.Expired,
        StatusForbidden => SonosConnectAnswer.PlusNeeded,
        StatusTooManyRequests or StatusUnavailable => SonosConnectAnswer.StoreBusy,
        _ => SonosConnectAnswer.Failed,
    };

    /// <summary>The dates of a Connect answer; each is null when the answer has none (an old Worker) or holds something that is not a date. Never a guess.</summary>
    public static SonosConnectDates DatesOf(string? answerJson)
    {
        if (string.IsNullOrEmpty(answerJson))
        {
            return new SonosConnectDates(null, null);
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(answerJson);
            JsonElement root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object ? new SonosConnectDates(DateField(root, PlanEndsField), DateField(root, NextReconnectField)) : new SonosConnectDates(null, null);
        }
        catch (JsonException)
        {
            // no-fallback: not JSON, so there are no dates to show
            return new SonosConnectDates(null, null);
        }
    }

    private static DateTimeOffset? DateField(JsonElement root, string name) =>
        root.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? ParseDate(value.GetString()) : null;

    /// <summary>An ISO date and time as the Worker or the device wrote it, or null when it is empty or not a date.</summary>
    public static DateTimeOffset? ParseDate(string? text) =>
        DateTimeOffset.TryParse(text, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out DateTimeOffset date) ? date : null;

    /// <summary>The text the device keeps for a reconnect date (round-trip ISO).</summary>
    public static string DateText(DateTimeOffset date) => date.ToUniversalTime().ToString("o", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// The time left: counted in calendar days of <paramref name="zone"/> (the device's own), so a plan that ends tomorrow at 00:30 is "1 day" at 23:50 and a plan that ends later today is "ends today", never "0 days".
    /// No end date, or an end already past, shows nothing.
    /// </summary>
    public static SonosTimeLeft TimeLeftOf(DateTimeOffset? ends, DateTimeOffset now, TimeZoneInfo zone)
    {
        if (ends is not { } end || end <= now)
        {
            return SonosTimeLeft.None;
        }

        int days = (TimeZoneInfo.ConvertTime(end, zone).Date - TimeZoneInfo.ConvertTime(now, zone).Date).Days;
        return days <= 0 ? new SonosTimeLeft(SonosTimeLeftKind.EndsToday, 0, end) : new SonosTimeLeft(SonosTimeLeftKind.Days, days, end);
    }

    /// <summary>
    /// The record the Connect page draws the time left from (Slice 771c). A device read gives no confirmed end, so a plan ending within a day showed no date although the Worker had confirmed it before the read: when the read kept that same
    /// end, it is still the confirmed one. An end the read changed (a new one, or "now" in place of a passed one) is not carried, so no guess is ever shown.
    /// </summary>
    public static SubscriptionRecord? WithConfirmedEnd(SubscriptionRecord? before, SubscriptionRecord? after) =>
        before is { Confirmed: true, EndsAt: { } end } && after is { Confirmed: false } && after.EndsAt == end && SubscriptionAccess.IsEntitled(after.State) ? after with { Confirmed = true } : after;

    /// <summary>True when the kept reconnect date has passed: the page says it is time to connect again.</summary>
    public static bool ReconnectDue(DateTimeOffset? kept, DateTimeOffset now) => kept is { } date && date <= now;

    /// <summary>The reconnect date to keep after a Connect: the Worker's, or the old one when the answer had none (an older Worker); never a date worked out here.</summary>
    public static DateTimeOffset? ReconnectToKeep(SonosConnectDates answer, DateTimeOffset? kept) => answer.NextReconnectAt ?? kept;
}
