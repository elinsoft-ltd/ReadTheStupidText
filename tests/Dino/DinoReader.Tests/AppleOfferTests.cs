using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 775 part B (B4, B5): the iPhone's offer shows only when our server's offer is running, equals StoreKit's price and currency, and has a higher normal price; the ask never holds a price read.</summary>
public class AppleOfferTests
{
    private const string Book = "uk.sirous.dinoreader.book.moon_fox";
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);

    private static BookPrice StoreKit(decimal amount = 0.49m, string currency = "GBP") => BookPrice.From("£" + amount, amount, currency)!;

    private static AppleOffer Offer(long offer = 490_000, string currency = "GBP", long normal = 990_000, int fromDays = -1, int? toDays = 5) =>
        new(Book, currency, offer, Now.AddDays(fromDays), toDays is { } days ? Now.AddDays(days) : null, normal);

    // ---- B5: the good case, and each case that shows the current price only ----

    [Fact]
    public void A_running_offer_with_the_same_price_and_currency_adds_the_normal_price()
    {
        BookPrice judged = AppleOffers.Judge(StoreKit(), Offer(), Now);
        Assert.True(judged.IsOffer);
        Assert.Equal(0.99m, judged.NormalAmount);
        Assert.Equal(0.49m, judged.Amount);
        Assert.Null(judged.Normal); // part D writes the crossed-out text from NormalAmount and Currency
    }

    [Fact]
    public void Another_currency_shows_the_current_price_only()
    {
        BookPrice judged = AppleOffers.Judge(StoreKit(), Offer(currency: "USD"), Now);
        Assert.False(judged.IsOffer);
        Assert.Equal(StoreKit(), judged);
    }

    [Fact]
    public void A_different_current_price_shows_the_current_price_only()
    {
        Assert.Equal(StoreKit(0.59m), AppleOffers.Judge(StoreKit(0.59m), Offer(), Now));
        Assert.Equal(StoreKit(0.490001m), AppleOffers.Judge(StoreKit(0.490001m), Offer(), Now)); // exact, not rounded
    }

    [Fact]
    public void An_offer_that_ended_shows_the_current_price_only_and_the_end_is_exclusive()
    {
        Assert.False(AppleOffers.Judge(StoreKit(), Offer(fromDays: -9, toDays: -1), Now).IsOffer);
        Assert.False(AppleOffers.Judge(StoreKit(), Offer(toDays: 0), Now).IsOffer); // valid_to is the first moment it is over
    }

    [Fact]
    public void An_offer_that_has_not_begun_shows_the_current_price_only_and_the_start_is_inclusive()
    {
        Assert.False(AppleOffers.Judge(StoreKit(), Offer(fromDays: 2), Now).IsOffer);
        Assert.True(AppleOffers.Judge(StoreKit(), Offer(fromDays: 0), Now).IsOffer);
        Assert.True(AppleOffers.Judge(StoreKit(), Offer(toDays: null), Now).IsOffer); // no end
    }

    [Fact]
    public void A_normal_price_that_is_not_higher_is_no_offer()
    {
        Assert.False(AppleOffers.Judge(StoreKit(), Offer(normal: 490_000), Now).IsOffer);
        Assert.False(AppleOffers.Judge(StoreKit(), Offer(normal: 100_000), Now).IsOffer);
    }

    [Fact]
    public void No_answer_or_no_offer_for_a_book_leaves_every_price_as_it_is()
    {
        var details = new Dictionary<string, BookPrice> { [Book] = StoreKit(), ["other"] = StoreKit() };
        Assert.Equal(details, AppleOffers.JudgeAll(details, null, Now));
        Assert.Equal(details, AppleOffers.JudgeAll(details, [], Now));
        Dictionary<string, BookPrice> judged = AppleOffers.JudgeAll(details, [Offer()], Now);
        Assert.True(judged[Book].IsOffer);
        Assert.Equal(StoreKit(), judged["other"]);
    }

    // ---- the answer's text ----

    [Fact]
    public void The_servers_answer_is_read_and_a_bad_offer_is_skipped_not_the_rest()
    {
        const string body = """
            {"offers":[
              {"productId":"a","currency":"GBP","offerMicros":490000,"validFrom":"2026-12-30T00:00:00.000Z","validTo":"2027-01-05T00:00:00.000Z","normalMicros":990000},
              {"productId":"b","currency":"GBP","offerMicros":"x","validFrom":"2026-12-30T00:00:00.000Z","validTo":null,"normalMicros":990000},
              {"productId":"c","currency":"EUR","offerMicros":100,"validFrom":"2026-12-30T00:00:00.000Z","validTo":null,"normalMicros":200}]}
            """;
        IReadOnlyList<AppleOffer>? offers = AppleOffers.Parse(body);
        Assert.NotNull(offers);
        Assert.Equal(["a", "c"], offers.Select(o => o.ProductId));
        Assert.Equal(new DateTimeOffset(2027, 1, 5, 0, 0, 0, TimeSpan.Zero), offers[0].ValidTo);
        Assert.Null(offers[1].ValidTo);
        IReadOnlyList<AppleOffer>? none = AppleOffers.Parse("""{"offers":[]}""");
        Assert.NotNull(none);
        Assert.Empty(none);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("""{"offers":5}""")]
    [InlineData("[]")]
    public void An_answer_that_is_not_an_offer_list_is_no_answer(string? body) => Assert.Null(AppleOffers.Parse(body));

    [Fact]
    public void The_storefront_is_three_letters_from_the_products_answer_or_nothing()
    {
        Assert.Equal("GBR", AppleOffers.StorefrontOf("""{"ok":true,"products":[],"storefront":"gbr"}"""));
        Assert.Null(AppleOffers.StorefrontOf("""{"ok":true,"products":[]}"""));
        Assert.Null(AppleOffers.StorefrontOf("""{"storefront":"GB"}"""));
        Assert.Null(AppleOffers.StorefrontOf("""{"storefront":null}"""));
        Assert.Null(AppleOffers.StorefrontOf("nope"));
    }

    // ---- B4: the ask never holds a read, and a late or failed answer is judged against the current price ----

    private sealed class Clock
    {
        public DateTimeOffset Value = Now;
    }

    [Fact]
    public async Task The_ask_returns_at_once_and_an_answer_that_arrives_later_reaches_the_next_apply_and_raises_a_re_read()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<AppleOffer>?>();
        int raised = 0;
        var feed = new AppleOfferFeed((_, _) => gate.Task, () => Now, () => raised++);
        var details = new Dictionary<string, BookPrice> { [Book] = StoreKit() };

        Task ask = feed.Ask("GBR");
        Assert.False(ask.IsCompleted); // the read goes on while the server has not answered
        Assert.False(feed.Apply(details, "GBR")[Book].IsOffer);

        gate.SetResult([Offer()]);
        await ask;
        Assert.Equal(1, raised);
        Assert.True(feed.Apply(details, "GBR")[Book].IsOffer);
    }

    [Fact]
    public async Task An_answer_judged_after_the_price_changed_is_judged_against_the_new_price()
    {
        var feed = new AppleOfferFeed((_, _) => Task.FromResult<IReadOnlyList<AppleOffer>?>([Offer()]), () => Now, () => { });
        await feed.Ask("GBR");
        Assert.True(feed.Apply(new Dictionary<string, BookPrice> { [Book] = StoreKit() }, "GBR")[Book].IsOffer);
        Assert.False(feed.Apply(new Dictionary<string, BookPrice> { [Book] = StoreKit(0.99m) }, "GBR")[Book].IsOffer); // the price changed: StoreKit's wins
        Assert.False(feed.Apply(new Dictionary<string, BookPrice> { [Book] = StoreKit() }, "USA")[Book].IsOffer); // another storefront: nothing kept for it
        Assert.False(feed.Apply(new Dictionary<string, BookPrice> { [Book] = StoreKit() }, null)[Book].IsOffer);
    }

    [Fact]
    public async Task A_kept_offer_stops_showing_when_its_end_passes_without_a_new_answer()
    {
        var clock = new Clock();
        var feed = new AppleOfferFeed((_, _) => Task.FromResult<IReadOnlyList<AppleOffer>?>([Offer(toDays: 1)]), () => clock.Value, () => { });
        await feed.Ask("GBR");
        var details = new Dictionary<string, BookPrice> { [Book] = StoreKit() };
        Assert.True(feed.Apply(details, "GBR")[Book].IsOffer);
        clock.Value = Now.AddDays(1);
        Assert.False(feed.Apply(details, "GBR")[Book].IsOffer);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("timeout")]
    [InlineData("io")]
    public async Task A_failed_or_missing_answer_changes_nothing_and_raises_nothing(string how)
    {
        int raised = 0;
        Task<IReadOnlyList<AppleOffer>?> Fetch(string country, CancellationToken cancel) => how switch
        {
            "null" => Task.FromResult<IReadOnlyList<AppleOffer>?>(null),
            "timeout" => Task.FromException<IReadOnlyList<AppleOffer>?>(new TimeoutException()),
            _ => Task.FromException<IReadOnlyList<AppleOffer>?>(new IOException()),
        };

        var feed = new AppleOfferFeed(Fetch, () => Now, () => raised++);
        await feed.Ask("GBR");
        Assert.Equal(0, raised);
        BookPrice price = StoreKit();
        Assert.Equal(price, feed.Apply(new Dictionary<string, BookPrice> { [Book] = price }, "GBR")[Book]);
    }

    [Fact]
    public async Task A_failed_ask_after_a_good_one_keeps_the_good_offers()
    {
        var clock = new Clock();
        bool fail = false;
        var feed = new AppleOfferFeed((_, _) => fail ? Task.FromResult<IReadOnlyList<AppleOffer>?>(null) : Task.FromResult<IReadOnlyList<AppleOffer>?>([Offer()]), () => clock.Value, () => { });
        await feed.Ask("GBR");
        fail = true;
        clock.Value = Now.AddMinutes(6);
        await feed.Ask("GBR");
        Assert.True(feed.Apply(new Dictionary<string, BookPrice> { [Book] = StoreKit() }, "GBR")[Book].IsOffer);
    }

    [Fact]
    public async Task One_ask_per_country_at_a_time_and_not_again_within_five_minutes_and_no_raise_for_the_same_answer()
    {
        var clock = new Clock();
        int calls = 0;
        int raised = 0;
        var feed = new AppleOfferFeed((_, _) => { calls++; return Task.FromResult<IReadOnlyList<AppleOffer>?>([Offer()]); }, () => clock.Value, () => raised++);
        await feed.Ask("GBR");
        await feed.Ask("GBR");
        Assert.Equal(1, calls);
        clock.Value = Now.AddMinutes(6);
        await feed.Ask("GBR");
        Assert.Equal(2, calls);
        Assert.Equal(1, raised); // the second answer was the same: no new read, so no loop
        await feed.Ask(null);
        Assert.Equal(2, calls);
    }
}
