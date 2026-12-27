using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 633 item 14: what the Store page shows for the page-wide price notice, decided in Core.</summary>
public class PricesNoticeViewTests
{
    [Theory]
    [InlineData(PriceNotice.None, false, false)]
    [InlineData(PriceNotice.Loading, false, true)]
    [InlineData(PriceNotice.Failed, true, false)]
    [InlineData(PriceNotice.PaymentsBlocked, true, false)]
    [InlineData(PriceNotice.PaymentsNotAllowed, true, false)]
    public void Each_notice_shows_the_failure_block_or_the_loading_strip_or_neither(PriceNotice notice, bool failed, bool loading) =>
        Assert.Equal(new PricesNoticeView(failed, loading), PricesNoticeView.Of(notice));

    [Fact]
    public void Every_notice_is_decided_and_never_shows_both_blocks()
    {
        foreach (PriceNotice notice in Enum.GetValues<PriceNotice>())
        {
            PricesNoticeView view = PricesNoticeView.Of(notice);
            Assert.False(view.Failed && view.Loading, notice.ToString());
        }
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    public void A_block_is_touched_only_when_what_it_shows_differs(bool shownNow, bool wanted, bool changes) =>
        Assert.Equal(changes, PricesNoticeView.Changes(shownNow, wanted));
}
