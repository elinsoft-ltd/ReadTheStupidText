using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;

namespace ReadTheStupidText.Tests;

/// <summary>Slice 554: <see cref="BackgroundWorkRunner"/> reports a failure once with its area, never a cancel, and WhenIdleAsync waits for all.</summary>
public class BackgroundWorkTests
{
    private sealed class RecordingSink : IFallbackSink
    {
        public List<(string Area, string Reason)> Reports { get; } = [];

        public void Report(string area, string reason, string? language = null)
        {
            lock (Reports)
            {
                Reports.Add((area, reason));
            }
        }
    }

    [Fact]
    public async Task Failure_IsReportedOnceWithItsAreaAndReason()
    {
        var sink = new RecordingSink();
        var runner = new BackgroundWorkRunner(sink);

        await runner.Run(FallbackArea.Store, () => throw new InvalidOperationException("boom"), FallbackReason.UpdateCheckFailed);
        await runner.Run(FallbackArea.Pack, async () =>
        {
            await Task.Yield();
            throw new IOException("late");
        }, FallbackReason.PackSyncFailed);
        await runner.WhenIdleAsync();

        Assert.Equal([(FallbackArea.Store, FallbackReason.UpdateCheckFailed), (FallbackArea.Pack, FallbackReason.PackSyncFailed)], sink.Reports);
    }

    [Fact]
    public async Task Failure_WithNoReasonGiven_IsReportedAsBackgroundFailed()
    {
        var sink = new RecordingSink();
        var runner = new BackgroundWorkRunner(sink);

        await runner.Run(FallbackArea.Ui, () => throw new InvalidOperationException("boom"));
        await runner.WhenIdleAsync();

        Assert.Equal([(FallbackArea.Ui, "background_failed")], sink.Reports);
        Assert.Contains(FallbackReason.BackgroundFailed, FallbackReason.All);
    }

    [Fact]
    public async Task Cancel_IsNotAFailure()
    {
        var sink = new RecordingSink();
        var runner = new BackgroundWorkRunner(sink);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await runner.Run(FallbackArea.Store, () => Task.Delay(Timeout.Infinite, cts.Token), FallbackReason.UpdateCheckFailed);
        await runner.Run(FallbackArea.Store, () => throw new OperationCanceledException(), FallbackReason.UpdateCheckFailed);

        Assert.Empty(sink.Reports);
    }

    [Fact]
    public async Task HttpTimeout_IsAFailure_NotACancel()
    {
        var sink = new RecordingSink();
        var runner = new BackgroundWorkRunner(sink);

        await runner.Run(FallbackArea.Config, () => throw new TaskCanceledException("timed out", new TimeoutException()), FallbackReason.ConfigDefault);

        Assert.Equal([(FallbackArea.Config, FallbackReason.ConfigDefault)], sink.Reports);
    }

    [Fact]
    public async Task CancelWithAGivenToken_IsAFailureOnlyWhenThatTokenWasNotCancelled()
    {
        var sink = new RecordingSink();
        var runner = new BackgroundWorkRunner(sink);
        using var cts = new CancellationTokenSource();

        await runner.RunCancellable(FallbackArea.Config, () => throw new TaskCanceledException(), FallbackReason.ConfigDefault, cts.Token);
        Assert.Single(sink.Reports);

        cts.Cancel();
        await runner.RunCancellable(FallbackArea.Config, () => throw new TaskCanceledException(), FallbackReason.ConfigDefault, cts.Token);
        Assert.Single(sink.Reports);
    }

    [Fact]
    public async Task FailureBeforeTheSinkExists_IsReportedWhenItArrives()
    {
        var runner = new BackgroundWorkRunner(null);
        await runner.Run(FallbackArea.Config, () => throw new InvalidOperationException("early"), FallbackReason.ConfigDefault);

        var sink = new RecordingSink();
        runner.UseSink(sink);

        Assert.Equal([(FallbackArea.Config, FallbackReason.ConfigDefault)], sink.Reports);
    }

    [Fact]
    public async Task WhenIdleAsync_WaitsForEveryRunningTask()
    {
        var runner = new BackgroundWorkRunner(new RecordingSink());
        var gate = new TaskCompletionSource();
        var finished = 0;
        _ = runner.Run(FallbackArea.Ui, async () => { await gate.Task; Interlocked.Increment(ref finished); }, FallbackReason.TapFailed);
        _ = runner.Run(FallbackArea.Ui, async () => { await gate.Task; Interlocked.Increment(ref finished); }, FallbackReason.TapFailed);

        var idle = runner.WhenIdleAsync();
        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.False(idle.IsCompleted);

        gate.SetResult();
        await idle;

        Assert.Equal(2, Volatile.Read(ref finished));
    }

    [Fact]
    public async Task WhenIdleAsync_WithNothingRunning_ReturnsAtOnce()
    {
        await new BackgroundWorkRunner(new RecordingSink()).WhenIdleAsync();
    }

    [Fact]
    public async Task WorkStartedWhileWaiting_IsAlsoWaitedFor()
    {
        var runner = new BackgroundWorkRunner(new RecordingSink());
        var second = false;
        _ = runner.Run(FallbackArea.Ui, async () =>
        {
            await Task.Yield();
            _ = runner.Run(FallbackArea.Ui, async () => { await Task.Delay(30); second = true; }, FallbackReason.TapFailed);
        }, FallbackReason.TapFailed);

        await runner.WhenIdleAsync();

        Assert.True(second);
    }

    [Fact]
    public async Task Work_StartsOnTheCallersThreadUntilItsFirstAwait()
    {
        var runner = new BackgroundWorkRunner(new RecordingSink());
        var started = false;
        var task = runner.Run(FallbackArea.Ui, async () => { started = true; await Task.Yield(); }, FallbackReason.TapFailed);

        Assert.True(started);
        await task;
    }

    [Fact]
    public async Task ThrowingSink_DoesNotFailTheCaller()
    {
        var runner = new BackgroundWorkRunner(new ThrowingSink());

        await runner.Run(FallbackArea.Ui, () => throw new InvalidOperationException(), FallbackReason.TapFailed);
    }

    private sealed class ThrowingSink : IFallbackSink
    {
        public void Report(string area, string reason, string? language = null) => throw new InvalidOperationException("sink");
    }
}
