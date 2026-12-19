using DinoReader.Core;
using Sirous.Reading.Application.Usage;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 647 part D, review 647bcd 1, 2, 3: which price problem is owed to the Worker, judged on the state at the moment the retry schedule ends.</summary>
public class PriceProblemLedgerTests
{
    private static readonly PriceProblem Billing = new(FallbackReason.BillingError, 12, null, "billing_error:12");
    private static readonly PriceProblem Missing = new(FallbackReason.PricesMissing, null, "standard", "prices_missing:1standard");

    [Fact]
    public void A_failed_re_read_with_every_price_live_owes_nothing()
    {
        var ledger = new PriceProblemLedger();

        ledger.NoteRead(Billing, allLive: true, hasInternet: true); // the store page reopened at 70 s and the re-read failed, but every paid book still has a live price

        Assert.False(ledger.Missing);
        Assert.Null(ledger.TakeAtEnd(hasInternet: true));
    }

    [Fact]
    public void A_problem_is_sent_when_the_schedule_ends_with_a_price_still_missing_and_internet()
    {
        var ledger = new PriceProblemLedger();
        ledger.NoteRead(Billing, allLive: false, hasInternet: true);

        Assert.True(ledger.Missing);
        Assert.Equal(Billing, ledger.TakeAtEnd(hasInternet: true));
        Assert.Null(ledger.TakeAtEnd(hasInternet: true)); // once per change
    }

    [Fact]
    public void An_old_problem_is_not_sent_for_a_session_that_went_offline()
    {
        var ledger = new PriceProblemLedger();
        ledger.NoteRead(Billing, allLive: false, hasInternet: true);
        ledger.NoteRead(null, allLive: false, hasInternet: false); // try 3 ran with no connection

        Assert.Null(ledger.TakeAtEnd(hasInternet: false));
        Assert.Null(ledger.TakeAtEnd(hasInternet: true)); // review 647bcd-check 6: the offline last try owes nothing from the earlier online one
        Assert.True(ledger.Missing); // the price is still missing: the network coming back runs the schedule again
    }

    [Fact]
    public void A_read_that_threw_online_is_a_failure_with_a_missing_price_and_keeps_what_is_pending()
    {
        var fresh = new PriceProblemLedger();
        fresh.NoteRead(null, allLive: false, hasInternet: true, threw: true); // the first read threw (a store HRESULT)

        Assert.True(fresh.Missing); // check 1: the network coming back forces the full schedule
        Assert.Null(fresh.TakeAtEnd(hasInternet: true)); // a throw owes no count of its own (it was reported at once)

        var pending = new PriceProblemLedger();
        pending.NoteRead(Billing, allLive: false, hasInternet: true);
        pending.NoteRead(null, allLive: false, hasInternet: true, threw: true);

        Assert.Equal(Billing, pending.TakeAtEnd(hasInternet: true)); // a read with no answer neither clears nor replaces it
    }

    [Fact]
    public void A_read_that_threw_with_every_price_live_owes_nothing_and_keeps_the_reported_key()
    {
        var ledger = new PriceProblemLedger();
        ledger.NoteRead(Billing, allLive: false, hasInternet: true);
        Assert.Equal(Billing, ledger.TakeAtEnd(hasInternet: true));

        ledger.NoteRead(null, allLive: true, hasInternet: true, threw: true);
        ledger.NoteRead(Billing, allLive: false, hasInternet: true);

        Assert.False(ledger.Missing && ledger.TakeAtEnd(hasInternet: true) is not null); // a throw is no clean answer: the same problem is not sent twice
    }

    [Fact]
    public void A_clean_read_that_priced_everything_cancels_the_pending_problem_and_a_later_identical_problem_is_sent_again()
    {
        var ledger = new PriceProblemLedger();
        ledger.NoteRead(Billing, allLive: false, hasInternet: true);
        Assert.Equal(Billing, ledger.TakeAtEnd(hasInternet: true));

        ledger.NoteRead(null, allLive: true, hasInternet: true); // a store-page read finished clean
        Assert.Null(ledger.TakeAtEnd(hasInternet: true));

        ledger.NoteRead(Billing, allLive: false, hasInternet: true); // the same problem comes back
        Assert.Equal(Billing, ledger.TakeAtEnd(hasInternet: true));
    }

    [Fact]
    public void A_read_that_finishes_after_the_end_hook_took_the_problem_does_not_hand_it_out_twice()
    {
        var ledger = new PriceProblemLedger();
        ledger.NoteRead(Billing, allLive: false, hasInternet: true);

        PriceProblem? first = ledger.TakeAtEnd(hasInternet: true);
        ledger.NoteRead(Billing, allLive: false, hasInternet: true); // another failed read of the same problem

        Assert.Equal(Billing, first);
        Assert.Null(ledger.TakeAtEnd(hasInternet: true));
    }

    [Fact]
    public void A_changed_problem_is_sent_again()
    {
        var ledger = new PriceProblemLedger();
        ledger.NoteRead(Billing, allLive: false, hasInternet: true);
        Assert.Equal(Billing, ledger.TakeAtEnd(hasInternet: true));

        ledger.NoteRead(Missing, allLive: false, hasInternet: true);

        Assert.Equal(Missing, ledger.TakeAtEnd(hasInternet: true));
    }

    [Fact]
    public void A_read_with_no_paid_book_sends_its_store_failure_at_once_once_per_change()
    {
        var ledger = new PriceProblemLedger();
        var notAssociated = new PriceProblem(FallbackReason.StoreNotAssociated, null, null, "store_not_associated");

        Assert.Equal(notAssociated, ledger.NoteNoPaidBooks(notAssociated, hasInternet: true));
        Assert.Null(ledger.NoteNoPaidBooks(notAssociated, hasInternet: true));
        Assert.Null(ledger.NoteNoPaidBooks(null, hasInternet: true)); // a clean answer: the same failure may be reported again
        Assert.Equal(notAssociated, ledger.NoteNoPaidBooks(notAssociated, hasInternet: true));
        Assert.False(ledger.Missing);
    }

    [Fact]
    public void A_subscription_only_read_sends_its_failure_once_per_change_and_touches_nothing_else()
    {
        var ledger = new PriceProblemLedger();
        ledger.NoteRead(Missing, allLive: false, hasInternet: true);

        Assert.Equal(Billing, ledger.NoteSubscriptionOnly(Billing));
        Assert.Null(ledger.NoteSubscriptionOnly(Billing));
        Assert.Null(ledger.NoteSubscriptionOnly(null));
        Assert.True(ledger.Missing); // the books' state stands
        Assert.Equal(Missing, ledger.TakeAtEnd(hasInternet: true));
    }
}
