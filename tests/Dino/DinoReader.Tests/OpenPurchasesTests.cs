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
    public void A_plan_started_from_a_books_page_names_that_book_from_the_start_to_the_end_also_after_a_restart() // Slice 793
    {
        OpenPurchase begun = Fresh().Begin(SubscriptionProducts.Yearly, PurchaseDetail.OfferTrial, BookId, null);
        Assert.Equal(("sub_yearly.started.trial", BookId, null), (begun.Started().Detail, begun.Started().BookId, begun.Started().Language));

        OpenPurchases later = Fresh(); // the app was killed behind the sheet: only the saved text is left
        Settle(later, Assert.Single(later.Askable(NoSheet)), PurchaseDetail.Bought);

        PurchaseCount count = Assert.Single(_queued);
        Assert.Equal(("sub_yearly.bought.trial", BookId), (count.Detail, count.BookId));
    }

    // Slice 754: a press the check before the store's sheet ended, with no sheet.
    [Theory]
    [InlineData(SheetStep.Unreachable, BuyOutcome.StoreUnreachable, "book.failed", StoreCodes.PurchaseCheckUnanswered)]
    [InlineData(SheetStep.Waiting, BuyOutcome.Pending, "book.failed", StoreCodes.PurchaseCheckWaiting)]
    [InlineData(SheetStep.Finishing, BuyOutcome.Finishing, "book.already_owned", null)] // part E: bought a moment ago and not listed yet: paid for already, not a failure
    [InlineData(SheetStep.Owned, BuyOutcome.Bought, "book.already_owned", null)]
    [InlineData(null, BuyOutcome.Cancelled, "book.cancelled", StoreCodes.PurchaseCheckCancelled)]
    [InlineData(null, BuyOutcome.PaymentsBlocked, "book.failed", PaymentsBlock.PlayBillingUnavailable)] // part D: the store's own code
    [InlineData(null, BuyOutcome.PaymentsNotAllowed, "book.failed", 200_103)]
    public void A_press_the_check_ended_is_one_outcome_with_the_checks_code_and_the_book(SheetStep? step, BuyOutcome ended, string detail, int? code)
    {
        OpenPurchases purchases = Fresh();
        OpenPurchase press = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");
        if (step is { } stopped)
        {
            Assert.Equal(ended, BuyCheck.Ended(stopped, asked: true));
        }

        SettleResult Once() => purchases.Settle(press, OpenPurchases.ByAnswer, _ => BuyCheck.Count(press, ended, 5), Queue);

        Assert.Equal((SettleResult.Queued, SettleResult.AlreadySettled), (Once(), Once()));
        PurchaseCount count = Assert.Single(_queued);
        Assert.Equal((detail, code, BookId, 5), (count.Detail, count.StoreCode, count.BookId, count.Seconds));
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
        Assert.Equal(["BookId", "Claimed", "Id", "Language", "Offer", "OwnedUnread", "PlanHeld", "Product", "StartedAt"], note.RootElement[0].EnumerateObject().Select(p => p.Name).Order());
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

    // What a read says about a purchase whose sheet went away, ten minutes after its start.
    private string? ReadLate(string product, PurchaseSnapshot? read, bool hadInternet = true, bool planHeld = false)
    {
        _saved = string.Empty;
        OpenPurchases purchases = Fresh();
        OpenPurchase open = purchases.Begin(product, PurchaseDetail.OfferPaid, null, null, planHeld);
        purchases.StopWaiting(open.Id);
        _now = _now.Add(OpenPurchases.AbandonAfter);
        return purchases.Verdict(open, read, hadInternet, purchases.ReadStarting());
    }

    [Fact]
    public void A_store_that_answered_says_bought_pending_or_abandoned()
    {
        SubscriptionStatus none = SubscriptionStatus.None;
        Assert.Equal(PurchaseDetail.Bought, ReadLate(Book, Read(owned: [Book])));
        Assert.Equal(PurchaseDetail.Pending, ReadLate(Book, Read(pending: [Book])));
        Assert.Equal(PurchaseDetail.Abandoned, ReadLate(Book, Read(owned: [SubscriptionProducts.Monthly])));
        Assert.Equal(PurchaseDetail.Bought, ReadLate(SubscriptionProducts.Yearly, Read(owned: [SubscriptionProducts.Monthly], plan: none))); // Play names one product for both plans
        Assert.Equal(PurchaseDetail.Abandoned, ReadLate(SubscriptionProducts.Yearly, Read(owned: [Book], plan: none)));
    }

    [Fact]
    public void A_read_that_cannot_say_settles_nothing()
    {
        Assert.Null(ReadLate(Book, null));
        Assert.Null(ReadLate(Book, PurchaseSnapshot.Empty)); // the store was not reached
        Assert.Null(ReadLate(Book, Read(), hadInternet: false)); // no internet: an answer from the store's own cache
        Assert.Null(ReadLate(Book, Read() with { Incomplete = true }));
        Assert.Null(ReadLate(SubscriptionProducts.Monthly, Read())); // this read did not ask about plans
    }

    [Fact]
    public void A_read_that_holds_the_product_settles_it_also_when_it_is_incomplete()
    {
        Assert.Equal(PurchaseDetail.Bought, ReadLate(Book, Read(owned: [Book]) with { Incomplete = true }, hadInternet: false));
        Assert.Equal(PurchaseDetail.Pending, ReadLate(Book, Read(pending: [Book]) with { Incomplete = true }));
        Assert.Equal(PurchaseDetail.Bought, ReadLate(SubscriptionProducts.Monthly, Read(owned: [SubscriptionProducts.Monthly]))); // no subscription answer, but the plan is there
    }

    [Fact]
    public void A_plan_the_account_already_had_is_not_taken_for_this_buys()
    {
        PurchaseSnapshot plan = Read(owned: [SubscriptionProducts.Monthly], plan: SubscriptionStatus.None);

        Assert.Equal(PurchaseDetail.Abandoned, ReadLate(SubscriptionProducts.Yearly, plan, planHeld: true));
        Assert.Equal(PurchaseDetail.Pending, ReadLate(SubscriptionProducts.Yearly, plan with { Pending = new HashSet<string> { SubscriptionProducts.Yearly } }, planHeld: true));
        Assert.Equal(PurchaseDetail.Bought, ReadLate(Book, Read(owned: [Book]), planHeld: true)); // only a plan can be held already
        Assert.Null(OpenPurchases.Held(SubscriptionProducts.Yearly, planHeld: true, plan)); // also for a buy that is not noted
    }

    [Fact]
    public void A_note_saved_without_the_plan_field_reads_as_not_held()
    {
        _saved = $$"""[{"Product":"{{SubscriptionProducts.Monthly}}","Offer":"paid","StartedAt":"2026-12-24T09:00:00+00:00","Id":"old"}]""";
        OpenPurchases purchases = Fresh();

        OpenPurchase open = Assert.Single(purchases.Askable(NoSheet));

        Assert.False(open.PlanHeld);
        Assert.Equal(PurchaseDetail.Bought, purchases.Held(open, Read(owned: [SubscriptionProducts.Monthly])));
    }

    [Fact]
    public void Within_ten_minutes_a_read_that_does_not_hold_the_product_says_nothing()
    {
        OpenPurchases purchases = Fresh();
        OpenPurchase open = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");
        purchases.StopWaiting(open.Id);

        _now = _now.Add(OpenPurchases.AbandonAfter).AddSeconds(-1);
        DateTimeOffset early = purchases.ReadStarting();
        _now = _now.AddSeconds(30); // the read answers after the ten minutes: its start is what counts

        Assert.Null(purchases.Verdict(open, Read(), true, early));
        Assert.Equal(PurchaseDetail.Abandoned, purchases.Verdict(open, Read(), true, purchases.ReadStarting()));
    }

    [Fact]
    public void After_a_restart_a_read_may_say_abandoned_at_once()
    {
        Fresh().Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");

        OpenPurchases restarted = Fresh();
        OpenPurchase found = Assert.Single(restarted.Askable(NoSheet));

        Assert.Equal(PurchaseDetail.Abandoned, restarted.Verdict(found, Read(), true, restarted.ReadStarting()));
    }

    [Fact]
    public void A_retry_takes_what_the_store_holds_and_one_sale_is_counted_once()
    {
        OpenPurchases purchases = Fresh();
        OpenPurchase first = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");
        purchases.StopWaiting(first.Id);
        OpenPurchase second = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");

        Assert.Null(purchases.Held(first, Read(owned: [Book]))); // the newer one takes it
        Settle(purchases, second, PurchaseDetail.Bought);
        _now = _now.Add(OpenPurchases.AbandonAfter);

        Assert.Equal(PurchaseDetail.Abandoned, purchases.Verdict(first, Read(owned: [Book]), true, purchases.ReadStarting()));
    }

    // The older try paid, Buy was pressed again, and the read holds the product while the newer sheet is still up.
    [Theory]
    [InlineData(PurchaseDetail.AlreadyOwned, PurchaseDetail.Bought)]
    [InlineData(PurchaseDetail.Cancelled, PurchaseDetail.Bought)]
    [InlineData(PurchaseDetail.Bought, PurchaseDetail.Abandoned)]
    public void A_read_holding_the_product_leaves_the_older_try_until_the_newer_one_ends(string newerOutcome, string olderOutcome)
    {
        OpenPurchases purchases = Fresh();
        OpenPurchase first = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");
        purchases.StopWaiting(first.Id);
        _now = _now.Add(OpenPurchases.AbandonAfter);
        OpenPurchase second = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");
        PurchaseSnapshot read = Read(owned: [Book]);

        Assert.Null(purchases.Verdict(first, read, true, purchases.ReadStarting()));
        Settle(purchases, second, newerOutcome);

        Assert.Equal(olderOutcome, purchases.Verdict(first, read, true, purchases.ReadStarting()));
    }

    // One read: the newer try is settled bought, and the older one left to it ends in the same read, once.
    [Fact]
    public void One_read_settles_the_older_try_left_to_the_newer_one_in_the_same_read()
    {
        OpenPurchases purchases = Fresh();
        OpenPurchase first = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");
        purchases.StopWaiting(first.Id);
        _now = _now.Add(OpenPurchases.AbandonAfter);
        OpenPurchase second = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");
        purchases.StopWaiting(second.Id);
        var settled = new List<(string Id, string Outcome)>();

        purchases.SettleRead([first, second], Read(owned: [Book]), true, purchases.ReadStarting(), (open, outcome) =>
        {
            settled.Add((open.Id, outcome));
            Settle(purchases, open, outcome, OpenPurchases.ByRead);
        });

        Assert.Equal([(second.Id, PurchaseDetail.Bought), (first.Id, PurchaseDetail.Abandoned)], settled);
        Assert.Equal(2, _queued.Count);
    }

    [Fact]
    public void A_read_that_does_not_hold_the_product_abandons_the_older_try_while_the_newer_one_is_open()
    {
        OpenPurchases purchases = Fresh();
        OpenPurchase first = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");
        purchases.StopWaiting(first.Id);
        _now = _now.Add(OpenPurchases.AbandonAfter);
        purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");

        Assert.Equal(PurchaseDetail.Abandoned, purchases.Verdict(first, Read(), true, purchases.ReadStarting()));
    }

    [Fact]
    public void A_plan_held_before_the_start_is_abandoned_also_while_a_newer_try_is_open()
    {
        OpenPurchases purchases = Fresh();
        OpenPurchase first = purchases.Begin(SubscriptionProducts.Yearly, PurchaseDetail.OfferPaid, null, null, holdsPlan: true);
        purchases.StopWaiting(first.Id);
        _now = _now.Add(OpenPurchases.AbandonAfter);
        purchases.Begin(SubscriptionProducts.Monthly, PurchaseDetail.OfferPaid, null, null);
        PurchaseSnapshot read = Read(owned: [SubscriptionProducts.Monthly], plan: SubscriptionStatus.None);

        Assert.Equal(PurchaseDetail.Abandoned, purchases.Verdict(first, read, true, purchases.ReadStarting()));
    }

    [Fact]
    public void Two_purchases_open_at_once_each_get_their_own_outcome()
    {
        const string other = "uk.sirous.dinoreader.book.other";
        OpenPurchases purchases = Fresh();
        OpenPurchase first = purchases.Begin(Book, PurchaseDetail.OfferPaid, BookId, "en");
        purchases.StopWaiting(first.Id);
        OpenPurchase second = purchases.Begin(other, PurchaseDetail.OfferPaid, null, null);
        purchases.StopWaiting(second.Id);

        PurchaseSnapshot read = Read(owned: [other]);
        Assert.Null(purchases.Verdict(first, read, true, purchases.ReadStarting()));
        Settle(purchases, second, purchases.Verdict(second, read, true, purchases.ReadStarting())!, OpenPurchases.ByRead);
        Settle(purchases, first, PurchaseDetail.Failed, code: 6);

        Assert.Equal([(second.Id, "book.bought"), (first.Id, "book.failed")], _queued.Select(c => (c.Id!, c.Detail)));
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
