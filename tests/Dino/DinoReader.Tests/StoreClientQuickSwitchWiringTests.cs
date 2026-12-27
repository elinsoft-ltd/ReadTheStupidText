using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>
/// Slice 626 item 2: the HasQuick + SlowLinkWatch wiring of <c>StoreClient.FetchBookPackageRetryingLagAsync</c> / <c>FetchBookPackageWithSwitchAsync</c>.
/// StoreClient lives in the MAUI app project (not reachable from here), so its decisions were moved into <see cref="FirstBookQuickRun"/> (DinoReader.Core), which StoreClient calls and this test calls
/// with the download replaced by a callback that reports bytes and then waits (or finishes) under the watch's token. A change to the wiring (gate, watch size, watch token, catch filter) fails here.
/// </summary>
public sealed class StoreClientQuickSwitchWiringTests
{
    private const long StandardBytes = 4_140_000;
    private const long HdBytes = 40_000_000;
    private static readonly TimeSpan Check = TimeSpan.FromMilliseconds(40);
    private const double BytesPerSecond = 2_500_000;

    private enum Landed { StandardKept, QuickSwitched, Cancelled }

    private static StoreItem Item(string? quickUrl, long? listedBytes = null, long? bytes = StandardBytes, long? hdBytes = null) =>
        new("lion", "The Lion and the Mouse", "en", 1, 1, null, null, null, "/d", Bytes: bytes, ListedBytes: listedBytes, QuickDownloadUrl: quickUrl, QuickBytes: quickUrl is null ? null : 1_500_000, HdBytes: hdBytes);

    private static async Task<(Landed Landed, bool Watched)> RunAsync(StoreItem item, PictureSize size, bool allowQuick, CancellationToken cancel, Func<SlowLinkWatch?, CancellationToken, Task> download, TimeSpan? checkAfter = null)
    {
        bool watched = false;
        try
        {
            PictureSize result = await FirstBookQuickRun.RunAsync(item, size, FirstBookQuickRun.MayGoQuick(allowQuick, item), cancel,
                async (watch, token) =>
                {
                    watched = watch is not null;
                    await download(watch, token);
                    return size;
                },
                _ => Task.FromResult(PictureSize.Quick),
                checkAfter: checkAfter ?? Check);
            return (result == PictureSize.Quick ? Landed.QuickSwitched : Landed.StandardKept, watched);
        }
        catch (OperationCanceledException)
        {
            return (Landed.Cancelled, watched);
        }
    }

    private static Func<SlowLinkWatch?, CancellationToken, Task> Stalled(long bytesSoFar) => async (watch, token) =>
    {
        watch?.Observe(bytesSoFar); // far too slow for the listed size
        await Task.Delay(TimeSpan.FromSeconds(10), token);
    };

    [Fact]
    public async Task SlowFirstBookWithAQuickPackage_SwitchesToQuick()
    {
        var (landed, watched) = await RunAsync(Item("/d?quick"), PictureSize.Standard, allowQuick: true, CancellationToken.None, Stalled(1_000));

        Assert.True(watched);
        Assert.Equal(Landed.QuickSwitched, landed);
    }

    [Theory]
    [InlineData(false, "/d?quick")] // not a first-book download: allowQuick is off
    [InlineData(true, null)] // the store lists no quick package: HasQuick is false
    [InlineData(true, " ")]
    public async Task NoQuickAllowedOrListed_NoWatchIsStarted_AndNeverSwitches(bool allowQuick, string? quickUrl)
    {
        var (landed, watched) = await RunAsync(Item(quickUrl), PictureSize.Standard, allowQuick, CancellationToken.None, (_, _) => Task.Delay(Check * 3)); // as slow as the switching case, but nothing is watching

        Assert.False(watched);
        Assert.Equal(Landed.StandardKept, landed);
    }

    [Fact]
    public async Task AFastDownload_IsKept_EvenWithAQuickPackage()
    {
        var (landed, _) = await RunAsync(Item("/d?quick"), PictureSize.Standard, allowQuick: true, CancellationToken.None, async (watch, token) =>
        {
            watch!.Observe(StandardBytes); // everything is already here when the check time comes
            await Task.Delay(Check * 3, token);
        });

        Assert.Equal(Landed.StandardKept, landed);
    }

    [Fact]
    public async Task TheGrownUpsOwnCancel_IsNotASwitch()
    {
        // No timing: the watch's check is far away, so only the grown-up's cancel, sent by a signal once the download has begun, can end the run (Slice 704 A3; it was a 5 ms timer against a 40 ms check and failed under load).
        using var caller = new CancellationTokenSource();
        var started = new TaskCompletionSource();

        Task<(Landed Landed, bool Watched)> run = RunAsync(Item("/d?quick"), PictureSize.Standard, allowQuick: true, caller.Token, async (watch, token) =>
        {
            watch?.Observe(1_000); // far too slow for the listed size, were the check ever to come
            started.SetResult();
            await Task.Delay(Timeout.Infinite, token);
        }, checkAfter: TimeSpan.FromMinutes(5));
        await started.Task;
        caller.Cancel();

        Assert.Equal(Landed.Cancelled, (await run).Landed);
    }

    [Fact]
    public async Task TheDownloadIsHandedTheWatchsToken_SoTheWatchCanCancelIt()
    {
        bool linked = false, notTheCallers = false;
        using var caller = new CancellationTokenSource();

        await RunAsync(Item("/d?quick"), PictureSize.Standard, allowQuick: true, caller.Token, (_, token) =>
        {
            notTheCallers = token != caller.Token; // the watch must be able to cancel it
            caller.Cancel();
            linked = token.IsCancellationRequested; // and the grown-up's cancel still reaches it
            return Task.CompletedTask;
        });

        Assert.True(notTheCallers);
        Assert.True(linked);
    }

    [Theory]
    [InlineData(PictureSize.Standard)]
    [InlineData(PictureSize.High)]
    public async Task TheWatchIsSizedByThePackageFetched_NotByTheRewrittenListedBytes(PictureSize size) // Slice 474 item 1
    {
        // the first-books list rewrote Bytes to the size line of the pack this device fetches; the watch is sized by BytesFor(size), not by Bytes.
        // 100 kB in 40 ms is 2.5 MB/s: the right total leaves about 1.6 s (kept) for 4.14 MB, a wrong 40 MB total about 16 s (switch). Standard: Bytes is 40 MB (wrong), ListedBytes 4.14 MB (right). High: Bytes is 4.14 MB (wrong), HdBytes 40 MB (right: judged slow).
        StoreItem shown = size == PictureSize.Standard
            ? Item("/d?quick", listedBytes: StandardBytes, bytes: HdBytes)
            : Item("/d?quick", listedBytes: StandardBytes, bytes: StandardBytes, hdBytes: HdBytes);
        Landed expected = size == PictureSize.Standard ? Landed.StandardKept : Landed.QuickSwitched;

        // Slice 654 item 11: the bytes follow the real elapsed time (2.5 MB/s), so a delay that runs late on a busy machine cannot change the measured speed (a fixed 100 kB after a late delay read as slow and switched Standard).
        var (landed, _) = await RunAsync(shown, size, allowQuick: true, CancellationToken.None, async (watch, token) =>
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (clock.Elapsed < Check * 6)
            {
                watch!.Observe((long)(clock.Elapsed.TotalSeconds * BytesPerSecond));
                await Task.Delay(TimeSpan.FromMilliseconds(5), token);
            }
        });

        Assert.Equal(expected, landed);
    }
}
