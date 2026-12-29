using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 739 part A: progress reaches the row only when the whole percentage changes, a progress step is told apart from a state change, the body reader never goes back to a captured context,.</summary>
public class StoreDownloadSpeedTests
{
    private sealed class Counting : IProgress<double>
    {
        public List<double> Seen { get; } = [];

        public void Report(double value) => Seen.Add(value);
    }

    [Fact]
    public void Thousands_of_small_reads_make_at_most_101_reports()
    {
        var inner = new Counting();
        var gate = new PercentGate(inner);
        const int reads = 50_000;
        for (int i = 1; i <= reads; i++)
        {
            gate.Report((double)i / reads);
        }

        Assert.InRange(inner.Seen.Count, 1, 101);
        Assert.Equal(1.0, inner.Seen[^1]);
        Assert.Equal(inner.Seen.Count, inner.Seen.Select(PercentGate.PercentOf).Distinct().Count());
    }

    [Fact]
    public void The_same_whole_percent_is_not_reported_twice_and_a_new_one_is_reported_even_when_it_goes_down()
    {
        var inner = new Counting();
        var gate = new PercentGate(inner);
        gate.Report(0.501);
        gate.Report(0.509);
        gate.Report(0.52);
        gate.Report(0.10);

        Assert.Equal([0.501, 0.52, 0.10], inner.Seen);
    }

    [Fact]
    public void The_gate_counts_a_percent_the_way_the_rows_text_does()
    {
        Assert.Equal(0, PercentGate.PercentOf(-1));
        Assert.Equal(99, PercentGate.PercentOf(0.999));
        Assert.Equal(100, PercentGate.PercentOf(7));
    }

    [Theory]
    [InlineData("Progress")]
    [InlineData("ProgressText")]
    [InlineData("ProgressHint")]
    [InlineData("CardDescription")]
    public void The_four_names_of_a_progress_step_need_no_full_redraw(string name) => Assert.True(StoreRowChange.IsProgressOnly(name));

    [Theory]
    [InlineData("IsDownloading")]
    [InlineData("IsWaitingForStore")]
    [InlineData("Cover")]
    [InlineData("Error")]
    [InlineData("IsGet")]
    [InlineData("EdgeBrush")]
    [InlineData("")]
    [InlineData(null)]
    public void Every_other_change_is_a_full_redraw(string? name) => Assert.False(StoreRowChange.IsProgressOnly(name));

    [Fact]
    public void A_card_steps_only_while_it_shows_the_progress_label_of_a_row_that_still_downloads()
    {
        Assert.False(StoreRowChange.CardNeedsFullRedraw(rowDownloading: true, progressLabelShown: true));
        Assert.True(StoreRowChange.CardNeedsFullRedraw(rowDownloading: true, progressLabelShown: false)); // Get was just tapped
        Assert.True(StoreRowChange.CardNeedsFullRedraw(rowDownloading: false, progressLabelShown: true)); // the download ended
    }

    private sealed class ForgetfulContext : SynchronizationContext
    {
        public int Posts;

        public override void Post(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref Posts);
            ThreadPool.QueueUserWorkItem(_ => d(state));
        }
    }

    private sealed class YieldingBody(int chunks) : Stream
    {
        private int _sent;

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancel = default)
        {
            await Task.Delay(1, cancel).ConfigureAwait(false);
            if (_sent++ == chunks)
            {
                return 0;
            }

            buffer.Span[..1].Fill(1);
            return 1;
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    [Fact]
    public async Task The_body_reader_does_not_resume_on_the_context_it_was_started_from()
    {
        var context = new ForgetfulContext();
        SynchronizationContext? before = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            long total = 0;
            int postsInsideTheLoop = 0;
            await StoreBodyReader.CopyAsync(new YieldingBody(8), 1000, 16, (chunk, _) => Task.CompletedTask, done => { total = done; postsInsideTheLoop = context.Posts; }, CancellationToken.None);
            Assert.Equal(8, total);
            Assert.Equal(0, postsInsideTheLoop); // a main-thread caller would have been posted to after every read; only this test's own await returns to the context
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(before);
        }
    }
}
