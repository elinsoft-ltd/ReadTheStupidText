using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 754 part C: prices may show before the store has said what the account owns, and a press on Buy asks that first. A pretend shop runs the Core rules in the order BookPurchases does, against a store whose answers come, or never do.</summary>
public class PurchaseOwnershipTests
{
    private const string Own = "uk.sirous.dinoreader.book.pigs";
    private static readonly TimeSpan Long = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(40);
    private static readonly TimeSpan Guard = TimeSpan.FromSeconds(20); // a hang fails the test instead of the run
    private static readonly HashSet<string> None = [];
    private static readonly StoreItem Pigs = new("pigs", "Pigs", "en", 1, 1, 5, 3, null, "https://x/pigs", Sale: BookSale.Paid, ProductId: Own, UnlockedBy: [Own, .. SubscriptionProducts.All]);

    private static CancellationToken TestEnd => TestContext.Current.CancellationToken;

    // What the store said about ownership: null is a half that never answered.
    private sealed record Answer(string[]? Books, bool? PlanRuns, string[]? Waiting = null);

    private sealed class Shop(string[]? kept = null, bool grants = false)
    {
        private readonly StoreReadGate<string> _gate = new();
        private IReadOnlySet<string> _held = new HashSet<string>();
        private IReadOnlySet<string> _pending = new HashSet<string>();
        private string _prices = "none";

        public OwnershipLedger Ledger { get; } = new();

        public bool Grants { get; set; } = grants;

        public bool EndedPlan { get; init; }

        public IReadOnlySet<string> Shown => Ledger.Shown(SubscriptionAccess.OwnedWhile(_held, Grants), new HashSet<string>(kept ?? []), Grants);

        public SheetStep Step(string product = Own, AskStage stage = AskStage.Waiting) => Ledger.StepFor(product, Pigs, Shown, _pending, EndedPlan, stage);

        public StoreAction Card => BookAccess.Plan(true, Pigs, onShelf: false, Shown, _pending, "£1", StoreAnswer.Answered).Action;

        // One read: the prices at once, told early unless the store is quick, then what the account owns.
        public Task<string> Refresh(Task<Answer> store, bool pageWaits) => _gate.ReadAsync(() => ReadAsync(store), pageWaits, () => _prices);

        public Task<string> ReadAsync(Task<Answer> store, bool afterPurchase = false, string answer = "all") => _gate.RunAsync(async turn =>
        {
            int started = Ledger.ReadStarting();
            var ask = new PriceAsk([Pigs], _ =>
            {
                _prices = "early";
                _gate.TellPrices(turn);
            });
            await ask.TellUnlessQuickAsync(new PriceAnswer(new Dictionary<string, string> { [Own] = "£1" }), store, TimeSpan.FromMilliseconds(10));
            Answer said = await store;
            if (!_gate.TryKeep(turn))
            {
                return "ended";
            }

            Keep(said, started);
            return _prices = answer;
        }, afterPurchase, TestEnd);

        public void Keep(Answer answer, int started, bool hasInternet = true)
        {
            string[] plans = answer.PlanRuns == true ? [SubscriptionProducts.Subscription] : [];
            Grants = answer.PlanRuns ?? Grants;
            _held = BookAccess.MergeAnswered(_held, new HashSet<string>((answer.Books ?? []).Concat(plans)), answer.Books is not null, answer.PlanRuns is not null);
            _pending = BookAccess.MergeAnswered(_pending, new HashSet<string>(answer.Waiting ?? []), answer.Books is not null, answer.PlanRuns is not null);
            Ledger.Note(answer.Books is not null, answer.PlanRuns is not null, hasInternet, started);
        }

        public Task<SheetStep> Press(Func<Task> read, TimeSpan shortLimit, TimeSpan longLimit, string product = Own) => PressUntil(read, shortLimit, longLimit, TestEnd, product);

        public Task<SheetStep> PressUntil(Func<Task> read, TimeSpan shortLimit, TimeSpan longLimit, CancellationToken cancel, string product = Own) =>
            Ledger.AskAsync(stage => Step(product, stage), read, shortLimit, longLimit, cancel).WaitAsync(Guard, TestEnd);
    }

    private static Task<Answer> Never => new TaskCompletionSource<Answer>().Task;

    private static Task<Answer> Says(string[]? books, bool? planRuns, string[]? waiting = null) => Task.FromResult(new Answer(books, planRuns, waiting));

    [Fact]
    public async Task An_owned_answer_that_never_comes_opens_the_sheet_after_the_short_limit_when_nothing_was_ever_bought()
    {
        var shop = new Shop();

        Assert.Equal("early", await shop.Refresh(Never, pageWaits: true).WaitAsync(Guard, TestEnd));
        Assert.Equal(StoreAction.Buy, shop.Card);
        Assert.Equal(SheetStep.Open, await shop.Press(() => shop.ReadAsync(Never), Short, Long)); // the store decides, not our check
        Assert.Equal(SheetStep.Open, await shop.Press(() => shop.ReadAsync(Never), Short, Long, SubscriptionProducts.Yearly)); // Subscribe the same
    }

    [Fact]
    public async Task A_read_that_ends_without_an_answer_ends_the_wait_at_once()
    {
        var shop = new Shop();
        var signed = new Shop(kept: [Own]);

        Assert.Equal(SheetStep.Open, await shop.Press(() => shop.ReadAsync(Says(null, null)), Long, Long));
        Assert.Equal(SheetStep.Open, await shop.Press(() => Task.FromException(new InvalidOperationException()), Long, Long));
        Assert.Equal(SheetStep.Unreachable, await signed.Press(() => signed.ReadAsync(Says(null, null)), Long, Long));
    }

    [Fact]
    public async Task A_press_with_a_sign_waits_past_the_short_limit_for_a_slow_healthy_read()
    {
        var shop = new Shop(kept: [Own]);
        var slow = new TaskCompletionSource<Answer>();
        Task<SheetStep> press = shop.Press(() => shop.ReadAsync(slow.Task), Short, Long);
        await Task.Delay(Short * 5, TestEnd);
        Assert.False(press.IsCompleted);

        slow.SetResult(new Answer([], false));
        Assert.Equal(SheetStep.Open, await press);
    }

    [Fact]
    public async Task A_press_with_a_sign_and_a_silent_store_ends_at_the_long_limit_and_try_again_asks_again()
    {
        var shop = new Shop(grants: true);

        Assert.Equal(SheetStep.Unreachable, await shop.Press(() => shop.ReadAsync(Never), Short, Short * 3)); // "couldn't reach the store, try again"
        var again = new Shop(grants: true);
        Assert.Equal(SheetStep.Unreachable, await again.Press(() => again.ReadAsync(Says(null, null)), Short, Long));
        Assert.Equal(SheetStep.Open, await again.Press(() => again.ReadAsync(Says([], false)), Short, Long));
    }

    [Fact]
    public async Task An_ended_plan_alone_never_blocks_once_the_books_answered()
    {
        var shop = new Shop { EndedPlan = true };

        Assert.Equal(SheetStep.Unreachable, await shop.Press(() => shop.ReadAsync(Says(null, null)), Short, Long));
        Assert.Equal(SheetStep.Open, await shop.Press(() => shop.ReadAsync(Says([], null)), Short, Long));
        Assert.Equal(SheetStep.Open, shop.Step(SubscriptionProducts.Yearly, AskStage.Over));
    }

    [Fact]
    public async Task A_redeemed_code_makes_ownership_unread_until_a_read_from_after_it_answers()
    {
        var shop = new Shop();
        await shop.ReadAsync(Says([], false));
        Assert.Equal(SheetStep.Open, shop.Step());
        int before = shop.Ledger.ReadStarting(); // a read that runs while the code is redeemed

        shop.Ledger.RedeemOpening();
        Assert.True(shop.Ledger.NoteStoreUpdate()); // the store reports the redeemed code
        Assert.False(shop.Ledger.NoteStoreUpdate()); // a later update is not the code again
        Assert.Equal((SheetStep.Unknown, SheetStep.Unreachable), (shop.Step(), shop.Step(stage: AskStage.Over)));
        Assert.Equal(SheetStep.Unreachable, shop.Step(SubscriptionProducts.Yearly, AskStage.Over));

        shop.Keep(new Answer([], false), before); // its answer is from before the code
        Assert.Equal(SheetStep.Unreachable, shop.Step(stage: AskStage.Over));

        await shop.ReadAsync(Says([], null)); // half an answer: the code may have been for a plan
        Assert.Equal(SheetStep.Unreachable, shop.Step(stage: AskStage.Over));

        await shop.ReadAsync(Says([Own], false));
        Assert.Equal(SheetStep.Owned, shop.Step());
    }

    [Fact]
    public async Task An_opened_redeem_screen_alone_is_worth_the_long_wait_and_never_a_refusal()
    {
        var shop = new Shop();
        await shop.ReadAsync(Says([], false));
        shop.Ledger.RedeemOpening();
        shop.Ledger.NoteRedeemScreen(); // whether a code was entered nobody says
        Assert.Equal((SheetStep.Unknown, SheetStep.Unknown), (shop.Step(), shop.Step(stage: AskStage.ShortLimitPassed)));

        Task<SheetStep> silent = shop.Press(() => Never, Short, Short * 10);
        await Task.Delay(Short * 3, TestEnd);
        Assert.False(silent.IsCompleted); // past the short limit
        Assert.Equal(SheetStep.Open, await silent);
        Assert.Equal(SheetStep.Open, shop.Step(SubscriptionProducts.Yearly, AskStage.Over));

        await shop.ReadAsync(Says([], false));
        Assert.Equal(SheetStep.Open, shop.Step()); // answered: no wait any more
    }

    [Fact]
    public void A_store_update_with_no_redeem_screen_before_it_is_no_redeemed_code() => Assert.False(new OwnershipLedger().NoteStoreUpdate());

    [Fact]
    public async Task The_read_after_a_purchase_ends_one_the_store_never_answers_and_whoever_waited_for_it_gets_the_new_answer()
    {
        var shop = new Shop();
        var silent = new TaskCompletionSource<Answer>();
        Task<string> leftover = shop.ReadAsync(silent.Task); // the check before the sheet left it running
        Task<string> download = shop.Refresh(Says([Own], false), pageWaits: false); // queued behind it
        Task<SheetStep> press = shop.Press(() => leftover, Long, Long);
        var bought = new TaskCompletionSource<Answer>();

        Task<string> page = shop.ReadAsync(bought.Task, afterPurchase: true, answer: "after the purchase");
        await Task.Delay(Short, TestEnd);
        Assert.False(leftover.IsCompleted || page.IsCompleted); // both wait for the one read
        bought.SetResult(new Answer([Own], false));

        Assert.Equal("after the purchase", await page.WaitAsync(Guard, TestEnd));
        Assert.Equal("after the purchase", await leftover.WaitAsync(Guard, TestEnd));
        Assert.Equal(SheetStep.Owned, await press);
        Assert.Equal("all", await download.WaitAsync(Guard, TestEnd)); // the gate is free for the next one

        silent.SetResult(new Answer([], false)); // from before the purchase
        await Task.Delay(Short, TestEnd);
        Assert.Equal(StoreAction.Get, shop.Card);
    }

    [Fact]
    public async Task A_read_after_a_purchase_that_fails_ends_everybodys_wait_and_the_next_read_runs()
    {
        var shop = new Shop();
        Task<string> leftover = shop.ReadAsync(Never);

        Assert.Equal("all", await shop.ReadAsync(Says(null, null), afterPurchase: true).WaitAsync(Guard, TestEnd));
        Assert.Equal("all", await leftover.WaitAsync(Guard, TestEnd));
        await shop.ReadAsync(Says([Own], false)).WaitAsync(Guard, TestEnd); // the retry
        Assert.Equal(StoreAction.Get, shop.Card);
    }

    [Fact]
    public async Task A_read_that_has_its_answer_is_not_ended_and_the_read_after_a_purchase_is_the_next()
    {
        var gate = new StoreReadGate<string>();
        var writing = new TaskCompletionSource<string>();
        List<string> order = [];
        Task<string> Read(string name, bool afterPurchase, Task<string>? end = null, CancellationToken? cancel = null) => gate.RunAsync(async turn =>
        {
            Assert.True(gate.TryKeep(turn));
            string answer = end is null ? name : await end;
            order.Add(name);
            return answer;
        }, afterPurchase, cancel ?? TestEnd).WaitAsync(Guard, TestEnd);

        using var left = new CancellationTokenSource();
        Task<string> running = Read("running", afterPurchase: false, writing.Task);
        Task<string> gone = Read("gone", afterPurchase: false, cancel: left.Token);
        Task<string> queued = Read("queued", afterPurchase: false);
        Task<string> bought = Read("bought", afterPurchase: true);
        await left.CancelAsync();
        writing.SetResult("kept");

        Assert.Equal(["kept", "queued", "bought"], await Task.WhenAll(running, queued, bought));
        Assert.Equal(["running", "bought", "queued"], order);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => gone);
    }

    [Fact]
    public async Task An_ended_read_tells_no_prices_and_a_second_purchase_ends_the_read_of_the_first()
    {
        var gate = new StoreReadGate<string>();
        StoreReadGate<string>.Turn? first = null;
        Task<string> ended = gate.RunAsync(turn => new TaskCompletionSource<string>(first = turn).Task, endsRunning: false, TestEnd);
        Task<string> firstPurchase = gate.RunAsync(_ => new TaskCompletionSource<string>().Task, endsRunning: true, TestEnd);
        var answer = new TaskCompletionSource<string>();
        Task<string> page = gate.ReadAsync(() => ended, pageWaits: true, () => "early");
        gate.TellPrices(first!);
        await Task.Delay(Short, TestEnd);
        Assert.False(gate.IsRunning(first!) || gate.TryKeep(first!) || page.IsCompleted);

        Task<string> secondPurchase = gate.RunAsync(_ => answer.Task, endsRunning: true, TestEnd);
        answer.SetResult("second");
        Assert.Equal(["second", "second", "second", "second"], await Task.WhenAll(ended, firstPurchase, page, secondPurchase).WaitAsync(Guard, TestEnd));
    }

    [Theory]
    [InlineData(BuyOutcome.Bought, false, true)]
    [InlineData(BuyOutcome.Bought, true, true)] // "already owned"
    [InlineData(BuyOutcome.Pending, false, true)]
    [InlineData(BuyOutcome.Cancelled, false, false)]
    [InlineData(BuyOutcome.Failed, false, false)]
    [InlineData(BuyOutcome.StoreUnreachable, false, false)]
    [InlineData(BuyOutcome.NotForSale, false, false)]
    public void The_page_waits_for_the_read_after_the_sheet_unless_it_was_cancelled_or_refused(BuyOutcome outcome, bool alreadyOwned, bool waits) =>
        Assert.Equal(waits, BuyCheck.NeedsRead(outcome, alreadyOwned));

    // The slice's promise: no sign on the phone and nothing owned means the sheet always opens, whatever the store does or does not say. Every combination of sign, books answer, plans answer, network and time.
    [Fact]
    public void Every_combination_follows_the_rule_and_with_no_sign_the_sheet_always_opens()
    {
        HalfAnswer[] halves = Enum.GetValues<HalfAnswer>();
        (bool IsPlan, bool PlanMayOpen)[] presses = [(false, true), (false, false), (true, false)];
        int seen = 0;
        foreach (PurchaseSign signs in Enumerable.Range(0, 128).Select(bits => (PurchaseSign)bits))
        foreach (HalfAnswer said in halves)
        foreach (HalfAnswer plansSaid in halves)
        foreach (bool network in new[] { true, false })
        foreach (AskStage stage in Enum.GetValues<AskStage>())
        foreach ((bool isPlan, bool planMayOpen) in presses)
        {
            HalfAnswer books = network ? said : HalfAnswer.None; // without internet nothing was answered (the ledger's Note)
            HalfAnswer plans = network ? plansSaid : HalfAnswer.None;
            SheetStep step = SheetRule.Decide(signs, books, plans, isPlan, planMayOpen, stage);
            string at = $"signs={signs} books={books} plans={plans} plan={isPlan} included={planMayOpen} stage={stage}";

            bool booksCount = !isPlan;
            bool plansCount = isPlan || planMayOpen;
            bool owned = (booksCount && books == HalfAnswer.Owned) || (plansCount && plans == HalfAnswer.Owned);
            bool answered = (!booksCount || books != HalfAnswer.None) && (!plansCount || plans != HalfAnswer.None);
            Assert.True(owned == (step == SheetStep.Owned), at);
            Assert.False(stage == AskStage.Over && step == SheetStep.Unknown, at); // a press always ends
            Assert.False(answered && (step is SheetStep.Unknown or SheetStep.Unreachable), at); // a full answer is never waited for, nor blamed on the store
            if (signs == PurchaseSign.None && !owned)
            {
                Assert.True(step == (answered || stage != AskStage.Waiting ? SheetStep.Open : SheetStep.Unknown), at);
            }

            if (signs == PurchaseSign.RedeemScreen && !owned)
            {
                Assert.True(step == (answered || stage == AskStage.Over ? SheetStep.Open : SheetStep.Unknown), at); // the longer wait, never a refusal
            }

            seen++;
        }

        Assert.Equal(128 * 3 * 3 * 2 * 3 * 3, seen);
    }

    [Theory]
    [InlineData(PurchaseSign.OwnedBook, HalfAnswer.None, HalfAnswer.NotOwned, false, SheetStep.Unreachable)]
    [InlineData(PurchaseSign.OwnedBook, HalfAnswer.NotOwned, HalfAnswer.None, false, SheetStep.Open)] // refunded, says the store
    [InlineData(PurchaseSign.PendingBook, HalfAnswer.None, HalfAnswer.None, false, SheetStep.Unreachable)]
    [InlineData(PurchaseSign.PendingBook, HalfAnswer.NotOwned, HalfAnswer.NotOwned, false, SheetStep.Waiting)]
    [InlineData(PurchaseSign.RunningPlan, HalfAnswer.NotOwned, HalfAnswer.None, false, SheetStep.Unreachable)]
    [InlineData(PurchaseSign.RunningPlan, HalfAnswer.None, HalfAnswer.NotOwned, false, SheetStep.Open)] // the plan is over and the book has no sign
    [InlineData(PurchaseSign.EndedPlan, HalfAnswer.NotOwned, HalfAnswer.None, false, SheetStep.Open)]
    [InlineData(PurchaseSign.EndedPlan, HalfAnswer.None, HalfAnswer.None, false, SheetStep.Unreachable)]
    [InlineData(PurchaseSign.EndedPlan | PurchaseSign.RedeemedCode, HalfAnswer.NotOwned, HalfAnswer.None, false, SheetStep.Unreachable)]
    [InlineData(PurchaseSign.EndedPlan, HalfAnswer.NotOwned, HalfAnswer.None, true, SheetStep.Open)]
    [InlineData(PurchaseSign.PendingPlan, HalfAnswer.NotOwned, HalfAnswer.None, true, SheetStep.Unreachable)]
    [InlineData(PurchaseSign.PendingPlan, HalfAnswer.None, HalfAnswer.NotOwned, true, SheetStep.Waiting)]
    [InlineData(PurchaseSign.OwnedBook | PurchaseSign.PendingBook, HalfAnswer.None, HalfAnswer.None, true, SheetStep.Open)] // a book's signs say nothing about a plan
    [InlineData(PurchaseSign.RedeemedCode, HalfAnswer.None, HalfAnswer.None, true, SheetStep.Unreachable)]
    [InlineData(PurchaseSign.RedeemScreen, HalfAnswer.None, HalfAnswer.None, false, SheetStep.Open)]
    [InlineData(PurchaseSign.RedeemScreen | PurchaseSign.OwnedBook, HalfAnswer.None, HalfAnswer.None, false, SheetStep.Unreachable)]
    [InlineData(PurchaseSign.RedeemScreen | PurchaseSign.EndedPlan, HalfAnswer.NotOwned, HalfAnswer.None, true, SheetStep.Open)]
    public void Each_sign_counts_only_for_its_own_unanswered_half(PurchaseSign signs, HalfAnswer books, HalfAnswer plans, bool isPlan, SheetStep expected) =>
        Assert.Equal(expected, SheetRule.Decide(signs, books, plans, isPlan, planMayOpen: true, AskStage.Over));

    [Fact]
    public void Only_a_record_of_a_real_plan_counts_as_an_ended_one()
    {
        DateTimeOffset day = new(2026, 12, 26, 0, 0, 0, TimeSpan.Zero);

        Assert.False(SheetRule.IsEndedPlan(null, grants: false));
        Assert.False(SheetRule.IsEndedPlan(new SubscriptionRecord(SubscriptionState.Expired, null, day, null), grants: false)); // what a store that knows no plan leaves
        Assert.True(SheetRule.IsEndedPlan(new SubscriptionRecord(SubscriptionState.Expired, day, day, null), grants: false));
        Assert.True(SheetRule.IsEndedPlan(new SubscriptionRecord(SubscriptionState.Expired, null, day, SubscriptionProducts.Yearly), grants: false));
        Assert.True(SheetRule.IsEndedPlan(new SubscriptionRecord(SubscriptionState.Active, null, day, null), grants: false));
        Assert.False(SheetRule.IsEndedPlan(new SubscriptionRecord(SubscriptionState.Active, null, day, SubscriptionProducts.Yearly), grants: true)); // that is a running one
    }

    [Fact]
    public void A_press_whose_sheet_may_open_is_not_ended_by_the_check()
    {
        Assert.Null(BuyCheck.Ended(SheetStep.Open, asked: true));
        Assert.Null(BuyCheck.Ended(SheetStep.Waiting, asked: false)); // known to be waiting already: the store's to answer, as before
    }

    [Theory]
    [InlineData(SheetStep.Owned, BuyOutcome.Bought)]
    [InlineData(SheetStep.Waiting, BuyOutcome.Pending)]
    [InlineData(SheetStep.Open, BuyOutcome.Failed)] // not in the account after all: "didn't go through, please try again", never silence
    [InlineData(SheetStep.Unreachable, BuyOutcome.Failed)]
    [InlineData(SheetStep.Unknown, BuyOutcome.Failed)]
    public void Already_owned_opens_the_item_only_when_the_read_after_it_lists_it(SheetStep read, BuyOutcome page) =>
        Assert.Equal(page, BuyCheck.AfterAlreadyOwned(read));

    [Fact]
    public async Task Not_owned_opens_the_sheet_by_itself_and_owned_or_included_or_waiting_never_does()
    {
        async Task<SheetStep> PressWhen(Task<Answer> store)
        {
            var newDevice = new Shop(); // nothing kept on it
            Assert.Equal(SheetStep.Unknown, newDevice.Step());
            return await newDevice.Press(() => newDevice.ReadAsync(store), Long, Long);
        }

        Assert.Equal(SheetStep.Open, await PressWhen(Says([], false)));
        Assert.Equal(SheetStep.Owned, await PressWhen(Says([Own], false)));
        Assert.Equal(SheetStep.Owned, await PressWhen(Says([], true)));
        Assert.Equal(SheetStep.Owned, await PressWhen(Says(null, true))); // an Active plan counts though the bought books did not answer
        Assert.Equal(SheetStep.Owned, await PressWhen(Says([Own], null))); // and the reverse
        Assert.Equal(SheetStep.Waiting, await PressWhen(Says([], false, waiting: [Own])));
    }

    [Fact]
    public async Task The_prices_of_the_read_that_holds_the_gate_let_every_waiting_page_go_on()
    {
        var shop = new Shop();
        var silent = new TaskCompletionSource<Answer>();
        Task<string> background = shop.Refresh(silent.Task, pageWaits: false); // the app-start read, whose owned query never comes
        Task<string> page = shop.Refresh(Says([], false), pageWaits: true); // queued behind it

        Assert.Equal("early", await page.WaitAsync(Guard, TestEnd));
        Assert.Equal("early", await shop.Refresh(Says([], false), pageWaits: true).WaitAsync(Guard, TestEnd)); // one that comes later goes on at once
        Assert.False(background.IsCompleted); // a download still waits for its proof

        silent.SetResult(new Answer([], false));
        Assert.Equal("all", await background.WaitAsync(Guard, TestEnd));
    }

    [Fact]
    public async Task After_a_read_ended_the_next_page_waits_for_prices_of_its_own()
    {
        var gate = new StoreReadGate<string>();
        await gate.RunAsync(turn =>
        {
            gate.TellPrices(turn);
            return Task.FromResult("all");
        }, endsRunning: false, TestEnd);
        var next = new TaskCompletionSource<string>();

        Task<string> page = gate.ReadAsync(() => next.Task, pageWaits: true, () => "early");
        await Task.Delay(Short, TestEnd);
        Assert.False(page.IsCompleted);
        next.SetResult("all");
        Assert.Equal("all", await page.WaitAsync(Guard, TestEnd));
    }

    [Fact]
    public async Task The_read_after_a_redeem_waits_for_what_was_redeemed_not_for_the_prices()
    {
        var shop = new Shop();
        var slow = new TaskCompletionSource<Answer>();
        Task<string> redeem = shop.Refresh(slow.Task, pageWaits: false);
        Assert.Equal("early", await shop.Refresh(Never, pageWaits: true).WaitAsync(Guard, TestEnd)); // the prices are out

        Assert.False(redeem.IsCompleted);
        Assert.Equal(StoreAction.Buy, shop.Card);
        slow.SetResult(new Answer([], true));
        Assert.Equal("all", await redeem.WaitAsync(Guard, TestEnd));
        Assert.Equal(StoreAction.Get, shop.Card);
    }

    [Fact]
    public async Task A_press_goes_on_with_the_answer_of_the_read_it_is_queued_behind()
    {
        var shop = new Shop();
        var running = new TaskCompletionSource<Answer>();
        _ = shop.ReadAsync(running.Task);
        Task<SheetStep> press = shop.Press(() => shop.ReadAsync(Never), Long, Long);
        await Task.Delay(Short, TestEnd);
        Assert.False(press.IsCompleted);

        running.SetResult(new Answer([Own], false));
        Assert.Equal(SheetStep.Owned, await press);
    }

    [Fact]
    public async Task A_plans_only_timeout_is_a_failed_read_and_a_book_a_plan_may_include_asks_again_first()
    {
        var shop = new Shop();
        await shop.ReadAsync(Says([], null));

        Assert.True(BookAccess.OwnershipFailed(reachable: true, plansAnswered: false, pricesAnswered: true));
        Assert.False(BookAccess.IsCompleteRead(reachable: true, incomplete: false, hasInternet: true, plansAnswered: false)); // so no book locks as unbought
        Assert.Equal(SheetStep.Unknown, shop.Step());
        Assert.Equal(SheetStep.Unknown, shop.Step(SubscriptionProducts.Yearly));
        Assert.Equal(SheetStep.Open, shop.Ledger.StepFor(Own, Pigs with { UnlockedBy = [Own] }, shop.Shown, None, endedPlan: false, AskStage.Waiting)); // no plan opens this one: the books' answer is enough
        Assert.Equal(SheetStep.Unknown, shop.Ledger.StepFor(Own, null, shop.Shown, None, endedPlan: false, AskStage.Waiting)); // not in the listing: a plan might

        await shop.ReadAsync(Says(null, true)); // the retry hears the plans
        Assert.Equal(SheetStep.Owned, shop.Step());
    }

    [Fact]
    public async Task A_subscribers_cold_start_shows_included_until_the_store_says_otherwise()
    {
        var shop = new Shop(grants: true);
        Assert.Equal(StoreAction.Get, shop.Card);
        Assert.Equal((SheetStep.Unknown, SheetStep.Unreachable), (shop.Step(), shop.Step(stage: AskStage.Over))); // a kept record is a sign, not the store's word: asked first, and no sheet without an answer
        Assert.Equal(SheetStep.Unreachable, shop.Step(SubscriptionProducts.Monthly, AskStage.Over)); // no second plan either

        await shop.ReadAsync(Says([], null)); // the plans stay silent: still included
        Assert.Equal(StoreAction.Get, shop.Card);

        await shop.ReadAsync(Says([], false));
        Assert.Equal(StoreAction.Buy, shop.Card);
        Assert.Equal(SheetStep.Open, shop.Step());
    }

    [Fact]
    public async Task A_book_the_phone_knows_as_bought_counts_until_the_store_says_otherwise()
    {
        var shop = new Shop(kept: [Own]);
        Assert.Equal((StoreAction.Get, SheetStep.Unreachable), (shop.Card, shop.Step(stage: AskStage.Over)));

        await shop.ReadAsync(Says(null, false)); // only the plans answered
        Assert.Equal(StoreAction.Get, shop.Card);

        await shop.ReadAsync(Says([], false)); // refunded, or another account
        Assert.Equal((StoreAction.Buy, SheetStep.Open), (shop.Card, shop.Step()));
    }

    [Fact]
    public void An_answer_without_internet_is_the_phones_cache_and_counts_as_none()
    {
        var shop = new Shop(kept: [Own]);
        shop.Keep(new Answer([], false), started: 0, hasInternet: false);

        Assert.Equal(SheetStep.Unreachable, shop.Step(stage: AskStage.Over));
        Assert.Equal(SheetStep.Unknown, shop.Step(SubscriptionProducts.Yearly));
        Assert.Equal(SheetStep.Open, shop.Step(SubscriptionProducts.Yearly, AskStage.Over)); // no sign of a plan: the store says it has no network
    }

    [Fact]
    public async Task A_press_that_was_cancelled_never_opens_a_sheet_even_when_the_answer_comes()
    {
        var shop = new Shop();
        using var cancel = new CancellationTokenSource();
        var slow = new TaskCompletionSource<Answer>();
        Task<SheetStep> press = shop.PressUntil(() => shop.ReadAsync(slow.Task), Long, Long, cancel.Token);

        cancel.Cancel();
        slow.SetResult(new Answer([], false));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => press);
    }

    [Fact]
    public void Each_half_that_answered_replaces_its_own_part_and_a_silent_one_keeps_it()
    {
        IReadOnlySet<string> before = new HashSet<string> { SubscriptionProducts.Subscription, "old" };
        IReadOnlySet<string> read = new HashSet<string> { "new" };
        IReadOnlyDictionary<string, int> proofs = new Dictionary<string, int> { [SubscriptionProducts.Subscription] = 1, ["old"] = 1 };
        IReadOnlyDictionary<string, int> readProofs = new Dictionary<string, int> { ["old"] = 2 };

        Assert.True(BookAccess.MergeAnswered(before, read, booksAnswered: true, plansAnswered: true).SetEquals(["new"]));
        Assert.True(BookAccess.MergeAnswered(before, read, booksAnswered: true, plansAnswered: false).SetEquals([SubscriptionProducts.Subscription, "new"]));
        Assert.True(BookAccess.MergeAnswered(before, None, booksAnswered: false, plansAnswered: true).SetEquals(["old"]));
        Assert.True(BookAccess.MergeAnswered(before, None, booksAnswered: false, plansAnswered: false).SetEquals(before));
        Assert.Equal([1, 2], BookAccess.MergeAnswered(proofs, readProofs, booksAnswered: true, plansAnswered: false).Values.Order());
        Assert.Equal(1, Assert.Single(BookAccess.MergeAnswered(proofs, new Dictionary<string, int>(), booksAnswered: false, plansAnswered: true)).Value);
    }

    [Theory]
    [InlineData(true, true, false, true)] // both answered, nothing there: nothing to restore
    [InlineData(true, false, false, false)] // half an answer that found nothing is a failure
    [InlineData(false, true, true, true)] // half an answer that found the plan restored it
    [InlineData(false, false, false, false)]
    public void A_restore_is_answered_by_both_halves_or_by_what_it_found(bool books, bool plans, bool foundAny, bool expected) =>
        Assert.Equal(expected, BookAccess.RestoreAnswered(books, plans, foundAny));

    [Theory]
    [InlineData(true, true, true, false)]
    [InlineData(true, false, false, true)]
    [InlineData(false, false, true, true)]
    [InlineData(false, false, false, false)] // the store was not reached at all: its own report
    public void Ownership_failed_when_any_half_is_missing_beside_an_answer(bool reachable, bool plans, bool prices, bool expected) =>
        Assert.Equal(expected, BookAccess.OwnershipFailed(reachable, plans, prices));
}
