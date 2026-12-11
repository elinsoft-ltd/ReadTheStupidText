using DinoReader.Core;

namespace DinoReader.Tests;

public class MainThreadSpanRecorderTests
{
    [Fact]
    public void A_span_adds_its_time_and_a_call_under_its_name()
    {
        var recorder = new MainThreadSpanRecorder();
        recorder.Begin("a", 100);
        recorder.End(130);
        recorder.Begin("a", 200);
        recorder.End(210);

        Assert.Equal([new SpanTotal("a", 40, 2)], recorder.TakeWindow());
    }

    [Fact]
    public void A_nested_span_counts_its_own_time_and_takes_it_off_the_outer_one()
    {
        var recorder = new MainThreadSpanRecorder();
        recorder.Begin("outer", 0);
        recorder.Begin("inner", 10);
        recorder.Begin("deep", 20);
        recorder.End(50); // deep 30
        recorder.End(60); // inner 50 total, 20 own
        recorder.End(100); // outer 100 total, 50 own

        Assert.Equal([new SpanTotal("outer", 50, 1), new SpanTotal("deep", 30, 1), new SpanTotal("inner", 20, 1)], recorder.TakeWindow());
    }

    [Fact]
    public void The_names_add_up_to_the_outer_span()
    {
        var recorder = new MainThreadSpanRecorder();
        recorder.Begin("outer", 0);
        recorder.Begin("inner", 10);
        recorder.End(40);
        recorder.End(70);

        Assert.Equal(70, recorder.TakeWindow().Sum(total => total.Milliseconds));
    }

    [Fact]
    public void Taking_the_window_starts_an_empty_one_and_a_reset_drops_what_was_recorded()
    {
        var recorder = new MainThreadSpanRecorder();
        recorder.Begin("a", 0);
        recorder.End(10);
        recorder.ResetWindow();

        Assert.Empty(recorder.TakeWindow());
        recorder.Begin("b", 20);
        recorder.End(25);
        Assert.Single(recorder.TakeWindow());
        Assert.Empty(recorder.TakeWindow());
    }

    [Fact]
    public void An_end_with_no_open_span_does_nothing()
    {
        var recorder = new MainThreadSpanRecorder();
        recorder.End(10);

        Assert.Empty(recorder.TakeWindow());
    }

    [Fact]
    public void A_span_open_across_a_reset_lands_in_the_new_window_when_it_ends()
    {
        var recorder = new MainThreadSpanRecorder();
        recorder.Begin("long", 0);
        recorder.ResetWindow();
        recorder.End(500);

        Assert.Equal([new SpanTotal("long", 500, 1)], recorder.TakeWindow());
    }

    [Fact]
    public void The_stall_line_names_the_top_eight_by_time_and_the_time_outside_every_span()
    {
        List<SpanTotal> window = [.. Enumerable.Range(1, 10).Select(i => new SpanTotal($"s{i}", i * 10, i))];

        string text = MainThreadSpanRecorder.Format(1000, window);

        Assert.Equal("spans=s10:100x10,s9:90x9,s8:80x8,s7:70x7,s6:60x6,s5:50x5,s4:40x4,s3:30x3 other=450", text);
    }

    [Fact]
    public void A_stall_with_no_span_says_so_and_other_is_never_negative()
    {
        Assert.Equal("spans=- other=300", MainThreadSpanRecorder.Format(300, []));
        Assert.Equal("spans=a:50x1 other=0", MainThreadSpanRecorder.Format(40, [new SpanTotal("a", 50, 1)]));
    }
}
