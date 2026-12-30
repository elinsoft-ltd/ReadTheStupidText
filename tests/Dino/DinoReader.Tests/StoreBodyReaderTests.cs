using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 577: the store's body-read loops and the lag retry, driven by fake streams and a fake fetch through the download run: a stalled part, a wrong size, offline, a retry that succeeds.</summary>
public class StoreBodyReaderTests
{
    private const int Buffer = 64;

    /// <summary>A body that hands out its chunks, each after a pause, then either ends or never answers again.</summary>
    private sealed class FakeBody(int chunks, int chunkBytes, TimeSpan pause, bool hangAtEnd) : Stream
    {
        private int _sent;

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancel = default)
        {
            if (_sent == chunks)
            {
                if (hangAtEnd)
                {
                    await Task.Delay(Timeout.Infinite, cancel);
                }

                return 0;
            }

            await Task.Delay(pause, cancel);
            _sent++;
            int n = Math.Min(chunkBytes, buffer.Length);
            buffer.Span[..n].Fill(65);
            return n;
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

    private static StoreDownloadSteps StepsFor(Func<Task<PictureSize>> fetch, List<Exception> reported) => new()
    {
        IsInstalled = () => Task.FromResult(false),
        Prepare = () => Task.CompletedTask,
        Fetch = fetch,
        Import = _ => Task.FromResult(true),
        RecordImported = _ => { },
        InstallPacks = () => Task.CompletedTask,
        IsExpectedFailure = ex => ex is HttpRequestException or IOException or OperationCanceledException,
        LogFailure = _ => { },
        ReportFailure = reported.Add,
        RecordFailure = _ => { },
    };

    // The fetch the app runs: the lag retry around one stall-guarded, capped copy (the stall timer restarts after every chunk, as in StoreClient.CopyCappedAsync).
    private static async Task<PictureSize> CopyWithStallTimerAsync(Stream body, long cap, TimeSpan stallTimeout, List<long> written, CancellationToken caller)
    {
        using var stall = CancellationTokenSource.CreateLinkedTokenSource(caller);
        stall.CancelAfter(stallTimeout);
        await StoreBodyReader.CopyAsync(body, cap, Buffer, (chunk, _) => { written.Add(chunk.Length); return Task.CompletedTask; }, _ => stall.CancelAfter(stallTimeout), stall.Token);
        return PictureSize.Standard;
    }

    [Fact]
    public async Task AStalledPart_FailsTheRun_AsAStallNotACancel_AfterTheBytesThatDidArrive()
    {
        var written = new List<long>();
        var reported = new List<Exception>();
        Exception? seen = null;
        var steps = StepsFor(async () =>
        {
            try
            {
                return await CopyWithStallTimerAsync(new FakeBody(2, 10, TimeSpan.Zero, hangAtEnd: true), 1000, TimeSpan.FromMilliseconds(150), written, CancellationToken.None);
            }
            catch (Exception ex)
            {
                seen = ex;
                throw;
            }
        }, reported);

        Assert.Equal(DownloadOutcome.Failed, await StoreDownloadRun.RunAsync(steps, CancellationToken.None));
        Assert.Equal(2, written.Count);
        Assert.NotNull(seen);
        Assert.True(StoreDownloadRun.IsStall(seen!, callerCancelled: false));
        Assert.Single(reported);
    }

    [Fact]
    public async Task EveryChunk_IsFollowedByARestartWithTheBytesSoFar_SoABodyOfAnyLengthIsNoStall() // Slice 780: renamed, the test checks the byte counts given to chunkDone, not a timer
    {
        var written = new List<long>();
        var restartedAt = new List<long>();

        // Slice 769 A5: no real clock. The stall timer is whatever the caller restarts in chunkDone, so the property is that it restarts after every chunk, with the bytes so far:
        // a body of any total length is no stall while each chunk is followed by a restart (the earlier version raced 60 ms pauses against a 300 ms timer and failed once on a loaded host).
        await StoreBodyReader.CopyAsync(new FakeBody(8, 10, TimeSpan.Zero, hangAtEnd: false), 1000, Buffer, (chunk, _) => { written.Add(chunk.Length); return Task.CompletedTask; }, restartedAt.Add, CancellationToken.None);

        Assert.Equal(8, written.Count);
        Assert.Equal([10L, 20, 30, 40, 50, 60, 70, 80], restartedAt);
    }

    [Fact]
    public async Task ACancelByTheCaller_IsNotAStall()
    {
        using var caller = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        var ex = await Record.ExceptionAsync(() => CopyWithStallTimerAsync(new FakeBody(0, 10, TimeSpan.Zero, hangAtEnd: true), 1000, TimeSpan.FromSeconds(30), [], caller.Token));

        Assert.IsAssignableFrom<OperationCanceledException>(ex);
        Assert.False(StoreDownloadRun.IsStall(ex!, callerCancelled: true));
    }

    [Fact]
    public async Task ABodyBiggerThanTheCap_FailsTheRun_AndStopsWritingAtTheCap()
    {
        var written = new List<long>();
        var reported = new List<Exception>();
        var steps = StepsFor(() => CopyWithStallTimerAsync(new FakeBody(10, 64, TimeSpan.Zero, hangAtEnd: false), 200, TimeSpan.FromSeconds(30), written, CancellationToken.None), reported);

        Assert.Equal(DownloadOutcome.Failed, await StoreDownloadRun.RunAsync(steps, CancellationToken.None));
        Assert.Equal(3, written.Count); // 3 x 64 = 192 fits; the 4th chunk (256) is over 200 and is never written
        Assert.Equal(StoreDownloadRun.TooLargeMessage, Assert.IsType<IOException>(Assert.Single(reported)).Message);
    }

    [Fact]
    public async Task ABodyExactlyAtTheCap_IsCopiedWhole()
    {
        var written = new List<long>();

        await CopyWithStallTimerAsync(new FakeBody(2, 50, TimeSpan.Zero, hangAtEnd: false), 100, TimeSpan.FromSeconds(30), written, CancellationToken.None);

        Assert.Equal(2, written.Count);
    }

    [Fact]
    public async Task AListBiggerThanTheCap_FailsWithTheListMessage_AndASmallOneIsRead()
    {
        var ex = await Assert.ThrowsAsync<IOException>(() => StoreBodyReader.ReadTextAsync(new FakeBody(5, 64, TimeSpan.Zero, hangAtEnd: false), 100, Buffer, "list too big", CancellationToken.None));
        Assert.Equal("list too big", ex.Message);

        string text = await StoreBodyReader.ReadTextAsync(new FakeBody(2, 10, TimeSpan.Zero, hangAtEnd: false), 100, Buffer, "list too big", CancellationToken.None);
        Assert.Equal(new string('A', 20), text);
    }

    [Fact]
    public void ADeclaredSizeOverTheCap_FailsBeforeAnyBodyIsRead_ButAnUnknownSizePasses()
    {
        Assert.Equal(StoreDownloadRun.TooLargeMessage, Assert.Throws<IOException>(() => StoreDownloadRun.ThrowIfOverCap(101, 100)).Message);
        StoreDownloadRun.ThrowIfOverCap(100, 100);
        StoreDownloadRun.ThrowIfOverCap(null, 100);
    }

    [Fact]
    public async Task Offline_FailsTheRun_WithoutALagRetry()
    {
        int attempts = 0;
        var reported = new List<Exception>();
        var steps = StepsFor(() => PurchaseLagRetry.RunAsync<PictureSize>(
            () => { attempts++; throw new HttpRequestException("no route"); },
            ex => false, // a 403 is the only lag; no connection is not
            (_, _) => Task.CompletedTask,
            _ => { },
            CancellationToken.None), reported);

        Assert.Equal(DownloadOutcome.Failed, await StoreDownloadRun.RunAsync(steps, CancellationToken.None));
        Assert.Equal(1, attempts);
        Assert.Single(reported);
    }

    [Fact]
    public async Task ARetryThatSucceeds_CopiesTheBodyOnTheSecondTry_AndTheRunIsDone()
    {
        int attempts = 0;
        var written = new List<long>();
        var waiting = new List<bool>();
        var steps = StepsFor(() => PurchaseLagRetry.RunAsync(
            () => ++attempts == 1
                ? throw new HttpRequestException("403")
                : CopyWithStallTimerAsync(new FakeBody(2, 10, TimeSpan.Zero, hangAtEnd: false), 1000, TimeSpan.FromSeconds(30), written, CancellationToken.None),
            ex => ex is HttpRequestException,
            (_, _) => Task.CompletedTask,
            waiting.Add,
            CancellationToken.None), []);

        Assert.Equal(DownloadOutcome.Done, await StoreDownloadRun.RunAsync(steps, CancellationToken.None));
        Assert.Equal(2, attempts);
        Assert.Equal(2, written.Count);
        Assert.Equal([true, false], waiting);
    }
}
