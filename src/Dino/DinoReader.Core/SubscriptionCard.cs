namespace DinoReader.Core;

/// <summary>Which card the Store shows for the subscription (Slice 397, mock frames SB1-SB5).</summary>
public enum SubscriptionCardKind
{
    /// <summary>SB1: a new subscriber, plans with the free trial.</summary>
    Offer,

    /// <summary>SB2: the store says the account cannot have the trial again; plain prices.</summary>
    TrialUsed,

    /// <summary>SB3: subscribed and in the free trial.</summary>
    Trial,

    /// <summary>SB3: subscribed, paying.</summary>
    Active,

    /// <summary>SB4: the renewal payment failed and the store is still trying; the books stay open.</summary>
    Grace,

    /// <summary>SB5: the subscription ended; the plans again, with no trial.</summary>
    Ended,
}

/// <summary>The line under the card's title while subscribed (SB3).</summary>
public enum SubscriptionStateLine
{
    None,
    Trial,
    RenewsYearly,
    RenewsMonthly,

    /// <summary>Slice 829 A2: the person cancelled and the plan only runs out: the line says when it ends, never that it renews.</summary>
    Ends,
}

/// <summary>What the card shows: the app turns these choices into strings (Slice 397). <see cref="SaveTag"/> is the yearly plan's "Save N%" or null. <see cref="TrialAnswer"/> (Slice 777) is the store's own answer about the trial, null when it gave none.</summary>
public sealed record SubscriptionCardPlan(
    SubscriptionCardKind Kind,
    bool Visible,
    bool ShowPlans,
    bool PlansHaveTrial,
    int? SaveTag,
    bool ShowTerms,
    bool TermsHaveTrial,
    bool ShowManage,
    bool ShowFixPayment,
    SubscriptionStateLine StateLine,
    DateTimeOffset? EndsAt,
    int LockedCount,
    bool? TrialAnswer);

/// <summary>The pure rules of the subscription card (Slice 397): the state, the two store prices, whether the store allows the trial and how many books are locked choose the card.</summary>
public static class SubscriptionCard
{
    /// <summary>A saving under this many percent is not worth a tag (Decision 2).</summary>
    public const int MinimumSavePercent = 10;

    /// <summary>From this content width (dp) the plans move to a 300-wide column at the right (mock SB10; tablets and phone landscape).</summary>
    public const double WideFrom = 600;

    /// <summary>The width of the plans column of the wide layout (mock SB10).</summary>
    public const double PlansColumnWidth = 300;

    /// <summary>Whether a content width gets the wide card (words left, plans right).</summary>
    public static bool IsWide(double contentWidth) => contentWidth >= WideFrom;

    private const int MonthsInYear = 12;
    private const int Percent = 100;
    private static readonly TimeSpan RealEndAfter = TimeSpan.FromHours(24);

    /// <summary>
    /// Chooses the card. <paramref name="trialAvailable"/> is the store's answer about the free trial: null means the store cannot say (iOS until StoreKit 2 answers, Windows): the card stays an offer but says nothing about a trial (Slice 777; only a true shows it). An ended subscription is one the record knows
    /// of (an end date or a product) or that locked <paramref name="lockedCount"/> books; a store with no subscription ever is the plain offer.
    /// </summary>
    public static SubscriptionCardPlan Choose(bool sold, SubscriptionRecord? record, bool grants, bool? trialAvailable, string? monthlyPrice, string? yearlyPrice, int lockedCount, DateTimeOffset now)
    {
        bool priced = HasPrice(monthlyPrice) || HasPrice(yearlyPrice);
        SubscriptionCardKind kind = KindOf(record, grants, trialAvailable, lockedCount);
        bool entitled = kind is SubscriptionCardKind.Trial or SubscriptionCardKind.Active or SubscriptionCardKind.Grace;
        bool trial = kind is SubscriptionCardKind.Offer or SubscriptionCardKind.Ended && trialAvailable == true; // Slice 777: only a clear yes from the store shows any trial text; unknown (null) shows none. Slice 829 A1: an Ended card whose store says a trial is open shows it too, never "You pay today"
        int? save = entitled ? null : SavePercent(yearlyPrice, monthlyPrice);
        DateTimeOffset? ends = entitled ? RealEnd(kind, record, now) : null;
        return new SubscriptionCardPlan(kind, sold && (entitled || priced), !entitled, trial, save, !entitled, trial, entitled, kind == SubscriptionCardKind.Grace,
            StateLineOf(kind, record, ends), ends, kind == SubscriptionCardKind.Ended ? lockedCount : 0, trialAvailable);
    }

    private static SubscriptionCardKind KindOf(SubscriptionRecord? record, bool grants, bool? trialAvailable, int lockedCount)
    {
        if (grants && record is not null)
        {
            return record.State switch
            {
                SubscriptionState.Trial => SubscriptionCardKind.Trial,
                SubscriptionState.InGrace => SubscriptionCardKind.Grace,
                _ => SubscriptionCardKind.Active,
            };
        }

        if (record is not null && (record.EndsAt is not null || record.ProductId is not null || lockedCount > 0))
        {
            return SubscriptionCardKind.Ended;
        }

        return trialAvailable == false ? SubscriptionCardKind.TrialUsed : SubscriptionCardKind.Offer;
    }

    // The date is shown only when the store gave a real one: a device read with no end date holds "now" as the end (SubscriptionAccess), and that must never be shown as a renewal day.
    // Grace shows it too (its body names the day), and a Trial or Active card also drops a day already past (the offline grace keeps the books open after it).
    private static DateTimeOffset? RealEnd(SubscriptionCardKind kind, SubscriptionRecord? record, DateTimeOffset now)
    {
        if (record?.EndsAt is not { } ends || !(record.Confirmed || ends > record.CheckedAt + RealEndAfter))
        {
            return null;
        }

        return kind != SubscriptionCardKind.Grace && ends <= now ? null : ends;
    }

    private static SubscriptionStateLine StateLineOf(SubscriptionCardKind kind, SubscriptionRecord? record, DateTimeOffset? ends)
    {
        if (ends is null || record is null || kind is not (SubscriptionCardKind.Trial or SubscriptionCardKind.Active))
        {
            return SubscriptionStateLine.None;
        }

        if (record.AutoRenewOff)
        {
            return SubscriptionStateLine.Ends;
        }

        return kind == SubscriptionCardKind.Trial ? SubscriptionStateLine.Trial : record.ProductId switch
        {
            SubscriptionProducts.Yearly => SubscriptionStateLine.RenewsYearly,
            SubscriptionProducts.Monthly => SubscriptionStateLine.RenewsMonthly,
            _ => SubscriptionStateLine.None,
        };
    }

    private static bool HasPrice(string? price) => !string.IsNullOrWhiteSpace(price);

    /// <summary>
    /// The yearly plan's saving against twelve monthly payments, in whole percent rounded down: 100 minus yearly / (12 x monthly) x 100, from the store's two price strings. Null when either price is missing or unreadable, or
    /// the saving is under <see cref="MinimumSavePercent"/>.
    /// </summary>
    public static int? SavePercent(string? yearlyPrice, string? monthlyPrice)
    {
        if (!PriceNumber.TryParse(yearlyPrice, out decimal yearly) || !PriceNumber.TryParse(monthlyPrice, out decimal monthly) || yearly <= 0 || monthly <= 0)
        {
            return null;
        }

        int saving = (int)Math.Floor(Percent - (yearly * Percent / (MonthsInYear * monthly)));
        return saving >= MinimumSavePercent ? saving : null;
    }
}

/// <summary>The line under the Settings "Subscription" row (Slice 399, mock SB9).</summary>
public enum SettingsSubscriptionLine
{
    /// <summary>Subscribed, but the store gave no usable date or plan: the row shows its title only.</summary>
    None,
    Yearly,
    Monthly,
    Trial,
    NotSubscribed,
    Grace,
}

/// <summary>What the Settings "Subscription" row shows and does. <see cref="Date"/> is the renewal or trial-end day (null for the lines with none); <see cref="OpensStore"/> is true when there is nothing to manage and the row opens the Store tab.</summary>
public sealed record SettingsSubscriptionRow(SettingsSubscriptionLine Line, DateTimeOffset? Date, bool OpensStore);

/// <summary>The pure choice behind the Settings "Subscription" row (Slice 399): it follows the same state as the Store's card (<see cref="SubscriptionCard.Choose"/>), so the two never disagree.</summary>
public static class SettingsSubscription
{
    public static SettingsSubscriptionRow Of(SubscriptionCardPlan plan) => plan.Kind switch
    {
        SubscriptionCardKind.Trial or SubscriptionCardKind.Active => new SettingsSubscriptionRow(LineOf(plan.StateLine), plan.EndsAt, OpensStore: false),
        SubscriptionCardKind.Grace => new SettingsSubscriptionRow(SettingsSubscriptionLine.Grace, null, OpensStore: false),
        _ => new SettingsSubscriptionRow(SettingsSubscriptionLine.NotSubscribed, null, OpensStore: true),
    };

    private static SettingsSubscriptionLine LineOf(SubscriptionStateLine line) => line switch
    {
        SubscriptionStateLine.Trial => SettingsSubscriptionLine.Trial,
        SubscriptionStateLine.RenewsYearly => SettingsSubscriptionLine.Yearly,
        SubscriptionStateLine.RenewsMonthly => SettingsSubscriptionLine.Monthly,
        _ => SettingsSubscriptionLine.None,
    };
}

/// <summary>The price of one plan on the Dino Plus page (Slice 648b): a plan whose store price has not come yet is Loading, then Failed once the read gave up.</summary>
public enum DinoPlusPrice
{
    Loading,
    Ready,
    Failed,
}

/// <summary>The two plans the Dino Plus page offers.</summary>
public enum DinoPlusPlan
{
    Yearly,
    Monthly,
}

/// <summary>Slice 754 part D: why the Dino Plus page offers no plan although its prices may be known.</summary>
public enum DinoPlusHold
{
    None,

    /// <summary>Google Play cannot take payments on this phone (<see cref="StoreAnswer.PaymentsBlocked"/>).</summary>
    PaymentsBlocked,

    /// <summary>The device forbids purchases (<see cref="StoreAnswer.Restricted"/>).</summary>
    PaymentsNotAllowed,

    /// <summary>A plan was just bought and the store has not listed it yet: neither plan may be bought again.</summary>
    Finishing,
}

/// <summary>What the Dino Plus page shows: each plan's price state, the plan Continue buys (null while no plan is priced) and whether the renewal line and links show. While <paramref name="Hold"/> is set both plans are gone and its message shows.</summary>
public sealed record DinoPlusPagePlan(DinoPlusPrice Yearly, DinoPlusPrice Monthly, DinoPlusPlan? Selected, bool CanContinue, bool ShowTerms, bool PlansHaveTrial, int? SaveTag, bool? TrialAnswer, DinoPlusHold Hold = DinoPlusHold.None)
{
    /// <summary>Slice 777: what the page's words may say about a trial: true only when the plans have one, false when the store answered and there is none, null when it gave no answer (then no line says when the first payment is).</summary>
    public bool? TrialForLines => PlansHaveTrial ? true : TrialAnswer is null ? null : false;

    /// <summary>Slice 754 part D: Try again asks the store once more; a purchase being finished is asked again by itself.</summary>
    public bool OffersTryAgain => AllFailed && Hold != DinoPlusHold.Finishing;

    /// <summary>Every plan failed: the page shows "Prices couldn't load" with Try again instead of the plans.</summary>
    public bool AllFailed => Yearly == DinoPlusPrice.Failed && Monthly == DinoPlusPrice.Failed;
}

/// <summary>Pure rules of the Dino Plus page (board 5, Slice 648b); it reuses <see cref="SubscriptionCard"/> for the offer, so the trial wording and the save tag stay what the card had.</summary>
public static class DinoPlusPage
{
    public static DinoPlusPagePlan Choose(SubscriptionCardPlan card, string? monthlyPrice, string? yearlyPrice, bool priceReadFailed, DinoPlusPlan? chosen, DinoPlusHold hold = DinoPlusHold.None)
    {
        if (hold != DinoPlusHold.None)
        {
            return new DinoPlusPagePlan(DinoPlusPrice.Failed, DinoPlusPrice.Failed, null, CanContinue: false, ShowTerms: false, card.PlansHaveTrial, card.SaveTag, card.TrialAnswer, hold);
        }

        DinoPlusPrice yearly = StateOf(yearlyPrice, priceReadFailed);
        DinoPlusPrice monthly = StateOf(monthlyPrice, priceReadFailed);
        DinoPlusPlan? selected = Selected(chosen, yearly, monthly);
        return new DinoPlusPagePlan(yearly, monthly, selected, selected is not null, card.ShowTerms, card.PlansHaveTrial, card.SaveTag, card.TrialAnswer);
    }

    /// <summary>Slice 754 part D: what holds the page back, from the store's answer and the products being finished. A plan just bought wins: the store took the payment.</summary>
    public static DinoPlusHold HoldOf(StoreAnswer answer, IReadOnlySet<string> finishing) => finishing.Any(SubscriptionProducts.Is)
        ? DinoPlusHold.Finishing
        : answer switch
        {
            StoreAnswer.PaymentsBlocked => DinoPlusHold.PaymentsBlocked,
            StoreAnswer.Restricted => DinoPlusHold.PaymentsNotAllowed,
            _ => DinoPlusHold.None,
        };

    /// <summary>Slice 754 part D: whether a finished price read's failure still speaks. Not while the store is asked again: the page is loading then, never telling the person to check the internet.</summary>
    public static bool PriceReadFailed(bool readFailed, StoreAnswer answer) => readFailed && answer != StoreAnswer.PricesLoading;

    private static DinoPlusPrice StateOf(string? price, bool readFailed)
    {
        if (!string.IsNullOrWhiteSpace(price))
        {
            return DinoPlusPrice.Ready;
        }

        return readFailed ? DinoPlusPrice.Failed : DinoPlusPrice.Loading;
    }

    // The plan the member tapped when its price is there; else the yearly one (the page's default), else the monthly one.
    /// <summary>Slice 724 part C: a press on a plan counts only when it changes the plan the page shows as chosen (<paramref name="shown"/>, which includes the preselected yearly plan): repeat presses on it, and the first one on the preselected plan, do nothing.</summary>
    public static bool ChangesPlan(DinoPlusPlan? shown, DinoPlusPlan pressed) => shown != pressed;

    private static DinoPlusPlan? Selected(DinoPlusPlan? chosen, DinoPlusPrice yearly, DinoPlusPrice monthly)
    {
        if (chosen == DinoPlusPlan.Yearly && yearly == DinoPlusPrice.Ready)
        {
            return DinoPlusPlan.Yearly;
        }

        if (chosen == DinoPlusPlan.Monthly && monthly == DinoPlusPrice.Ready)
        {
            return DinoPlusPlan.Monthly;
        }

        if (yearly == DinoPlusPrice.Ready)
        {
            return DinoPlusPlan.Yearly;
        }

        return monthly == DinoPlusPrice.Ready ? DinoPlusPlan.Monthly : null;
    }
}

/// <summary>What the member sheet shows (boards 6 and 6a, Slice 648b). <see cref="Plan"/> null hides the Plan row (the store gave no product); <see cref="RenewsOn"/> null hides the "Renews on" row. Books included is always "All, and every new one".</summary>
public sealed record MemberSheetPlan(bool Visible, DinoPlusPlan? Plan, DateTimeOffset? RenewsOn, SubscriptionCardKind Kind, bool ShowFixPayment, bool EndsNotRenews = false);

/// <summary>Pure rules of the member badge and sheet: the badge shows while the subscription grants (trial, active, grace); an ended one is a non-member.</summary>
public static class MemberSheet
{
    public static MemberSheetPlan Of(SubscriptionCardPlan card, string? productId) => new(
        card.ShowManage,
        PlanOf(productId),
        card.Kind == SubscriptionCardKind.Grace ? null : card.EndsAt, // grace has no renewal day: its line names the day the access ends
        card.Kind,
        card.ShowFixPayment,
        card.StateLine == SubscriptionStateLine.Ends); // Slice 829 A2: a cancelled plan's date row reads "Ends on"

    private static DinoPlusPlan? PlanOf(string? productId) => productId switch
    {
        SubscriptionProducts.Yearly => DinoPlusPlan.Yearly,
        SubscriptionProducts.Monthly => DinoPlusPlan.Monthly,
        _ => null,
    };
}

/// <summary>Reads the number out of a store's formatted price ("£14.99", "14,99 €", "¥1,500", "1.299,00 kr").</summary>
public static class PriceNumber
{
    private const int MaxDecimals = 2;

    public static bool TryParse(string? price, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(price))
        {
            return false;
        }

        string run = NumberRun(Latin(price));
        if (run.Length == 0)
        {
            return false;
        }

        return decimal.TryParse(Normalised(run), System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out value);
    }

    private const char ArabicDecimalSeparator = '٫';
    private const char ArabicThousandsSeparator = '٬';
    private const char ArabicComma = '،'; // the Arabic comma, which some stores print as the decimal mark

    // Arabic-Indic and Persian digits (any Unicode decimal digit) become 0-9, and the Arabic decimal and thousands separators become . and , so ar and fa stores' prices read like the others.
    private static string Latin(string price)
    {
        var text = new System.Text.StringBuilder(price.Length);
        foreach (char c in price)
        {
            text.Append(c switch
            {
                ArabicDecimalSeparator => '.',
                ArabicThousandsSeparator or ArabicComma => ',',
                _ when char.IsDigit(c) => (char)('0' + (int)char.GetNumericValue(c)),
                _ => c,
            });
        }

        return text.ToString();
    }

    // The first stretch of digits with separators (. , and the spaces some locales group with).
    private static string NumberRun(string price)
    {
        int start = price.IndexOfAny("0123456789".ToCharArray());
        if (start < 0)
        {
            return string.Empty;
        }

        int end = start;
        while (end < price.Length && (char.IsDigit(price[end]) || price[end] is '.' or ',' or '\u00A0' or '\u202F')) // a plain space ends the run: "14.99 12" is a price then a count, never one number
        {
            end++;
        }

        return price[start..end].TrimEnd('.', ',', '\u00A0', '\u202F');
    }

    // The last separator is the decimal one when 1 or 2 digits follow it; every other separator is grouping.
    private static string Normalised(string run)
    {
        string compact = run.Replace("\u00A0", string.Empty).Replace("\u202F", string.Empty);
        int last = compact.LastIndexOfAny(['.', ',']);
        if (last < 0)
        {
            return compact;
        }

        string whole = compact[..last].Replace(".", string.Empty).Replace(",", string.Empty);
        string tail = compact[(last + 1)..];
        return tail.Length is > 0 and <= MaxDecimals ? whole + "." + tail : whole + tail;
    }
}
