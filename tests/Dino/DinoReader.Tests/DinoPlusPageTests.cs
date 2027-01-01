using System.Globalization;
using DinoReader.Core;
using DinoReader.Resources.Strings;

namespace DinoReader.Tests;

// Slice 648b: the Dino Plus page's states and the member sheet's rows, on the three purchase paths (Google Play, App Store, Microsoft Store).
public class DinoPlusPageTests
{
    private const string Monthly = "£1.99";
    private const string Yearly = "£14.99";
    private static readonly DateTimeOffset Now = new(2026, 11, 15, 12, 0, 0, TimeSpan.Zero);

    private static SubscriptionRecord Record(SubscriptionState state, int endsInDays = 30, string? product = SubscriptionProducts.Yearly, bool confirmed = true) =>
        new(state, Now.AddDays(endsInDays), Now, product, confirmed, 1);

    private static SubscriptionCardPlan Card(SubscriptionRecord? record, bool? trial = true) =>
        SubscriptionCard.Choose(true, record, SubscriptionAccess.Grants(record, Now), trial, Monthly, Yearly, 0, Now);

    private static DinoPlusPagePlan Page(string? monthly, string? yearly, bool failed = false, DinoPlusPlan? chosen = null, bool? trial = true) =>
        DinoPlusPage.Choose(Card(null, trial), monthly, yearly, failed, chosen);

    [Fact]
    public void ThePreselectedYearlyPlan_IsNotChangedByPressingIt_ButMonthlyIs()
    {
        DinoPlusPagePlan fresh = Page(Monthly, Yearly); // nothing chosen yet: yearly is shown as chosen

        Assert.Equal(DinoPlusPlan.Yearly, fresh.Selected);
        Assert.False(DinoPlusPage.ChangesPlan(fresh.Selected, DinoPlusPlan.Yearly)); // the first press on the preselected plan changes nothing: not counted
        Assert.True(DinoPlusPage.ChangesPlan(fresh.Selected, DinoPlusPlan.Monthly));

        DinoPlusPagePlan monthly = Page(Monthly, Yearly, chosen: DinoPlusPlan.Monthly);
        Assert.False(DinoPlusPage.ChangesPlan(monthly.Selected, DinoPlusPlan.Monthly)); // repeat presses on the chosen plan: not counted
        Assert.True(DinoPlusPage.ChangesPlan(monthly.Selected, DinoPlusPlan.Yearly));
    }

    [Fact]
    public void WhilePricesLoad_BothPlansLoad_AndContinueIsOff()
    {
        DinoPlusPagePlan page = Page(null, null);

        Assert.Equal(DinoPlusPrice.Loading, page.Yearly);
        Assert.Equal(DinoPlusPrice.Loading, page.Monthly);
        Assert.Null(page.Selected);
        Assert.False(page.CanContinue || page.AllFailed);
    }

    [Fact]
    public void WhenPricesLoaded_YearlyIsTheDefaultAndContinueIsOn()
    {
        DinoPlusPagePlan page = Page(Monthly, Yearly);

        Assert.Equal(DinoPlusPrice.Ready, page.Yearly);
        Assert.Equal(DinoPlusPrice.Ready, page.Monthly);
        Assert.Equal(DinoPlusPlan.Yearly, page.Selected);
        Assert.True(page.CanContinue);
        Assert.Equal(37, page.SaveTag);
    }

    [Theory]
    [InlineData(DinoPlusPlan.Yearly)]
    [InlineData(DinoPlusPlan.Monthly)]
    public void EachPlanTheMemberChooses_IsTheOneContinueBuys(DinoPlusPlan chosen) =>
        Assert.Equal(chosen, Page(Monthly, Yearly, chosen: chosen).Selected);

    [Fact]
    public void WhenThePricesFailed_BothPlansFailAndTryAgainShows()
    {
        DinoPlusPagePlan page = Page(null, null, failed: true);

        Assert.True(page.AllFailed);
        Assert.False(page.CanContinue);
    }

    [Fact]
    public void WhenOnlyOnePriceCame_ThatPlanIsSelectedAndTheOtherFails()
    {
        DinoPlusPagePlan monthlyOnly = Page(Monthly, null, failed: true, chosen: DinoPlusPlan.Yearly);

        Assert.Equal(DinoPlusPlan.Monthly, monthlyOnly.Selected);
        Assert.Equal(DinoPlusPrice.Failed, monthlyOnly.Yearly);
        Assert.False(monthlyOnly.AllFailed);
        Assert.Equal(DinoPlusPlan.Yearly, Page(null, Yearly, chosen: DinoPlusPlan.Monthly).Selected);
    }

    [Fact]
    public void ThePage_KeepsTheCardsTrialWording()
    {
        Assert.True(Page(Monthly, Yearly).PlansHaveTrial);
        Assert.False(Page(Monthly, Yearly, trial: false).PlansHaveTrial);
        Assert.True(Page(Monthly, Yearly).ShowTerms);
    }

    [Fact]
    public void YearlyMember_ShowsPlanAndRenewalDate_NoStatusLineFix()
    {
        SubscriptionCardPlan card = Card(Record(SubscriptionState.Active));
        MemberSheetPlan sheet = MemberSheet.Of(card, SubscriptionProducts.Yearly);

        Assert.True(sheet.Visible);
        Assert.Equal(DinoPlusPlan.Yearly, sheet.Plan);
        Assert.Equal(Now.AddDays(30), sheet.RenewsOn);
        Assert.False(sheet.ShowFixPayment);
    }

    [Fact]
    public void MonthlyMember_ShowsTheMonthlyPlan()
    {
        MemberSheetPlan sheet = MemberSheet.Of(Card(Record(SubscriptionState.Active, product: SubscriptionProducts.Monthly)), SubscriptionProducts.Monthly);

        Assert.Equal(DinoPlusPlan.Monthly, sheet.Plan);
        Assert.NotNull(sheet.RenewsOn);
    }

    [Fact]
    public void TrialMember_IsAMemberWithTheTrialEndAsTheDate()
    {
        SubscriptionCardPlan card = Card(Record(SubscriptionState.Trial, endsInDays: 5));
        MemberSheetPlan sheet = MemberSheet.Of(card, SubscriptionProducts.Yearly);

        Assert.True(sheet.Visible);
        Assert.Equal(SubscriptionCardKind.Trial, sheet.Kind);
        Assert.Equal(Now.AddDays(5), sheet.RenewsOn);
    }

    [Fact]
    public void GraceMember_ShowsFixPayment_AndNoRenewalDate()
    {
        SubscriptionCardPlan card = Card(Record(SubscriptionState.InGrace, endsInDays: 3));
        MemberSheetPlan sheet = MemberSheet.Of(card, SubscriptionProducts.Yearly);

        Assert.True(sheet.Visible && sheet.ShowFixPayment);
        Assert.Null(sheet.RenewsOn);
        Assert.Equal(SubscriptionCardKind.Grace, sheet.Kind);
    }

    [Fact]
    public void ADateTheStoreDidNotGive_HidesTheRenewsOnRow()
    {
        SubscriptionRecord noDate = new(SubscriptionState.Active, null, Now, SubscriptionProducts.Yearly, false, 1);
        MemberSheetPlan sheet = MemberSheet.Of(Card(noDate), SubscriptionProducts.Yearly);

        Assert.True(sheet.Visible);
        Assert.Null(sheet.RenewsOn);
    }

    [Fact]
    public void AnUnknownProduct_HidesThePlanRow()
    {
        Assert.Null(MemberSheet.Of(Card(Record(SubscriptionState.Active, product: null)), null).Plan);
    }

    [Fact]
    public void ANonMember_HasNoBadge()
    {
        Assert.False(MemberSheet.Of(Card(null), null).Visible);
        Assert.False(MemberSheet.Of(Card(Record(SubscriptionState.Expired, endsInDays: -3)), SubscriptionProducts.Yearly).Visible);
    }

    [Theory]
    [InlineData(PurchaseProofs.IosStore, "Manage in the App Store")]
    [InlineData(PurchaseProofs.WindowsStore, "Manage in the Microsoft Store")]
    [InlineData("google", "Manage in Google Play")]
    public void TheManageButton_IsNamedForThePurchasePath(string store, string expected) =>
        Assert.Equal(expected, SubscriptionCardText.ManageButton(store));

    [Theory]
    [InlineData(DinoPlusPlan.Yearly, "$29.99", "7 days free, then $29.99 a year.")]
    [InlineData(DinoPlusPlan.Monthly, "$3.99", "7 days free, then $3.99 a month.")]
    public void TheTrialTerms_NameThePriceWithItsPeriod(DinoPlusPlan plan, string price, string expected) =>
        Assert.Equal(expected, SubscriptionCardText.PlusLineText(PlusLine.TrialThenPrice, PurchaseProofs.IosStore, plan, price));

    [Fact]
    public void TheMemberRows_ReadTheDeviceDateAndThePlanName()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        CultureInfo britain = CultureInfo.GetCultureInfo("en-GB");
        CultureInfo.CurrentCulture = britain;
        try
        {
            DateTimeOffset day = new(2027, 3, 4, 12, 0, 0, TimeSpan.Zero);

            Assert.Equal(day.ToLocalTime().ToString("d MMM yyyy", britain), SubscriptionCardText.RenewsOn(day));
            Assert.Equal("Yearly", SubscriptionCardText.PlanName(DinoPlusPlan.Yearly));
            Assert.Equal("Monthly", SubscriptionCardText.PlanName(DinoPlusPlan.Monthly));
            Assert.Equal("All, and every new one", AppResources.DinoPlus_MemberBooksAll);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [InlineData(PurchaseProofs.IosStore)]
    [InlineData(PurchaseProofs.WindowsStore)]
    [InlineData("google")]
    public void TheStatusLine_IsEmptyWhenActive_AndNamesTheTrialAndTheGraceDay(string store)
    {
        SubscriptionCardPlan active = Card(Record(SubscriptionState.Active));
        SubscriptionCardPlan trial = Card(Record(SubscriptionState.Trial, endsInDays: 5));
        SubscriptionCardPlan grace = Card(Record(SubscriptionState.InGrace, endsInDays: 3));

        Assert.Equal(string.Empty, SubscriptionCardText.MemberLine(active, store, Monthly, Yearly, SubscriptionProducts.Yearly));
        Assert.Contains(Yearly, SubscriptionCardText.MemberLine(trial, store, Monthly, Yearly, SubscriptionProducts.Yearly));
        Assert.NotEqual(string.Empty, SubscriptionCardText.MemberLine(grace, store, Monthly, Yearly, SubscriptionProducts.Yearly));
    }

    [Fact]
    public void ThePaymentProblem_HasItsOwnTitleInTheSheet_AndNoOtherStateHasOne()
    {
        Assert.Equal(AppResources.Sub_GraceTitle, SubscriptionCardText.MemberProblemTitle(Card(Record(SubscriptionState.InGrace, endsInDays: 3))));
        Assert.Equal(string.Empty, SubscriptionCardText.MemberProblemTitle(Card(Record(SubscriptionState.Active))));
        Assert.Equal(string.Empty, SubscriptionCardText.MemberProblemTitle(Card(Record(SubscriptionState.Trial, endsInDays: 5))));
    }

    [Fact]
    public void TheBrandName_ReplacesTheOldSubscriptionTitle()
    {
        Assert.Equal("Dino Plus", AppResources.Sub_Title);
        Assert.DoesNotContain("one subscription", AppResources.Sub_Title);
    }
}
