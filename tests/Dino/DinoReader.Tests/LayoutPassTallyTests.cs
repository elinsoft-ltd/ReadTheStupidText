using DinoReader.Testing;
using Xunit;

namespace DinoReader.Tests;

/// <summary>The Debug per-page layout trace's pure part (Slice 400 item 3).</summary>
public class LayoutPassTallyTests
{
    [Fact]
    public void QuickFewEvents_NeverReport()
    {
        var tally = new LayoutPassTally();
        for (int i = 0; i < 10; i++)
        {
            Assert.Null(tally.Record(i * 10));
        }
    }

    [Fact]
    public void BurstReachingCountThreshold_ReportsOnceThenAtDoubling()
    {
        var tally = new LayoutPassTally();
        var reports = new List<LayoutPassReport>();
        for (int i = 0; i < LayoutPassTally.CountThreshold * 2; i++)
        {
            if (tally.Record(i) is { } report)
            {
                reports.Add(report);
            }
        }

        Assert.Equal(new[] { LayoutPassTally.CountThreshold, LayoutPassTally.CountThreshold * 2 }, reports.Select(r => r.Count));
    }

    [Fact]
    public void SlowBurst_ReportsWhenItPassesTheDurationOnce()
    {
        var tally = new LayoutPassTally();
        Assert.Null(tally.Record(0));
        Assert.Null(tally.Record(200));
        Assert.Null(tally.Record(400));
        var report = tally.Record(LayoutPassTally.ReportAfterMilliseconds);
        Assert.Equal(new LayoutPassReport(4, LayoutPassTally.ReportAfterMilliseconds), report);
        Assert.Null(tally.Record(600));
    }

    [Fact]
    public void QuietGap_StartsANewBurst()
    {
        var tally = new LayoutPassTally();
        Assert.Null(tally.Record(0));
        Assert.Null(tally.Record(250));
        long later = 250 + LayoutPassTally.QuietGapMilliseconds + 1;
        Assert.Null(tally.Record(later));
        Assert.Null(tally.Record(later + 250));
    }

    [Fact]
    public void NewBurst_ReportsAgain()
    {
        var tally = new LayoutPassTally();
        for (int i = 0; i < LayoutPassTally.CountThreshold; i++)
        {
            tally.Record(i);
        }

        long later = LayoutPassTally.CountThreshold + LayoutPassTally.QuietGapMilliseconds + 10;
        LayoutPassReport? last = null;
        for (int i = 0; i < LayoutPassTally.CountThreshold; i++)
        {
            last = tally.Record(later + i) ?? last;
        }

        Assert.Equal(LayoutPassTally.CountThreshold, last?.Count);
    }

    [Fact]
    public void Format_NamesPageCountAndDuration()
    {
        Assert.Equal("[Layout] slow page=GalleryPage passes=120 ms=730", LayoutPassTally.Format("GalleryPage", new LayoutPassReport(120, 730)));
    }
}
