using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 775 part A (A2 to A4): each book's own price with its offer, the state Plus only, and one batched ask.</summary>
public class BookPriceTests
{
    private const string Prefix = "uk.sirous.dinoreader.book.";
    private static readonly IReadOnlySet<string> None = new HashSet<string>();

    private static StoreItem Book(string id, BookSale sale = BookSale.Paid) =>
        new(id, id, "en", 1, 1, 5, 3, null, "https://x/" + id, Sale: sale, ProductId: Prefix + id, UnlockedBy: [Prefix + id, SubscriptionProducts.Yearly]);

    private static StoreCardPlan PlanFor(StoreItem item, StoreAnswer answer, IReadOnlyDictionary<string, string> prices, BookPrice? detail = null) =>
        BookAccess.Plan(true, item, onShelf: false, None, None, BookAccess.PriceOf(item, prices), answer, detail: detail);

    // ---- A4: an offer needs a real higher normal price in the same currency ----

    [Fact]
    public void An_offer_needs_a_normal_price_that_is_higher_than_the_current_one()
    {
        Assert.True(BookPrice.From("£0.99", 0.99m, "GBP", normalAmount: 1.99m)!.IsOffer);
        Assert.False(BookPrice.From("£0.99", 0.99m, "GBP", normalAmount: 0.99m)!.IsOffer); // the same
        Assert.False(BookPrice.From("£0.99", 0.99m, "GBP", normalAmount: 0.49m)!.IsOffer); // lower
        Assert.False(BookPrice.From("£0.99", 0.99m, "GBP")!.IsOffer); // none
    }

    [Fact]
    public void A_normal_price_with_no_currency_is_never_an_offer_and_is_dropped()
    {
        BookPrice price = BookPrice.From("0.99", 0.99m, " ", normalAmount: 1.99m)!;

        Assert.False(price.IsOffer);
        Assert.Null(price.NormalAmount);
        Assert.Null(price.CrossedOut);
    }

    [Fact]
    public void A_text_only_normal_price_is_an_offer_only_when_the_store_says_on_sale_and_the_texts_differ()
    {
        Assert.True(BookPrice.From("£0.99", null, "GBP", "£1.99", null, onSale: true)!.IsOffer);
        Assert.Equal("£1.99", BookPrice.From("£0.99", null, "GBP", "£1.99", null, onSale: true)!.CrossedOut);
        Assert.False(BookPrice.From("£0.99", null, "GBP", "£1.99", null, onSale: false)!.IsOffer);
        Assert.False(BookPrice.From("£0.99", null, "GBP", "£0.99", null, onSale: true)!.IsOffer);
        Assert.False(BookPrice.From("£0.99", null, "GBP", " ", null, onSale: true)!.IsOffer);
    }

    [Fact]
    public void A_blank_shown_price_is_no_price()
    {
        Assert.Null(BookPrice.From(" ", 1m, "GBP"));
        Assert.Null(BookPrice.From(null, 1m, "GBP"));
    }

    [Fact]
    public void Micros_are_plain_numbers_and_a_missing_or_negative_one_is_none()
    {
        Assert.Equal(7.99m, BookPrice.FromMicros(7_990_000));
        Assert.Equal(0m, BookPrice.FromMicros(0));
        Assert.Null(BookPrice.FromMicros(null));
        Assert.Null(BookPrice.FromMicros(-1));
    }

    [Fact]
    public void The_currency_is_kept_in_capitals()
    {
        Assert.Equal("GBP", BookPrice.From("£1", 1m, " gbp ")!.Currency);
    }

    // ---- A3, A4: Plus only is never shown for any answer but Answered ----

    [Theory]
    [InlineData(StoreAnswer.NotReached, StoreAction.ConnectToBuy)]
    [InlineData(StoreAnswer.PriceQueryFailed, StoreAction.NotForSaleNow)]
    [InlineData(StoreAnswer.Restricted, StoreAction.NotForSaleNow)]
    [InlineData(StoreAnswer.PricesLoading, StoreAction.PricesLoading)]
    [InlineData(StoreAnswer.PaymentsBlocked, StoreAction.NotForSaleNow)]
    public void A_book_with_no_price_is_never_plus_only_unless_the_store_answered(StoreAnswer answer, StoreAction action)
    {
        StoreCardPlan plan = PlanFor(Book("a"), answer, new Dictionary<string, string>());

        Assert.False(plan.PlusOnly);
        Assert.Equal(action, plan.Action);
    }

    [Fact]
    public void A_paid_book_the_store_answered_without_a_product_is_plus_only_with_no_price_and_no_buy()
    {
        StoreCardPlan plan = PlanFor(Book("a"), StoreAnswer.Answered, new Dictionary<string, string> { [Prefix + "b"] = "£1" });

        Assert.True(plan.PlusOnly);
        Assert.Equal((StoreAction.NotForSaleNow, (string?)null, (BookPrice?)null), (plan.Action, plan.Price, plan.Detail)); // today's look: no price, no Buy
    }

    [Fact]
    public void One_missing_product_leaves_the_other_books_prices_alone()
    {
        var prices = new Dictionary<string, string> { [Prefix + "b"] = "£1", [Prefix + "c"] = "£2" };
        StoreItem[] books = [Book("a"), Book("b"), Book("c")];

        StoreCardPlan[] plans = [.. books.Select(book => PlanFor(book, StoreAnswer.Answered, prices))];

        Assert.Equal([true, false, false], plans.Select(plan => plan.PlusOnly));
        Assert.Equal([null, "£1", "£2"], plans.Select(plan => plan.Price));
        Assert.Equal([StoreAction.NotForSaleNow, StoreAction.Buy, StoreAction.Buy], plans.Select(plan => plan.Action));
    }

    [Fact]
    public void A_priced_free_owned_or_waiting_book_is_never_plus_only()
    {
        var prices = new Dictionary<string, string> { [Prefix + "a"] = "£1" };

        Assert.False(PlanFor(Book("a"), StoreAnswer.Answered, prices).PlusOnly);
        Assert.False(PlanFor(Book("f", BookSale.Free), StoreAnswer.Answered, new Dictionary<string, string>()).PlusOnly);
        Assert.False(BookAccess.Plan(true, Book("a"), false, new HashSet<string> { Prefix + "a" }, None, null, StoreAnswer.Answered).PlusOnly); // owned
        Assert.False(BookAccess.Plan(true, Book("a"), false, None, new HashSet<string> { Prefix + "a" }, null, StoreAnswer.Answered).PlusOnly); // waiting
        Assert.False(BookAccess.Plan(true, Book("a"), false, None, None, null, StoreAnswer.Answered, finishing: true).PlusOnly); // finishing
    }

    // ---- review fix (a): Plus only needs a price read of this session that really ended ----

    [Fact]
    public void Before_the_first_price_read_ended_a_book_with_no_price_is_not_plus_only()
    {
        StoreCardPlan cold = BookAccess.Plan(true, Book("a"), false, None, None, null, StoreAnswer.Answered, priceRead: false);
        StoreCardPlan answered = BookAccess.Plan(true, Book("a"), false, None, None, null, StoreAnswer.Answered, priceRead: true);
        StoreCardPlan failed = BookAccess.Plan(true, Book("a"), false, None, None, null, StoreAnswer.PriceQueryFailed, priceRead: true);

        Assert.False(cold.PlusOnly);
        Assert.True(answered.PlusOnly); // a read ended with an answer and no price
        Assert.False(failed.PlusOnly); // a read that failed
    }

    // ---- review fix (b): a change of the kept details alone is a change ----

    [Fact]
    public void Details_are_the_same_only_when_every_value_is_the_same()
    {
        BookPrice offer = BookPrice.From("£0.99", 0.99m, "GBP", normalAmount: 1.99m)!;
        BookPrice sameOffer = BookPrice.From("£0.99", 0.99m, "GBP", normalAmount: 1.99m)!;
        BookPrice fullPrice = BookPrice.From("£0.99", 0.99m, "GBP")!;
        BookPrice dollars = BookPrice.From("$0.99", 0.99m, "USD", normalAmount: 1.99m)!;
        var one = new Dictionary<string, BookPrice> { [Prefix + "a"] = offer };

        Assert.True(BookAccess.SameDetails(one, new Dictionary<string, BookPrice> { [Prefix + "a"] = sameOffer }));
        Assert.False(BookAccess.SameDetails(one, new Dictionary<string, BookPrice> { [Prefix + "a"] = fullPrice })); // the offer went
        Assert.False(BookAccess.SameDetails(one, new Dictionary<string, BookPrice> { [Prefix + "a"] = dollars })); // the currency changed
        Assert.False(BookAccess.SameDetails(one, new Dictionary<string, BookPrice>()));
        Assert.False(BookAccess.SameDetails(one, new Dictionary<string, BookPrice> { [Prefix + "b"] = offer }));
    }

    // ---- A2: the price of the product Buy buys, with its offer ----

    [Fact]
    public void The_plan_carries_the_detail_only_when_it_is_the_price_it_shows()
    {
        StoreItem book = Book("a");
        BookPrice offer = BookPrice.From("£0.99", 0.99m, "GBP", normalAmount: 1.99m)!;
        var prices = new Dictionary<string, string> { [Prefix + "a"] = "£0.99" };

        Assert.Same(offer, PlanFor(book, StoreAnswer.Answered, prices, offer).Detail);
        Assert.Null(PlanFor(book, StoreAnswer.Answered, new Dictionary<string, string> { [Prefix + "a"] = "£0.50" }, offer).Detail); // a saved or newer text: never beside another price
        Assert.Null(PlanFor(book, StoreAnswer.Answered, prices).Detail);
    }

    [Fact]
    public void A_books_detail_is_the_detail_of_its_own_product_only()
    {
        BookPrice other = BookPrice.From("£5", 5m, "GBP")!;
        var details = new Dictionary<string, BookPrice> { [Prefix + "b"] = other, [SubscriptionProducts.Yearly] = other };

        Assert.Null(BookAccess.DetailOf(Book("a"), details));
        Assert.Same(other, BookAccess.DetailOf(Book("b"), details));
        Assert.Null(BookAccess.DetailOf(Book("b"), null));
    }

    [Fact]
    public void Kept_details_follow_the_kept_prices_an_old_offer_never_outlives_its_price()
    {
        BookPrice offer = BookPrice.From("£0.99", 0.99m, "GBP", normalAmount: 1.99m)!;
        var before = new Dictionary<string, BookPrice> { [Prefix + "a"] = offer, [Prefix + "b"] = offer };

        IReadOnlyDictionary<string, BookPrice> afterOneBook = BookAccess.KeepDetails(before, new Dictionary<string, string> { [Prefix + "a"] = "£1.99" }, new Dictionary<string, BookPrice>());
        IReadOnlyDictionary<string, BookPrice> sameText = BookAccess.KeepDetails(before, new Dictionary<string, string> { [Prefix + "a"] = "£0.99" }, before);
        IReadOnlyDictionary<string, BookPrice> otherText = BookAccess.KeepDetails(before, new Dictionary<string, string> { [Prefix + "a"] = "£1.50" }, before);

        Assert.False(afterOneBook.ContainsKey(Prefix + "a")); // the read priced it without an offer
        Assert.True(afterOneBook.ContainsKey(Prefix + "b")); // not read this time: kept
        Assert.Same(offer, sameText[Prefix + "a"]);
        Assert.False(otherText.ContainsKey(Prefix + "a")); // a detail of another text is never kept beside this price
    }

    [Fact]
    public void A_book_in_a_price_group_shows_only_its_own_products_price_never_the_groups()
    {
        const string group = Prefix + "goldilocks";
        StoreItem a = Book("a") with { PriceGroup = "standard", PriceProductId = group };
        StoreItem b = Book("b") with { PriceGroup = "standard", PriceProductId = group };
        var prices = new Dictionary<string, string> { [group] = "£group", [Prefix + "a"] = "£a" };

        Assert.Equal("£a", BookAccess.PriceOf(a, prices));
        Assert.Null(BookAccess.PriceOf(b, prices));
        Assert.Equal([b.Id], BookAccess.UnpricedBooks([a, b], prices));
        Assert.DoesNotContain(group, BookAccess.PriceProductsOf([a, b])); // the group's product is not asked either
        Assert.Empty(BookAccess.OwnProductsToAsk([a, b], prices)); // every own product was in the first call
        Assert.Null(new MissingGroupReport().Take([a, b], prices));
    }

    [Fact]
    public void The_price_shown_is_the_price_of_the_product_the_buy_button_buys()
    {
        // StorePage.BuyAsync buys row.Item.Products.FirstOrDefault(p => !SubscriptionProducts.Is(p)).
        StoreItem book = Book("a") with { UnlockedBy = [SubscriptionProducts.Monthly, Prefix + "a", "bundle"] };
        var prices = new Dictionary<string, string> { [SubscriptionProducts.Monthly] = "£1.99", ["bundle"] = "£5", [Prefix + "a"] = "£0.99" };

        Assert.Equal(Prefix + "a", BookAccess.BuyProductOf(book));
        Assert.Equal("£0.99", BookAccess.PriceOf(book, prices));
        Assert.Null(BookAccess.PriceOf(book, new Dictionary<string, string> { ["bundle"] = "£5" })); // a bundle's price is never shown while Buy buys the own product
    }

    [Fact]
    public void A_group_price_a_former_version_saved_is_never_shown_for_another_book()
    {
        const string group = Prefix + "goldilocks";
        DateTimeOffset now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
        PriceMemory saved = PriceMemory.Empty.Save(new Dictionary<string, string> { [group] = "£group" }, "GBP", now);

        IReadOnlyDictionary<string, string> shown = saved.Show(new Dictionary<string, string>(), now, "GBP");

        Assert.Null(BookAccess.PriceOf(Book("a"), shown));
        Assert.Equal("£group", BookAccess.PriceOf(Book("goldilocks"), shown)); // its own product's saved price is still its own
    }

    // ---- the rules the old group tests covered, now by each book's own product ----

    [Fact]
    public async Task A_failed_read_is_returned_as_it_is_with_its_code_and_never_asks_a_second_time_and_the_earlier_prices_stay()
    {
        StoreItem[] books = [Book("a"), Book("b")];
        var earlier = new Dictionary<string, string> { [Prefix + "a"] = "£a" };
        var failed = new PriceAnswer(new Dictionary<string, string>(), Failed: true, Code: 6);
        int asks = 0;

        PriceAnswer answer = await new PriceAsk(books).CompleteAsync(failed, _ => { asks++; return Task.FromResult(new PriceAnswer(earlier)); });

        Assert.Equal((true, 6, 0), (answer.Failed, answer.Code, asks));
        Assert.Equal("£a", BookAccess.PriceOf(books[0], BookAccess.KeepPrices(earlier, answer.Prices))); // a failed read never blanks a card
    }

    [Fact]
    public async Task An_answer_with_no_price_for_a_book_is_never_asked_a_second_time_and_the_next_read_replaces_a_changed_price()
    {
        StoreItem[] books = [Book("a"), Book("b")];
        int asks = 0;
        Task<PriceAnswer> Query(IReadOnlyCollection<string> own) { asks++; return Task.FromResult(new PriceAnswer(new Dictionary<string, string>())); }
        PriceAnswer morning = await new PriceAsk(books).CompleteAsync(new PriceAnswer(new Dictionary<string, string> { [Prefix + "a"] = "£1" }, Currency: "GBP"), Query);
        PriceAnswer evening = await new PriceAsk(books).CompleteAsync(new PriceAnswer(new Dictionary<string, string> { [Prefix + "a"] = "£2" }, Currency: "GBP"), Query);

        Assert.Equal(0, asks);
        Assert.Equal("£2", BookAccess.PriceOf(books[0], BookAccess.KeepPrices(morning.Prices, evening.Prices))); // the price that changed is the one shown
    }

    [Fact]
    public async Task Own_prices_still_show_while_the_owned_query_is_silent()
    {
        StoreItem[] books = [Book("a"), Book("b")];
        PriceAnswer? told = null;
        var ask = new PriceAsk(books, answer => told = answer);
        var prices = new PriceAnswer(new Dictionary<string, string> { [Prefix + "a"] = "£a" });

        await ask.TellUnlessQuickAsync(prices, new TaskCompletionSource().Task, TimeSpan.FromMilliseconds(30));

        Assert.NotNull(told);
        StoreCardPlan card = PlanFor(books[0], StoreAnswer.Answered, told.Prices);
        Assert.Equal((StoreAction.Buy, "£a"), (card.Action, card.Price));
    }

    // ---- A2: one batched call, split when a list is long ----

    [Fact]
    public void Every_paid_books_own_product_is_asked_in_one_list_whatever_the_number_of_books()
    {
        StoreItem[] books = [.. Enumerable.Range(0, 60).Select(i => Book("book" + i)), Book("free", BookSale.Free)];

        IReadOnlyList<string[]> calls = PriceBatches.Split(BookAccess.PriceProductsOf(books));

        string[] only = Assert.Single(calls);
        Assert.Equal(61, only.Length); // 60 books plus the yearly plan: one call, not one per book
    }

    [Fact]
    public void A_longer_list_is_split_into_calls_of_at_most_the_size_with_nothing_lost_or_repeated()
    {
        string[] ids = [.. Enumerable.Range(0, 250).Select(i => "p" + i), "p3", " ", ""];

        IReadOnlyList<string[]> calls = PriceBatches.Split(ids, 100);

        Assert.Equal([100, 100, 50], calls.Select(call => call.Length));
        Assert.Equal(250, calls.SelectMany(call => call).Distinct().Count());
        Assert.Empty(PriceBatches.Split([]));
        Assert.Equal(3, PriceBatches.Split(["a", "b", "c"], 0).Count); // a size under 1 is 1
    }

    // ---- iOS: the wrapper's answer ----

    [Fact]
    public void The_apple_answer_gives_each_products_amount_and_currency_and_never_a_normal_price()
    {
        const string answer = """{"ok":true,"products":[{"id":"p1","price":"£0.99","amount":"0.99","currency":"GBP"},{"id":"p2","price":" ","amount":"1","currency":"GBP"},{"id":"p3","price":"€2","currency":"XXX"},{"id":"p4","price":"$3","amount":"x","currency":"USD"}],"invalid":[]}""";

        Dictionary<string, BookPrice> details = PriceAnswerJudge.DetailsOf(answer);

        Assert.Equal(["p1", "p3", "p4"], details.Keys.Order());
        Assert.Equal((0.99m, "GBP", (string?)null, false), (details["p1"].Amount, details["p1"].Currency, details["p1"].Normal, details["p1"].IsOffer));
        Assert.Null(details["p3"].Currency); // XXX is no currency
        Assert.Null(details["p4"].Amount); // an amount that is not a number
        Assert.Empty(PriceAnswerJudge.DetailsOf(null));
        Assert.Empty(PriceAnswerJudge.DetailsOf("not json"));
    }
}
