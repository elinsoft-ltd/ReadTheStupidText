namespace Sirous.Reading.Application.Usage;

/// <summary>Slice 754 E1: who a failed store call was asking: the closed list the Worker keeps by position (<c>STORE_CALL_SOURCES</c>), so a new value goes at its end.</summary>
public static class StoreCallSource
{
    /// <summary>The app's own server: the book list, covers, book files, and what it says about a plan's end.</summary>
    public const string OurServer = "our_server";
    public const string Google = "google";
    public const string Apple = "apple";
    public const string Microsoft = "microsoft";

    /// <summary>The app itself, or nobody outside known to have been asked: a file on the phone, a page that could not be drawn.</summary>
    public const string App = "app";

    public static IReadOnlyList<string> All { get; } = [OurServer, Google, Apple, Microsoft, App];

    private const string Android = "android";
    private const string Ios = "ios";
    private const string Windows = "windows";

    /// <summary>The company whose store sells on the platform (<c>android</c>, <c>ios</c>, <c>windows</c>); <see cref="App"/> for any other name.</summary>
    public static string OfPlatform(string platform) => platform switch
    {
        Android => Google,
        Ios => Apple,
        Windows => Microsoft,
        _ => App,
    };
}

/// <summary>Slice 754 E1: what the failed store call was for: the closed list the Worker keeps by position (<c>STORE_CALL_SITES</c>), so a new value goes at its end.</summary>
public static class StoreCallSite
{
    public const string Other = "other";
    public const string BookList = "book_list";
    public const string Cover = "cover";
    public const string InsidePicture = "inside_picture";

    /// <summary>A book the person asked for.</summary>
    public const string BookFile = "book_file";

    /// <summary>A newer or sharper copy of a book already on the shelf, fetched by itself.</summary>
    public const string BookUpdate = "book_update";

    /// <summary>The last list saved on the phone.</summary>
    public const string SavedList = "saved_list";

    /// <summary>The shop page itself.</summary>
    public const string ShopPage = "shop_page";
    public const string Prices = "prices";

    /// <summary>What the account owns.</summary>
    public const string Owned = "owned";
    public const string Buy = "buy";
    public const string Redeem = "redeem";
    public const string Manage = "manage";

    /// <summary>When the plan ends, asked of the app's own server.</summary>
    public const string PlanEnd = "plan_end";
    public const string Acknowledge = "acknowledge";

    public static IReadOnlyList<string> All { get; } =
        [Other, BookList, Cover, InsidePicture, BookFile, BookUpdate, SavedList, ShopPage, Prices, Owned, Buy, Redeem, Manage, PlanEnd, Acknowledge];
}

/// <summary>Slice 754 E1: the phone's network when the call failed: the closed list the Worker keeps by position (<c>STORE_CALL_NETWORKS</c>), so a new value goes at its end. Never a network's name.</summary>
public static class StoreCallNetwork
{
    public const string Offline = "offline";
    public const string Wifi = "wifi";
    public const string Cellular = "cellular";
    public const string Ethernet = "ethernet";
    public const string Other = "other";

    public static IReadOnlyList<string> All { get; } = [Offline, Wifi, Cellular, Ethernet, Other];

    /// <summary>The kind of the network in use; with several at once the one a phone prefers (cable, then Wi-Fi, then mobile data).</summary>
    public static string Of(bool internet, bool wifi, bool cellular, bool ethernet) => (internet, ethernet, wifi, cellular) switch
    {
        (false, _, _, _) => Offline,
        (_, true, _, _) => Ethernet,
        (_, _, true, _) => Wifi,
        (_, _, _, true) => Cellular,
        _ => Other,
    };
}

/// <summary>
/// Slice 754 E1: the facts of one failed store call, for its <c>store:*</c> fallback row: closed values and whole numbers only, never an address, a product or a message. A null is a fact nobody knew; the Worker keeps the rest.
/// </summary>
/// <param name="Source">A <see cref="StoreCallSource"/>.</param>
/// <param name="Site">A <see cref="StoreCallSite"/>.</param>
/// <param name="HttpStatus">The status the app's own server answered with; null when it did not answer, or a store was asked.</param>
/// <param name="Try">Which try of the same job failed, 1 for the first; null for a call nobody retries.</param>
/// <param name="ElapsedMs">How long the failed call took.</param>
/// <param name="Network">A <see cref="StoreCallNetwork"/>, read at the moment the call failed; null only for a failure reported from where it happened with no facts, which the app's counter fills in.</param>
public sealed record StoreCallFacts(string Source, string Site, int? HttpStatus = null, int? Try = null, int? ElapsedMs = null, string? Network = null)
{
    /// <summary>The highest try number sent; a later try is sent as this.</summary>
    public const int MaxTry = 9;

    /// <summary>The longest time sent (the Worker keeps whole numbers to a million): a little under 17 minutes.</summary>
    public const int MaxElapsedMs = 1_000_000;

    private const int MinHttpStatus = 100;
    private const int MaxHttpStatus = 599;

    /// <summary>These facts with every number inside the range the Worker keeps; a status outside HTTP's own range is dropped.</summary>
    public StoreCallFacts InRange() => this with
    {
        HttpStatus = HttpStatus is >= MinHttpStatus and <= MaxHttpStatus ? HttpStatus : null,
        Try = Try is { } number ? Math.Clamp(number, 1, MaxTry) : null,
        ElapsedMs = ElapsedMs is { } elapsed ? Math.Clamp(elapsed, 0, MaxElapsedMs) : null,
    };

    /// <summary>A time as whole milliseconds, never past <see cref="MaxElapsedMs"/>.</summary>
    public static int Milliseconds(TimeSpan elapsed) => (int)Math.Clamp(elapsed.TotalMilliseconds, 0, MaxElapsedMs);

    /// <summary>What a reason alone says about a store failure whose place reports no facts of its own: who was asked and for what, on the store of <paramref name="platform"/>.</summary>
    public static StoreCallFacts OfReason(string reason, string platform) => reason switch
    {
        FallbackReason.StoreUnreachable or FallbackReason.StoreTimeout or FallbackReason.StoreNoNetwork or FallbackReason.StoreDns or FallbackReason.StoreTls or FallbackReason.StoreHttp5xx or FallbackReason.StoreHttp4xx
            => new(StoreCallSource.OurServer, StoreCallSite.Other),
        FallbackReason.DownloadRefused or FallbackReason.PurchaseNotValid => new(StoreCallSource.OurServer, StoreCallSite.BookFile),
        FallbackReason.UpdateCheckFailed or FallbackReason.QuickUpgradeFailed => new(StoreCallSource.App, StoreCallSite.BookUpdate),
        FallbackReason.PricesMissing or FallbackReason.BillingError => new(StoreCallSource.OfPlatform(platform), StoreCallSite.Prices),
        FallbackReason.StoreSettleTimeout => new(StoreCallSource.OfPlatform(platform), StoreCallSite.Owned),
        FallbackReason.BuyAskFailed => new(StoreCallSource.OfPlatform(platform), StoreCallSite.Buy),
        FallbackReason.AcknowledgeFailed => new(StoreCallSource.OfPlatform(platform), StoreCallSite.Acknowledge),
        FallbackReason.StoreNotAssociated or FallbackReason.StoreNoWindow or FallbackReason.InAppUpdateFailed => new(StoreCallSource.OfPlatform(platform), StoreCallSite.Other),
        _ => new(StoreCallSource.App, StoreCallSite.Other),
    };
}

/// <summary>One <c>store:*</c> fallback row to send: how many times it happened this session, with the facts and the store code of the latest time.</summary>
/// <param name="Part">The price groups of <c>prices_missing</c> or the book of <c>buy_ask_failed</c>; empty for every other reason.</param>
public sealed record StoreFallbackRow(string Reason, string Part, string Language, int Count, StoreCallFacts Facts, int? StoreCode);

/// <summary>
/// Slice 754 E1: the session's store fallbacks. The same once-per-kind rule as <see cref="FallbackTally"/> (the first at once, then one row with the total at a flush), but who was asked and for what is part of the kind: a cover that timed
/// out never hides the book list that timed out after it. A repeat row carries the latest time's facts and code, never an older one's.
/// </summary>
public sealed class StoreFallbackTally
{
    private const char KindSeparator = '/';
    private readonly FallbackTally _tally = new();
    private readonly object _lock = new();
    private readonly Dictionary<(string Reason, string Kind, string Language), StoreFallbackRow> _latest = [];

    /// <summary>Notes one more failure and returns its row; only a first one (<see cref="FallbackTally.IsFirst"/> of its count) is sent at once.</summary>
    public StoreFallbackRow Note(string reason, string part, string language, StoreCallFacts facts, int? storeCode)
    {
        string kind = string.Join(KindSeparator, facts.Source, facts.Site, part);
        int? code = StoreCodes.Carries(FallbackArea.Store, reason) && StoreCodes.IsCode(storeCode) ? storeCode : null;
        lock (_lock)
        {
            int count = _tally.Note(FallbackArea.Store, reason, kind, language);
            return _latest[(reason, kind, language)] = new StoreFallbackRow(reason, part, language, count, facts, code);
        }
    }

    /// <summary>The kinds that happened again since their last row, each once.</summary>
    public IReadOnlyList<StoreFallbackRow> TakeRepeats()
    {
        lock (_lock)
        {
            return [.. _tally.TakeRepeats().Select(total => _latest[(total.Reason, total.Book, total.Language)])];
        }
    }
}

/// <summary>Slice 754 E1: a fallback sink that keeps the facts of a store call. A sink that is not one gets the same fallback without them.</summary>
public interface IStoreFallbackSink : IFallbackSink
{
    /// <summary>Reports a store fallback with its <paramref name="facts"/>, the store's own error number and the part its detail ends with, when it has them.</summary>
    void ReportStore(string area, string reason, StoreCallFacts facts, int? storeCode, string? part);
}

/// <summary>Reports through <see cref="IStoreFallbackSink"/> when the sink is one, else as the fallback it was before the facts existed.</summary>
public static class StoreFallbackSinks
{
    public static void ReportStore(this IFallbackSink sink, string area, string reason, StoreCallFacts facts, int? storeCode = null, string? part = null)
    {
        if (sink is IStoreFallbackSink withFacts)
        {
            withFacts.ReportStore(area, reason, facts, storeCode, part);
        }
        else if (part is not null)
        {
            sink.ReportBook(area, reason, part);
        }
        else
        {
            sink.ReportCode(area, reason, storeCode);
        }
    }
}
