using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 754 part D (D1 to D4): Google Play's "cannot take payments here" (code 3), a payment that was not accepted, and a device that may not pay: what the shop, the book page and the Dino Plus page then say.</summary>
public class PurchasePaymentsBlockedTests
{
    private const string Play = PurchaseProofs.AndroidStore;
    private const string Own = "uk.sirous.dinoreader.book.pigs";
    private static readonly HashSet<string> None = [];
    private static readonly StoreItem Pigs = new("pigs", "Pigs", "en", 1, 1, 5, 3, null, "https://x/pigs", Sale: BookSale.Paid, ProductId: Own, UnlockedBy: [Own, .. SubscriptionProducts.All]);

    [Theory]
    [InlineData(false, Play, true, false, 3, true)] // Play said it
    [InlineData(false, Play, true, false, 2, false)] // any other code
    [InlineData(false, Play, true, false, null, false)] // a time-out carries none
    [InlineData(false, Play, false, false, 3, false)] // offline says nothing about payments
    [InlineData(false, PurchaseProofs.IosStore, true, false, 3, false)] // only Play numbers it so
    [InlineData(false, PurchaseProofs.WindowsStore, true, false, 3, false)]
    [InlineData(true, Play, true, true, null, false)] // a good price read clears it
    [InlineData(true, Play, true, false, 2, true)] // a time-out later does not
    [InlineData(true, Play, false, true, null, true)] // nor a cached answer offline
    public void Only_Plays_code_3_blocks_payments_and_only_a_good_price_read_clears_it(bool before, string store, bool online, bool answered, int? code, bool after) =>
        Assert.Equal(after, PaymentsBlock.After(before, store, online, answered, code));

    [Theory]
    [InlineData(true, false, StoreAnswer.PaymentsBlocked)]
    [InlineData(true, true, StoreAnswer.PricesLoading)] // while it is asked once more
    [InlineData(false, false, StoreAnswer.NotReached)]
    public void The_stores_answer_is_payments_blocked_except_offline_and_while_it_is_asked_again(bool online, bool retrying, StoreAnswer expected) =>
        Assert.Equal(expected, BookAccess.AnswerOf(online, pricesFailed: true, restricted: false, retrying, blocked: true));

    private static StoreCardPlan Card(StoreAnswer answer, string? price = "£1") => BookAccess.Plan(true, Pigs, onShelf: false, None, None, price, answer);

    [Theory]
    [InlineData(StoreAnswer.PaymentsBlocked, PriceNotice.PaymentsBlocked, DinoPlusHold.PaymentsBlocked)]
    [InlineData(StoreAnswer.Restricted, PriceNotice.PaymentsNotAllowed, DinoPlusHold.PaymentsNotAllowed)]
    [InlineData(StoreAnswer.PriceQueryFailed, PriceNotice.Failed, DinoPlusHold.None)]
    public void The_shop_the_book_page_and_the_plans_page_read_one_answer(StoreAnswer answer, PriceNotice notice, DinoPlusHold hold)
    {
        Assert.Equal(notice, BookAccess.NoticeOf([Card(answer, price: null)], answer));
        Assert.Equal(hold, DinoPlusPage.HoldOf(answer, None));
    }

    [Theory]
    [InlineData(StoreAnswer.PaymentsBlocked)]
    [InlineData(StoreAnswer.Restricted)]
    public void No_Buy_shows_where_no_payment_can_be_taken_whatever_price_is_known(StoreAnswer answer)
    {
        Assert.Equal((StoreAction.NotForSaleNow, null), (Card(answer).Action, Card(answer).Price));
    }

    [Fact]
    public void A_free_book_is_still_Get_and_the_page_message_stays()
    {
        StoreCardPlan free = BookAccess.Plan(true, Pigs with { Sale = BookSale.Free }, onShelf: false, None, None, null, StoreAnswer.PaymentsBlocked);

        Assert.Equal(StoreAction.Get, free.Action);
        Assert.Equal(PriceNotice.PaymentsBlocked, BookAccess.NoticeOf([free, Card(StoreAnswer.PaymentsBlocked)], StoreAnswer.PaymentsBlocked));
    }

    private static BookPagePlan Page(StoreAnswer answer, StoreCardPlan? card = null, bool preview = true)
    {
        card ??= Card(answer);
        PriceNotice notice = BookAccess.NoticeOf([card], answer);
        return BookPagePlan.Choose(new BookPageInput(card, Free: false, Member: false, BoughtOrOwned: false, Downloading: false, Failed: false, Gone: false, MonthlyPrice: null, BookPagePriceState.Of(notice, null), notice,
            PreviewListed: preview, PreviewReachable: true));
    }

    [Theory]
    [InlineData(StoreAnswer.PaymentsBlocked)]
    [InlineData(StoreAnswer.Restricted)]
    public void The_book_page_gives_the_message_and_the_free_preview_and_offers_neither_Buy_nor_Dino_Plus(StoreAnswer answer)
    {
        BookPagePlan page = Page(answer);

        Assert.Equal(BookMain.PricesFailed, page.Main);
        Assert.False(page.DinoPlusButton);
        Assert.True(page.PreviewButton);
        Assert.Null(page.BuyPrice);
    }

    [Fact]
    public void The_book_page_of_a_purchase_being_finished_has_one_line_and_no_button()
    {
        BookPagePlan page = Page(StoreAnswer.Answered, BookAccess.Plan(true, Pigs, onShelf: false, None, None, "£1", StoreAnswer.Answered, finishing: true));

        Assert.Equal(BookMain.Finishing, page.Main);
        Assert.False(page.DinoPlusButton || page.PreviewButton);
    }

    [Theory]
    [InlineData(DinoPlusHold.PaymentsBlocked, true)]
    [InlineData(DinoPlusHold.PaymentsNotAllowed, true)]
    [InlineData(DinoPlusHold.Finishing, false)] // the store is asked again by itself
    public void The_plans_page_offers_no_plan_while_it_is_held_even_with_prices(DinoPlusHold hold, bool tryAgain)
    {
        SubscriptionCardPlan card = SubscriptionCard.Choose(true, null, false, true, "£1.99", "£14.99", 0, DateTimeOffset.UtcNow);

        DinoPlusPagePlan page = DinoPlusPage.Choose(card, "£1.99", "£14.99", priceReadFailed: false, DinoPlusPlan.Yearly, hold);

        Assert.True(page.AllFailed);
        Assert.False(page.CanContinue || page.ShowTerms);
        Assert.Null(page.Selected);
        Assert.Equal((hold, tryAgain), (page.Hold, page.OffersTryAgain));
    }

    [Theory]
    [InlineData(BuyOutcome.StoreUnreachable, false, false, BuyOutcome.PaymentsBlocked)] // a book: the connection was refused
    [InlineData(BuyOutcome.Failed, true, false, BuyOutcome.PaymentsBlocked)] // a plan: the same
    [InlineData(BuyOutcome.Failed, false, true, BuyOutcome.PaymentNotAccepted)] // after Google's sheet was open
    [InlineData(BuyOutcome.Failed, true, true, BuyOutcome.PaymentNotAccepted)]
    [InlineData(BuyOutcome.Cancelled, false, true, BuyOutcome.Cancelled)] // a person who cancelled is never told their payment failed
    [InlineData(BuyOutcome.Bought, false, true, BuyOutcome.Bought)]
    [InlineData(BuyOutcome.Pending, false, true, BuyOutcome.Pending)]
    public void Plays_code_3_at_a_Buy_means_the_phone_before_the_sheet_and_the_payment_after_it(BuyOutcome ended, bool isPlan, bool sheetOpened, BuyOutcome expected) =>
        Assert.Equal(expected, BuyTimeAsk.Verdict(ended, () => true, isPlan, Play, 3, sheetOpened));

    [Theory]
    [InlineData(6)] // Play's ERROR
    [InlineData(5)] // DEVELOPER_ERROR
    public void Any_other_failure_after_the_sheet_stays_a_plain_failure(int code)
    {
        Assert.Equal(BuyOutcome.Failed, BuyTimeAsk.Verdict(BuyOutcome.Failed, () => true, isPlan: false, Play, code, sheetOpened: true));
    }

    [Theory]
    [InlineData(200_103, true, BuyOutcome.PaymentsNotAllowed)] // StoreKit's purchaseNotAllowed: Screen Time
    [InlineData(200_103, false, BuyOutcome.PaymentsNotAllowed)]
    [InlineData(3, false, BuyOutcome.Failed)] // Play's number means nothing on iOS
    public void An_iPhone_that_may_not_pay_says_so(int code, bool isPlan, BuyOutcome expected) =>
        Assert.Equal(expected, BuyTimeAsk.Verdict(BuyOutcome.Failed, () => true, isPlan, PurchaseProofs.IosStore, code));

    [Fact]
    public void The_sheet_counts_as_open_once_it_covered_the_page()
    {
        var watch = new SheetWatch(TimeSpan.FromSeconds(3));
        Assert.False(watch.WasCovered);

        watch.PageCovered();
        watch.PageInFront();

        Assert.True(watch.WasCovered);
    }
}
