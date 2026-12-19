using Xunit;

namespace DinoReader.Tests;

public class PriceAnswerJudgeTests
{
    private const string AllThree = """{"ok":true,"products":[{"id":"a","price":"1 SAR"},{"id":"b","price":"2 SAR"},{"id":"c","price":"3 SAR"}],"invalid":[]}""";
    private const string TwoOfThree = """{"ok":true,"products":[{"id":"a","price":"1 SAR"},{"id":"b","price":"2 SAR"}],"invalid":["c"]}""";
    private const string EmptyOk = """{"ok":true,"products":[],"invalid":["a","b","c"]}""";

    [Theory]
    [InlineData("""{"ok":true,"products":[{"id":"a","price":"1","currency":"gbp"}],"invalid":[]}""", "GBP")]
    [InlineData("""{"ok":true,"products":[{"id":"a","price":"1","currency":"XXX"},{"id":"b","price":"2","currency":"EUR"}],"invalid":[]}""", "EUR")]
    [InlineData("""{"ok":true,"products":[{"id":"a","price":"1","currency":"XXX"}],"invalid":[]}""", null)]
    [InlineData("""{"ok":true,"products":[{"id":"a","price":"1","currency":"xxx"}],"invalid":[]}""", null)]
    [InlineData("""{"ok":true,"products":[{"id":"a","price":"1","currency":"12$"}],"invalid":[]}""", null)]
    [InlineData("""{"ok":true,"products":[{"id":"a","price":"1","currency":""}],"invalid":[]}""", null)]
    [InlineData("""{"ok":true,"products":[{"id":"a","price":"1","currency":null}],"invalid":[]}""", null)]
    [InlineData("""{"ok":true,"products":[{"id":"a","price":"1"}],"invalid":[]}""", null)]
    [InlineData(null, null)]
    public void The_currency_is_a_real_code_or_none_never_a_placeholder(string? answer, string? expected) => Assert.Equal(expected, PriceAnswerJudge.CurrencyOf(answer)); // review 647bcd 8

    [Fact]
    public void Every_asked_product_priced_is_all_known()
    {
        (PriceVerdict verdict, Dictionary<string, string> prices, _) = PriceAnswerJudge.Judge(AllThree, 3);

        Assert.Equal(PriceVerdict.AllKnown, verdict);
        Assert.Equal(3, prices.Count);
    }

    [Fact]
    public void Some_products_unknown_stays_a_read_with_prices_missing()
    {
        (PriceVerdict verdict, Dictionary<string, string> prices, IReadOnlyList<string> invalid) = PriceAnswerJudge.Judge(TwoOfThree, 3);

        Assert.Equal(PriceVerdict.SomeUnknown, verdict);
        Assert.Equal(2, prices.Count);
        Assert.Equal(["c"], invalid);
        Assert.False(PriceAnswerJudge.IsFailedQuery(verdict));
        Assert.False(PriceAnswerJudge.ShouldRetry(verdict));
    }

    [Fact]
    public void The_wrappers_zero_priced_answer_naming_every_asked_id_invalid_is_retried_then_stays_prices_missing()
    {
        (PriceVerdict verdict, Dictionary<string, string> prices, IReadOnlyList<string> invalid) = PriceAnswerJudge.Judge(EmptyOk, 3);

        Assert.Equal(PriceVerdict.NonePriced, verdict);
        Assert.Empty(prices);
        Assert.Equal(3, invalid.Count);
        Assert.True(PriceAnswerJudge.ShouldRetry(verdict));
        Assert.False(PriceAnswerJudge.IsFailedQuery(verdict)); // still zero after the retry: prices_missing, as before
    }

    [Fact]
    public void A_blank_price_counts_as_not_priced()
    {
        (PriceVerdict verdict, Dictionary<string, string> prices, IReadOnlyList<string> invalid) = PriceAnswerJudge.Judge("""{"ok":true,"products":[{"id":"a","price":"1 SAR"},{"id":"b","price":" "}],"invalid":[]}""", 2);

        Assert.Equal(PriceVerdict.SomeUnknown, verdict);
        Assert.Single(prices);
        Assert.Equal(["b"], invalid);
    }

    [Fact]
    public void An_ok_answer_with_no_product_and_nothing_invalid_is_retried_then_a_failed_query()
    {
        (PriceVerdict verdict, Dictionary<string, string> prices, _) = PriceAnswerJudge.Judge("""{"ok":true,"products":[],"invalid":[]}""", 3);

        Assert.Equal(PriceVerdict.NoneKnown, verdict);
        Assert.Empty(prices);
        Assert.True(PriceAnswerJudge.IsFailedQuery(verdict));
        Assert.True(PriceAnswerJudge.ShouldRetry(verdict));
    }

    [Fact]
    public void An_error_answer_or_garbage_is_failed_and_retried()
    {
        foreach (string answer in new[] { """{"ok":false,"error":"SKErrorDomain:2"}""", "not json", string.Empty })
        {
            (PriceVerdict verdict, _, _) = PriceAnswerJudge.Judge(answer, 3);

            Assert.Equal(PriceVerdict.Failed, verdict);
            Assert.True(PriceAnswerJudge.ShouldRetry(verdict));
        }
    }

    [Fact]
    public void A_timeout_is_failed_and_retried()
    {
        (PriceVerdict verdict, _, _) = PriceAnswerJudge.Judge(null, 3);

        Assert.Equal(PriceVerdict.Failed, verdict);
        Assert.True(PriceAnswerJudge.IsFailedQuery(verdict));
        Assert.True(PriceAnswerJudge.ShouldRetry(verdict));
    }

    [Fact]
    public void Nothing_asked_is_all_known()
    {
        (PriceVerdict verdict, _, _) = PriceAnswerJudge.Judge("""{"ok":true,"products":[],"invalid":[]}""", 0);

        Assert.Equal(PriceVerdict.AllKnown, verdict);
    }
}
