using DinoReader.Core;
using Sirous.Reading.Application.Usage;

namespace DinoReader.Tests;

/// <summary>Slice 721: every started purchase gets exactly one outcome count, whoever answers first and also after the app was killed.</summary>
public class OpenPurchasesTests
{
    private const string Book = "uk.sirous.dinoreader.book.goldilocks";
    private const string BookId = "0f8fad5b-d9cb-469f-a165-70867728950e";

    private readonly List<PurchaseCount> _queued = [];
    private readonly List<string> _trace = [];
    private string _saved = string.Empty;
    private DateTimeOffset _now = new(2026, 12, 24, 10, 0, 0, TimeSpan.Zero);

    private OpenPurchases Fresh() => new(() => _saved, text => _saved = text, () => _now, _trace.Add);

    private bool Queue(PurchaseCount count)
    {
        _queued.Add(count);
        return true;
    }

    private SettleResult Settle(OpenPurchases purchases, OpenPurchase open, string outcome, string by = OpenPurchases.ByAnswer, int? code = null) =>
        purchases.Settle(open, by, seconds => open.Ended(outcome, seconds, storeCode: code), Queue);

    private static bool NoSheet(string product) => false;

    private static PurchaseSnapshot Read(string[]? owned = null, string[]? pending = null, SubscriptionStatus? plan = null) =>
        PurchaseSnapshot.Empty with { Reachable = true, Owned = (owned ?? []).ToHashSet(), Pending = (pending ?? []).ToHashSet(), Subscription = plan };

    [Fact]
    public void A_failed_buy_is_one_count_with_the_stores_code_the_seconds_and_the_book()
    {
        OpenPurchases purchases = Fresh();
        OpenPurchase open = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");
        _now = _now.AddSeconds(42.9);

        Assert.Equal(SettleResult.Queued, Settle(purchases, open, PurchaseDetail.Failed, code: 6));

        PurchaseCount count = Assert.Single(_queued);
        Assert.Equal("book.failed", count.Detail);
        Assert.Equal((6, 42, BookId, "en", open.Id), (count.StoreCode, count.Seconds, count.BookId, count.Language, count.Id));
        Assert.Equal(string.Empty, _saved); // forgotten once counted
    }

    [Fact]
    public void A_late_second_answer_counts_nothing()
    {
        OpenPurchases purchases = Fresh();
        OpenPurchase open = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");
        purchases.StopWaiting(open.Id);

        Assert.Equal(SettleResult.Queued, Settle(purchases, open, PurchaseDetail.Abandoned, OpenPurchases.ByRead));
        Assert.Equal(SettleResult.AlreadySettled, Settle(purchases, open, PurchaseDetail.Bought));

        Assert.Equal("book.abandoned", Assert.Single(_queued).Detail);
        Assert.Single(_trace, line => line.StartsWith(OpenPurchases.SettledMarker, StringComparison.Ordinal));
    }

    [Fact]
    public void Answers_that_race_give_one_count()
    {
        OpenPurchases purchases = Fresh();
        OpenPurchase open = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");

        Parallel.For(0, 16, _ => Settle(purchases, open, PurchaseDetail.Bought));

        Assert.Single(_queued);
    }

    [Fact]
    public void After_a_kill_the_next_start_still_settles_it_with_the_time_since_the_start()
    {
        OpenPurchase open = Fresh().Begin(SubscriptionProducts.Yearly, PurchaseDetail.OfferTrial, null, null);
        _now = _now.AddHours(1);

        OpenPurchases restarted = Fresh();
        OpenPurchase found = Assert.Single(restarted.Askable(NoSheet));
        Assert.Equal(open, found);
        Settle(restarted, found, PurchaseDetail.Abandoned, OpenPurchases.ByRead);

        PurchaseCount count = Assert.Single(_queued);
        Assert.Equal(("sub_yearly.abandoned.trial", 3600, open.Id), (count.Detail, count.Seconds, count.Id));
        Assert.Empty(Fresh().Askable(NoSheet));
    }

    [Fact]
    public void A_purchase_whose_sheet_may_be_open_is_not_asked_about()
    {
        OpenPurchases purchases = Fresh();
        OpenPurchase open = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");
        Assert.Empty(purchases.Askable(NoSheet)); // the platform call is still waiting

        purchases.StopWaiting(open.Id);
        Assert.Empty(purchases.Askable(product => product == Book)); // iOS: the wait ended, the sheet did not
        Assert.Equal(open, Assert.Single(purchases.Askable(NoSheet)));
    }

    [Fact]
    public void Counting_that_is_off_still_settles_once()
    {
        OpenPurchases purchases = Fresh();
        OpenPurchase open = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");

        Assert.Equal(SettleResult.NotQueued, purchases.Settle(open, OpenPurchases.ByAnswer, seconds => open.Ended(PurchaseDetail.Cancelled, seconds), _ => false));
        Assert.Equal(SettleResult.AlreadySettled, Settle(purchases, open, PurchaseDetail.Cancelled));
    }

    [Fact]
    public void The_note_on_the_device_holds_no_account_price_or_token()
    {
        Fresh().Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");

        using var note = System.Text.Json.JsonDocument.Parse(_saved);
        Assert.Equal(["BookId", "Id", "Language", "Offer", "Product", "StartedAt"], note.RootElement[0].EnumerateObject().Select(p => p.Name).Order());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("[{}]")]
    public void A_damaged_note_reads_as_empty_and_does_not_stop_the_next_buy(string damaged)
    {
        _saved = damaged;
        OpenPurchases purchases = Fresh();

        Assert.Empty(purchases.Askable(NoSheet));
        Assert.Equal(SettleResult.Queued, Settle(purchases, purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en"), PurchaseDetail.Bought));
    }

    [Fact]
    public void A_note_that_cannot_be_saved_does_not_stop_the_buy()
    {
        var purchases = new OpenPurchases(() => string.Empty, _ => throw new IOException("full"), () => _now, _trace.Add);

        Assert.Equal(SettleResult.Queued, Settle(purchases, purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en"), PurchaseDetail.Bought));
    }

    [Fact]
    public void Only_the_newest_open_purchases_are_kept_and_the_time_is_never_over_a_day_or_below_zero()
    {
        OpenPurchases purchases = Fresh();
        OpenPurchase first = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");
        for (int i = 0; i < OpenPurchases.MaxKept; i++)
        {
            purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");
        }

        IReadOnlyList<OpenPurchase> kept = Fresh().Askable(NoSheet);
        Assert.Equal(OpenPurchases.MaxKept, kept.Count);
        Assert.DoesNotContain(kept, p => p.Id == first.Id);

        _now = _now.AddDays(3);
        Settle(purchases, kept[0], PurchaseDetail.Abandoned);
        _now = _now.AddDays(-9); // the clock was set back
        Settle(purchases, kept[1], PurchaseDetail.Abandoned);
        Assert.Equal([OpenPurchases.MaxSeconds, 0], _queued.Select(c => c.Seconds));
    }

    [Fact]
    public void The_started_count_has_no_id_and_only_a_failed_outcome_has_a_code()
    {
        var open = new OpenPurchase(Book, PurchaseDetail.OfferPaid, BookId, "en", _now, "id");

        Assert.Equal(("book.started", null, null), (open.Started().Detail, open.Started().Id, open.Started().Seconds));
        Assert.All(PurchaseDetail.Outcomes, outcome => Assert.Equal(outcome == PurchaseDetail.Failed ? 5 : null, open.Ended(outcome, 1, storeCode: 5).StoreCode));
    }

    [Fact]
    public void A_store_that_answered_says_bought_pending_or_abandoned()
    {
        SubscriptionStatus none = SubscriptionStatus.None;
        Assert.Equal(PurchaseDetail.Bought, OpenPurchases.Verdict(Book, Read(owned: [Book]), true));
        Assert.Equal(PurchaseDetail.Pending, OpenPurchases.Verdict(Book, Read(pending: [Book]), true));
        Assert.Equal(PurchaseDetail.Abandoned, OpenPurchases.Verdict(Book, Read(owned: [SubscriptionProducts.Monthly]), true));
        Assert.Equal(PurchaseDetail.Bought, OpenPurchases.Verdict(SubscriptionProducts.Yearly, Read(owned: [SubscriptionProducts.Monthly], plan: none), true)); // Play names one product for both plans
        Assert.Equal(PurchaseDetail.Abandoned, OpenPurchases.Verdict(SubscriptionProducts.Yearly, Read(owned: [Book], plan: none), true));
    }

    [Fact]
    public void A_read_that_cannot_say_settles_nothing()
    {
        Assert.Null(OpenPurchases.Verdict(Book, null, true));
        Assert.Null(OpenPurchases.Verdict(Book, PurchaseSnapshot.Empty, true)); // the store was not reached
        Assert.Null(OpenPurchases.Verdict(Book, Read(), false)); // no internet: an answer from the store's own cache
        Assert.Null(OpenPurchases.Verdict(Book, Read() with { Incomplete = true }, true));
        Assert.Null(OpenPurchases.Verdict(SubscriptionProducts.Monthly, Read(), true)); // this read did not ask about plans
    }

    [Fact]
    public void The_page_never_keeps_waiting_after_an_unanswered_buy()
    {
        Assert.Equal(BuyOutcome.Bought, OpenPurchases.OutcomeForPage(PurchaseDetail.Bought));
        Assert.Equal(BuyOutcome.Pending, OpenPurchases.OutcomeForPage(PurchaseDetail.Pending));
        Assert.Equal(BuyOutcome.Cancelled, OpenPurchases.OutcomeForPage(PurchaseDetail.Abandoned));
        Assert.Equal(BuyOutcome.Cancelled, OpenPurchases.OutcomeForPage(null));
    }
}
