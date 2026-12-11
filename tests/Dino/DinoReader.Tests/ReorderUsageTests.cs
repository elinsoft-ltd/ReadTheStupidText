using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 604: the reorder mode's usage counts: closed lists in step with the Worker, the book buckets, the slow-start rule and the one-visit session.</summary>
public class ReorderUsageTests
{
    private static string[] WorkerList(string name)
    {
        string source = WorkerEventsSource.Read(StarterBuilder.RepoRoot());
        Match list = Regex.Match(source, name + @" = \[(?<names>[^\]]*)\]");
        Assert.True(list.Success, name);
        return [.. Regex.Matches(list.Groups["names"].Value, "\"([a-z0-9_]+)\"").Select(m => m.Groups[1].Value)];
    }

    [Fact]
    public void The_Worker_lists_exactly_the_buckets_and_left_details_the_app_can_send()
    {
        Assert.Equal(ReorderUsage.BookBuckets.Order(), WorkerList("REORDER_BOOK_BUCKETS").Order());
        Assert.Equal(ReorderUsage.LeftDetails.Order(), WorkerList("REORDER_LEFT_DETAILS").Order());
    }

    [Fact]
    public void The_Worker_accepts_every_reorder_event_name_about_no_book()
    {
        string source = WorkerEventsSource.Read(StarterBuilder.RepoRoot());

        foreach (string name in new[] { UsageEventName.ReorderEntered, UsageEventName.ReorderMoved, UsageEventName.ReorderLeft, UsageEventName.ReorderSlow })
        {
            Assert.Matches($@"\n  {name}: \{{ sources: \[NO_BOOK\]", source);
        }
    }

    [Theory]
    [InlineData(0, "1_5")]
    [InlineData(1, "1_5")]
    [InlineData(5, "1_5")]
    [InlineData(6, "6_12")]
    [InlineData(12, "6_12")]
    [InlineData(13, "13_25")]
    [InlineData(25, "13_25")]
    [InlineData(26, "26_plus")]
    [InlineData(400, "26_plus")]
    public void A_shelf_size_falls_in_one_bucket(int books, string expected)
    {
        Assert.Equal(expected, ReorderUsage.BookBucket(books));
        Assert.Contains(expected, ReorderUsage.BookBuckets);
    }

    [Fact]
    public void Left_says_moved_or_unchanged()
    {
        Assert.Equal("moved", ReorderUsage.LeftDetail(true));
        Assert.Equal("unchanged", ReorderUsage.LeftDetail(false));
    }

    private static ReorderFrameMeter Feed(double frameMs, int frames, int dropEvery = 0)
    {
        var meter = new ReorderFrameMeter(frameMs);
        double t = 1000;
        meter.Add(t);
        for (int i = 1; i <= frames; i++)
        {
            t += dropEvery > 0 && i % dropEvery == 0 ? frameMs * 2 : frameMs; // a gap of two intervals drops one frame
            meter.Add(t);
        }

        return meter;
    }

    [Fact]
    public void Steady_frames_are_not_slow()
    {
        ReorderFrameMeter meter = Feed(16.67, 180);

        Assert.Equal(0, meter.Dropped);
        Assert.False(meter.IsSlow);
    }

    [Fact]
    public void A_gap_of_n_intervals_is_one_shown_and_n_minus_one_dropped_frames()
    {
        var meter = new ReorderFrameMeter(10);
        meter.Add(0);
        meter.Add(40);

        Assert.Equal(4, meter.Total);
        Assert.Equal(3, meter.Dropped);
    }

    [Fact]
    public void More_than_a_quarter_dropped_is_slow_and_exactly_a_quarter_is_not()
    {
        Assert.True(Feed(10, 90, dropEvery: 2).IsSlow); // every second gap drops one: 1 in 3 frames
        var over = new ReorderFrameMeter(10);
        over.Add(0);
        over.Add(40); // 4 frames, 3 dropped
        over.Add(50);
        over.Add(60);
        over.Add(70); // 7 frames, 3 dropped: 3/7 is over a quarter
        Assert.True(over.IsSlow);
        var quarter = new ReorderFrameMeter(10);
        quarter.Add(0);
        quarter.Add(20); // 2 frames, 1 dropped
        quarter.Add(30);
        quarter.Add(40); // 4 frames, 1 dropped: exactly a quarter
        Assert.False(quarter.IsSlow);
    }

    [Fact]
    public void The_window_ends_at_the_first_callback_three_seconds_after_the_first()
    {
        var meter = new ReorderFrameMeter(1000);
        Assert.False(meter.Add(0));
        Assert.False(meter.Add(1000));
        Assert.False(meter.Add(2000));
        Assert.True(meter.Add(3000));
    }

    [Fact]
    public void A_meter_with_no_frames_is_not_slow_and_a_bad_interval_falls_back_to_sixty_hertz()
    {
        Assert.False(new ReorderFrameMeter(16).IsSlow);
        var meter = new ReorderFrameMeter(0);
        meter.Add(0);
        meter.Add(16.67);
        Assert.Equal(0, meter.Dropped);
    }

    [Fact]
    public void A_visit_counts_one_move_per_change_and_leaves_moved_only_when_the_order_differs()
    {
        var session = new ReorderUsageSession();
        Assert.False(session.NoteOrder(["a", "b"])); // not open yet
        Assert.Null(session.Close(["a", "b"]));

        session.Open(["a", "b", "c"]);
        Assert.False(session.NoteOrder(["a", "b", "c"]));
        Assert.True(session.NoteOrder(["b", "a", "c"]));
        Assert.False(session.NoteOrder(["b", "a", "c"]));
        Assert.True(session.NoteOrder(["a", "b", "c"])); // moved back: a second change
        Assert.False(session.Close(["a", "b", "c"]));

        session.Open(["a", "b"]);
        Assert.True(session.Close(["b", "a"]));
        Assert.Null(session.Close(["b", "a"])); // closed once, counted once
    }
}
