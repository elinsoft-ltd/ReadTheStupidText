using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 754 part D (D6): the store says "bought" and the read after it does not list it. Nothing may be bought twice, the page is free, and a book listed later is fetched.</summary>
public class PurchaseFinishingTests
{
    private const string Own = "uk.sirous.dinoreader.book.pigs";
    private static readonly HashSet<string> None = [];
    private static readonly StoreItem Pigs = new("pigs", "Pigs", "en", 1, 1, 5, 3, null, "https://x/pigs", Sale: BookSale.Paid, ProductId: Own, UnlockedBy: [Own, .. SubscriptionProducts.All]);
    private static readonly StoreItem Hen = Pigs with { Id = "hen", ProductId = Own + "2", UnlockedBy = [Own + "2", .. SubscriptionProducts.All] };

    private string _saved = string.Empty;
    private DateTimeOffset _now = new(2026, 12, 25, 10, 0, 0, TimeSpan.Zero);

    private OwnershipLedger Fresh() => new(() => _saved, text => _saved = text, () => _now);

    private static IReadOnlyList<string> Read(OwnershipLedger ledger, string[] owned, bool books = true, bool plans = true, bool online = true, bool complete = true, int? started = null, string[]? pending = null) =>
        ledger.Note(books, plans, online, started ?? ledger.ReadStarting(), new ListedPurchases(new HashSet<string>(owned), new HashSet<string>(pending ?? []), complete));

    private static SheetStep Step(OwnershipLedger ledger, string product, StoreItem? item, IReadOnlySet<string>? shown = null) =>
        ledger.StepFor(product, item, shown ?? None, None, endedPlan: false, AskStage.Over);

    [Fact]
    public void After_bought_and_a_silent_read_the_card_says_it_is_being_finished_and_no_sheet_opens()
    {
        OwnershipLedger ledger = Fresh();
        ledger.NoteBought(Own);

        Assert.Empty(Read(ledger, [], books: false, plans: false)); // the read after it failed
        Assert.True(ledger.LeaveFinishing(Own));

        StoreCardPlan card = BookAccess.Plan(true, Pigs, onShelf: false, None, None, "£1", StoreAnswer.Answered, finishing: BookAccess.IsFinishing(Pigs, ledger.Finishing));
        Assert.Equal((BookState.Finishing, StoreAction.Finishing, null), (card.State, card.Action, card.Price));
        Assert.Equal(SheetStep.Finishing, Step(ledger, Own, Pigs));
        Assert.Equal(StoreAction.Buy, BookAccess.Plan(true, Hen, onShelf: false, None, None, "£1", StoreAnswer.Answered, finishing: BookAccess.IsFinishing(Hen, ledger.Finishing)).Action); // the other books as before
        Assert.Equal(SheetStep.Open, Step(ledger, Hen.ProductId!, Hen));
    }

    [Fact]
    public void A_bought_plan_that_is_not_listed_stops_both_plans_and_every_book_it_includes()
    {
        OwnershipLedger ledger = Fresh();
        ledger.NoteBought(SubscriptionProducts.Monthly);

        Assert.Equal(SheetStep.Finishing, Step(ledger, SubscriptionProducts.Monthly, null));
        Assert.Equal(SheetStep.Finishing, Step(ledger, SubscriptionProducts.Yearly, null));
        Assert.Equal(SheetStep.Finishing, Step(ledger, Own, Pigs));
        Assert.Equal(DinoPlusHold.Finishing, DinoPlusPage.HoldOf(StoreAnswer.Answered, ledger.Finishing));

        Assert.Empty(Read(ledger, [SubscriptionProducts.Subscription])); // Play names its one subscription for both plans; its page still waits, so there is nothing to tell
        Assert.Empty(ledger.Finishing);
    }

    [Fact]
    public void The_read_that_lists_it_hands_the_book_over_once_and_only_when_its_page_went_on()
    {
        OwnershipLedger told = Fresh();
        told.NoteBought(Own);
        told.LeaveFinishing(Own);
        Assert.Equal([Own], Read(told, [Own]));
        Assert.Empty(Read(told, [Own]));
        Assert.Equal(string.Empty, _saved);

        OwnershipLedger waited = Fresh();
        waited.NoteBought(Own);
        Assert.Empty(Read(waited, [Own]));
        Assert.False(waited.LeaveFinishing(Own)); // the page itself goes on as after any purchase
    }

    [Fact]
    public void A_purchase_the_store_lists_as_waiting_for_approval_is_no_longer_being_finished()
    {
        OwnershipLedger ledger = Fresh();
        ledger.NoteBought(Own);

        Read(ledger, [], pending: [Own]);

        Assert.Empty(ledger.Finishing);
    }

    [Theory]
    [InlineData(119, true, true, true, true)] // too early: the store may only be slow
    [InlineData(121, true, true, true, false)] // a certain "not there" late enough ends it: Buy is right again
    [InlineData(-600, true, true, true, false)] // a clock set back must not keep it for ever
    [InlineData(600, false, true, true, true)] // offline: the phone's own cache
    [InlineData(600, true, false, true, true)] // the books did not answer
    [InlineData(600, true, true, false, true)] // the read left something out
    public void Only_a_certain_and_late_answer_rules_a_purchase_out(int secondsLater, bool online, bool books, bool complete, bool stays)
    {
        OwnershipLedger ledger = Fresh();
        ledger.NoteBought(Own);
        _now = _now.AddSeconds(secondsLater);

        Assert.Empty(Read(ledger, [], books: books, online: online, complete: complete));

        Assert.Equal(stays, ledger.Finishing.Contains(Own));
        Assert.Equal(stays ? SheetStep.Finishing : SheetStep.Open, Step(ledger, Own, Pigs));
    }

    [Fact]
    public void A_read_that_began_before_the_purchase_never_rules_it_out()
    {
        OwnershipLedger ledger = Fresh();
        int before = ledger.ReadStarting();
        ledger.NoteBought(Own);
        _now = _now.AddMinutes(10);

        Read(ledger, [], started: before);

        Assert.Contains(Own, ledger.Finishing);
    }

    [Fact]
    public void A_restart_keeps_it_and_the_book_is_handed_over_then()
    {
        Fresh().NoteBought(Own);

        OwnershipLedger next = Fresh();
        Assert.Equal(SheetStep.Finishing, Step(next, Own, Pigs));
        Assert.Equal([Own], Read(next, [Own])); // no page of this run waits for it
        Assert.Empty(Fresh().Finishing);
    }

    [Theory]
    [InlineData("rubbish")]
    [InlineData("a|b;|5;;x")]
    public void A_damaged_note_is_forgotten(string text)
    {
        _saved = text;
        Assert.Empty(Fresh().Finishing);
    }

    [Fact]
    public void A_note_that_cannot_be_read_or_written_still_holds_for_this_run()
    {
        var ledger = new OwnershipLedger(() => throw new InvalidOperationException(), _ => throw new InvalidOperationException());
        ledger.NoteBought(Own);
        Assert.Contains(Own, ledger.Finishing);
    }

    [Fact]
    public void A_book_the_account_owns_never_says_finishing_and_a_locked_one_on_the_shelf_does()
    {
        Assert.Equal(BookState.Owned, BookAccess.StateOf(true, Pigs, onShelf: false, new HashSet<string> { Own }, None, finishing: true));
        Assert.Equal(BookState.KeptFromBefore, BookAccess.StateOf(true, Pigs, onShelf: true, None, None, finishing: true));
        Assert.Equal(BookState.Finishing, BookAccess.StateOf(true, Pigs, onShelf: true, None, None, lapsed: true, finishing: true));
        Assert.Equal(BookState.Free, BookAccess.StateOf(false, Pigs, onShelf: false, None, None, finishing: true));

        OwnershipLedger ledger = Fresh();
        ledger.NoteBought(Own);
        Read(ledger, []); // the store has spoken this session
        Assert.Equal(SheetStep.Owned, Step(ledger, Own, Pigs, new HashSet<string> { Own }));
    }

    [Fact]
    public void A_press_on_what_is_being_finished_ends_at_once_with_its_own_outcome()
    {
        Assert.Equal(BuyOutcome.Finishing, BuyCheck.Ended(SheetStep.Finishing, asked: true));
        Assert.Equal(BuyOutcome.Finishing, BuyCheck.Ended(SheetStep.Finishing, asked: false));
    }

    [Fact]
    public async Task The_store_is_asked_again_soon_then_every_minute_until_nothing_is_being_finished()
    {
        List<double> pauses = [];
        int reads = 0;
        var loop = new FinishingReads(() => reads < 8, () => Task.FromResult(++reads), (length, _) =>
        {
            pauses.Add(length.TotalSeconds);
            return Task.CompletedTask;
        });

        await loop.Kick();

        Assert.Equal([3, 6, 10, 15, 20, 30, 60, 60], pauses);
        Assert.Equal(8, reads);
        await loop.Kick(now: true); // nothing to finish: nothing is asked
        Assert.Equal(8, reads);
    }

    [Fact]
    public async Task Coming_back_ends_the_pause_and_a_second_start_joins_the_loop()
    {
        CancellationToken end = TestContext.Current.CancellationToken;
        int reads = 0;
        var paused = new TaskCompletionSource();
        var loop = new FinishingReads(() => reads < 1, () => Task.FromResult(++reads), async (_, cancel) =>
        {
            paused.SetResult();
            await Task.Delay(Timeout.Infinite, cancel);
        });

        Task running = loop.Kick();
        await paused.Task.WaitAsync(end);
        Assert.True(loop.Kick().IsCompleted);
        Assert.Equal(0, reads);

        await loop.Kick(now: true);
        await running.WaitAsync(TimeSpan.FromSeconds(20), end);
        Assert.Equal(1, reads);
    }

    [Fact]
    public async Task A_failed_read_ends_the_loop_and_the_next_start_asks_again()
    {
        bool fails = true;
        int reads = 0;
        var loop = new FinishingReads(() => reads < 2, () =>
        {
            reads++;
            return fails ? Task.FromException(new InvalidOperationException()) : Task.CompletedTask;
        }, (_, _) => Task.CompletedTask);

        await Assert.ThrowsAsync<InvalidOperationException>(() => loop.Kick());
        fails = false;
        await loop.Kick();

        Assert.Equal(2, reads);
    }
}
