using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 777 part A: the Dino Plus page's worked-out lines and words. The owner's example prices are test data only; nothing in the app types a price.
public class PlusOfferTests
{
    private static BookPrice Usd(string shown, decimal amount) => new(shown, amount, "USD");

    private static readonly BookPrice Year = Usd("$29.99", 29.99m);
    private static readonly BookPrice Month = Usd("$3.99", 3.99m);

    private static PlusShelfBook Alone(string shown, decimal amount) => new(Usd(shown, amount), BoughtAlone: true);

    [Fact]
    public void ACoverThatLoadsLater_TakesAnEmptyTile_AndTheOthersStay()
    {
        IReadOnlyList<string?> first = PlusCoverTiles.Placed([null, null, null], ["second"]); // the second book's cover came first
        Assert.Equal(["second", null, null], first);

        Assert.Equal(["second", "first", null], PlusCoverTiles.Placed(first, ["first", "second"]));
    }

    [Fact]
    public void TheCoverTiles_DropACoverThatIsGone_AndTakeNoMoreThanFit()
    {
        Assert.Equal(["c", "b"], PlusCoverTiles.Placed(["a", "b"], ["b", "c", "d"]));
        Assert.Equal([null, null], PlusCoverTiles.Placed<string>(["a", null], []));
    }

    [Theory]
    [InlineData("۰۱۲۳۴۵۶۷۸۹", "۷ روز دیگر", "۳۷")] // Farsi: the page writes Persian digits
    [InlineData("٠١٢٣٤٥٦٧٨٩", "بعد 7 أيام", "37")] // Arabic: the page itself writes 7
    [InlineData("0123456789", "In 7 days", "37")]
    public void ANumber_IsWrittenInTheDigitsOfThePagesOwnWords(string digits, string pageWords, string shown) =>
        Assert.Equal(shown, PlusDigits.Shown(37, digits, pageWords));

    [Fact]
    public void TheOwnersExamplePrices_Give37Percent_AboutTwoFifty_AndTheRightTotal()
    {
        PlusShelfBook[] shelf = [.. Enumerable.Range(0, 22).Select(_ => Alone("$1.99", 1.99m))];

        PlusOfferLines lines = PlusOffer.Of(Year, Month, shelf);

        Assert.Equal(37, lines.SavePercent); // 100 - 29.99 x 100 / (12 x 3.99) = 37.37, rounded down
        Assert.Equal("$2.50", lines.YearlyPerMonth);
        Assert.Equal(22, lines.BooksCount);
        Assert.Equal("$43.78", lines.BooksTotal);
    }

    [Fact]
    public void AMissingPrice_HidesTheLinesThatNeedIt()
    {
        Assert.Equal(new PlusOfferLines(null, null, null, null), PlusOffer.Of(null, Month, []));
        PlusOfferLines noMonthly = PlusOffer.Of(Year, null, [Alone("$40.00", 40m)]);
        Assert.Null(noMonthly.SavePercent);
        Assert.Null(noMonthly.YearlyPerMonth); // "about X a month" tells a saving, so it hides with it
        Assert.Equal(1, noMonthly.BooksCount);

        Assert.Null(PlusOffer.Of(Year, Month, [new PlusShelfBook(null, BoughtAlone: true), Alone("$40.00", 40m)]).BooksTotal); // a book with no price would make the total wrong
        Assert.Null(PlusOffer.Of(Usd("$29.99", 0m), Month, []).SavePercent);
        Assert.Null(PlusOffer.Of(new BookPrice("$29.99"), Month, []).SavePercent); // text only, no number
    }

    [Fact]
    public void MixedCurrencies_HideTheLines()
    {
        BookPrice euroMonth = new("3,99 €", 3.99m, "EUR");
        Assert.Null(PlusOffer.Of(Year, euroMonth, []).SavePercent);
        PlusOfferLines books = PlusOffer.Of(Year, Month, [new PlusShelfBook(new BookPrice("€40", 40m, "EUR"), BoughtAlone: true)]);
        Assert.Null(books.BooksCount);
        Assert.Null(books.BooksTotal);
    }

    [Fact]
    public void FreeBooksAndPlusOnlyBooks_AreLeftOut_AndNCountsOnlyTheBooksAdded()
    {
        PlusShelfBook[] shelf =
        [
            Alone("$20.00", 20m),
            Alone("$20.00", 20m),
            new(null, BoughtAlone: false), // free or Plus only: no price, no count
            new(Usd("$5.00", 5m), BoughtAlone: false), // never added even with a price
        ];

        PlusOfferLines lines = PlusOffer.Of(Year, Month, shelf);

        Assert.Equal(2, lines.BooksCount);
        Assert.Equal("$40.00", lines.BooksTotal);
    }

    [Fact]
    public void ATotalThatIsNotAboveTheYear_HidesTheComparison()
    {
        Assert.Null(PlusOffer.Of(Year, Month, [Alone("$29.99", 29.99m)]).BooksTotal); // equal
        Assert.Null(PlusOffer.Of(Year, Month, [Alone("$10.00", 10m)]).BooksTotal); // lower
        Assert.Null(PlusOffer.Of(Year, Month, []).BooksCount);
    }

    [Fact]
    public void AYearDearerThanTwelveMonths_HidesTheSaving()
    {
        BookPrice dearYear = Usd("$60.00", 60m);

        PlusOfferLines lines = PlusOffer.Of(dearYear, Month, []);

        Assert.Null(lines.SavePercent);
        Assert.Null(lines.YearlyPerMonth);
        Assert.Null(PlusOffer.SaveOf(Usd("$47.88", 47.88m), Month)); // exactly twelve months: not a saving
    }

    [Fact]
    public void Yen_HasNoDecimals_AndIsWrittenAsTheStoreWritesIt()
    {
        BookPrice year = new("¥3,500", 3500m, "JPY");
        BookPrice month = new("¥480", 480m, "JPY");

        PlusOfferLines lines = PlusOffer.Of(year, month, [new PlusShelfBook(new BookPrice("¥1,200", 1200m, "JPY"), BoughtAlone: true), new PlusShelfBook(new BookPrice("¥2,800", 2800m, "JPY"), BoughtAlone: true)]);

        Assert.Equal(39, lines.SavePercent); // 3500 / 5760 = 60.76 -> 39.24 less, rounded down
        Assert.Equal("¥292", lines.YearlyPerMonth); // 291.67 to a whole yen
        Assert.Equal("¥4,000", lines.BooksTotal);
        Assert.Equal(0, PlusOffer.DecimalsOf("jpy"));
        Assert.Equal(2, PlusOffer.DecimalsOf("USD"));
        Assert.Equal(3, PlusOffer.DecimalsOf("KWD"));
    }

    [Theory]
    [InlineData("29,99 €", "29.99", "EUR", "2,50 €")]
    [InlineData("1.299,00 kr", "1299.00", "SEK", "108,25 kr")]
    [InlineData("£14.99", "14.99", "GBP", "£1.25")]
    [InlineData("CHF 29.99", "29.99", "CHF", "CHF 2.50")]
    [InlineData("Rp 129.000", "129000", "IDR", "Rp 10.750,00")] // shown without decimals: the grouping mark is never used twice
    [InlineData("$ 59.900", "59900", "COP", "$ 4.991,67")]
    [InlineData("MX$1,299", "1299", "MXN", "MX$108.25")]
    public void TheMonthlyShare_KeepsTheStoresOwnShape(string shown, string amountText, string currency, string expected)
    {
        decimal amount = decimal.Parse(amountText, System.Globalization.CultureInfo.InvariantCulture);
        BookPrice year = new(shown, amount, currency);

        Assert.Equal(expected, PlusOffer.Written(year, Math.Round(amount / 12m, 2, MidpointRounding.AwayFromZero)));
    }

    [Fact]
    public void ANumberThatDoesNotMatchTheStoresAmount_IsNeverGuessed()
    {
        Assert.Null(PlusOffer.Written(new BookPrice("$29.99", 31m, "USD"), 2.5m));
        Assert.Null(PlusOffer.Written(new BookPrice("free", 1m, "USD"), 2.5m));
    }

    [Fact]
    public void PersianDigits_AreWrittenInTheSameDigits()
    {
        BookPrice year = new("۲۹٫۹۹ $", 29.99m, "USD");

        Assert.Equal("۲٫۵۰ $", PlusOffer.Written(year, 2.5m));
    }

    [Fact]
    public void WithAClearYes_TheTrialLinesAreTold_InOrder()
    {
        PlusLine[] yearly = [.. PlusPageLines.Of(DinoPlusPlan.Yearly, trial: true)];
        PlusLine[] monthly = [.. PlusPageLines.Of(DinoPlusPlan.Monthly, trial: true)];

        Assert.Equal([PlusLine.TodayEveryBookFree, PlusLine.InSevenDaysFirstPayment, PlusLine.TrialThenPrice, PlusLine.RenewsYearly, PlusLine.CancelBeforeTrialEnds], yearly);
        Assert.Equal(PlusLine.RenewsMonthly, monthly[3]); // picking a plan changes the renewal text
    }

    [Theory]
    [InlineData(DinoPlusPlan.Yearly, PlusLine.RenewsYearly)]
    [InlineData(DinoPlusPlan.Monthly, PlusLine.RenewsMonthly)]
    public void WithoutATrial_NoLineNamesOne_AndThePriceCancelAndRenewalAreThere(DinoPlusPlan plan, PlusLine renews)
    {
        PlusLine[] lines = [.. PlusPageLines.Of(plan, trial: false)];

        Assert.Equal([PlusLine.TodayFirstPayment, renews, PlusLine.CancelAnyTime], lines);
        Assert.DoesNotContain(PlusLine.TodayEveryBookFree, lines);
        Assert.DoesNotContain(PlusLine.InSevenDaysFirstPayment, lines);
        Assert.DoesNotContain(PlusLine.TrialThenPrice, lines);
        Assert.DoesNotContain(PlusLine.CancelBeforeTrialEnds, lines);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [InlineData(null)]
    public void HowToCancel_IsToldInEveryState_EvenWithNoPlanPicked(bool? trial)
    {
        Assert.Equal([PlusLine.CancelAnyTime], PlusPageLines.Of(null, trial));
        Assert.Contains(trial == true ? PlusLine.CancelBeforeTrialEnds : PlusLine.CancelAnyTime, PlusPageLines.Of(DinoPlusPlan.Yearly, trial));
    }

    [Theory]
    [InlineData(true, DinoPlusPlan.Yearly)]
    [InlineData(true, DinoPlusPlan.Monthly)]
    [InlineData(false, DinoPlusPlan.Yearly)]
    [InlineData(false, DinoPlusPlan.Monthly)]
    [InlineData(null, DinoPlusPlan.Yearly)]
    [InlineData(null, DinoPlusPlan.Monthly)]
    public void TheStoresThreeTrialAnswers_EachSayTheirOwnLines(bool? storeAnswer, DinoPlusPlan plan)
    {
        DateTimeOffset now = new(2026, 12, 31, 0, 0, 0, TimeSpan.Zero);
        SubscriptionCardPlan card = SubscriptionCard.Choose(true, null, false, storeAnswer, "$3.99", "$29.99", 0, now);
        DinoPlusPagePlan page = DinoPlusPage.Choose(card, "$3.99", "$29.99", false, plan);
        PlusLine renews = plan == DinoPlusPlan.Yearly ? PlusLine.RenewsYearly : PlusLine.RenewsMonthly;
        PlusLine[] expected = storeAnswer switch
        {
            true => [PlusLine.TodayEveryBookFree, PlusLine.InSevenDaysFirstPayment, PlusLine.TrialThenPrice, renews, PlusLine.CancelBeforeTrialEnds],
            false => [PlusLine.TodayFirstPayment, renews, PlusLine.CancelAnyTime],
            _ => [renews, PlusLine.CancelAnyTime], // no answer: no trial word and no day of a first payment
        };

        Assert.Equal(expected, PlusPageLines.Of(page.Selected, page.TrialForLines));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyAClearYesFromTheStoreShowsAnyTrialText(bool? storeAnswer)
    {
        DateTimeOffset now = new(2026, 12, 31, 0, 0, 0, TimeSpan.Zero);

        SubscriptionCardPlan card = SubscriptionCard.Choose(true, null, false, storeAnswer, "$3.99", "$29.99", 0, now);
        DinoPlusPagePlan page = DinoPlusPage.Choose(card, "$3.99", "$29.99", false, null);

        Assert.Equal(storeAnswer == true, page.PlansHaveTrial);
        Assert.Equal(storeAnswer == true, card.TermsHaveTrial);
        Assert.Equal(storeAnswer == true, PlusPageLines.Of(page.Selected, page.TrialForLines).Contains(PlusLine.TrialThenPrice)); // an unknown answer is still an offer, never a trial
    }

    [Fact]
    public void YearlyIsSelectedFirst_AndAHandPickChangesIt()
    {
        SubscriptionCardPlan card = SubscriptionCard.Choose(true, null, false, true, "$3.99", "$29.99", 0, DateTimeOffset.UnixEpoch);

        Assert.Equal(DinoPlusPlan.Yearly, DinoPlusPage.Choose(card, "$3.99", "$29.99", false, null).Selected);
        Assert.Equal(DinoPlusPlan.Monthly, DinoPlusPage.Choose(card, "$3.99", "$29.99", false, DinoPlusPlan.Monthly).Selected);
    }

    [Fact]
    public void ThePlanEvent_CountsOnlyAHandPickThatChangesThePlan()
    {
        Assert.Null(PlusPageLines.PlanPickedDetail(DinoPlusPlan.Yearly, DinoPlusPlan.Yearly)); // the first selection or a repeat press
        Assert.Equal("monthly", PlusPageLines.PlanPickedDetail(DinoPlusPlan.Yearly, DinoPlusPlan.Monthly));
        Assert.Equal("yearly", PlusPageLines.PlanPickedDetail(DinoPlusPlan.Monthly, DinoPlusPlan.Yearly));
    }

    [Fact]
    public void TheLeftEvent_NamesTheSelectedPlan_NeverAfterAPurchase_AndNeverWithNoPlan()
    {
        Assert.Equal("yearly", PlusPageLines.LeftDetail(DinoPlusPlan.Yearly, bought: false));
        Assert.Equal("monthly", PlusPageLines.LeftDetail(DinoPlusPlan.Monthly, bought: false));
        Assert.Null(PlusPageLines.LeftDetail(DinoPlusPlan.Yearly, bought: true));
        Assert.Null(PlusPageLines.LeftDetail(null, bought: false));
    }
}
