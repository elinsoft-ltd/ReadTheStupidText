using DinoReader.Core;

namespace DinoReader.Tests;

public class StoreDownloadStagesTests
{
    [Fact]
    public void Names_AreTheFiveClosedOnes()
    {
        string[] names = Enum.GetValues<StoreDownloadStage>().Select(StoreDownloadStages.NameOf).ToArray();
        Assert.Equal(["purchase_check", "book_fetch", "book_import", "audio_fetch", "audio_unpack"], names);
    }

    [Fact]
    public void Line_HasWholeMillisecondsAndNothingElse()
    {
        Assert.Equal("[StoreTime] stage=book_fetch ms=1234", StoreDownloadStages.Line("book_fetch", TimeSpan.FromMilliseconds(1234.9)));
        Assert.Equal("[StoreTime] stage=total ms=0", StoreDownloadStages.Line(StoreDownloadStages.TotalName, TimeSpan.Zero));
    }

    [Fact]
    public async Task TimeAsync_ReportsOnceAndReturnsTheResult()
    {
        var seen = new List<(StoreDownloadStage, TimeSpan)>();
        int result = await StoreDownloadStages.TimeAsync(StoreDownloadStage.BookImport, async () => { await Task.Delay(20); return 7; }, (s, t) => seen.Add((s, t)));
        Assert.Equal(7, result);
        (StoreDownloadStage stage, TimeSpan elapsed) = Assert.Single(seen);
        Assert.Equal(StoreDownloadStage.BookImport, stage);
        Assert.True(elapsed >= TimeSpan.FromMilliseconds(10));
    }

    [Fact]
    public async Task TimeAsync_Plain_ReportsOnce()
    {
        int calls = 0;
        await StoreDownloadStages.TimeAsync(StoreDownloadStage.PurchaseCheck, () => Task.CompletedTask, (_, _) => calls++);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task TimeAsync_Failure_PassesTheSameExceptionAndReportsNothing()
    {
        int calls = 0;
        var boom = new InvalidOperationException("x");
        var caught = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            StoreDownloadStages.TimeAsync<int>(StoreDownloadStage.BookFetch, () => throw boom, (_, _) => calls++));
        Assert.Same(boom, caught);
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task TimeAsync_Cancelled_StaysCancelledAndReportsNothing()
    {
        int calls = 0;
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            StoreDownloadStages.TimeAsync(StoreDownloadStage.AudioFetch, () => Task.Delay(Timeout.Infinite, cts.Token), (_, _) => calls++));
        Assert.Equal(0, calls);
    }

    [Fact]
    public void ReportAfterStart_GivesNonNegativeElapsed()
    {
        TimeSpan seen = TimeSpan.MinValue;
        long started = StoreDownloadStages.Start();
        StoreDownloadStages.Report(StoreDownloadStage.AudioUnpack, started, (_, t) => seen = t);
        Assert.True(seen >= TimeSpan.Zero);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void SinkFor_logs_every_run_but_counts_only_a_run_the_user_started(bool userStarted, int counts)
    {
        int logs = 0, counted = 0;
        Action<StoreDownloadStage, TimeSpan> sink = StoreDownloadStages.SinkFor(userStarted, (_, _) => logs++, (_, _) => counted++);

        sink(StoreDownloadStage.BookFetch, TimeSpan.FromSeconds(1));

        Assert.Equal((1, counts), (logs, counted));
    }
}
