using System.Globalization;
using DinoReader.Core;
using DinoReader.Resources.Strings;

namespace DinoReader;

/// <summary>The strings of the Store's subscription card (Slice 397): <see cref="SubscriptionCard"/> chooses, this turns the choice into the app's text. Dates are the device's own (Decision 3); prices are the store's own strings.</summary>
public static class SubscriptionCardText
{
    private const string DayMonth = "d MMM";
    private const string DayMonthYear = "d MMM yyyy";

    public static string Title(SubscriptionCardPlan plan) => plan.Kind switch
    {
        SubscriptionCardKind.Trial or SubscriptionCardKind.Active => AppResources.Sub_Active,
        SubscriptionCardKind.Grace => AppResources.Sub_GraceTitle,
        SubscriptionCardKind.Ended => AppResources.Sub_EndedTitle,
        _ => AppResources.Sub_Title,
    };

    /// <summary>The line under the title: the offer's line, the state line while subscribed (empty when the store gave no usable date or plan), the grace and ended bodies.</summary>
    public static string Line(SubscriptionCardPlan plan, string store, string? monthlyPrice, string? yearlyPrice, string? planProduct) => plan.Kind switch
    {
        SubscriptionCardKind.Trial or SubscriptionCardKind.Active => StateLine(plan, planProduct, PriceOf(planProduct, monthlyPrice, yearlyPrice)),
        SubscriptionCardKind.Grace => GraceBody(store, plan.EndsAt),
        SubscriptionCardKind.Ended => plan.LockedCount > 0 ? EndedBody(plan.LockedCount) : AppResources.Sub_Line,
        _ => AppResources.Sub_Line,
    };

    public static string Yearly(SubscriptionCardPlan plan, string price) =>
        AppResources.Format(plan.PlansHaveTrial ? AppResources.Sub_Yearly : AppResources.Sub_YearlyPlain, price);

    public static string Monthly(SubscriptionCardPlan plan, string price) =>
        AppResources.Format(plan.PlansHaveTrial ? AppResources.Sub_Monthly : AppResources.Sub_MonthlyPlain, price);

    public static string Terms(SubscriptionCardPlan plan) => plan.TermsHaveTrial ? AppResources.Sub_Terms : AppResources.Sub_TermsNoTrial;

    public static string Save(int percent) => AppResources.Format(AppResources.Sub_Save, percent);

    /// <summary>The member sheet's "Plan" value (Slice 648b).</summary>
    public static string PlanName(DinoPlusPlan plan) => plan == DinoPlusPlan.Yearly ? AppResources.DinoPlus_Yearly : AppResources.DinoPlus_Monthly;

    /// <summary>The member sheet's "Renews on" value: the device's own date format, with the year.</summary>
    public static string RenewsOn(DateTimeOffset date) => Date(date, DayMonthYear);

    /// <summary>The member sheet's manage button, named for the store the purchase path runs on (App Store, Microsoft Store, else Google Play).</summary>
    public static string ManageButton(string store) => store switch
    {
        PurchaseProofs.IosStore => AppResources.DinoPlus_ManageApple,
        PurchaseProofs.WindowsStore => AppResources.DinoPlus_ManageMicrosoft,
        _ => AppResources.DinoPlus_ManageGoogle,
    };

    /// <summary>Slice 777: the Dino Plus page's words for one <see cref="PlusLine"/>. <paramref name="planPrice"/> is the picked <paramref name="plan"/>'s own price text (as the store wrote it): the first payment names it "for the year", the trial terms "a year"; the cancel lines are in each store's own words.</summary>
    public static string PlusLineText(PlusLine line, string store, DinoPlusPlan plan, string planPrice) => line switch
    {
        PlusLine.TodayEveryBookFree => AppResources.DinoPlus_TodayFree,
        PlusLine.TodayFirstPayment => AppResources.Format(AppResources.DinoPlus_TodayPay, FirstPaymentPrice(plan, planPrice)),
        PlusLine.InSevenDaysFirstPayment => AppResources.Format(AppResources.DinoPlus_FirstPayment, FirstPaymentPrice(plan, planPrice)),
        PlusLine.TrialThenPrice => AppResources.Format(AppResources.DinoPlus_TrialThen, PriceWithPeriod(plan, planPrice)),
        PlusLine.RenewsYearly => AppResources.DinoPlus_RenewsYear,
        PlusLine.RenewsMonthly => AppResources.DinoPlus_RenewsMonth,
        PlusLine.CancelBeforeTrialEnds => store switch
        {
            PurchaseProofs.IosStore => AppResources.DinoPlus_CancelTrialApple,
            PurchaseProofs.WindowsStore => AppResources.DinoPlus_CancelTrialMicrosoft,
            _ => AppResources.DinoPlus_CancelTrialGoogle,
        },
        _ => store switch
        {
            PurchaseProofs.IosStore => AppResources.DinoPlus_CancelApple,
            PurchaseProofs.WindowsStore => AppResources.DinoPlus_CancelMicrosoft,
            _ => AppResources.DinoPlus_CancelGoogle,
        },
    };

    private static string FirstPaymentPrice(DinoPlusPlan plan, string price) =>
        AppResources.Format(plan == DinoPlusPlan.Yearly ? AppResources.DinoPlus_ForYear : AppResources.DinoPlus_ForMonth, price);

    // The price with its period in the language's own order ("$29.99 a year").
    private static string PriceWithPeriod(DinoPlusPlan plan, string price) =>
        AppResources.Format(AppResources.DinoPlus_PriceWithPeriod, price, plan == DinoPlusPlan.Yearly ? AppResources.DinoPlus_PeriodYear : AppResources.DinoPlus_PeriodMonth);

    /// <summary>The member sheet's status line: the trial's and the grace's own line (an active subscription's date is already the "Renews on" row, so its line is empty).</summary>
    public static string MemberLine(SubscriptionCardPlan plan, string store, string? monthlyPrice, string? yearlyPrice, string? planProduct) =>
        plan.Kind == SubscriptionCardKind.Active ? string.Empty : Line(plan, store, monthlyPrice, yearlyPrice, planProduct);

    /// <summary>The bold line over the member sheet's status line: the payment problem, as the old card's title said it (also when the store gave no end date); empty in every other state.</summary>
    public static string MemberProblemTitle(SubscriptionCardPlan plan) =>
        plan.Kind == SubscriptionCardKind.Grace ? Title(plan) : string.Empty;

    private static string StateLine(SubscriptionCardPlan plan, string? planProduct, string? recurringPrice)
    {
        if (plan.EndsAt is not { } ends)
        {
            return string.Empty;
        }

        return plan.StateLine switch
        {
            SubscriptionStateLine.Trial when recurringPrice is not null => AppResources.Format(TrialTemplate(planProduct), Date(ends, DayMonth), recurringPrice),
            SubscriptionStateLine.Ends => AppResources.Format(AppResources.DinoPlus_StateEnds, Date(ends, DayMonthYear)),
            SubscriptionStateLine.RenewsYearly => AppResources.Format(AppResources.Sub_StateRenewsYearly, Date(ends, DayMonthYear)),
            SubscriptionStateLine.RenewsMonthly => AppResources.Format(AppResources.Sub_StateRenewsMonthly, Date(ends, DayMonthYear)),
            _ => string.Empty,
        };
    }

    // The trial's "Then {1} a year": the store's price for the plan the subscription is on; null (the line is hidden, the mock's copy has no price-less form) when the plan or its price is unknown.
    private static string? PriceOf(string? planProduct, string? monthlyPrice, string? yearlyPrice)
    {
        string? price = planProduct switch
        {
            SubscriptionProducts.Yearly => yearlyPrice,
            SubscriptionProducts.Monthly => monthlyPrice,
            _ => null,
        };
        return BookAccess.HasPrice(price) ? price : null;
    }

    private static string TrialTemplate(string? planProduct) =>
        planProduct == SubscriptionProducts.Yearly ? AppResources.Sub_StateTrialYearly : AppResources.Sub_StateTrialMonthly;

    private static string GraceBody(string store, DateTimeOffset? ends)
    {
        if (ends is not { } end)
        {
            return string.Empty; // no real end date from the store: never "until ." and never a device-estimated day
        }

        string template = store switch
        {
            PurchaseProofs.IosStore => AppResources.Sub_GraceBody_Apple,
            PurchaseProofs.WindowsStore => AppResources.Sub_GraceBody_Microsoft,
            _ => AppResources.Sub_GraceBody_Google,
        };
        return AppResources.Format(template, Date(end, DayMonth));
    }

    private static string EndedBody(int locked) =>
        locked == 1 ? AppResources.Sub_EndedBody_One : AppResources.Format(AppResources.Sub_EndedBody_Other, locked);

    private static string Date(DateTimeOffset date, string format) => date.ToLocalTime().ToString(format, CultureInfo.CurrentCulture);
}
