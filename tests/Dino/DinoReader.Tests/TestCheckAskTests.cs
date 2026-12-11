using DinoReader.Core;

namespace DinoReader.Tests;

public sealed class TestCheckAskTests
{
    [Theory]
    [InlineData(404)]
    [InlineData(402)]
    [InlineData(403)]
    [InlineData(429)]
    [InlineData(200)]
    public void A_definitive_answer_from_the_Worker_is_never_asked_again(int status) =>
        Assert.False(TestCheckAsk.NoAnswer(status).Retry);

    [Theory]
    [InlineData(null)]
    [InlineData(500)]
    [InlineData(503)]
    public void A_network_error_or_a_server_failure_is_asked_again(int? status) =>
        Assert.True(TestCheckAsk.NoAnswer(status).Retry);

    [Fact]
    public void A_purchase_check_answer_maps_to_the_mark_a_real_sale_never_gets_wrongly()
    {
        Assert.Equal(PurchaseMark.Test, TestCheckAsk.MarkOf(true));
        Assert.Equal(PurchaseMark.None, TestCheckAsk.MarkOf(false));
        Assert.Equal(PurchaseMark.Unverified, TestCheckAsk.MarkOf(null));
    }

    [Theory]
    [InlineData(PurchaseMark.None, true, false, true)]
    [InlineData(PurchaseMark.Test, true, false, true)]
    [InlineData(PurchaseMark.None, true, true, false)]
    [InlineData(PurchaseMark.Unverified, true, false, false)]
    [InlineData(PurchaseMark.None, false, false, false)] // never queued (counting off, sampled out): nothing to requeue
    [InlineData(PurchaseMark.Test, false, false, false)]
    public void An_answer_whose_unverified_row_was_already_sent_is_queued_again(PurchaseMark mark, bool firstQueued, bool replaced, bool expected) =>
        Assert.Equal(expected, TestCheckAsk.NeedsRequeue(mark, firstQueued, replaced));

    [Fact]
    public void An_answer_is_not_asked_again()
    {
        Assert.False(TestCheckAsk.Answered(true).Retry);
        Assert.True(TestCheckAsk.Answered(false).Test is false);
    }
}
