using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using UsageBuckets = Sirous.Reading.Application.Usage.UsageBuckets;
using UsageWaitStage = Sirous.Reading.Application.Usage.UsageWaitStage;

namespace DinoReader.Tests;

// Slice 720 part C: a read that starts while its book's sound pack is queued or downloading waits for it, and nothing leaves that wait hanging.
public sealed class AudioPackWaitTests : IDisposable
{
    private const string Book = "0123456789abcdef0123456789abcdef";
    private const string OtherBook = "fedcba9876543210fedcba9876543210";
    private const string Language = "fa";
    private const string Line = "یک متن";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "dino-pack-wait-test-" + Guid.NewGuid().ToString("N"));
    private readonly List<PackWaitLook> _shown = [];

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    private static PackWaitLook Coming(int percent = 0, string subject = "book/fa") => new(subject, OnItsWay: true, Installed: false, Expected: true, Online: true, percent);

    // A waiter that is shown the given looks one after another, with no real time in between.
    private PackWaiter Waiter(params PackWaitLook[] looks) => Waiter(() => true, looks);

    private PackWaiter Waiter(Func<bool> mayStart, params PackWaitLook[] looks)
    {
        var next = new Queue<PackWaitLook>(looks);
        return new PackWaiter(next.Dequeue, _ => Task.CompletedTask, _shown.Add, mayStart);
    }

    // A waiter that stays in its first pause until it is stopped.
    private PackWaiter Held(PackWaitLook? held = null) => new(() => held ?? Coming(), stop => Task.Delay(Timeout.Infinite, stop), _shown.Add, () => true);

    [Theory]
    [InlineData(true, false, true, true, PackWaitDecision.Wait)]
    [InlineData(true, false, false, true, PackWaitDecision.Wait)]
    [InlineData(true, true, true, true, PackWaitDecision.Read)] // an older version reads fine while its update downloads
    [InlineData(false, true, true, false, PackWaitDecision.Read)]
    [InlineData(false, false, true, true, PackWaitDecision.Read)] // nobody is fetching it (it failed, or its retry is not due)
    [InlineData(false, false, false, true, PackWaitDecision.Read)]
    [InlineData(false, false, false, false, PackWaitDecision.Read)] // offline, and there was never a pack for it
    [InlineData(true, false, true, false, PackWaitDecision.ReadWithoutPack)]
    [InlineData(false, false, true, false, PackWaitDecision.ReadWithoutPack)]
    public void Decision_WaitsOnlyForAPackThatIsOnItsWayWithANetwork(bool onItsWay, bool installed, bool expected, bool online, PackWaitDecision decision) =>
        Assert.Equal(decision, new PackWaitLook("book/fa", onItsWay, installed, expected, online, 0).Decision);

    // Slice 801: a closed book (its door says why) is never read without sound: waits while the pack comes, else stays.
    [Theory]
    [InlineData(true, true, BookDoorReason.Coming, PackWaitDecision.Wait)]
    [InlineData(true, false, BookDoorReason.Offline, PackWaitDecision.Stay)] // was ReadWithoutPack
    [InlineData(false, true, BookDoorReason.Failed, PackWaitDecision.Stay)] // was Read: a failed pack
    [InlineData(false, true, BookDoorReason.NewerApp, PackWaitDecision.Stay)] // was Read: the German case of the bug
    [InlineData(false, true, BookDoorReason.NotListed, PackWaitDecision.Stay)]
    [InlineData(false, false, BookDoorReason.Offline, PackWaitDecision.Stay)]
    public void Decision_OfAClosedBook_WaitsOrStays_NeverReadsSilently(bool onItsWay, bool online, BookDoorReason closed, PackWaitDecision decision) =>
        Assert.Equal(decision, new PackWaitLook("book/de", onItsWay, false, false, online, 0, closed).Decision);

    [Fact]
    public void Decision_OfAClosedBookWhosePackLanded_IsRead() =>
        Assert.Equal(PackWaitDecision.Read, new PackWaitLook("book/de", false, true, false, true, 0, BookDoorReason.Failed).Decision);

    [Theory]
    [InlineData(BookDoorReason.NewerApp, PackWaitEnd.NotComing)]
    [InlineData(BookDoorReason.Failed, PackWaitEnd.NotComing)]
    [InlineData(BookDoorReason.Offline, PackWaitEnd.Offline)]
    public async Task Run_OfAClosedBook_EndsAtOnceWithTheReason_AndNoRead(BookDoorReason reason, PackWaitEnd end)
    {
        PackWaitResult result = await Waiter(new PackWaitLook("book/de", false, false, false, reason != BookDoorReason.Offline, 0, reason)).RunAsync(0);

        Assert.Equal(new PackWaitResult(end, true, Closed: reason), result);
        Assert.Empty(_shown);
    }

    [Fact]
    public async Task Run_WhenTheDownloadFailsDuringTheWait_EndsClosedAsFailed()
    {
        var looks = new Queue<PackWaitLook>([Coming(), Coming() with { OnItsWay = false, Closed = BookDoorReason.Failed }]);
        var waiter = new PackWaiter(looks.Dequeue, _ => Task.CompletedTask, _shown.Add, () => true);

        Assert.Equal(new PackWaitResult(PackWaitEnd.NotComing, true, Waited: true, Closed: BookDoorReason.Failed), await waiter.RunAsync(0));
    }

    // Slice 801: a language change inside a book asks for the sound and waits for it; the ask's download is not registered in the same instant.
    [Theory]
    [InlineData(0, true, BookDoorReason.Coming, PackWaitDecision.Wait)]
    [InlineData(0, true, BookDoorReason.Failed, PackWaitDecision.Wait)] // the ask is a new try
    [InlineData(5, true, BookDoorReason.Failed, PackWaitDecision.Stay)] // no download came of it
    [InlineData(0, false, BookDoorReason.Offline, PackWaitDecision.Stay)]
    [InlineData(0, true, BookDoorReason.NewerApp, PackWaitDecision.Stay)]
    [InlineData(0, true, BookDoorReason.NotListed, PackWaitDecision.Stay)]
    public void AskedSince_WaitsOnlyForASoundThatCanStillCome(int seconds, bool online, BookDoorReason closed, PackWaitDecision decision) =>
        Assert.Equal(decision, new PackWaitLook("book/de", false, false, false, online, 0, closed).AskedSince(TimeSpan.FromSeconds(seconds)).Decision);

    [Theory]
    [InlineData(PackWaitEnd.Installed, null, true)]
    [InlineData(PackWaitEnd.NotNeeded, null, true)]
    [InlineData(PackWaitEnd.NotComing, null, true)] // the list dropped the book meanwhile: its door is open
    [InlineData(PackWaitEnd.NotComing, BookDoorReason.Failed, false)]
    [InlineData(PackWaitEnd.NotComing, BookDoorReason.NewerApp, false)]
    [InlineData(PackWaitEnd.Offline, BookDoorReason.Offline, false)]
    [InlineData(PackWaitEnd.Cancelled, BookDoorReason.Coming, false)]
    [InlineData(PackWaitEnd.Cancelled, null, false)] // Cancel in the instant the sound landed still keeps the language
    [InlineData(PackWaitEnd.Left, null, false)]
    public void LetsLanguageChange_OnlyWhenTheBookCanBeHeardInIt(PackWaitEnd end, BookDoorReason? closed, bool changes) =>
        Assert.Equal(changes, new PackWaitResult(end, false, Closed: closed).LetsLanguageChange);

    [Fact]
    public async Task Run_ABookWithNoPackToWaitFor_ReadsAtOnce_AndShowsNothing()
    {
        PackWaitResult result = await Waiter(default(PackWaitLook)).RunAsync(4);

        Assert.Equal(new PackWaitResult(PackWaitEnd.NotNeeded, false), result);
        Assert.Empty(_shown);
    }

    [Fact]
    public async Task Run_WithNoNetwork_DoesNotWait_AndSaysThePackIsMissed()
    {
        PackWaitResult result = await Waiter(Coming() with { Online = false }).RunAsync(0);

        Assert.Equal(new PackWaitResult(PackWaitEnd.Offline, true), result);
        Assert.Empty(_shown);
    }

    // Slice 750 G: the shelf run's own call is app code, so the source pins it: a book the run is done with leaves through Handled (which also answers the ask), never only Pending.Remove.
    [Fact]
    public void TheShelfRun_MarksEachBookItFinishesWithHandled_AndNeverOnlyWithPendingRemove()
    {
        string source = File.ReadAllText(Path.Combine(DinoReader.BookBuilder.StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "ShelfAudioPacks.cs"));

        Assert.Contains("run.Handled(pick.Item.Id)", source);
        Assert.DoesNotContain("Pending.Remove(", source);
    }

    [Fact]
    public async Task WaitedFor_StopsAtTheLookThatSettledThePack_NotAtTheLaterStartOfAHeldRead()
    {
        long clock = 0;
        bool mayStart = false;
        var looks = new Queue<PackWaitLook>([Coming(), Coming() with { Installed = true }, Coming() with { Installed = true }, Coming() with { Installed = true }]);
        var waiter = new PackWaiter(looks.Dequeue, async stop => { clock += Stopwatch.Frequency * 5; mayStart = clock >= Stopwatch.Frequency * 15; await Task.Yield(); }, _shown.Add, () => mayStart, () => clock);

        PackWaitResult result = await waiter.RunAsync(0); // looks at 5 s (the pack is in), 10 s and 15 s (the screen is on again, the read may start)

        Assert.Equal(PackWaitEnd.Installed, result.End);
        Assert.Equal(TimeSpan.FromSeconds(5), result.WaitedFor);
    }

    [Fact]
    public async Task WaitedFor_OfACancel_IsTheTimeUntilTheCancel()
    {
        long clock = 0;
        var waiter = new PackWaiter(() => Coming(), stop => Task.Delay(Timeout.Infinite, stop), _shown.Add, () => true, () => clock);
        Task<PackWaitResult> run = waiter.RunAsync(0);
        clock = Stopwatch.Frequency * 7;
        waiter.Cancel();

        Assert.Equal(TimeSpan.FromSeconds(7), (await run.WaitAsync(Patience, TestContext.Current.CancellationToken)).WaitedFor);
    }

    [Fact]
    public async Task Run_WhileThePackArrives_ShowsItsPercent_AndEndsWhenItIsIn()
    {
        PackWaitResult result = await Waiter(Coming(0), Coming(40), Coming(90), Coming(90) with { Installed = true }).RunAsync(0);

        Assert.Equal(new PackWaitResult(PackWaitEnd.Installed, false, Waited: true), result);
        Assert.Equal([0, 40, 90], _shown.Select(look => look.Percent));
    }

    [Theory]
    [InlineData(BookDoorReason.Coming, true)]
    [InlineData(null, false)]
    public async Task Run_WhenThePackLands_SaysWhetherTheBookWasClosedWhenTheWaitBegan(BookDoorReason? door, bool beganClosed)
    {
        PackWaitResult result = await Waiter(Coming() with { Closed = door }, Coming() with { Installed = true }).RunAsync(0);

        Assert.Equal(beganClosed, result.BeganClosed);
    }

    [Fact]
    public async Task Run_ThePackComesInWhileTheReadMayNotStart_HoldsTheRead_UntilItMay()
    {
        PackWaitLook installed = Coming(90) with { Installed = true };
        var answers = new Queue<bool>([false, false, true]); // the language list is open, or the page is covered, for two looks

        PackWaitResult result = await Waiter(answers.Dequeue, Coming(), installed, installed, installed).RunAsync(0);

        Assert.Equal(new PackWaitResult(PackWaitEnd.Installed, false, Waited: true), result);
        Assert.Empty(answers);
    }

    [Fact]
    public async Task Run_ALanguagePickedWhileTheReadIsHeld_WaitsForThatPack()
    {
        PackWaitLook persian = Coming(90) with { Installed = true };
        PackWaitLook swedish = Coming(5, "book/sv");
        var answers = new Queue<bool>([false, true]);

        PackWaitResult result = await Waiter(answers.Dequeue, Coming(), persian, swedish, swedish with { Installed = true }).RunAsync(0);

        Assert.Equal(new PackWaitResult(PackWaitEnd.Installed, false, Waited: true), result);
        Assert.Equal(["book/fa", "book/sv"], _shown.Select(look => look.Subject));
    }

    private int _looks;

    [Theory]
    [InlineData(PackWaitEnd.Cancelled)]
    [InlineData(PackWaitEnd.Left)]
    public async Task CancelOrLeave_EndsAHeldRead(PackWaitEnd expected)
    {
        _looks = 0;
        var waiter = new PackWaiter(() => Interlocked.Increment(ref _looks) == 1 ? Coming() : Coming() with { Installed = true }, stop => Task.Delay(5, stop), _shown.Add, () => false);
        Task<PackWaitResult> run = waiter.RunAsync(0);
        // Slice 750 T1: wait for the state the check needs, the pack in while the read is held back, never a longer sleep: a fixed 100 ms could end before the loop's own 5 ms pause under load (the Cancel then met the look that still waited, MissesPack true).
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(Patience);
        while (Volatile.Read(ref _looks) < 3)
        {
            await Task.Delay(1, limit.Token);
        }

        Assert.False(run.IsCompleted);

        if (expected == PackWaitEnd.Cancelled)
        {
            waiter.Cancel();
        }
        else
        {
            waiter.Leave();
        }

        Assert.Equal(new PackWaitResult(expected, false, Waited: true), await run.WaitAsync(Patience, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task MarkFrom_DuringAWait_IsTheWaitingSentence_AndTheCurrentOneOtherwise()
    {
        PackWaiter waiter = Held();
        Assert.Equal(3, waiter.MarkFrom(3));

        Task<PackWaitResult> run = waiter.RunAsync(2);
        waiter.TryJoin(7); // a skip forward during the wait
        Assert.Equal(7, waiter.MarkFrom(3)); // the next skip goes on from there, not from the page's old mark

        waiter.Leave();
        await run.WaitAsync(Patience, TestContext.Current.CancellationToken);
    }

    // Parts C and D together: the store lists the pack, it comes down, says another text than the phone's and is thrown away. The run is done with the book, so the read goes on at once.
    [Fact]
    public async Task Run_ThePackThatComesInDoesNotFitTheText_EndsTheWait_AndGaveUp()
    {
        var runs = new ShelfRunBook<ShelfRun>();
        ShelfRun run = runs.Begin(Language, visible: false, allowed: true, previous => new ShelfRun(Language, false, previous)).Run!;
        run.Pending.Add(Book);
        run.Planned = true;
        runs.Ask(Language, [Book]);
        var rejected = false;
        StoreItem listed = new(Book, "Pigs", "en", 1, 1, 5, 3, null, "https://x/pigs", Audio: new Dictionary<string, AudioPackInfo> { [Language] = CurrentReader.Pack(1, 1000, "https://x/p.zip") });
        PackWaitLook Look()
        {
            bool expected = PackExpectation.For(listed, true, true, Language, "en", "en", rejected) == PackExpectationKind.Expected;
            return new PackWaitLook("book/fa", runs.IsOnItsWay(Language, Book, expected), Installed: false, expected, Online: true, 0);
        }

        Task Reject(CancellationToken stop)
        {
            Assert.False(rejected); // one look later the wait is over
            rejected = true;
            run.Handled(Book);
            return Task.CompletedTask;
        }

        PackWaitResult result = await new PackWaiter(Look, Reject, _shown.Add, () => true).RunAsync(0);

        Assert.Equal(new PackWaitResult(PackWaitEnd.NotComing, true, Waited: true), result);
        Assert.Equal("gave_up", AudioPackUsage.WaitEnd(result.End, overtaken: false));
        runs.EndAndFollow(run, true, previous => new ShelfRun(Language, false, previous)); // the follow-up its ask still gets
        Assert.False(Look().OnItsWay);
    }

    [Fact]
    public async Task Run_TheNetworkGoesDuringTheWait_EndsIt_AndThePackIsMissed()
    {
        PackWaitResult result = await Waiter(Coming(), Coming(10) with { Online = false }).RunAsync(0);

        Assert.Equal(new PackWaitResult(PackWaitEnd.Offline, true, Waited: true), result);
    }

    [Fact]
    public async Task Run_TheDownloadFails_EndsTheWait_AndThePackIsMissed()
    {
        PackWaitResult result = await Waiter(Coming(), Coming(10) with { OnItsWay = false }).RunAsync(0);

        Assert.Equal(new PackWaitResult(PackWaitEnd.NotComing, true, Waited: true), result);
    }

    [Fact]
    public async Task Run_TheReaderChangesToALanguageWithNothingComing_Reads_AndNothingIsMissed()
    {
        PackWaitResult result = await Waiter(Coming(), Coming(0, "book/en") with { OnItsWay = false }).RunAsync(0);

        Assert.Equal(new PackWaitResult(PackWaitEnd.NotComing, false, Waited: true), result);
    }

    [Fact]
    public async Task Run_TheReaderChangesToAnotherLanguageOnItsWay_KeepsWaitingForThatOne()
    {
        PackWaitResult result = await Waiter(Coming(50), Coming(5, "book/sv"), Coming(5, "book/sv") with { OnItsWay = false }).RunAsync(0);

        Assert.Equal(new PackWaitResult(PackWaitEnd.NotComing, true, Waited: true), result);
        Assert.Equal(["book/fa", "book/sv"], _shown.Select(look => look.Subject));
    }

    [Fact]
    public async Task Cancel_EndsTheWait_AndTheBookStaysClosed_Slice801()
    {
        PackWaiter waiter = Held(Coming() with { Closed = BookDoorReason.Coming });
        Task<PackWaitResult> run = waiter.RunAsync(2);
        Assert.True(waiter.IsWaiting);

        waiter.Cancel();

        Assert.Equal(new PackWaitResult(PackWaitEnd.Cancelled, true, Waited: true, Closed: BookDoorReason.Coming), await run.WaitAsync(Patience, TestContext.Current.CancellationToken));
        Assert.False(waiter.IsWaiting);
    }

    [Fact]
    public async Task Cancel_OfABookWithAnOpenDoor_LeavesItToBeRead()
    {
        PackWaiter waiter = Held();
        Task<PackWaitResult> run = waiter.RunAsync(2);

        waiter.Cancel();

        Assert.Equal(new PackWaitResult(PackWaitEnd.Cancelled, true, Waited: true), await run.WaitAsync(Patience, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Leave_EndsTheWait_WithNothingToReadAndNothingMissed_AlsoWhenCancelFollows()
    {
        PackWaiter waiter = Held();
        Task<PackWaitResult> run = waiter.RunAsync(2);

        waiter.Leave();
        waiter.Cancel();

        Assert.Equal(new PackWaitResult(PackWaitEnd.Left, false, Waited: true), await run.WaitAsync(Patience, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TryJoin_ASecondPlayDuringTheWait_StartsNoSecondRead_AndMovesWhereItBegins()
    {
        PackWaiter waiter = Held();
        Assert.False(waiter.TryJoin(1)); // nothing waits yet: the caller runs its own

        Task<PackWaitResult> run = waiter.RunAsync(2);
        Assert.True(waiter.TryJoin(7));
        waiter.Cancel();
        await run.WaitAsync(Patience, TestContext.Current.CancellationToken);

        Assert.Equal(7, waiter.Sentence);
        Assert.False(waiter.TryJoin(9)); // over: the next Play is a new read
    }

    [Fact]
    public async Task Run_AfterACancelledWait_CanWaitAgain()
    {
        PackWaiter waiter = Held();
        Task<PackWaitResult> first = waiter.RunAsync(0);
        waiter.Cancel();
        await first.WaitAsync(Patience, TestContext.Current.CancellationToken);

        Task<PackWaitResult> second = waiter.RunAsync(0);
        Assert.False(second.IsCompleted);
        waiter.Leave();

        Assert.Equal(PackWaitEnd.Left, (await second.WaitAsync(Patience, TestContext.Current.CancellationToken)).End);
    }

    // The onboarding's demo read waits for its pack too, so its book goes to the front of the shelf's runs before the demo's early return; only a preview, which is no shelf book, is left out. Read from the source: the page is a MAUI type.
    [Fact]
    public void Open_ADemoReadsBookIsPreferred_ButNothingIsRepairedForIt()
    {
        string root = DinoReader.BookBuilder.StarterBuilder.RepoRoot();
        string status = File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "Reading", "SoundPackStatus.cs"));
        string repair = status[status.IndexOf("private void RepairMissingSound()", StringComparison.Ordinal)..];
        int preview = repair.IndexOf("_preview is not null", StringComparison.Ordinal);
        int prefer = repair.IndexOf("shelfAudio.Prefer(id);", StringComparison.Ordinal);
        int demo = repair.IndexOf("if (_demoRead)", StringComparison.Ordinal);
        int repairs = repair.IndexOf("shelfAudio.Repair.OnBookOpened(", StringComparison.Ordinal);

        Assert.True(preview >= 0 && preview < prefer, "a preview is left out before Prefer");
        Assert.True(prefer < demo, "Prefer comes before the demo read's return");
        Assert.True(demo < repairs, "a demo read returns before the repair");
        Assert.DoesNotContain("_demoRead", repair[..prefer]);
    }

    [Fact]
    public void OnTheirWay_APackAskedForTwice_StaysUntilTheLastOneIsOver()
    {
        var packs = new PacksOnTheirWay();
        Assert.Null(packs.PercentOf("a"));

        PacksOnTheirWay.Trip first = packs.Begin("a");
        PacksOnTheirWay.Trip second = packs.Begin("a");
        second.Percent = 30;
        Assert.False(first.BehindAnother);
        Assert.True(second.BehindAnother);
        Assert.Equal(30, packs.PercentOf("a"));
        Assert.Null(packs.PercentOf("b"));

        second.Dispose();
        Assert.Equal(0, packs.PercentOf("a"));
        first.Dispose();
        Assert.Null(packs.PercentOf("a"));
    }

    [Fact]
    public async Task AReadOpenedDuringTheDownload_Waits_ThenFindsThePremadeClip()
    {
        using var fetcher = new HeldFetcher(Zip());
        AudioPackStore store = Store(fetcher);
        Task<PackInstall> download = Install(store, fetcher, Book);
        Assert.True(fetcher.Started.Wait(Patience, TestContext.Current.CancellationToken));

        Task<PackWaitResult> read = ReaderOf(store).RunAsync(0);
        Assert.False(read.IsCompleted);
        Assert.NotEmpty(_shown);
        fetcher.Release.Set();

        Assert.Equal(new PackWaitResult(PackWaitEnd.Installed, false, Waited: true), await read.WaitAsync(Patience, TestContext.Current.CancellationToken));
        Assert.NotNull(store.Open(Book, Language)?.PathOf(0, Line));
        Assert.Equal(PackInstall.Installed, await download);
        Assert.Null(store.PercentOnItsWay(Book, Language));
    }

    [Fact]
    public async Task AReadOpenedWhileItsPackQueues_WaitsToo()
    {
        using var fetcher = new HeldFetcher(Zip());
        AudioPackStore store = Store(fetcher);
        Task<PackInstall> other = Install(store, fetcher, OtherBook);
        Assert.True(fetcher.Started.Wait(Patience, TestContext.Current.CancellationToken));
        Task<PackInstall> queued = store.InstallAsync(Book, Language, fetcher.Pack, null, CancellationToken.None);

        Assert.Equal(0, store.PercentOnItsWay(Book, Language));
        Task<PackWaitResult> read = ReaderOf(store).RunAsync(0);
        fetcher.Release.Set();

        Assert.Equal(PackWaitEnd.Installed, (await read.WaitAsync(Patience, TestContext.Current.CancellationToken)).End);
        await Task.WhenAll(other, queued);
    }

    [Fact]
    public async Task ADownloadThatFailsDuringTheWait_EndsIt_AndThePackIsMissed()
    {
        using var fetcher = new HeldFetcher([1, 2, 3]); // not a zip
        AudioPackStore store = Store(fetcher);
        Task<PackInstall> download = Install(store, fetcher, Book);
        Assert.True(fetcher.Started.Wait(Patience, TestContext.Current.CancellationToken));

        Task<PackWaitResult> read = ReaderOf(store).RunAsync(0);
        fetcher.Release.Set();

        Assert.Equal(new PackWaitResult(PackWaitEnd.NotComing, true, Waited: true), await read.WaitAsync(Patience, TestContext.Current.CancellationToken));
        await download;
    }

    [Fact]
    public async Task ADownloadBehindAnother_IsCountedAsQueued_BeforeItStarts_AndTheFirstIsNot()
    {
        using var fetcher = new HeldFetcher(Zip());
        AudioPackStore store = Store(fetcher);
        List<string> outcomes = Outcomes(store);
        Task<PackInstall> first = Install(store, fetcher, OtherBook);
        Assert.True(fetcher.Started.Wait(Patience, TestContext.Current.CancellationToken));
        Task<PackInstall> second = store.InstallAsync(Book, Language, fetcher.Pack, null, CancellationToken.None);
        fetcher.Release.Set();
        await Task.WhenAll(first, second);

        Assert.Equal([AudioPackUsage.PackQueued, AudioPackUsage.PackStarted, AudioPackUsage.PackDone], Of(outcomes, Book));
        Assert.Equal([AudioPackUsage.PackStarted, AudioPackUsage.PackDone], Of(outcomes, OtherBook));
    }

    [Fact]
    public async Task APackThatIsAlreadyIn_IsNeverCountedAsQueued()
    {
        using var fetcher = new HeldFetcher(Zip());
        fetcher.Release.Set();
        AudioPackStore store = Store(fetcher);
        await store.InstallAsync(Book, Language, fetcher.Pack, null, CancellationToken.None);
        fetcher.Started.Reset();
        fetcher.Release.Reset();
        List<string> outcomes = Outcomes(store);
        Task<PackInstall> other = Install(store, fetcher, OtherBook);
        Assert.True(fetcher.Started.Wait(Patience, TestContext.Current.CancellationToken));

        Task<PackInstall> again = store.InstallAsync(Book, Language, fetcher.Pack, null, CancellationToken.None);
        fetcher.Release.Set();
        await Task.WhenAll(other, again);

        Assert.Empty(Of(outcomes, Book));
    }

    [Theory]
    [InlineData(UsageEventName.WaitShown)]
    [InlineData(UsageEventName.WaitCancelled)]
    public void TheWaitForAPack_IsCountedAsGettingFile(string name)
    {
        string detail = UsageDetail.Wait(UsageWaitStage.Of(WaitStage.GettingFile), UsageBuckets.Duration(TimeSpan.FromSeconds(3)));

        UsageEvent count = UsageEvent.ForNoBook(name, UsageEvent.NoLanguage, detail, 1, "1.0", AppPlatform.Android, DateTimeOffset.UnixEpoch);

        Assert.Equal((name, "getting_file:2-5"), (count.Name, count.Detail));
    }

    private AudioPackStore Store(IAudioPackFetcher fetcher) => new(Path.Combine(_dir, "packs"), Path.Combine(_dir, "cache"), fetcher, _ => { });

    // On its own thread, as the held download blocks the thread it runs on.
    private static Task<PackInstall> Install(AudioPackStore store, HeldFetcher fetcher, string book) =>
        Task.Run(() => store.InstallAsync(book, Language, fetcher.Pack, null, CancellationToken.None), TestContext.Current.CancellationToken);

    // The page's look, on a real store: on its way first, then installed.
    private PackWaiter ReaderOf(AudioPackStore store) => new(() => LookAt(store), stop => Task.Delay(10, stop), _shown.Add, () => true);

    private static PackWaitLook LookAt(AudioPackStore store)
    {
        int? percent = store.PercentOnItsWay(Book, Language);
        return new PackWaitLook("book/fa", percent is not null, store.InstalledVersion(Book, Language) is not null, Expected: true, Online: true, percent ?? 0);
    }

    private static List<string> Outcomes(AudioPackStore store)
    {
        var seen = new List<string>();
        store.Outcome += (book, _, detail, _) =>
        {
            lock (seen)
            {
                seen.Add($"{book}:{detail}");
            }
        };
        return seen;
    }

    private static IEnumerable<string> Of(List<string> outcomes, string book) => outcomes.Where(line => line.StartsWith(book, StringComparison.Ordinal)).Select(line => line[(book.Length + 1)..]);

    private static byte[] Zip()
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write(zip, PremadeAudio.ManifestFile, Encoding.UTF8.GetBytes($$"""{"version":3,"book":"b","language":"{{Language}}","entries":[{"index":0,"hash":"{{PremadeAudio.HashOf(Line)}}","clip":"a.m4a"}]}"""));
            Write(zip, "a.m4a", [1, 2, 3]);
        }

        return stream.ToArray();
    }

    private static void Write(ZipArchive zip, string name, byte[] content)
    {
        using Stream entry = zip.CreateEntry(name).Open();
        entry.Write(content);
    }

    // A download that stays under way until it is released.
    private sealed class HeldFetcher(byte[] content) : IAudioPackFetcher, IDisposable
    {
        public ManualResetEventSlim Started { get; } = new();

        public ManualResetEventSlim Release { get; } = new();

        public AudioPackInfo Pack => CurrentReader.Pack(1, content.Length, "u");

        public Task FetchAsync(string url, string toPath, IProgress<long> bytesSoFar, CancellationToken cancel)
        {
            Started.Set();
            Release.Wait(Patience, cancel);
            File.WriteAllBytes(toPath, content);
            bytesSoFar.Report(content.Length);
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            Started.Dispose();
            Release.Dispose();
        }
    }
}
