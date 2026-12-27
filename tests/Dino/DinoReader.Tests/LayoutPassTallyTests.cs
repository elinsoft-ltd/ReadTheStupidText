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

    // Slice 704 A6: the burst counter lets the trace start its source counts afresh at each burst.
    [Fact]
    public void EachNewBurst_CountsOneMore_AndEventsInsideABurstDoNot()
    {
        var tally = new LayoutPassTally();
        Assert.Equal(0, tally.Burst);

        tally.Record(0);
        tally.Record(100);
        Assert.Equal(1, tally.Burst);

        tally.Record(100 + LayoutPassTally.QuietGapMilliseconds + 1);
        Assert.Equal(2, tally.Burst);
    }

    // Slice 704 A6: the settled line needs a layout event after the call before a quiet gap counts.
    [Fact]
    public void Settled_AQuietGapBeforeAnyEventAfterTheCallIsNotSettling()
    {
        var check = new SettledCheck(startedMilliseconds: 1000, eventsAtStart: 5);

        Assert.Equal(SettledVerdict.Wait, check.Decide(1400, eventsNow: 5, lastEventMilliseconds: 100)); // the old event is long past, but none came after the call
        Assert.Equal(SettledVerdict.Wait, check.Decide(1800, eventsNow: 5, lastEventMilliseconds: 100));
    }

    [Fact]
    public void Settled_AfterAnEventAndAWholeQuietCheck()
    {
        var check = new SettledCheck(1000, 5);

        Assert.Equal(SettledVerdict.Wait, check.Decide(1400, eventsNow: 6, lastEventMilliseconds: 1300)); // events still came 100 ms ago
        Assert.Equal(SettledVerdict.Settled, check.Decide(1800, eventsNow: 6, lastEventMilliseconds: 1300));
    }

    [Fact]
    public void Settled_AnEventResetsTheQuietTime_SoALoopNeverSettles()
    {
        var check = new SettledCheck(0, 0);

        for (int i = 1; i < SettledCheck.MaxChecks; i++)
        {
            long now = i * SettledCheck.QuietMilliseconds;
            Assert.Equal(SettledVerdict.Wait, check.Decide(now, eventsNow: i, lastEventMilliseconds: now - 50));
        }
    }

    [Fact]
    public void Settled_APageThatNeverLaysOutIsSettledAfterTheGrace_NotLeftSilent()
    {
        var check = new SettledCheck(0, 0);

        Assert.Equal(SettledVerdict.Wait, check.Decide(SettledCheck.NoEventGraceMilliseconds - 1, 0, 0));
        Assert.Equal(SettledVerdict.Settled, check.Decide(SettledCheck.NoEventGraceMilliseconds, 0, 0));
    }

    [Fact]
    public void Settled_APageThatNeverGoesQuietGivesUpAtTheCap_WithAWord()
    {
        var check = new SettledCheck(0, 0);
        SettledVerdict last = SettledVerdict.Wait;

        for (int i = 1; i <= SettledCheck.MaxChecks; i++)
        {
            long now = i * SettledCheck.QuietMilliseconds;
            last = check.Decide(now, eventsNow: i, lastEventMilliseconds: now - 10);
        }

        Assert.Equal(SettledVerdict.GaveUp, last);
    }

    [Fact]
    public void Format_NamesPageCountAndDuration()
    {
        Assert.Equal("[Layout] slow page=GalleryPage passes=120 ms=730", LayoutPassTally.Format("GalleryPage", new LayoutPassReport(120, 730)));
    }
}
