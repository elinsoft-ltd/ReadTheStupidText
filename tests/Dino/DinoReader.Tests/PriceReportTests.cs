using DinoReader.Core;
using Sirous.Reading.Application.Usage;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 647 part D: prices_shown and prices_recovered once per session, and the closed detail shapes the Worker accepts.</summary>
public class PriceReportTests
{
    private static StoreItem Book(string id, string? group) =>
        new(id, id, "en", 1, 1, 5, 3, null, "https://x/" + id, Sale: BookSale.Paid, ProductId: "p." + id, PriceGroup: group, PriceProductId: group is null ? null : "p.group");

    [Fact]
    public void Prices_shown_is_sent_once_with_live_or_saved_and_the_try()
    {
        var report = new PriceReport();

        Assert.Equal("saved:1", report.TakeShown(live: false, tryNumber: 1));
        Assert.Null(report.TakeShown(live: true, tryNumber: 2));
    }

    [Fact]
    public void The_try_number_is_kept_between_1_and_9()
    {
        Assert.Equal("live:9", PriceReport.ShownDetail(true, 40));
        Assert.Equal("live:1", PriceReport.ShownDetail(true, 0));
    }

    [Fact]
    public void Recovered_names_the_first_failure_and_is_sent_once()
    {
        var report = new PriceReport();
        Assert.Null(report.TakeRecovered());

        report.NoteFailure(FallbackReason.BillingError, 2);
        report.NoteFailure(FallbackReason.PricesMissing, null);

        Assert.Equal("billing_error:2", report.TakeRecovered());
        Assert.Null(report.TakeRecovered());
    }

    [Fact]
    public void A_failure_with_no_store_code_has_minus_one()
    {
        var report = new PriceReport();
        report.NoteFailure(FallbackReason.PricesMissing, null);

        Assert.Equal("prices_missing:-1", report.TakeRecovered());
    }

    [Theory]
    [InlineData("live:1", true)]
    [InlineData("saved:9", true)]
    [InlineData("live:0", false)]
    [InlineData("live:10", false)]
    [InlineData("live:01", false)]
    [InlineData("cached:1", false)]
    [InlineData("live", false)]
    [InlineData(null, false)]
    public void Shown_details_are_closed(string? detail, bool expected) => Assert.Equal(expected, PriceReport.IsShownDetail(detail));

    [Theory]
    [InlineData("billing_error:2", true)]
    [InlineData("prices_missing:-1", true)]
    [InlineData("made_up:2", false)]
    [InlineData("billing_error:-2", false)]
    [InlineData("billing_error:2000000", false)]
    [InlineData("billing_error", false)]
    public void Recovered_details_are_closed(string detail, bool expected) => Assert.Equal(expected, PriceReport.IsRecoveredDetail(detail));

    [Fact]
    public void Groups_are_sorted_distinct_and_at_most_four()
    {
        StoreItem[] books = [Book("a", "zeta"), Book("b", "alpha"), Book("c", "alpha"), Book("d", "mid"), Book("e", "beta"), Book("f", "gamma")];

        Assert.Equal("alpha+beta+gamma+mid", PriceReport.GroupsOf(books));
    }

    [Fact]
    public void A_book_with_no_group_or_a_bad_group_name_is_none()
    {
        Assert.Equal("none", PriceReport.GroupsOf([Book("a", null)]));
        Assert.Equal("none", PriceReport.GroupsOf([Book("a", "Has Space")]));
    }

    [Fact]
    public void The_fallback_detail_carries_its_part_only_for_the_reasons_that_name_one()
    {
        Assert.Equal("store:prices_missing:alpha+beta", PriceReport.FallbackDetail(FallbackArea.Store, FallbackReason.PricesMissing, "alpha+beta"));
        Assert.Equal("store:prices_missing", PriceReport.FallbackDetail(FallbackArea.Store, FallbackReason.PricesMissing, "not valid!"));
        Assert.Equal("store:billing_error", PriceReport.FallbackDetail(FallbackArea.Store, FallbackReason.BillingError, "alpha"));
        Assert.Equal("store:buy_ask_failed:0123456789abcdef0123456789abcdef", PriceReport.FallbackDetail(FallbackArea.Store, FallbackReason.BuyAskFailed, "0123456789abcdef0123456789abcdef"));
        Assert.Equal("store:buy_ask_failed", PriceReport.FallbackDetail(FallbackArea.Store, FallbackReason.BuyAskFailed, "short"));
    }

    [Fact]
    public void Buy_ask_failed_is_on_the_fallback_reason_list()
    {
        Assert.Contains(FallbackReason.BuyAskFailed, FallbackReason.All);
    }
}
