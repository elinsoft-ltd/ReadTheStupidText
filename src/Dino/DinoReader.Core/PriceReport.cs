using System.Text.RegularExpressions;
using Sirous.Reading.Application.Usage;

namespace DinoReader.Core;

/// <summary>
/// Slice 647 part D: the honest counts of the price read. <c>prices_shown</c> goes out once per session, the first time a paid book has a price to show (detail <c>&lt;live|saved&gt;:&lt;try&gt;</c>); <c>prices_recovered</c> once per session, when a live price
/// follows a failure (detail <c>&lt;reason&gt;:&lt;code&gt;</c> of the first failure). Pure, so it is tested on any OS; <c>worker/events/dino.ts</c> holds the same shapes and <c>PriceReportTests</c> compares the lists.
/// The price groups of a <c>store:prices_missing</c> row and the book of a <c>store:buy_ask_failed</c> row travel as the third part of the fallback detail (<see cref="FallbackDetail"/>).
/// </summary>
public sealed class PriceReport
{
    public const string Live = "live";
    public const string Saved = "saved";

    /// <summary>The highest try number sent; a later try is sent as this.</summary>
    public const int MaxTry = 9;

    /// <summary>A group id the server names (<c>standard</c>); lower case letters, digits and an underscore, at most 24.</summary>
    public const int MaxGroupLength = 24;

    /// <summary>The most price groups one row names.</summary>
    public const int MaxGroups = 4;

    /// <summary>The group named for a book whose listing has none (an older Worker): the read asked every product of the book.</summary>
    public const string NoGroup = "none";

    private const char Separator = ':';
    private const char GroupSeparator = '+';
    private static readonly Regex GroupPattern = new($"^[a-z0-9_]{{1,{MaxGroupLength}}}$", RegexOptions.CultureInvariant);

    private readonly object _lock = new();
    private bool _shownSent;
    private bool _recoveredSent;
    private (string Reason, int Code)? _firstFailure;

    /// <summary>The detail of <c>prices_shown</c> the first time a price is shown in the session, else null. <paramref name="tryNumber"/> is which read of the session it was (1 is the first).</summary>
    public string? TakeShown(bool live, int tryNumber)
    {
        lock (_lock)
        {
            if (_shownSent)
            {
                return null;
            }

            _shownSent = true;
            return ShownDetail(live, tryNumber);
        }
    }

    /// <summary>Remembers the first failure since the last recovery (its reason and store code, <see cref="StoreCodes.None"/> when it had none); a later failure does not replace it.</summary>
    public void NoteFailure(string reason, int? code)
    {
        lock (_lock)
        {
            _firstFailure ??= (reason, StoreCodes.IsCode(code) ? code!.Value : StoreCodes.None);
        }
    }

    /// <summary>The detail of <c>prices_recovered</c> when a live price follows a failure, once per session; null when no failure was noted or it was sent already.</summary>
    public string? TakeRecovered()
    {
        lock (_lock)
        {
            if (_recoveredSent || _firstFailure is not { } failure)
            {
                return null;
            }

            _recoveredSent = true;
            return RecoveredDetail(failure.Reason, failure.Code);
        }
    }

    public static string ShownDetail(bool live, int tryNumber) =>
        string.Concat(live ? Live : Saved, Separator, Math.Clamp(tryNumber, 1, MaxTry));

    public static string RecoveredDetail(string reason, int code) => string.Concat(reason, Separator, StoreCodes.IsCode(code) ? code : StoreCodes.None);

    /// <summary>True for a <c>prices_shown</c> detail: <c>live</c> or <c>saved</c>, a colon, a try from 1 to <see cref="MaxTry"/>.</summary>
    public static bool IsShownDetail(string? detail)
    {
        string[] parts = detail?.Split(Separator) ?? [];
        return parts.Length == 2 && parts[0] is Live or Saved && int.TryParse(parts[1], out int number) && number is >= 1 and <= MaxTry && parts[1] == number.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>True for a <c>prices_recovered</c> detail: a reason on the fallback list, a colon, a store code (a whole number from 0 to a million, or -1 for none).</summary>
    public static bool IsRecoveredDetail(string? detail)
    {
        string[] parts = detail?.Split(Separator) ?? [];
        return parts.Length == 2 && FallbackReason.All.Contains(parts[0]) && int.TryParse(parts[1], out int code) && code is >= StoreCodes.None and <= 1_000_000 && parts[1] == code.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>The reasons whose fallback detail may end with a part: <c>prices_missing</c> names the price groups without a price, <c>buy_ask_failed</c> the book whose own product could not be asked.</summary>
    public static bool NamesPart(string reason) => reason is FallbackReason.PricesMissing or FallbackReason.BuyAskFailed;

    /// <summary>The group names of the paid books left without a price, sorted, joined with <c>+</c>; at most <see cref="MaxGroups"/>; a book with no group is <see cref="NoGroup"/>. Empty when none.</summary>
    public static string GroupsOf(IEnumerable<StoreItem> unpriced) =>
        string.Join(GroupSeparator, unpriced.Select(i => GroupName(i.PriceGroup)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).Take(MaxGroups));

    private static string GroupName(string? group) => group is not null && GroupPattern.IsMatch(group) ? group : NoGroup;

    /// <summary>True for a part the Worker accepts on <c>store:prices_missing</c>: one to <see cref="MaxGroups"/> group names joined with <c>+</c>.</summary>
    public static bool IsGroupsPart(string? part)
    {
        string[] groups = part?.Split(GroupSeparator) ?? [];
        return groups.Length is >= 1 and <= MaxGroups && groups.All(g => GroupPattern.IsMatch(g));
    }

    /// <summary>
    /// The fallback detail of <paramref name="area"/> and <paramref name="reason"/> with its part when the reason names one and the part is valid for it (groups for <c>prices_missing</c>, a 32-hex store book id for <c>buy_ask_failed</c>);
    /// otherwise the plain two-part detail (null when either half is off its list).
    /// </summary>
    public static string? FallbackDetail(string area, string reason, string? part)
    {
        string? plain = FallbackUsage.Detail(area, reason);
        if (plain is null || part is null || area != FallbackArea.Store || !NamesPart(reason))
        {
            return plain;
        }

        bool valid = reason == FallbackReason.PricesMissing ? IsGroupsPart(part) : UsageEvent.ShelfId(part) is not null;
        string text = reason == FallbackReason.PricesMissing ? part : UsageEvent.ShelfId(part) ?? string.Empty;
        return valid ? string.Concat(plain, Separator, text) : plain;
    }
}

/// <summary>
/// Slice 647 part D: why a price read gave no price: its fallback <paramref name="Reason"/>, the store's own <paramref name="Code"/> (billing_error only), the price groups left without a price (prices_missing only) and the <paramref name="Key"/> that says "the same problem again".
/// Slice 754 E1: <paramref name="Call"/> is that read's own facts (its try, time and network), kept because the problem is sent only when the retry schedule has ended.
/// </summary>
public sealed record PriceProblem(string Reason, int? Code, string? Groups, string Key, StoreCallFacts? Call = null);

/// <summary>
/// Slice 647 part D (review 647bcd 1, 2, 3): the one owner of "which price problem is owed to the Worker". Every read tells it what it found, the end of the retry schedule asks it what to send, all under one lock (a leaf lock: nothing is called while it is held),
/// so a read finishing while the end hook runs can never hand out an old problem or lose a deduplication. What is sent is judged on the state at that moment: a paid book still has no live price, and the device has internet.
/// A problem goes out once per change; a read with no paid book to wait for sends its problem at once, as before the retry schedule existed. Pure, so it is tested on any OS.
/// </summary>
public sealed class PriceProblemLedger
{
    private readonly object _lock = new();
    private PriceProblem? _pending;
    private bool _missing;
    private string _reported = string.Empty;

    /// <summary>True while a paid book of the last read of the books still has no live price.</summary>
    public bool Missing
    {
        get
        {
            lock (_lock)
            {
                return _missing;
            }
        }
    }

    /// <summary>
    /// A read of a list with paid books. <paramref name="allLive"/>: every paid book has a live price now (then nothing is owed, however the read itself went). Otherwise a problem is kept as pending;
    /// a read with no connection clears it (nothing is owed from an earlier online try); a read that <paramref name="threw"/> (no answer at all, online) counts as a failure with a missing price and keeps what is pending;
    /// a clean answer with internet clears it and lets the same problem be sent again if it comes back. Every outcome of a read of the books goes through here (review 647bcd-check 1, 6).
    /// </summary>
    public void NoteRead(PriceProblem? problem, bool allLive, bool hasInternet, bool threw = false)
    {
        lock (_lock)
        {
            _missing = !allLive;
            if (allLive)
            {
                _pending = null;
                ForgetReported(problem is null && hasInternet && !threw);
            }
            else if (problem is not null)
            {
                _pending = problem;
            }
            else if (!hasInternet)
            {
                _pending = null; // review 647bcd-check 6: a try with no connection owes nothing, whatever an earlier online try found
            }
            else if (!threw)
            {
                _pending = null;
                _reported = string.Empty;
            }
        }
    }

    /// <summary>A read of a list with no paid book (nothing to wait for): the problem to send now (once per change), else null. A clean answer with internet lets the same problem be sent again later.</summary>
    public PriceProblem? NoteNoPaidBooks(PriceProblem? problem, bool hasInternet)
    {
        lock (_lock)
        {
            _missing = false;
            _pending = null;
            return TakeIfNew(problem, hasInternet);
        }
    }

    /// <summary>A read that says nothing about the books (the subscription alone): its problem, once per change; it changes nothing else.</summary>
    public PriceProblem? NoteSubscriptionOnly(PriceProblem? problem)
    {
        lock (_lock)
        {
            return TakeIfNew(problem, hasInternet: false);
        }
    }

    /// <summary>The retry schedule is over: the pending problem when a paid book still has no live price and the device has internet now, and it is not the one sent already; else null.</summary>
    public PriceProblem? TakeAtEnd(bool hasInternet)
    {
        lock (_lock)
        {
            if (_pending is not { } problem || !_missing || !hasInternet)
            {
                return null;
            }

            return TakeIfNew(problem, hasInternet: false);
        }
    }

    private PriceProblem? TakeIfNew(PriceProblem? problem, bool hasInternet)
    {
        if (problem is null)
        {
            ForgetReported(hasInternet);
            return null;
        }

        if (problem.Key == _reported)
        {
            return null;
        }

        _reported = problem.Key;
        return problem;
    }

    private void ForgetReported(bool clean)
    {
        if (clean)
        {
            _reported = string.Empty;
        }
    }
}
