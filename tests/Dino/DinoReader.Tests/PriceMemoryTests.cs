using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 647 part B: the last good prices are kept for 24 hours, in one currency, and a live price always replaces a saved one.</summary>
public class PriceMemoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);
    private const string Pigs = "uk.sirous.dinoreader.book.pigs";
    private const string Goldilocks = "uk.sirous.dinoreader.book.goldilocks";

    private static Dictionary<string, string> Live(params (string Id, string Price)[] prices) => prices.ToDictionary(p => p.Id, p => p.Price);

    [Fact]
    public void A_saved_price_shows_while_it_is_under_24_hours_old_and_the_live_read_has_none()
    {
        PriceMemory memory = PriceMemory.Empty.Save(Live((Pigs, "£0.99")), "GBP", Now);

        Assert.Equal("£0.99", memory.Show(Live(), Now.AddHours(23))[Pigs]);
        Assert.Empty(memory.Show(Live(), Now.AddHours(24)));
        Assert.Empty(memory.Show(Live(), Now.AddDays(3)));
    }

    [Fact]
    public void A_live_price_replaces_the_saved_one()
    {
        PriceMemory memory = PriceMemory.Empty.Save(Live((Pigs, "£0.99")), "GBP", Now);

        IReadOnlyDictionary<string, string> shown = memory.Show(Live((Pigs, "£1.29")), Now.AddHours(1));

        Assert.Equal("£1.29", shown[Pigs]);
    }

    [Fact]
    public void A_saved_price_fills_only_the_product_the_live_read_left_out()
    {
        PriceMemory memory = PriceMemory.Empty.Save(Live((Pigs, "£0.99"), (Goldilocks, "£0.99")), "GBP", Now);

        IReadOnlyDictionary<string, string> shown = memory.Show(Live((Pigs, "£1.29")), Now.AddHours(1));

        Assert.Equal("£1.29", shown[Pigs]);
        Assert.Equal("£0.99", shown[Goldilocks]);
    }

    [Fact]
    public void A_read_in_another_currency_drops_every_saved_price()
    {
        PriceMemory memory = PriceMemory.Empty.Save(Live((Pigs, "£0.99"), (Goldilocks, "£0.99")), "GBP", Now);

        PriceMemory moved = memory.Save(Live((Pigs, "0,99 €")), "EUR", Now.AddHours(1));

        Assert.Equal(["0,99 €"], moved.Show(Live(), Now.AddHours(2)).Values);
        Assert.Single(moved.Entries);
    }

    [Fact]
    public void A_read_with_no_currency_or_no_price_saves_nothing()
    {
        PriceMemory memory = PriceMemory.Empty;

        Assert.Same(memory, memory.Save(Live((Pigs, "£0.99")), null, Now));
        Assert.Same(memory, memory.Save(Live((Pigs, "£0.99")), " ", Now));
        Assert.Same(memory, memory.Save(Live((Pigs, " ")), "GBP", Now));
        Assert.Same(memory, memory.Save(Live(), "GBP", Now));
    }

    [Fact]
    public void The_file_round_trips()
    {
        PriceMemory memory = PriceMemory.Empty.Save(Live((Pigs, "£0.99")), "GBP", Now);

        PriceMemory read = PriceMemory.FromJson(memory.ToJson(), Now.AddHours(1));

        Assert.Equal("£0.99", read.Show(Live(), Now.AddHours(1))[Pigs]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"v\":99,\"prices\":{}}")]
    [InlineData("{\"v\":1,\"prices\":{\"a\":{\"p\":\"\",\"c\":\"GBP\",\"t\":\"2026-12-19T10:00:00+00:00\"}}}")]
    public void A_missing_or_broken_file_is_no_saved_prices_and_never_throws(string? json)
    {
        Assert.Empty(PriceMemory.FromJson(json, Now).Entries);
    }

    [Fact]
    public void A_file_dated_in_the_future_is_empty()
    {
        PriceMemory memory = PriceMemory.Empty.Save(Live((Pigs, "£0.99")), "GBP", Now.AddDays(2));

        Assert.Empty(PriceMemory.FromJson(memory.ToJson(), Now).Entries);
    }

    [Fact]
    public void The_cache_file_is_written_read_and_survives_a_broken_file()
    {
        string path = Path.Combine(Path.GetTempPath(), "price-cache-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var cache = new PriceCache(() => path, () => Now);
            Assert.Empty(cache.Read().Entries);

            cache.Write(PriceMemory.Empty.Save(Live((Pigs, "£0.99")), "GBP", Now));
            Assert.Equal("£0.99", cache.Read().Show(Live(), Now)[Pigs]);

            File.WriteAllText(path, "{ broken");
            Assert.Empty(cache.Read().Entries);
        }
        finally
        {
            File.Delete(path);
        }
    }

    // Review 647bcd 4: the account moves from GBP to EUR; the live read prices the book in EUR and the plans not at all.
    private const string Monthly = "uk.sirous.dinoreader.plus.monthly";

    [Fact]
    public void After_a_currency_change_the_saved_prices_are_dropped_before_the_shown_ones_are_rebuilt()
    {
        PriceMemory gbp = PriceMemory.Empty.Save(Live((Pigs, "£0.99"), (Monthly, "£2.99")), "GBP", Now);

        PriceMemory eur = gbp.Save(Live((Pigs, "1,19 €")), "EUR", Now.AddHours(1));
        IReadOnlyDictionary<string, string> shown = eur.Show(Live((Pigs, "1,19 €")), Now.AddHours(1));

        Assert.Equal("1,19 €", shown[Pigs]);
        Assert.False(shown.ContainsKey(Monthly)); // no GBP plan price next to the EUR book price
    }

    [Fact]
    public void A_saved_price_in_another_currency_than_the_live_read_is_never_shown()
    {
        PriceMemory gbp = PriceMemory.Empty.Save(Live((Pigs, "£0.99"), (Monthly, "£2.99")), "GBP", Now);

        IReadOnlyDictionary<string, string> shown = gbp.Show(Live((Pigs, "1,19 €")), Now.AddHours(1), "EUR");

        Assert.Equal("1,19 €", shown[Pigs]);
        Assert.False(shown.ContainsKey(Monthly));
        Assert.Equal("£2.99", gbp.Show(Live(), Now.AddHours(1), "gbp")[Monthly]); // the same currency (any case) still shows
    }
}
