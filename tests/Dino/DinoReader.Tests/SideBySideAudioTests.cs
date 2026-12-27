using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 739 C2: the audio pack downloads beside its book. The decisions (when the audio may start, when a pack may publish, how the two ends combine) are driven with signals, never with delays.
/// </summary>
public class SideBySideAudioTests
{
    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static async Task Settle()
    {
        for (int i = 0; i < 25; i++)
        {
            await Task.Yield();
        }
    }

    // A run whose steps are gates the test opens: Fetch waits for FetchGo, Import for ImportGo, the audio install records what it saw.
    private sealed class Rig
    {
        public readonly SideBySideAudio Side;
        public readonly TaskCompletionSource FetchGo = Signal();
        public readonly TaskCompletionSource ImportGo = Signal();
        public readonly TaskCompletionSource AudioStarted = Signal();
        public readonly TaskCompletionSource AudioEnded = Signal();
        public readonly List<string> Events = [];
        public bool? SawOnShelf;
        public bool KeptPart;
        public bool ImportOk = true;
        public Exception? FetchFails;
        public Exception? AudioFails;
        public bool AcceptBeforeFetchWaits = true;
        public int WantedPacks = 1;
        public Task? AudioStillGoing; // the pack is still on its way after the book landed
        public readonly TaskCompletionSource Landed = Signal(); // the audio saw the book's landing answer
        public Action? PackSettled; // runs once the pack ended on its own
        public readonly DownloadRunState RunState = new();
        public readonly object Lock = new();

        public Rig(bool needsJudgement = false) => Side = new SideBySideAudio(needsJudgement);

        public void Note(string what)
        {
            lock (Lock)
            {
                Events.Add(what);
            }
        }

        public StoreDownloadSteps Steps() => new()
        {
            IsInstalled = () => Task.FromResult(false),
            Prepare = () =>
            {
                Side.Wants(WantedPacks);
                return Task.CompletedTask;
            },
            OnAudioCancelled = RunState.MarkAudioCancelled,
            Fetch = async () =>
            {
                if (AcceptBeforeFetchWaits)
                {
                    Side.BookAccepted(); // the server accepted the book's request: its first bytes
                }

                await FetchGo.Task;
                if (FetchFails is not null)
                {
                    throw FetchFails;
                }

                Note("fetched");
                return PictureSize.Standard;
            },
            Import = async size =>
            {
                await ImportGo.Task;
                Note("imported");
                return ImportOk;
            },
            RecordImported = _ => Note("recorded"),
            InstallPacks = () => { Note("packs-after"); return Task.CompletedTask; },
            IsExpectedFailure = ex => ex is HttpRequestException or IOException or InvalidDataException or OperationCanceledException,
            LogFailure = _ => { },
            ReportFailure = _ => { },
            RecordFailure = _ => { },
            Side = Side,
            InstallSide = InstallAsync,
        };

        private async Task InstallAsync(SideBySideAudio side, CancellationToken stop)
        {
            Note("audio-start");
            AudioStarted.TrySetResult();
            try
            {
                if (AudioFails is not null)
                {
                    throw AudioFails;
                }

                bool onShelf = await side.OnShelf.WaitAsync(stop);
                lock (Lock)
                {
                    SawOnShelf = onShelf;
                }

                Note(onShelf ? "publish" : "not-published");
                if (!onShelf)
                {
                    await Task.Delay(Timeout.InfiniteTimeSpan, stop); // an abandoned run always stops the audio next; without this wait the answer can win the race against the stop
                }

                Landed.TrySetResult();
                if (AudioStillGoing is not null)
                {
                    await AudioStillGoing.WaitAsync(stop);
                }

                side.PackSettled();
                PackSettled?.Invoke();
            }
            catch (OperationCanceledException)
            {
                lock (Lock)
                {
                    KeptPart = side.KeepPartOnStop;
                }

                Note("audio-cancelled");
                throw;
            }
            finally
            {
                AudioEnded.TrySetResult();
            }
        }

        public Task<DownloadOutcome> RunAsync(CancellationToken cancel) => StoreDownloadRun.RunAsync(Steps(), cancel);
    }

    [Fact]
    public async Task CancelAfterEveryPackEnded_LeavesTheRunDone()
    {
        using var cancel = new CancellationTokenSource();
        var rig = new Rig { PackSettled = cancel.Cancel };
        Task<DownloadOutcome> run = rig.RunAsync(cancel.Token);
        rig.FetchGo.SetResult();
        rig.ImportGo.SetResult();

        DownloadOutcome outcome = await run;

        Assert.True(cancel.IsCancellationRequested);
        Assert.Equal(DownloadEndedOutcome.Done, rig.RunState.EndedAs(outcome));
    }

    [Fact]
    public async Task CancelBeforeTheAudioStarted_MarksTheLandedRunsAudioCancelled()
    {
        using var cancel = new CancellationTokenSource();
        var rig = new Rig { AcceptBeforeFetchWaits = false };
        Task<DownloadOutcome> run = rig.RunAsync(cancel.Token);
        await Settle();

        await cancel.CancelAsync(); // too late for the book (its bytes are whole), before the audio asked for anything
        rig.FetchGo.SetResult();
        rig.ImportGo.SetResult();
        DownloadOutcome outcome = await run;

        Assert.DoesNotContain("audio-start", rig.Events);
        Assert.Equal(DownloadEndedOutcome.AudioCancelled, rig.RunState.EndedAs(outcome));
    }

    [Theory]
    [InlineData(1, DownloadEndedOutcome.AudioCancelled)]
    [InlineData(0, DownloadEndedOutcome.Done)] // nothing wanted: there was no audio to cancel
    public async Task CancelWhileThePackIsOnItsWay_MarksTheAudioCancelled_OnlyWhenOneWasWanted(int wanted, DownloadEndedOutcome ended)
    {
        using var cancel = new CancellationTokenSource();
        var rig = new Rig { WantedPacks = wanted, AudioStillGoing = Signal().Task };
        Task<DownloadOutcome> run = rig.RunAsync(cancel.Token);
        rig.FetchGo.SetResult();
        rig.ImportGo.SetResult();
        await rig.Landed.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        await cancel.CancelAsync();

        Assert.Equal(ended, rig.RunState.EndedAs(await run));
    }

    [Fact]
    public async Task BookAndAudio_RunAtTheSameTime()
    {
        var rig = new Rig();
        Task<DownloadOutcome> run = rig.RunAsync(CancellationToken.None);

        await rig.AudioStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken); // the audio is running while the book's fetch is still waiting
        Assert.False(rig.FetchGo.Task.IsCompleted);
        Assert.False(run.IsCompleted);

        rig.FetchGo.SetResult();
        rig.ImportGo.SetResult();
        Assert.Equal(DownloadOutcome.Done, await run);
        Assert.Equal(["audio-start", "fetched", "imported", "recorded", "publish"], rig.Events);
    }

    [Fact]
    public async Task Audio_WaitsForTheServersAnswerToTheBook()
    {
        var rig = new Rig { AcceptBeforeFetchWaits = false };
        Task<DownloadOutcome> run = rig.RunAsync(CancellationToken.None);

        await Settle();
        Assert.False(rig.AudioStarted.Task.IsCompleted); // a fresh purchase's 403 lag happens here: the audio has not asked for anything
        Assert.False(rig.Side.CanStart);

        rig.Side.BookAccepted();
        await rig.AudioStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        rig.FetchGo.SetResult();
        rig.ImportGo.SetResult();
        Assert.Equal(DownloadOutcome.Done, await run);
    }

    [Fact]
    public async Task Audio_InAWatchedRun_AlsoWaitsForTheSpeedJudgement()
    {
        var rig = new Rig(needsJudgement: true);
        Task<DownloadOutcome> run = rig.RunAsync(CancellationToken.None);

        await Settle();
        Assert.False(rig.AudioStarted.Task.IsCompleted); // accepted, but the watch is still measuring: the audio must not take its bandwidth
        Assert.False(rig.Side.CanStart);

        rig.Side.Judged();
        await rig.AudioStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        rig.FetchGo.SetResult();
        rig.ImportGo.SetResult();
        Assert.Equal(DownloadOutcome.Done, await run);
    }

    [Fact]
    public async Task Audio_InAWatchedRun_StartsWhenTheWatchedFetchEnds()
    {
        var rig = new Rig(needsJudgement: true);
        Task<DownloadOutcome> run = rig.RunAsync(CancellationToken.None);

        rig.FetchGo.SetResult(); // the fetch ended whole before any judgement: nothing is measured any more
        await rig.AudioStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        rig.ImportGo.SetResult();
        Assert.Equal(DownloadOutcome.Done, await run);
    }

    [Fact]
    public async Task AudioThatIsReadyFirst_PublishesOnlyAfterTheImport()
    {
        var rig = new Rig();
        Task<DownloadOutcome> run = rig.RunAsync(CancellationToken.None);
        await rig.AudioStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        rig.FetchGo.SetResult();

        await Settle();
        Assert.DoesNotContain("publish", rig.Events); // the book is fetched but not imported: the pack waits

        rig.ImportGo.SetResult();
        Assert.Equal(DownloadOutcome.Done, await run);
        Assert.True(rig.Events.IndexOf("publish") > rig.Events.IndexOf("imported"));
    }

    [Fact]
    public async Task BookFailed_PublishesNothing_AndTheRunReturnsOnlyAfterTheAudioEnded()
    {
        var rig = new Rig { FetchFails = new InvalidDataException("not a book") };
        Task<DownloadOutcome> run = rig.RunAsync(CancellationToken.None);
        await rig.AudioStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        rig.FetchGo.SetResult();

        Assert.Equal(DownloadOutcome.Failed, await run);
        Assert.True(rig.AudioEnded.Task.IsCompleted);
        Assert.False(rig.SawOnShelf ?? false); // the audio saw "not on the shelf" (or was stopped first): either way it published nothing
        Assert.DoesNotContain("publish", rig.Events);
        Assert.False(rig.KeptPart); // a bad package is not a drop: the audio's part is deleted
    }

    [Fact]
    public async Task BookDropped_StopsTheAudio_AndKeepsItsPartForAResume()
    {
        var rig = new Rig { FetchFails = new HttpRequestException("connection lost") };
        Task<DownloadOutcome> run = rig.RunAsync(CancellationToken.None);
        await rig.AudioStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        rig.FetchGo.SetResult();

        Assert.Equal(DownloadOutcome.Failed, await run);
        Assert.True(rig.AudioEnded.Task.IsCompleted);
        Assert.DoesNotContain("publish", rig.Events);
        Assert.True(rig.KeptPart);
    }

    [Fact]
    public async Task ImportRefused_PublishesNothing()
    {
        var rig = new Rig { ImportOk = false };
        Task<DownloadOutcome> run = rig.RunAsync(CancellationToken.None);
        await rig.AudioStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        rig.FetchGo.SetResult();
        rig.ImportGo.SetResult();

        Assert.Equal(DownloadOutcome.Failed, await run);
        Assert.True(rig.AudioEnded.Task.IsCompleted);
        Assert.DoesNotContain("publish", rig.Events);
        Assert.False(rig.KeptPart);
    }

    [Fact]
    public async Task CancelDuringTheBookFetch_EndsBothTasks_AndDeletesTheAudioPart()
    {
        var rig = new Rig();
        using var cancel = new CancellationTokenSource();
        Task<DownloadOutcome> run = rig.RunAsync(cancel.Token);
        await rig.AudioStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        rig.FetchFails = new OperationCanceledException(cancel.Token);
        await cancel.CancelAsync();
        rig.FetchGo.SetResult();

        Assert.Equal(DownloadOutcome.Cancelled, await run);
        Assert.True(rig.AudioEnded.Task.IsCompleted);
        Assert.DoesNotContain("publish", rig.Events);
        Assert.False(rig.KeptPart);
    }

    [Fact]
    public async Task CancelBeforeTheAudioStarted_EndsTheWaitingAudioToo()
    {
        var rig = new Rig(needsJudgement: true) { AcceptBeforeFetchWaits = false };
        using var cancel = new CancellationTokenSource();
        Task<DownloadOutcome> run = rig.RunAsync(cancel.Token);
        await Settle();

        rig.FetchFails = new OperationCanceledException(cancel.Token);
        await cancel.CancelAsync();
        rig.FetchGo.SetResult();

        Assert.Equal(DownloadOutcome.Cancelled, await run);
        Assert.False(rig.AudioStarted.Task.IsCompleted); // it never asked the server for anything
        Assert.DoesNotContain("audio-start", rig.Events);
    }

    [Fact]
    public async Task CancelAfterTheImport_KeepsTheBook_AndStopsTheAudio()
    {
        var rig = new Rig();
        using var cancel = new CancellationTokenSource();
        Task<DownloadOutcome> run = rig.RunAsync(cancel.Token);
        await rig.AudioStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        rig.FetchGo.SetResult();
        rig.ImportGo.SetResult();

        // The audio's own wait is cancelled with the run: Done, and the run returned only after the audio task ended.
        await cancel.CancelAsync();
        DownloadOutcome outcome = await run;

        Assert.Equal(DownloadOutcome.Done, outcome);
        Assert.True(rig.AudioEnded.Task.IsCompleted);
        Assert.Contains("recorded", rig.Events);
    }

    [Fact]
    public async Task AudioThatFails_NeverFailsOrDelaysTheBook()
    {
        var rig = new Rig { AudioFails = new IOException("disk full") };
        Task<DownloadOutcome> run = rig.RunAsync(CancellationToken.None);
        await rig.AudioEnded.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        rig.FetchGo.SetResult();
        rig.ImportGo.SetResult();

        Assert.Equal(DownloadOutcome.Done, await run);
        Assert.Contains("recorded", rig.Events);
    }

    [Fact]
    public async Task ABookAlreadyOnTheShelf_StartsNoAudio()
    {
        var rig = new Rig();
        StoreDownloadSteps steps = rig.Steps();
        var installed = new StoreDownloadSteps
        {
            IsInstalled = () => Task.FromResult(true),
            Prepare = steps.Prepare,
            Fetch = steps.Fetch,
            Import = steps.Import,
            RecordImported = steps.RecordImported,
            InstallPacks = steps.InstallPacks,
            IsExpectedFailure = steps.IsExpectedFailure,
            LogFailure = steps.LogFailure,
            ReportFailure = steps.ReportFailure,
            RecordFailure = steps.RecordFailure,
            Side = rig.Side,
            InstallSide = steps.InstallSide,
        };

        Assert.Equal(DownloadOutcome.Done, await StoreDownloadRun.RunAsync(installed, CancellationToken.None));
        await Settle();
        Assert.False(rig.AudioStarted.Task.IsCompleted);
    }

    [Fact]
    public async Task Abandon_WhenNothingWasStarted_ReturnsAtOnce()
    {
        var side = new SideBySideAudio(false);

        await side.AbandonAsync(keepAudioPart: false);

        Assert.False(await side.OnShelf);
    }

    [Fact]
    public void Watch_SaysDecidedOnce_OnlyFromTheCheckTimeOn()
    {
        TimeSpan now = TimeSpan.Zero;
        int decided = 0;
        using var watch = new SlowLinkWatch(CancellationToken.None, 1_000_000, TimeSpan.FromSeconds(3), () => now, cancelOnSlow: false, onDecided: () => decided++);

        now = TimeSpan.FromSeconds(1);
        watch.Observe(10);
        Assert.Equal(0, decided); // before the check time a progress tick does not judge at all

        now = TimeSpan.FromSeconds(4);
        watch.Observe(500_000);
        watch.Observe(600_000);
        Assert.Equal(1, decided);
    }

    [Theory]
    [InlineData(true, 0)] // a switch to the quick package: the audio must not start beside it on the slow link
    [InlineData(false, 1)] // slow, but the download goes on: the verdict is in
    public void Watch_ASlowVerdict_ReleasesTheAudioOnlyWhenTheDownloadGoesOn(bool cancelOnSlow, int expectedDecided)
    {
        TimeSpan now = TimeSpan.Zero;
        int decided = 0;
        using var watch = new SlowLinkWatch(CancellationToken.None, 100_000_000, TimeSpan.FromSeconds(3), () => now, cancelOnSlow: cancelOnSlow, onDecided: () => decided++);

        now = TimeSpan.FromSeconds(4);
        watch.Observe(1_000); // far too slow for 100 MB

        Assert.True(watch.Slow);
        Assert.Equal(expectedDecided, decided);
    }

    [Fact]
    public async Task QuickRun_SaysDecided_WhenTheWatchedFetchEnds_ButNotWhenItFails()
    {
        var item = new StoreItem("b", "B", "en", 1, 1, null, null, null, "/d", Bytes: 100);
        int decided = 0;

        await FirstBookQuickRun.RunAsync(item, PictureSize.Standard, mayGoQuick: true, CancellationToken.None, (_, _) => Task.FromResult(PictureSize.Standard), _ => Task.FromResult(PictureSize.Quick), decided: () => decided++);
        Assert.Equal(1, decided);

        await Assert.ThrowsAsync<HttpRequestException>(() => FirstBookQuickRun.RunAsync(item, PictureSize.Standard, true, CancellationToken.None, (_, _) => throw new HttpRequestException("403"), _ => Task.FromResult(PictureSize.Quick), decided: () => decided++));
        Assert.Equal(1, decided); // a failed attempt (a purchase refusal retried later) judged nothing
    }

    [Fact]
    public void Progress_DoesNotJumpUp_WhenAudioBytesArriveBeforeTheBookStarted_AndNeverGoesBack()
    {
        var seen = new List<double>();
        var summed = new SummedProgress(new SyncProgress<double>(seen.Add), packBytesListed: 1000);

        summed.Pack(900); // the audio ran ahead of the book
        Assert.DoesNotContain(seen, value => value > 0);

        summed.Book(10, 1000);
        summed.Pack(950);
        summed.PackEnded();
        summed.Book(500, 1000);

        Assert.Equal(seen.OrderBy(v => v), seen);
        Assert.True(seen[^1] <= 1);
    }

    [Fact]
    public void BookStarted_IsToldOnce_WithTheFirstBodyBytes()
    {
        int told = 0;
        var summed = new SummedProgress(new SyncProgress<double>(_ => { }), 0);
        summed.WhenBookStarts(() => told++);

        summed.Book(0, 100);
        Assert.Equal(0, told);
        summed.Book(10, 100);
        summed.Book(20, 100);

        Assert.Equal(1, told);
    }

    [Fact]
    public void Stage_StaysBook_UntilTheImport()
    {
        var state = new DownloadRunState();

        Assert.Equal(DownloadCancelStage.Book, state.StageNow(false)); // audio is running beside the book, the stage is still the book's
        state.BeginAudio(); // called after the import
        Assert.Equal(DownloadCancelStage.Audio, state.StageNow(false));
    }
}
