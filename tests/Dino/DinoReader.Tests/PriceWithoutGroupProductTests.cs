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

    [Fact]
    public async Task A_refusal_keeps_its_code_and_is_never_asked_as_a_missing_price()
    {
        var refused = new PriceAnswer(NoPrices, Failed: true, Code: 3);

        PriceAnswer answer = await new PriceAsk(Books).CompleteAsync(refused, _ => throw new InvalidOperationException("asked"));

        Assert.Same(refused, answer);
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
        var ask = new PriceAsk(Books, told.Add);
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
    public void Prices_count_though_ownership_was_not_read_but_an_empty_or_failed_answer_does_not()
    {
        var priced = new Dictionary<string, string> { [Group] = "£1" };

        Assert.True(BookAccess.PricesAnswered(reachable: false, pricesFailed: false, priced));
        Assert.True(BookAccess.PricesAnswered(reachable: true, pricesFailed: false, NoPrices)); // answered, and has no price: a missing price
        Assert.False(BookAccess.PricesAnswered(reachable: false, pricesFailed: false, NoPrices)); // nobody answered
        Assert.False(BookAccess.PricesAnswered(reachable: true, pricesFailed: true, priced)); // a refusal
    }

    [Fact]
    public void An_earlier_live_price_of_the_groups_product_gives_way_too()
    {
        var earlier = new Dictionary<string, string> { [Group] = "£1" };
        var read = new Dictionary<string, string> { [Prefix + "a"] = "£a" };

        Assert.Equal("£a", BookAccess.PriceOf(Books[1], BookAccess.KeepPrices(BookAccess.PreferOwnPrices(earlier, read, Books), read)));
    }
}
