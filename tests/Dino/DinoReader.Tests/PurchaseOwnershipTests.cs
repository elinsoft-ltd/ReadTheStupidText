using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 754 part C: prices may show before the store has said what the account owns, and no purchase sheet opens until it has. A pretend shop runs the Core rules in the order BookPurchases does, against a store whose answers come, or never do.</summary>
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
        private readonly StoreReadGate _gate = new();
        private IReadOnlySet<string> _held = new HashSet<string>();
        private IReadOnlySet<string> _pending = new HashSet<string>();
        private string _prices = "none";

        public OwnershipLedger Ledger { get; } = new();

        public bool Grants { get; set; } = grants;

        public IReadOnlySet<string> Shown => Ledger.Shown(SubscriptionAccess.OwnedWhile(_held, Grants), new HashSet<string>(kept ?? []), Grants);

        public SheetStep Step(string product = Own) => Ledger.StepFor(product, Pigs, Shown, _pending);

        public StoreAction Card => BookAccess.Plan(true, Pigs, onShelf: false, Shown, _pending, "£1", StoreAnswer.Answered).Action;

        // One read: the prices at once, told early unless the store is quick, then what the account owns.
        public Task<string> Refresh(Task<Answer> store, bool pageWaits) => _gate.ReadAsync(() => ReadAsync(store), pageWaits, () => _prices);

        public async Task<string> ReadAsync(Task<Answer> store)
        {
            await _gate.EnterAsync(TestEnd);
            try
            {
                var ask = new PriceAsk([Pigs], _ =>
                {
                    _prices = "early";
                    _gate.TellPrices();
                });
                await ask.TellUnlessQuickAsync(new PriceAnswer(new Dictionary<string, string> { [Own] = "£1" }), store, TimeSpan.FromMilliseconds(10));
                Keep(await store);
                return _prices = "all";
            }
            finally
            {
                _gate.Leave();
            }
        }

        public void Keep(Answer answer, bool hasInternet = true)
        {
            string[] plans = answer.PlanRuns == true ? [SubscriptionProducts.Subscription] : [];
            Grants = answer.PlanRuns ?? Grants;
            _held = BookAccess.MergeAnswered(_held, new HashSet<string>((answer.Books ?? []).Concat(plans)), answer.Books is not null, answer.PlanRuns is not null);
            _pending = BookAccess.MergeAnswered(_pending, new HashSet<string>(answer.Waiting ?? []), answer.Books is not null, answer.PlanRuns is not null);
            Ledger.Note(answer.Books is not null, answer.PlanRuns is not null, hasInternet);
        }

        public Task<SheetStep> Press(Func<Task> read, TimeSpan limit) => PressUntil(read, limit, TestEnd);

        public Task<SheetStep> PressUntil(Func<Task> read, TimeSpan limit, CancellationToken cancel) => Ledger.AskAsync(() => Step(), read, limit, cancel).WaitAsync(Guard, TestEnd);
    }

    private static Task<Answer> Never => new TaskCompletionSource<Answer>().Task;

    private static Task<Answer> Says(string[]? books, bool? planRuns, string[]? waiting = null) => Task.FromResult(new Answer(books, planRuns, waiting));

    [Fact]
    public async Task An_owned_answer_that_never_comes_opens_no_sheet_and_the_price_still_shows()
    {
        var shop = new Shop();

        Assert.Equal("early", await shop.Refresh(Never, pageWaits: true).WaitAsync(Guard, TestEnd));
        Assert.Equal(StoreAction.Buy, shop.Card);
        Assert.Equal(SheetStep.Unknown, await shop.Press(() => shop.ReadAsync(Never), Short)); // "couldn't reach the store, try again"
    }

    [Fact]
    public async Task A_read_that_ends_without_an_answer_ends_the_press_at_once()
    {
        var shop = new Shop();

        Assert.Equal(SheetStep.Unknown, await shop.Press(() => shop.ReadAsync(Says(null, null)), Long));
        Assert.Equal(SheetStep.Unknown, await shop.Press(() => Task.FromException(new InvalidOperationException()), Long));
    }

    [Fact]
    public async Task Not_owned_opens_the_sheet_by_itself_and_owned_or_included_or_waiting_never_does()
    {
        async Task<SheetStep> PressWhen(Task<Answer> store)
        {
            var newDevice = new Shop(); // nothing kept on it
            Assert.Equal(SheetStep.Unknown, newDevice.Step());
            return await newDevice.Press(() => newDevice.ReadAsync(store), Long);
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
        var gate = new StoreReadGate();
        await gate.EnterAsync(TestEnd);
        gate.TellPrices();
        gate.Leave();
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
        Task<SheetStep> press = shop.Press(() => shop.ReadAsync(Never), Long);
        await Task.Delay(Short, TestEnd);
        Assert.False(press.IsCompleted);

        running.SetResult(new Answer([Own], false));
        Assert.Equal(SheetStep.Owned, await press);
    }

    [Fact]
    public async Task A_plans_only_timeout_is_a_failed_read_and_opens_no_sheet_for_a_book_a_plan_may_include()
    {
        var shop = new Shop();
        await shop.ReadAsync(Says([], null));

        Assert.True(BookAccess.OwnershipFailed(reachable: true, plansAnswered: false, pricesAnswered: true));
        Assert.False(BookAccess.IsCompleteRead(reachable: true, incomplete: false, hasInternet: true, plansAnswered: false)); // so no book locks as unbought
        Assert.Equal(SheetStep.Unknown, shop.Step());
        Assert.Equal(SheetStep.Unknown, shop.Step(SubscriptionProducts.Yearly));
        Assert.Equal(SheetStep.Open, shop.Ledger.StepFor(Own, Pigs with { UnlockedBy = [Own] }, shop.Shown, None)); // no plan opens this one: the books' answer is enough
        Assert.Equal(SheetStep.Unknown, shop.Ledger.StepFor(Own, null, shop.Shown, None)); // not in the listing: a plan might

        await shop.ReadAsync(Says(null, true)); // the retry hears the plans
        Assert.Equal(SheetStep.Owned, shop.Step());
    }

    [Fact]
    public async Task A_subscribers_cold_start_shows_included_until_the_store_says_otherwise()
    {
        var shop = new Shop(grants: true);
        Assert.Equal(StoreAction.Get, shop.Card);
        Assert.Equal(SheetStep.Owned, shop.Step());
        Assert.Equal(SheetStep.Owned, shop.Step(SubscriptionProducts.Monthly)); // no second plan either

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
        Assert.Equal((StoreAction.Get, SheetStep.Owned), (shop.Card, shop.Step()));

        await shop.ReadAsync(Says(null, false)); // only the plans answered
        Assert.Equal(StoreAction.Get, shop.Card);

        await shop.ReadAsync(Says([], false)); // refunded, or another account
        Assert.Equal((StoreAction.Buy, SheetStep.Open), (shop.Card, shop.Step()));
    }

    [Fact]
    public void An_answer_without_internet_is_the_phones_cache_and_opens_no_sheet()
    {
        var shop = new Shop(kept: [Own]);
        shop.Keep(new Answer([], false), hasInternet: false);

        Assert.Equal(SheetStep.Owned, shop.Step());
        Assert.Equal(SheetStep.Unknown, shop.Step(SubscriptionProducts.Yearly));
    }

    [Fact]
    public async Task A_press_that_was_cancelled_never_opens_a_sheet_even_when_the_answer_comes()
    {
        var shop = new Shop();
        using var cancel = new CancellationTokenSource();
        var slow = new TaskCompletionSource<Answer>();
        Task<SheetStep> press = shop.PressUntil(() => shop.ReadAsync(slow.Task), Long, cancel.Token);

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
