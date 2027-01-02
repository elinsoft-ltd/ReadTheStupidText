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
    private static readonly TimeSpan FarCheck = TimeSpan.FromSeconds(60); // Slice 840 F: the real timer of a watch with this check time never fires in a test
    private static readonly TimeSpan JudgedAt = FarCheck; // what the fake clock reads at the one Observe
    private const long ReceivedBytes = 4_000_000;

    private enum Landed { StandardKept, QuickSwitched, Cancelled }

    private static StoreItem Item(string? quickUrl, long? listedBytes = null, long? bytes = StandardBytes, long? hdBytes = null) =>
        new("lion", "The Lion and the Mouse", "en", 1, 1, null, null, null, "/d", Bytes: bytes, ListedBytes: listedBytes, QuickDownloadUrl: quickUrl, QuickBytes: quickUrl is null ? null : 1_500_000, HdBytes: hdBytes);

    private static async Task<(Landed Landed, bool Watched)> RunAsync(StoreItem item, PictureSize size, bool allowQuick, CancellationToken cancel, Func<SlowLinkWatch?, CancellationToken, Task> download, TimeSpan? checkAfter = null, Func<TimeSpan>? clock = null)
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
                checkAfter: checkAfter ?? Check, clock: clock);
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
        // Slice 840 F: the same fake clock as below, so the real 40 ms timer cannot judge (zero bytes, a switch) before this callback has run on a loaded machine.
        TimeSpan now = TimeSpan.Zero;
        var (landed, _) = await RunAsync(Item("/d?quick"), PictureSize.Standard, allowQuick: true, CancellationToken.None, async (watch, token) =>
        {
            now = JudgedAt;
            watch!.Observe(StandardBytes); // everything is already here when the check time comes
            await Task.Delay(Check * 3, token);
        }, checkAfter: FarCheck, clock: () => now);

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
        // Slice 840 F: no real time is involved. The watch's real timer is set a minute away (it never fires) and a fake clock reads 60 s when one byte count is fed, so the one judgement is made by that Observe:
        // 4,000,000 bytes in 60 s is 66.7 kB/s: the right total (4.14 MB) leaves about 2.1 s (keep), a wrong 40 MB total about 540 s (switch). Standard: Bytes is 40 MB (wrong), ListedBytes 4.14 MB (right). High: Bytes is 4.14 MB (wrong), HdBytes 40 MB (right: judged slow).
        Assert.Equal(FirstBookChoice.Keep, FirstBookSwitch.Decide(ReceivedBytes, JudgedAt, StandardBytes, FarCheck));
        Assert.Equal(FirstBookChoice.Switch, FirstBookSwitch.Decide(ReceivedBytes, JudgedAt, HdBytes, FarCheck));
        StoreItem shown = size == PictureSize.Standard
            ? Item("/d?quick", listedBytes: StandardBytes, bytes: HdBytes)
            : Item("/d?quick", listedBytes: StandardBytes, bytes: StandardBytes, hdBytes: HdBytes);
        Landed expected = size == PictureSize.Standard ? Landed.StandardKept : Landed.QuickSwitched;

        // Slice 654 item 11 made the bytes follow real time; the real 40 ms timer could still judge before a late loop fed any (Slice 840 F, shown with a 100 ms loop delay: Standard switched). Now nothing waits on the clock.
        TimeSpan now = TimeSpan.Zero;
        var (landed, _) = await RunAsync(shown, size, allowQuick: true, CancellationToken.None, async (watch, token) =>
        {
            now = JudgedAt; // the check time has come, by the fake clock
            watch!.Observe(ReceivedBytes); // the one judgement: keep ends this callback, a switch cancels the token and the delay throws
            await Task.Delay(Check, token);
        }, checkAfter: FarCheck, clock: () => now);

        Assert.Equal(expected, landed);
    }
}
