using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 604: the reorder mode's usage counts: closed lists in step with the Worker, the book buckets, the slow-start rule and the one-visit session.</summary>
public class ReorderUsageTests
{
    private static string[] WorkerList(string name)
    {
        string source = WorkerEventsSource.Read(RepoRoot());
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
        string source = WorkerEventsSource.Read(RepoRoot());

        foreach (string name in new[] { UsageEventName.ReorderEntered, UsageEventName.ReorderMoved, UsageEventName.ReorderLeft, UsageEventName.ReorderSlow, UsageEventName.ReorderCoverRestored })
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
        double t = 0;
        meter.Add(t);
        for (int i = 0; i < 10; i++)
        {
            meter.Add(t += 10);
        }

        meter.Add(t += 40);

        Assert.Equal(14, meter.Total);
        Assert.Equal(3, meter.Dropped);
    }

    [Fact]
    public void The_frame_interval_is_measured_so_a_sixty_fps_app_on_a_120_hz_screen_is_not_slow()
    {
        var meter = new ReorderFrameMeter(1000.0 / 120); // the screen's top rate must not decide
        double t = 0;
        meter.Add(t);
        for (int i = 0; i < 180; i++)
        {
            meter.Add(t += 1000.0 / 60);
        }

        Assert.Equal(0, meter.Dropped);
        Assert.False(meter.IsSlow);
    }

    [Fact]
    public void A_gap_over_the_ceiling_is_the_app_away_and_counts_for_nothing()
    {
        var meter = new ReorderFrameMeter(10);
        double t = 0;
        meter.Add(t);
        for (int i = 0; i < 10; i++)
        {
            meter.Add(t += 10);
        }

        meter.Add(t += 20_000); // the phone was locked

        Assert.Equal(10, meter.Total);
        Assert.Equal(0, meter.Dropped);
        Assert.False(meter.IsSlow);
    }

    [Fact]
    public void A_freeze_before_the_first_callback_is_the_first_gap_when_the_window_was_begun_early()
    {
        var meter = new ReorderFrameMeter(10);
        meter.Begin(0); // the tiles are built next, then the callbacks start
        double t = 600; // a 600 ms freeze while building
        meter.Add(t);
        for (int i = 0; i < 10; i++)
        {
            meter.Add(t += 10);
        }

        Assert.Equal(40, meter.Total); // the 600 ms gap counts 30 frames at most
        Assert.Equal(29, meter.Dropped);
        Assert.True(meter.IsSlow);
    }

    [Fact]
    public void More_than_a_quarter_dropped_is_slow_and_exactly_a_quarter_is_not()
    {
        Assert.True(Feed(10, 90, dropEvery: 2).IsSlow); // every second gap drops one: 1 in 3 frames
        var over = new ReorderFrameMeter(10);
        double t = 0;
        over.Add(t);
        over.Add(t += 10);
        over.Add(t += 10);
        over.Add(t += 10);
        over.Add(t += 10);
        over.Add(t += 40); // 8 frames, 3 dropped: over a quarter
        Assert.True(over.IsSlow);
        var quarter = new ReorderFrameMeter(10);
        t = 0;
        quarter.Add(t);
        quarter.Add(t += 10);
        quarter.Add(t += 10);
        quarter.Add(t += 10);
        quarter.Add(t += 10);
        quarter.Add(t += 30); // 4 + 3 = 7 frames, 2 dropped
        quarter.Add(t += 10); // 8 frames, 2 dropped: exactly a quarter
        Assert.False(quarter.IsSlow);
    }

    [Fact]
    public void The_window_ends_at_the_first_callback_six_seconds_after_the_first()
    {
        var meter = new ReorderFrameMeter(1000);
        Assert.False(meter.Add(0));
        Assert.False(meter.Add(1000));
        Assert.False(meter.Add(3000));
        Assert.False(meter.Add(5000));
        Assert.True(meter.Add(6000));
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
        Assert.Null(session.Close(["a", "b"], saved: true));

        session.Open(["a", "b", "c"]);
        Assert.False(session.NoteOrder(["a", "b", "c"]));
        Assert.True(session.NoteOrder(["b", "a", "c"]));
        Assert.False(session.NoteOrder(["b", "a", "c"]));
        Assert.True(session.NoteOrder(["a", "b", "c"])); // moved back: a second change
        Assert.False(session.Close(["a", "b", "c"], saved: true));

        session.Open(["a", "b"]);
        Assert.True(session.Close(["b", "a"], saved: true));
        Assert.Null(session.Close(["b", "a"], saved: true)); // closed once, counted once
    }

    [Fact]
    public void Cancel_or_an_auto_lock_leaves_unchanged_even_with_the_order_edited()
    {
        var session = new ReorderUsageSession();
        session.Open(["a", "b"]);

        Assert.False(session.Close(["b", "a"], saved: false)); // nothing was saved
    }

    [Fact]
    public void A_move_is_counted_when_it_happens_so_a_cancel_after_it_still_has_its_moved_count()
    {
        var session = new ReorderUsageSession();
        session.Open(["a", "b", "c"]);

        Assert.True(session.NoteOrder(["b", "a", "c"])); // a lifted arrow move: the view counts reorder_moved now
        Assert.False(session.Close(["b", "a", "c"], saved: false)); // Cancel: reorder_left is unchanged, the move stays counted
    }

    [Fact]
    public void A_steady_33_ms_frame_time_is_slow()
    {
        ReorderFrameMeter meter = Feed(33, 90);

        Assert.True(meter.IsSlow);
        Assert.Equal(90, meter.Dropped); // two 60 Hz frames per shown frame: one dropped each
    }

    [Fact]
    public void A_60_fps_cap_on_a_120_hz_panel_is_not_slow_and_a_120_fps_run_is_not_either()
    {
        Assert.False(Feed(1000.0 / 60, 180).IsSlow);
        Assert.False(Feed(1000.0 / 120, 360).IsSlow);
    }

    [Fact]
    public void A_two_second_freeze_is_slow()
    {
        var meter = new ReorderFrameMeter(1000.0 / 60);
        meter.Begin(0);
        double t = 2000;
        meter.Add(t);
        for (int i = 0; i < 10; i++)
        {
            meter.Add(t += 1000.0 / 60);
        }

        Assert.Equal(ReorderFrameMeter.MaxFramesPerGap - 1, meter.Dropped); // the freeze counts at its capped weight
        Assert.True(meter.IsSlow);
    }

    [Fact]
    public void A_gap_over_the_ceiling_counts_for_nothing_and_a_first_callback_before_Begin_is_no_gap()
    {
        var meter = new ReorderFrameMeter(1000.0 / 60);
        meter.Begin(100);
        meter.Add(90); // a stale vsync time before Begin: no gap
        double t = 90;
        for (int i = 0; i < 10; i++)
        {
            meter.Add(t += 1000.0 / 60);
        }

        meter.Add(t += 60_000); // a long gap away from the screen

        Assert.Equal(10, meter.Total);
        Assert.False(meter.IsSlow);
    }

    // Slice 624: a 600 ms freeze at the open, then smooth frames, then a few dropped frames in the steady phase.
    private static ReorderFrameMeter OpenFreezeThenSteady(int steadyDropEvery)
    {
        const double frame = 1000.0 / 60;
        var meter = new ReorderFrameMeter(frame);
        meter.Begin(0);
        double t = 600;
        meter.Add(t);
        while (t < ReorderUsage.SlowWindowMs)
        {
            meter.Add(t += frame);
        }

        for (int i = 1; t < ReorderUsage.SlowWindowMs + ReorderUsage.SteadyWindowMs; i++)
        {
            t += steadyDropEvery > 0 && i % steadyDropEvery == 0 ? frame * 2 : frame;
            meter.Add(t);
        }

        return meter;
    }

    [Fact]
    public void The_open_freeze_is_the_open_stall_and_does_not_count_in_the_steady_frames()
    {
        ReorderFrameMeter meter = OpenFreezeThenSteady(steadyDropEvery: 0);

        Assert.Equal(600, meter.OpenStallMs, 1);
        Assert.True(meter.Dropped > 0);
        Assert.Equal(0, meter.SteadyDropped);
        Assert.InRange(meter.SteadyTotal, 170, 190);
    }

    [Fact]
    public void Dropped_frames_after_the_open_phase_are_counted_as_steady_not_open()
    {
        ReorderFrameMeter meter = OpenFreezeThenSteady(steadyDropEvery: 10);

        Assert.InRange(meter.SteadyDropped, 15, 20);
        Assert.Equal(29, meter.Dropped); // the open phase holds only the 600 ms freeze (30 frames at most, one shown)
    }

    [Fact]
    public void The_window_ends_after_the_open_and_the_steady_phase()
    {
        var meter = new ReorderFrameMeter(1000.0 / 60);
        meter.Begin(0);

        Assert.False(meter.Add(ReorderUsage.SlowWindowMs));
        Assert.True(meter.Add(ReorderUsage.SlowWindowMs + ReorderUsage.SteadyWindowMs));
    }

    [Fact]
    public void The_open_phase_is_over_once_a_frame_is_seen_after_its_three_seconds_and_before_the_steady_phase_ends()
    {
        var meter = new ReorderFrameMeter(1000.0 / 60);
        meter.Begin(0);
        meter.Add(1000);
        Assert.False(meter.OpenPhaseOver);

        Assert.False(meter.Add(ReorderUsage.SlowWindowMs + 100)); // the window is not over, but the open phase is: reorder_slow is judged now
        Assert.True(meter.OpenPhaseOver);
    }

    [Fact]
    public void A_freeze_that_starts_in_the_open_phase_and_ends_after_it_counts_as_open()
    {
        var meter = new ReorderFrameMeter(1000.0 / 60);
        meter.Begin(0);
        for (double t = 100; t <= 2700; t += 100)
        {
            meter.Add(t);
        }

        meter.Add(3400); // a 700 ms freeze from 2.7 s to 3.4 s

        Assert.Equal(700, meter.OpenStallMs);
        Assert.Equal(0, meter.SteadyTotal);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root (ReadTheStupidText.slnx) not found.");
    }
}
