using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 754 part C: a price hangs neither on one book (the price group's product) nor on one slow answer (what the account owns).</summary>
public class PriceWithoutGroupProductTests
{
    private const string Prefix = "uk.sirous.dinoreader.book.";
    private const string Group = Prefix + "goldilocks";
    private static readonly TimeSpan Limit = TimeSpan.FromMilliseconds(30);
    private static readonly Dictionary<string, string> NoPrices = [];
    private static readonly StoreItem[] Books = [Book("goldilocks"), Book("a"), Book("b"), Book("free", BookSale.Free)];

    private static StoreItem Book(string id, BookSale sale = BookSale.Paid, string? group = Group) =>
        new(id, id, "en", 1, 1, 5, 3, null, "https://x/" + id, Sale: sale, ProductId: Prefix + id,
            UnlockedBy: [Prefix + id, SubscriptionProducts.Yearly], PriceGroup: group is null ? null : "standard", PriceProductId: group);

    // The store sells every book but the group's product.
    private static Task<PriceAnswer> StoreWithoutGroup(IReadOnlyCollection<string> ids) =>
        Task.FromResult(new PriceAnswer(ids.Where(id => id != Group).ToDictionary(id => id, id => "£" + id[Prefix.Length..]), Currency: "GBP"));

    [Fact]
    public async Task With_no_price_for_the_groups_product_the_same_read_asks_the_books_own_and_each_card_shows_its_own()
    {
        var ask = new PriceAsk(Books, NoPrices);
        List<string> asked = [];

        PriceAnswer answer = await ask.CompleteAsync(new PriceAnswer(NoPrices), own => { asked.AddRange(own); return StoreWithoutGroup(own); });

        Assert.Equal([Group, SubscriptionProducts.Yearly], ask); // the first ask stays one product and the plans
        Assert.Equal([Prefix + "a", Prefix + "b"], asked);
        Assert.Equal("£a", BookAccess.PriceOf(Books[1], answer.Prices));
        Assert.Equal("£b", BookAccess.PriceOf(Books[2], answer.Prices));
        Assert.Null(BookAccess.PriceOf(Books[0], answer.Prices)); // only the missing one has none
        Assert.Equal("GBP", answer.Currency);
        Assert.False(answer.Failed);
    }

    [Fact]
    public async Task The_own_products_are_asked_once_in_a_read_and_never_when_the_group_has_its_price()
    {
        int asks = 0;
        Task<PriceAnswer> Query(IReadOnlyCollection<string> own)
        {
            asks++;
            return Task.FromResult(new PriceAnswer(NoPrices));
        }

        await new PriceAsk(Books, NoPrices).CompleteAsync(new PriceAnswer(new Dictionary<string, string> { [Group] = "£1" }), Query);
        await new PriceAsk(Books, new Dictionary<string, string> { [Group] = "£1" }).CompleteAsync(new PriceAnswer(NoPrices), Query); // priced earlier this session
        await new PriceAsk([Book("a", group: null)], NoPrices).CompleteAsync(new PriceAnswer(NoPrices), Query); // an older listing asked them already
        Assert.Equal(0, asks);

        var ask = new PriceAsk(Books, NoPrices);
        await ask.CompleteAsync(new PriceAnswer(NoPrices), Query);
        await ask.CompleteAsync(new PriceAnswer(NoPrices), Query);
        Assert.Equal(1, asks);
        Assert.True(ask.OwnAsked);
    }

    [Fact]
    public async Task A_refusal_keeps_its_code_and_is_never_asked_as_a_missing_price()
    {
        var refused = new PriceAnswer(NoPrices, Failed: true, Code: 3);

        PriceAnswer answer = await new PriceAsk(Books, NoPrices).CompleteAsync(refused, _ => throw new InvalidOperationException("asked"));

        Assert.Same(refused, answer);
    }

    [Fact]
    public async Task A_failed_second_ask_keeps_the_first_prices_and_carries_its_own_code()
    {
        var plans = new Dictionary<string, string> { [SubscriptionProducts.Yearly] = "£9" };

        PriceAnswer answer = await new PriceAsk(Books, NoPrices).CompleteAsync(new PriceAnswer(plans), _ => Task.FromResult(new PriceAnswer(NoPrices, Failed: true, Code: 6)));

        Assert.Equal((true, 6, "£9"), (answer.Failed, answer.Code, answer.Prices[SubscriptionProducts.Yearly]));
    }

    [Fact]
    public void Yesterdays_price_of_the_groups_product_gives_way_to_a_books_own_live_price()
    {
        var live = new Dictionary<string, string> { [Prefix + "a"] = "£a" };
        var shown = new Dictionary<string, string>(live) { [Group] = "£saved" };

        Assert.Equal("£a", BookAccess.PriceOf(Books[1], BookAccess.PreferOwnPrices(shown, live, Books)));
        Assert.Equal("£saved", BookAccess.PriceOf(Books[1], BookAccess.PreferOwnPrices(shown, NoPrices, Books))); // nothing live: the saved one still shows
    }

    [Fact]
    public async Task An_owned_query_that_never_answers_ends_at_its_limit_and_a_quick_one_is_returned()
    {
        Assert.Null(await StoreTimeLimit.AnswerAsync(new TaskCompletionSource<string>().Task, Limit).WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken));
        Assert.Equal("owned", await StoreTimeLimit.AnswerAsync(Task.FromResult("owned"), TimeSpan.FromMinutes(1)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => StoreTimeLimit.AnswerAsync(Task.FromException<string>(new InvalidOperationException()), TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public async Task Prices_are_told_early_only_when_the_owned_query_is_slow_and_there_are_prices()
    {
        List<PriceAnswer> told = [];
        var ask = new PriceAsk(Books, NoPrices, told.Add);
        var prices = new PriceAnswer(new Dictionary<string, string> { [Group] = "£1" });
        Task never = new TaskCompletionSource().Task;

        await ask.TellUnlessQuickAsync(prices, Task.CompletedTask, TimeSpan.FromMinutes(1)); // the normal case: no early Buy on a book that is owned
        await ask.TellUnlessQuickAsync(new PriceAnswer(NoPrices), never, Limit);
        await ask.TellUnlessQuickAsync(prices with { Failed = true, Code = 3 }, never, Limit);
        Assert.Empty(told);

        await ask.TellUnlessQuickAsync(prices, never, Limit);
        Assert.Same(prices, Assert.Single(told));
    }

    [Fact]
    public async Task With_the_groups_product_missing_and_the_owned_query_silent_the_own_prices_still_show()
    {
        PriceAnswer? told = null;
        var ask = new PriceAsk(Books, NoPrices, answer => told = answer);
        Task never = new TaskCompletionSource().Task;

        PriceAnswer answer = await ask.CompleteAsync(new PriceAnswer(NoPrices), StoreWithoutGroup);
        await ask.TellUnlessQuickAsync(answer, never, Limit);

        Assert.NotNull(told);
        StoreCardPlan card = BookAccess.Plan(true, Books[1], onShelf: false, new HashSet<string>(), new HashSet<string>(), BookAccess.PriceOf(Books[1], told.Prices), StoreAnswer.Answered);
        Assert.Equal((StoreAction.Buy, "£a"), (card.Action, card.Price));
    }

    [Fact]
    public void Prices_count_though_ownership_was_not_read_but_an_empty_or_failed_answer_does_not()
    {
        var priced = new Dictionary<string, string> { [Group] = "£1" };

        Assert.True(BookAccess.PricesAnswered(reachable: false, pricesFailed: false, priced));
        Assert.True(BookAccess.PricesAnswered(reachable: true, pricesFailed: false, NoPrices)); // answered, and has no price: a missing price
        Assert.False(BookAccess.PricesAnswered(reachable: false, pricesFailed: false, NoPrices)); // nobody answered
        Assert.False(BookAccess.PricesAnswered(reachable: true, pricesFailed: true, priced)); // a refusal
    }

    [Fact]
    public void A_plan_query_that_did_not_answer_keeps_the_running_plan_and_an_answer_replaces_it()
    {
        IReadOnlySet<string> before = new HashSet<string> { SubscriptionProducts.Subscription, Prefix + "refunded" };
        IReadOnlySet<string> read = new HashSet<string> { Prefix + "a" };
        IReadOnlyDictionary<string, string> proofs = new Dictionary<string, string> { [SubscriptionProducts.Subscription] = "token" };

        Assert.Equal([SubscriptionProducts.Subscription, Prefix + "a"], BookAccess.KeepPlans(before, read, plansAnswered: false).Order().OrderByDescending(p => p == SubscriptionProducts.Subscription));
        Assert.Equal(read, BookAccess.KeepPlans(before, read, plansAnswered: true));
        Assert.Equal("token", BookAccess.KeepPlans(proofs, NoPrices, plansAnswered: false)[SubscriptionProducts.Subscription]);
        Assert.Empty(BookAccess.KeepPlans(proofs, NoPrices, plansAnswered: true));
    }
}
