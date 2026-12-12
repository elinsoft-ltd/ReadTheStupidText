using DinoReader.Core;

namespace DinoReader.Tests;

public class MainThreadStallMeterTests
{
    [Fact]
    public void A_tick_that_runs_at_once_is_no_stall()
    {
        var meter = new MainThreadStallMeter();
        StallTick tick = meter.OnTimer(1000)!.Value;

        Assert.Null(meter.OnTickRan(tick, 1010));
        Assert.Equal(10, meter.TakeWorst());
    }

    [Fact]
    public void A_wait_of_250_ms_or_more_is_a_stall_returned_when_it_ends()
    {
        var meter = new MainThreadStallMeter();
        StallTick tick = meter.OnTimer(1000)!.Value;

        Assert.Equal(900, meter.OnTickRan(tick, 1900));
    }

    [Fact]
    public void A_wait_just_under_the_threshold_is_not_a_stall()
    {
        var meter = new MainThreadStallMeter();
        StallTick tick = meter.OnTimer(1000)!.Value;

        Assert.Null(meter.OnTickRan(tick, 1249));
    }

    [Fact]
    public void While_a_tick_has_not_run_no_second_one_is_posted_so_one_stall_is_one_measurement()
    {
        var meter = new MainThreadStallMeter();
        StallTick first = meter.OnTimer(1000)!.Value;

        Assert.Null(meter.OnTimer(1100));
        Assert.Null(meter.OnTimer(1200));
        Assert.Null(meter.OnTimer(1300));
        Assert.Equal(400, meter.OnTickRan(first, 1400));
        Assert.NotNull(meter.OnTimer(1400));
    }

    [Fact]
    public void A_long_stall_the_timer_thread_saw_is_counted_in_full()
    {
        var meter = new MainThreadStallMeter();
        StallTick tick = meter.OnTimer(0)!.Value;
        for (long now = 100; now <= 9800; now += 100)
        {
            Assert.Null(meter.OnTimer(now));
        }

        Assert.Equal(9900, meter.OnTickRan(tick, 9900));
    }

    [Fact]
    public void A_pause_of_the_whole_process_is_not_a_stall()
    {
        var meter = new MainThreadStallMeter();
        StallTick tick = meter.OnTimer(1000)!.Value;

        Assert.Null(meter.OnTickRan(tick, 8000)); // the timer thread was silent too: the app was in the background
        Assert.Equal(0, meter.TakeWorst());
        Assert.NotNull(meter.OnTimer(8100));
    }

    [Fact]
    public void A_tick_from_before_a_pause_is_dropped_when_the_timer_thread_wakes_first()
    {
        var meter = new MainThreadStallMeter();
        StallTick old = meter.OnTimer(1000)!.Value;
        StallTick fresh = meter.OnTimer(8000)!.Value; // the first timer call after the pause

        Assert.Null(meter.OnTickRan(old, 8001));
        Assert.Null(meter.OnTickRan(fresh, 8010));
        Assert.Equal(10, meter.TakeWorst());
    }

    [Fact]
    public void The_worst_wait_is_kept_until_taken_and_then_starts_again()
    {
        var meter = new MainThreadStallMeter();
        StallTick a = meter.OnTimer(1000)!.Value;
        meter.OnTickRan(a, 1600);
        StallTick b = meter.OnTimer(1700)!.Value;
        meter.OnTickRan(b, 1720);

        Assert.Equal(600, meter.TakeWorst());
        Assert.Equal(0, meter.TakeWorst());
    }
}
