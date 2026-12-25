using System.IO.Compression;
using System.Text;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 246 C2: the pack store's states, with a fake download. A folder with the final name exists only when whole.
public sealed class AudioPackStoreTests : IDisposable
{
    private const string Book = "0123456789abcdef0123456789abcdef";
    private const string Text = "یک متن";
    private const string SpokenTitle = "Tiny Dino";

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "dino-audio-store-test-" + Guid.NewGuid().ToString("N"));
    private readonly List<string> _log = [];

    private string Root => Path.Combine(_dir, "packs");

    private string Cache => Path.Combine(_dir, "cache");

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    private AudioPackStore Store(IAudioPackFetcher fetcher) => new(Root, Cache, fetcher, _log.Add);

    private static byte[] Zip(string language = "fa", IEnumerable<string>? clipsInManifest = null, IEnumerable<string>? clipsInZip = null, string entryPrefix = "", string? spokenClip = null)
    {
        string[] manifestClips = (clipsInManifest ?? ["a.m4a"]).ToArray();
        string[] zipClips = (clipsInZip ?? manifestClips.Concat(spokenClip is null ? [] : [spokenClip])).ToArray();
        string spoken = spokenClip is null ? "" : $$$""","spoken":{"title":{"hash":"{{{PremadeAudio.HashOf(SpokenTitle)}}}","clip":"{{{spokenClip}}}"}}""";
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            string entries = string.Join(',', manifestClips.Select((c, i) => $$"""{"index":{{i}},"hash":"{{PremadeAudio.HashOf(Text + c)}}","clip":"{{c}}"}"""));
            Write(zip, entryPrefix + "manifest.json", Encoding.UTF8.GetBytes($$"""{"version":3,"book":"b","language":"{{language}}","entries":[{{entries}}]{{spoken}} }"""));
            foreach (string clip in zipClips)
            {
                Write(zip, entryPrefix + clip, [1, 2, 3]);
            }
        }

        return stream.ToArray();
    }

    private static void Write(ZipArchive zip, string name, byte[] content)
    {
        using Stream entry = zip.CreateEntry(name).Open();
        entry.Write(content);
    }

    private static AudioPackInfo Info(byte[] zip, int version = 1) => CurrentReader.Pack(version, zip.Length, "u");

    [Fact]
    public async Task Install_PutsTheWholePackInItsFinalFolder_AndOpenFindsTheClip()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));

        PackInstall result = await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);

        Assert.Equal(PackInstall.Installed, result);
        Assert.Equal(1, store.InstalledVersion(Book, "fa"));
        InstalledPack pack = store.Open(Book, "fa")!;
        Assert.Equal(Path.Combine(Root, Book, "fa-v1", "a.m4a"), pack.PathOf(0, Text + "a.m4a"));
        Assert.Empty(Directory.EnumerateFiles(Cache));
        Assert.DoesNotContain(Directory.EnumerateDirectories(Path.Combine(Root, Book)), d => d.EndsWith(".tmp", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Install_TheSameVersionTwice_IsSkippedTheSecondTime_WithoutADownload()
    {
        byte[] zip = Zip();
        var fetcher = new FakeFetcher(zip);
        AudioPackStore store = Store(fetcher);

        await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);
        PackInstall again = await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);

        Assert.Equal(PackInstall.AlreadyInstalled, again);
        Assert.Equal(1, fetcher.Calls);
    }

    [Fact]
    public async Task Replace_SwitchesTheSameVersionPackInPlace_WithTheOldFolderGoneAndNothingLeftBehind()
    {
        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        byte[] standard = Zip(clipsInManifest: ["s.m4a"]);
        AudioPackStore store = Store(new FakeFetcher(quick));
        await store.InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);
        Assert.NotNull(store.Open(Book, "fa")!.PathOf(0, Text + "q.m4a"));

        PackInstall result = await store.InstallAsync(Book, "fa", Info(standard), null, CancellationToken.None, new FakeFetcher(standard), replaceSameVersion: true);

        Assert.Equal(PackInstall.Installed, result);
        Assert.Equal(1, store.InstalledVersion(Book, "fa"));
        Assert.NotNull(store.Open(Book, "fa")!.PathOf(0, Text + "s.m4a"));
        Assert.Equal(["fa-v1"], Directory.EnumerateDirectories(Path.Combine(Root, Book)).Select(Path.GetFileName));
    }

    [Fact]
    public async Task Replace_AFailedDownload_KeepsTheInstalledPack()
    {
        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        AudioPackStore store = Store(new FakeFetcher(quick));
        await store.InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);

        PackInstall result = await store.InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None, new FakeFetcher(null) { Throw = new HttpRequestException("offline") }, replaceSameVersion: true);

        Assert.Equal(PackInstall.Failed, result);
        Assert.Equal(1, store.InstalledVersion(Book, "fa"));
        Assert.NotNull(store.Open(Book, "fa")!.PathOf(0, Text + "q.m4a"));
    }

    [Fact]
    public async Task Replace_APackThatFailsVerification_KeepsTheInstalledPack()
    {
        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        byte[] broken = Zip(clipsInManifest: ["s.m4a"], clipsInZip: []); // the manifest names a clip the zip lacks
        AudioPackStore store = Store(new FakeFetcher(quick));
        await store.InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);

        PackInstall result = await store.InstallAsync(Book, "fa", Info(broken), null, CancellationToken.None, new FakeFetcher(broken), replaceSameVersion: true);

        Assert.Equal(PackInstall.Failed, result);
        Assert.NotNull(store.Open(Book, "fa")!.PathOf(0, Text + "q.m4a"));
        Assert.Equal(["fa-v1"], Directory.EnumerateDirectories(Path.Combine(Root, Book)).Select(Path.GetFileName));
    }

    private string FaFolder => Path.Combine(Root, Book, "fa-v1");

    [Fact]
    public async Task Install_APackWhoseSpokenClipIsMissing_FailsVerification_AndAPresentOneIsFoundByItsText()
    {
        byte[] broken = Zip(spokenClip: "title.m4a", clipsInZip: ["a.m4a"]); // the manifest's spoken section names a clip the zip lacks
        Assert.Equal(PackInstall.Failed, await Store(new FakeFetcher(broken)).InstallAsync(Book, "fa", Info(broken), null, CancellationToken.None));

        byte[] whole = Zip(spokenClip: "title.m4a");
        AudioPackStore store = Store(new FakeFetcher(whole));
        Assert.Equal(PackInstall.Installed, await store.InstallAsync(Book, "fa", Info(whole), null, CancellationToken.None));
        InstalledPack pack = store.Open(Book, "fa")!;
        Assert.Equal(Path.Combine(FaFolder, "title.m4a"), pack.SpokenPathOf(SpokenLine.Title, SpokenTitle));
        Assert.Null(pack.SpokenPathOf(SpokenLine.Title, "Another title"));
        Assert.Null(pack.SpokenPathOf(SpokenLine.Ending, SpokenTitle));
        File.Delete(Path.Combine(FaFolder, "title.m4a"));
        Assert.Null(pack.SpokenPathOf(SpokenLine.Title, SpokenTitle)); // a file that went missing later: the line is skipped
    }

    [Fact]
    public async Task Replace_KilledBetweenTheTwoRenames_TheNextStartRestoresTheInstalledPack()
    {
        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        await Store(new FakeFetcher(quick)).InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);
        Directory.Move(FaFolder, FaFolder + ".old"); // what a kill after the first rename leaves: no pack folder, the set-aside one
        Directory.CreateDirectory(FaFolder + ".tmp"); // and the verified copy's temp folder

        AudioPackStore afterKill = Store(new FakeFetcher(quick));

        Assert.Equal(1, afterKill.InstalledVersion(Book, "fa")); // the first look at the folders restores it: offline, the pack plays
        Assert.NotNull(afterKill.Open(Book, "fa")!.PathOf(0, Text + "q.m4a"));
        Assert.False(Directory.Exists(FaFolder + ".old"));
    }

    [Fact]
    public async Task Replace_TheCleanupOfInterruptedInstalls_NeverDeletesTheSetAsidePack()
    {
        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        await Store(new FakeFetcher(quick)).InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);
        Directory.Move(FaFolder, FaFolder + ".old");
        AudioPackStore afterKill = Store(new FakeFetcher(quick));

        afterKill.CleanupInterrupted();

        Assert.True(Directory.Exists(FaFolder)); // restored, not deleted as a leftover
        Assert.Equal(1, afterKill.InstalledVersion(Book, "fa"));
    }

    [Fact]
    public async Task Replace_KilledAfterTheSecondRename_TheNextStartDropsTheOldCopy()
    {
        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        await Store(new FakeFetcher(quick)).InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);
        Directory.CreateDirectory(FaFolder + ".old"); // the replace completed (the new pack is whole in its folder); only the delete of the old copy is missing
        File.WriteAllText(Path.Combine(FaFolder + ".old", "old.txt"), "x");

        AudioPackStore afterKill = Store(new FakeFetcher(quick));

        Assert.Equal(1, afterKill.InstalledVersion(Book, "fa"));
        Assert.False(Directory.Exists(FaFolder + ".old"));
        Assert.NotNull(afterKill.Open(Book, "fa")!.PathOf(0, Text + "q.m4a"));
    }

    [Fact]
    public async Task Replace_WhileAClipFileIsOpen_KeepsTheInstalledPackAndTheNextPassReplacesIt()
    {
        if (!OperatingSystem.IsWindows())
        {
            return; // only Windows refuses to rename a folder with an open file
        }

        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        byte[] standard = Zip(clipsInManifest: ["s.m4a"]);
        AudioPackStore store = Store(new FakeFetcher(quick));
        await store.InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);

        PackInstall during;
        using (new FileStream(Path.Combine(FaFolder, "q.m4a"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            during = await store.InstallAsync(Book, "fa", Info(standard), null, CancellationToken.None, new FakeFetcher(standard), replaceSameVersion: true);
            Assert.NotNull(store.Open(Book, "fa")!.PathOf(0, Text + "q.m4a")); // still the quick pack, still playing
        }

        Assert.Equal(PackInstall.Failed, during);
        Assert.Equal(["fa-v1"], Directory.EnumerateDirectories(Path.Combine(Root, Book)).Select(Path.GetFileName));

        PackInstall next = await store.InstallAsync(Book, "fa", Info(standard), null, CancellationToken.None, new FakeFetcher(standard), replaceSameVersion: true);

        Assert.Equal(PackInstall.Installed, next);
        Assert.NotNull(store.Open(Book, "fa")!.PathOf(0, Text + "s.m4a"));
    }

    [Fact]
    public async Task Replace_WhenTheOldCopyCannotBeDeleted_IsStillInstalled_AndTheNextLaunchRemovesTheCopy()
    {
        if (!OperatingSystem.IsWindows())
        {
            return; // a read-only file blocks a folder delete on Windows
        }

        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        byte[] standard = Zip(clipsInManifest: ["s.m4a"]);
        AudioPackStore store = Store(new FakeFetcher(quick));
        await store.InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);
        string oldClip = Path.Combine(FaFolder, "q.m4a");
        File.SetAttributes(oldClip, FileAttributes.ReadOnly); // the renamed .old copy then refuses to be deleted

        PackInstall result = await store.InstallAsync(Book, "fa", Info(standard), null, CancellationToken.None, new FakeFetcher(standard), replaceSameVersion: true);

        Assert.Equal(PackInstall.Installed, result); // decided by the new manifest being in place, not by the delete of the old copy
        Assert.NotNull(store.Open(Book, "fa")!.PathOf(0, Text + "s.m4a")); // the cached pack is the new one
        Assert.False(Directory.Exists(FaFolder + ".old")); // check pass 3 #2: renamed to a trash folder under the lock, the delete after it failed
        string[] trash = Directory.GetDirectories(Path.GetDirectoryName(FaFolder)!, "*.trash-*");
        Assert.Single(trash);
        File.SetAttributes(Path.Combine(trash[0], "q.m4a"), FileAttributes.Normal);

        AudioPackStore nextLaunch = Store(new FakeFetcher(standard));
        Assert.Equal(1, nextLaunch.InstalledVersion(Book, "fa"));

        Assert.Empty(Directory.GetDirectories(Path.GetDirectoryName(FaFolder)!, "*.trash-*")); // the next launch's recovery swept it
        Assert.NotNull(nextLaunch.Open(Book, "fa")!.PathOf(0, Text + "s.m4a"));
    }

    [Fact]
    public async Task LastFailure_ATimeoutOrIoError_IsNotABadFile_ASizeMismatchIs()
    {
        byte[] zip = Zip();
        AudioPackStore timeout = Store(new FakeFetcher(null) { Throw = new TimeoutException("slow") });
        AudioPackStore io = Store(new FakeFetcher(null) { Throw = new IOException("disk full") });
        AudioPackStore wrongSize = Store(new FakeFetcher(zip));

        Assert.Equal(PackInstall.Failed, await timeout.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None));
        Assert.Equal(PackInstall.Failed, await io.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None));
        Assert.Equal(PackInstall.Failed, await wrongSize.InstallAsync(Book, "fa", CurrentReader.Pack(1, zip.Length + 5, "u"), null, CancellationToken.None));

        Assert.NotEqual(PackFailureKind.Size, timeout.LastFailure(Book, "fa")!.Value);
        Assert.NotEqual(PackFailureKind.Size, io.LastFailure(Book, "fa")!.Value);
        Assert.Equal(PackFailureKind.Size, wrongSize.LastFailure(Book, "fa")!.Value);
    }

    [Fact]
    public async Task Recovery_CannotRunBetweenTheTwoRenamesOfASwap()
    {
        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        byte[] standard = Zip(clipsInManifest: ["s.m4a"]);
        AudioPackStore store = Store(new FakeFetcher(quick));
        await store.InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);
        Task? recovery = null;
        store.BetweenSwapRenames = () =>
        {
            recovery = Task.Run(store.RecoverInterruptedSwaps); // a second thread's recovery, while final is missing and .old holds the pack
            Assert.False(recovery.Wait(300), "the recovery must wait for the swap to finish");
            Assert.True(Directory.Exists(FaFolder + ".old"));
        };

        PackInstall result = await store.InstallAsync(Book, "fa", Info(standard), null, CancellationToken.None, new FakeFetcher(standard), replaceSameVersion: true);
        await recovery!;

        Assert.Equal(PackInstall.Installed, result);
        Assert.NotNull(store.Open(Book, "fa")!.PathOf(0, Text + "s.m4a"));
    }

    [Fact]
    public async Task Recovery_CannotRunInsideAPlainPublish()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));
        Task? recovery = null;
        store.BeforePlainPublish = () =>
        {
            recovery = Task.Run(store.RecoverInterruptedSwaps); // check pass 2 #2: a recovery from another thread must wait for the plain publish too
            Assert.False(recovery.Wait(300), "the recovery must wait for the publish to finish");
        };

        PackInstall result = await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);
        await recovery!;

        Assert.Equal(PackInstall.Installed, result);
    }

    [Fact]
    public async Task FailedRestoreAfterAFailedSwap_IsRecoveredByTheNextLookup_NotTheNextLaunch()
    {
        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        byte[] standard = Zip(clipsInManifest: ["s.m4a"]);
        AudioPackStore store = Store(new FakeFetcher(quick));
        await store.InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);
        store.BetweenSwapRenames = () => File.WriteAllText(FaFolder, "in the way"); // the second rename and the restore both fail
        PackInstall result = await store.InstallAsync(Book, "fa", Info(standard), null, CancellationToken.None, new FakeFetcher(standard), replaceSameVersion: true);
        Assert.Equal(PackInstall.Failed, result);
        Assert.True(Directory.Exists(FaFolder + ".old")); // the only copy is hidden
        store.BetweenSwapRenames = null;

        File.Delete(FaFolder); // the fault is gone

        Assert.Equal(1, store.InstalledVersion(Book, "fa")); // same store, same launch: the lookup ran the recovery again
        Assert.NotNull(store.Open(Book, "fa")!.PathOf(0, Text + "q.m4a"));
    }

    [Fact]
    public async Task Replace_ALeftoverOldCopyWithABrokenFinal_IsRestoredNotDeleted()
    {
        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        byte[] broken = Zip(clipsInManifest: ["s.m4a"], clipsInZip: []);
        AudioPackStore store = Store(new FakeFetcher(quick));
        await store.InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);
        Directory.Move(FaFolder, FaFolder + ".old"); // a kill between the renames, recovery not yet done
        Directory.CreateDirectory(FaFolder); // a final without a manifest
        AudioPackStore later = Store(new FakeFetcher(broken));

        PackInstall result = await later.InstallAsync(Book, "fa", Info(broken), null, CancellationToken.None, new FakeFetcher(broken), replaceSameVersion: true);

        Assert.Equal(PackInstall.Failed, result);
        Assert.NotNull(later.Open(Book, "fa")!.PathOf(0, Text + "q.m4a")); // the installed pack survived
    }

    [Fact]
    public async Task Recovery_AFaultInOneFolder_NeverThrows_AndTheNextCallTriesAgain()
    {
        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        await Store(new FakeFetcher(quick)).InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);
        Directory.Move(FaFolder, FaFolder + ".old");
        File.WriteAllText(FaFolder, "in the way"); // a FILE with the final name: the restore cannot move the copy back
        AudioPackStore afterKill = Store(new FakeFetcher(quick));

        Assert.Null(Record.Exception(() => afterKill.RecoverInterruptedSwaps())); // guarded: nothing escapes
        Assert.True(Directory.Exists(FaFolder + ".old")); // the only copy is kept

        File.Delete(FaFolder); // the fault is gone: a failed pass was not marked done
        Assert.Equal(1, afterKill.InstalledVersion(Book, "fa"));
        Assert.False(Directory.Exists(FaFolder + ".old"));
    }

    [Fact]
    public async Task Recovery_AfterAFullPass_IsNotRunAgain()
    {
        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        AudioPackStore store = Store(new FakeFetcher(quick));
        await store.InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);
        store.RecoverInterruptedSwaps(); // a full pass with nothing to do
        Directory.CreateDirectory(FaFolder + ".old"); // appears after the pass: only the next launch looks

        store.RecoverInterruptedSwaps();

        Assert.True(Directory.Exists(FaFolder + ".old"));
    }

    [Fact]
    public async Task Replace_WithNothingInstalled_IsAnOrdinaryInstall()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));

        PackInstall result = await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None, replaceSameVersion: true);

        Assert.Equal(PackInstall.Installed, result);
    }

    [Fact]
    public async Task Install_ANewVersion_ReplacesTheOldFolder()
    {
        byte[] first = Zip();
        byte[] second = Zip(clipsInManifest: ["b.m4a"]);
        AudioPackStore store = Store(new FakeFetcher(first));
        await store.InstallAsync(Book, "fa", Info(first), null, CancellationToken.None);

        PackInstall result = await Store(new FakeFetcher(second)).InstallAsync(Book, "fa", Info(second, 2), null, CancellationToken.None);

        Assert.Equal(PackInstall.Installed, result);
        Assert.Equal(2, store.InstalledVersion(Book, "fa"));
        Assert.False(Directory.Exists(Path.Combine(Root, Book, "fa-v1")));
        Assert.NotNull(Store(new FakeFetcher(second)).Open(Book, "fa")!.PathOf(0, Text + "b.m4a"));
    }

    [Fact]
    public async Task Install_AnotherLanguageIsKeptSeparate()
    {
        byte[] fa = Zip();
        byte[] nb = Zip("nb");
        await Store(new FakeFetcher(fa)).InstallAsync(Book, "fa", Info(fa), null, CancellationToken.None);

        await Store(new FakeFetcher(nb)).InstallAsync(Book, "nb", Info(nb, 4), null, CancellationToken.None);

        AudioPackStore store = Store(new FakeFetcher(fa));
        Assert.Equal(1, store.InstalledVersion(Book, "fa"));
        Assert.Equal(4, store.InstalledVersion(Book, "nb"));
    }

    [Fact]
    public async Task Install_ABytesMismatch_KeepsNothing()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));

        PackInstall result = await store.InstallAsync(Book, "fa", CurrentReader.Pack(1, zip.Length + 5, "u"), null, CancellationToken.None);

        Assert.Equal(PackInstall.Failed, result);
        Assert.Null(store.InstalledVersion(Book, "fa"));
        Assert.Empty(Directory.EnumerateFiles(Cache));
        Assert.Contains(_log, l => l.Contains("listing says", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Install_ACancelledDownload_IsCountedAsCancelled_NotAsFailed()
    {
        using var cancel = new CancellationTokenSource();
        AudioPackStore store = Store(new FakeFetcher(Zip()) { OnFetch = cancel.Cancel });
        var details = new List<string>();
        store.Outcome += (_, _, detail, _) => details.Add(detail);

        PackInstall result = await store.InstallAsync(Book, "fa", Info(Zip()), null, cancel.Token);

        Assert.Equal(PackInstall.Cancelled, result);
        Assert.Equal([AudioPackUsage.PackStarted, AudioPackUsage.PackCancelled], details);
        Assert.False(store.FailedThisLaunch(Book, "fa"));
    }

    // Slice 720 D4: a download the app itself stopped leaves nothing that holds the pack back; the next open of the book gets it.
    [Fact]
    public async Task Install_AfterACancelledDownload_TheNextTryInstallsThePack()
    {
        using var cancel = new CancellationTokenSource();
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip) { OnFetch = cancel.Cancel });
        await store.InstallAsync(Book, "fa", Info(zip), null, cancel.Token);
        Assert.Null(store.InstalledVersion(Book, "fa"));

        PackInstall result = await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);

        Assert.Equal(PackInstall.Installed, result);
        Assert.Equal(1, store.InstalledVersion(Book, "fa"));
    }

    // Slice 720 D3: a pack made for another text than the phone's is thrown away before it is installed, counted with its own outcome, and is not a failure the reader is told about.
    [Fact]
    public async Task Install_APackThatDoesNotFitThePhonesText_IsNotKept_AndHasItsOwnOutcome()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));
        var details = new List<string>();
        store.Outcome += (_, _, detail, _) => details.Add(detail);

        PackInstall result = await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None, fits: audio => PackFit.Fits(audio, ["another text"]));

        Assert.Equal(PackInstall.NotFitting, result);
        Assert.Equal([AudioPackUsage.PackStarted, AudioPackUsage.PackNotFitting], details);
        Assert.Null(store.InstalledVersion(Book, "fa"));
        Assert.Null(store.Open(Book, "fa"));
        Assert.Empty(Directory.EnumerateFiles(Cache));
        Assert.Empty(Directory.Exists(Path.Combine(Root, Book)) ? Directory.EnumerateDirectories(Path.Combine(Root, Book)) : []);
        Assert.False(store.FailedThisLaunch(Book, "fa"));
    }

    [Fact]
    public async Task Install_APackThatFitsThePhonesText_IsInstalled()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));

        PackInstall result = await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None, fits: audio => PackFit.Fits(audio, [Text + "a.m4a"]));

        Assert.Equal(PackInstall.Installed, result);
        Assert.Equal(1, store.InstalledVersion(Book, "fa"));
    }

    [Fact]
    public async Task Install_EveryOutcomeCarriesThePackVersionAskedFor()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));
        var versions = new List<int>();
        store.Outcome += (_, _, _, version) => versions.Add(version);

        await store.InstallAsync(Book, "fa", Info(zip, 3), null, CancellationToken.None);

        Assert.Equal([3, 3], versions); // started, done
    }

    [Fact]
    public async Task FailedThisLaunch_IsFalse_BeforeAnyDownloadAndAfterASuccess()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));
        Assert.False(store.FailedThisLaunch(Book, "fa"));

        await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);

        Assert.False(store.FailedThisLaunch(Book, "fa"));
    }

    [Fact]
    public async Task FailedThisLaunch_IsTrue_OnlyForTheBookAndLanguageThatFailed()
    {
        byte[] zip = Zip();
        AudioPackStore failing = Store(new FakeFetcher(null) { Throw = new HttpRequestException("offline") });

        await failing.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);

        Assert.True(failing.FailedThisLaunch(Book, "fa"));
        Assert.False(failing.FailedThisLaunch(Book, "nb"));
    }

    [Fact]
    public async Task Install_UnknownBytes_SkipsTheSizeCheckButStillVerifiesTheClips()
    {
        byte[] zip = Zip();

        PackInstall result = await Store(new FakeFetcher(zip)).InstallAsync(Book, "fa", CurrentReader.Pack(1, null, "u"), null, CancellationToken.None);

        Assert.Equal(PackInstall.Installed, result);
    }

    [Fact]
    public async Task Install_Offline_FailsButKeepsThePreviousPack()
    {
        byte[] first = Zip();
        AudioPackStore store = Store(new FakeFetcher(first));
        await store.InstallAsync(Book, "fa", Info(first), null, CancellationToken.None);

        PackInstall result = await Store(new FakeFetcher(null) { Throw = new HttpRequestException("offline") }).InstallAsync(Book, "fa", Info(first, 2), null, CancellationToken.None);

        Assert.Equal(PackInstall.Failed, result);
        Assert.Equal(1, store.InstalledVersion(Book, "fa"));
        Assert.Empty(Directory.EnumerateFiles(Cache));
    }

    [Fact]
    public async Task Install_NotInTheStore_IsNotFound_AndNotRetriedAsAFailure()
    {
        PackInstall result = await Store(new FakeFetcher(null) { Throw = new AudioPackNotFoundException("u") }).InstallAsync(Book, "fa", CurrentReader.Pack(1, 10, "u"), null, CancellationToken.None);

        Assert.Equal(PackInstall.NotFound, result);
    }

    [Fact]
    public async Task Install_Cancelled_LeavesNothingBehind()
    {
        using var cancel = new CancellationTokenSource();
        byte[] zip = Zip();
        var fetcher = new FakeFetcher(zip) { OnFetch = cancel.Cancel };
        AudioPackStore store = Store(fetcher);

        PackInstall result = await store.InstallAsync(Book, "fa", Info(zip), null, cancel.Token);

        Assert.Equal(PackInstall.Cancelled, result);
        Assert.Null(store.InstalledVersion(Book, "fa"));
        Assert.Empty(Directory.EnumerateFiles(Cache));
    }

    [Fact]
    public async Task Install_AZipMissingAClipTheManifestNames_IsNotKept()
    {
        byte[] zip = Zip(clipsInManifest: ["a.m4a", "b.m4a"], clipsInZip: ["a.m4a"]);
        AudioPackStore store = Store(new FakeFetcher(zip));

        PackInstall result = await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);

        Assert.Equal(PackInstall.Failed, result);
        Assert.Null(store.InstalledVersion(Book, "fa"));
        Assert.False(Directory.Exists(Path.Combine(Root, Book, "fa-v1")));
        Assert.False(Directory.Exists(Path.Combine(Root, Book, "fa-v1.tmp")));
    }

    [Fact]
    public async Task Install_AManifestOfAnotherLanguage_IsNotKept()
    {
        byte[] zip = Zip("nb");

        PackInstall result = await Store(new FakeFetcher(zip)).InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);

        Assert.Equal(PackInstall.Failed, result);
    }

    [Fact]
    public async Task Install_AFileInAFolderOfTheZip_IsRefused()
    {
        byte[] zip = Zip(entryPrefix: "sub/");

        PackInstall result = await Store(new FakeFetcher(zip)).InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);

        Assert.Equal(PackInstall.Failed, result);
    }

    [Fact]
    public async Task Install_ACorruptZip_Fails()
    {
        byte[] junk = [1, 2, 3, 4, 5, 6, 7, 8];

        PackInstall result = await Store(new FakeFetcher(junk)).InstallAsync(Book, "fa", Info(junk), null, CancellationToken.None);

        Assert.Equal(PackInstall.Failed, result);
    }

    [Fact]
    public async Task Install_AnUnsafeBookOrLanguageName_IsNeverTouched()
    {
        byte[] zip = Zip();
        var fetcher = new FakeFetcher(zip);
        AudioPackStore store = Store(fetcher);

        Assert.Equal(PackInstall.Failed, await store.InstallAsync("../x", "fa", Info(zip), null, CancellationToken.None));
        Assert.Equal(PackInstall.Failed, await store.InstallAsync(Book, "fa/../..", Info(zip), null, CancellationToken.None));
        Assert.Equal(0, fetcher.Calls);
    }

    [Fact]
    public void Cleanup_DeletesInterruptedPartFilesAndTmpFolders_ButNotAFinishedPack()
    {
        Directory.CreateDirectory(Cache);
        Directory.CreateDirectory(Path.Combine(Root, Book, "fa-v2.tmp"));
        Directory.CreateDirectory(Path.Combine(Root, Book, "fa-v1"));
        File.WriteAllText(Path.Combine(Root, Book, "fa-v1", "manifest.json"), "{}");
        File.WriteAllText(Path.Combine(Cache, "audio-packs-leftover.part"), "x");
        string partFolder = Path.Combine(Cache, "audio-packs");
        Directory.CreateDirectory(partFolder);
        File.WriteAllText(Path.Combine(partFolder, Book + "-fa-v2-abc.part"), "half");
        File.WriteAllText(Path.Combine(partFolder, "other.txt"), "not ours");

        Store(new FakeFetcher(null)).CleanupInterrupted();

        Assert.Empty(Directory.EnumerateFiles(partFolder, "*.part"));
        Assert.True(File.Exists(Path.Combine(partFolder, "other.txt")));
        Assert.False(Directory.Exists(Path.Combine(Root, Book, "fa-v2.tmp")));
        Assert.True(Directory.Exists(Path.Combine(Root, Book, "fa-v1")));
    }

    [Fact]
    public async Task Install_StartsByCleaningWhatAKillLeft_ThenInstallsNormally()
    {
        string partFolder = Path.Combine(Cache, "audio-packs");
        Directory.CreateDirectory(partFolder);
        File.WriteAllText(Path.Combine(partFolder, Book + "-fa-v1-dead.part"), "half");
        Directory.CreateDirectory(Path.Combine(Root, Book, "fa-v1.tmp"));
        File.WriteAllText(Path.Combine(Root, Book, "fa-v1.tmp", "a.m4a"), "half");
        byte[] zip = Zip();

        PackInstall result = await Store(new FakeFetcher(zip)).InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);

        Assert.Equal(PackInstall.Installed, result);
        Assert.Empty(Directory.EnumerateFiles(partFolder));
        Assert.False(Directory.Exists(Path.Combine(Root, Book, "fa-v1.tmp")));
    }

    [Fact]
    public void Open_AFolderWithoutAManifest_IsNotAnInstalledPack()
    {
        Directory.CreateDirectory(Path.Combine(Root, Book, "fa-v1"));

        Assert.Null(Store(new FakeFetcher(null)).InstalledVersion(Book, "fa"));
        Assert.Null(Store(new FakeFetcher(null)).Open(Book, "fa"));
    }

    [Fact]
    public async Task PathOf_NoClipForTheText_OrTheFileGone_FallsBackToTheDeviceVoice()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));
        await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);
        InstalledPack pack = store.Open(Book, "fa")!;

        Assert.Null(pack.PathOf(0, "an edited sentence"));
        Assert.Null(pack.PathOf(1, Text + "a.m4a"));
        File.Delete(Path.Combine(pack.Folder, "a.m4a"));
        Assert.Null(pack.PathOf(0, Text + "a.m4a"));
    }

    [Fact]
    public async Task Find_SaysWhyAPieceHasNoClip_AHashThatMissesIsATextMismatch_AGoneFileIsAMissingClip()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));
        await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);
        InstalledPack pack = store.Open(Book, "fa")!;

        Assert.Equal(new ClipLookup(Path.Combine(pack.Folder, "a.m4a"), ClipMiss.None), pack.Find(0, Text + "a.m4a"));
        Assert.Equal(ClipMiss.TextMismatch, pack.Find(0, "an edited sentence").Miss);
        Assert.Equal(1, pack.Audio.Count);
        Assert.Equal(ClipMiss.NoClip, pack.Find(1, Text + "a.m4a").Miss); // Slice 351: a position the pack has no entry for
        File.Delete(Path.Combine(pack.Folder, "a.m4a"));
        Assert.Equal(new ClipLookup(null, ClipMiss.FileMissing), pack.Find(0, Text + "a.m4a"));
    }

    [Fact]
    public async Task Sweep_DeletesThePacksOfBooksNotOnTheShelf_AndKeepsTheOthers()
    {
        byte[] zip = Zip();
        const string other = "ffffffffffffffffffffffffffffffff";
        AudioPackStore store = Store(new FakeFetcher(zip));
        await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);
        await store.InstallAsync(other, "fa", Info(zip), null, CancellationToken.None);

        await store.SweepAsync(() => Task.FromResult<ISet<string>?>(new HashSet<string> { Book.ToUpperInvariant() }), TestContext.Current.CancellationToken);

        Assert.Equal(1, store.InstalledVersion(Book, "fa"));
        Assert.Null(store.InstalledVersion(other, "fa"));
    }

    [Fact]
    public async Task Install_AnyUnexpectedFailure_IsAFailedInstall_NeverAnException()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip) { Throw = new UriFormatException("bad address") });

        PackInstall result = await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);

        Assert.Equal(PackInstall.Failed, result);
        Assert.Null(store.InstalledVersion(Book, "fa"));
    }

    [Fact]
    public async Task Sweep_AnEmptyShelfList_DeletesNothing()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));
        await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);

        await store.SweepAsync(() => Task.FromResult<ISet<string>?>(new HashSet<string>()), TestContext.Current.CancellationToken);

        Assert.Equal(1, store.InstalledVersion(Book, "fa"));
    }

    [Fact]
    public async Task Sweep_AnIncompleteReadOfTheLibrary_DeletesNothing()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));
        await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);

        await store.SweepAsync(() => Task.FromResult<ISet<string>?>(null), TestContext.Current.CancellationToken);

        Assert.Equal(1, store.InstalledVersion(Book, "fa"));
    }

    [Fact]
    public async Task LibraryFolders_AnUnreadableStoryFolder_IsNotAnswered_SoItsPacksAreKept()
    {
        string libraryRoot = Path.Combine(_dir, "stories");
        const string brokenId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        Directory.CreateDirectory(Path.Combine(libraryRoot, brokenId));
        File.WriteAllText(Path.Combine(libraryRoot, brokenId, "story.json"), "{ not json");
        var library = new FileStoryLibrary(libraryRoot);
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));
        await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);

        Assert.Null(await library.TryListSourceIdsAsync());
        await store.SweepAsync(library.TryListSourceIdsAsync, TestContext.Current.CancellationToken);

        Assert.Equal(1, store.InstalledVersion(Book, "fa"));
    }

    [Fact]
    public async Task LibraryFolders_AMissingRoot_IsNotAnswered()
    {
        Assert.Null(await new FileStoryLibrary(Path.Combine(_dir, "nowhere")).TryListSourceIdsAsync());
    }

    [Fact]
    public async Task DeleteBook_RemovesEveryLanguageOfThatBook()
    {
        byte[] fa = Zip();
        byte[] nb = Zip("nb");
        AudioPackStore store = Store(new FakeFetcher(fa));
        await store.InstallAsync(Book, "fa", Info(fa), null, CancellationToken.None);
        await Store(new FakeFetcher(nb)).InstallAsync(Book, "nb", Info(nb), null, CancellationToken.None);

        await store.DeleteBookAsync(Book, TestContext.Current.CancellationToken);

        Assert.Null(store.InstalledVersion(Book, "fa"));
        Assert.Null(store.InstalledVersion(Book, "nb"));
    }

    [Fact]
    public async Task DeleteBook_ForgetsTheCachedPacksOfThatBook() // Slice 474 item 5
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));
        await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);
        Assert.NotNull(store.Open(Book, "fa")); // cached

        await store.DeleteBookAsync(Book, TestContext.Current.CancellationToken);
        await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None); // the same folder name again

        Assert.NotNull(store.Open(Book, "fa")); // a fresh read of the new folder, not the dead cache entry
        Assert.Empty(Directory.GetDirectories(Path.Combine(Root, Book), "*.trash-*"));
    }

    [Fact]
    public async Task Trash_FoldersCarryAShortSuffix() // Slice 474 item 9
    {
        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        byte[] standard = Zip(clipsInManifest: ["s.m4a"]);
        AudioPackStore store = Store(new FakeFetcher(quick));
        await store.InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);
        var seen = new List<string>();
        store.BeforeTrashDelete = seen.Add; // the folder still exists here, on every OS (review #2)
        await store.InstallAsync(Book, "fa", Info(standard), null, CancellationToken.None, new FakeFetcher(standard), replaceSameVersion: true);

        string trash = Path.GetFileName(Assert.Single(seen));

        Assert.Equal(6, trash[(trash.IndexOf(".trash-", StringComparison.Ordinal) + ".trash-".Length)..].Length);
    }

    [Fact]
    public async Task Remove_WhenAFileIsHeld_LeavesThePackWholeInsteadOfDeletingItInPlace() // Slice 474 review #1
    {
        if (!OperatingSystem.IsWindows())
        {
            return; // an open file blocks a folder rename on Windows
        }

        byte[] zip = Zip(clipsInManifest: ["a.m4a", "b.m4a"]);
        AudioPackStore store = Store(new FakeFetcher(zip));
        await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None);

        using (new FileStream(Path.Combine(FaFolder, "a.m4a"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            await store.RemoveAsync(Book, "fa", TestContext.Current.CancellationToken);

            Assert.True(File.Exists(Path.Combine(FaFolder, "b.m4a"))); // never half-deleted under the lock
            Assert.True(File.Exists(Path.Combine(FaFolder, "manifest.json")));
        }
    }

    [Fact]
    public async Task Trash_ASuffixAlreadyTaken_IsDrawnAgain_NotTheLiveFolderDeleted() // Slice 474 review #4
    {
        byte[] quick = Zip(clipsInManifest: ["q.m4a"]);
        byte[] standard = Zip(clipsInManifest: ["s.m4a"]);
        AudioPackStore store = Store(new FakeFetcher(quick));
        await store.InstallAsync(Book, "fa", Info(quick), null, CancellationToken.None);
        Directory.CreateDirectory(FaFolder + ".old.trash-aaaaaa"); // the name the first draw gives is taken
        string[] draws = ["aaaaaa", "bbbbbb"];
        int next = 0;
        store.TrashSuffix = () => draws[Math.Min(next++, draws.Length - 1)];

        PackInstall result = await store.InstallAsync(Book, "fa", Info(standard), null, CancellationToken.None, new FakeFetcher(standard), replaceSameVersion: true);

        Assert.Equal(PackInstall.Installed, result);
        Assert.NotNull(store.Open(Book, "fa")!.PathOf(0, Text + "s.m4a"));
        Assert.True(next >= 2);
    }

    [Fact]
    public void Trash_APathQueuedWhileItsDeleteRuns_IsQueuedAgain() // Slice 474 review #3
    {
        AudioPackStore store = Store(new FakeFetcher(Zip()));
        string trash = Path.Combine(Root, Book, "fa-v1.old.trash-cccccc");
        Directory.CreateDirectory(trash);
        int calls = 0;
        store.BeforeTrashDelete = path =>
        {
            if (calls++ == 0)
            {
                store.QueueTrash(path); // a recovery pass meets the same leftover while it is being deleted
            }
        };
        store.QueueTrash(trash);

        store.EmptyTrash();

        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task Install_CancelledWhileWaitingForTheGate_InstallsNothing() // Slice 474 item 7
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        PackInstall result = await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None, gateCancel: cancelled.Token);

        Assert.Equal(PackInstall.Cancelled, result);
        Assert.Null(store.InstalledVersion(Book, "fa"));
    }

    [Fact]
    public async Task Install_CancelledWhileAnotherInstallHoldsTheGate_LeavesTheGateFree() // Slice 474 item 7 (review #7): the wait is really a wait, and the gate is not leaked
    {
        byte[] zip = Zip();
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        AudioPackStore store = Store(new FakeFetcher(zip) { OnFetch = () => { started.Set(); release.Wait(TimeSpan.FromSeconds(30)); } });
        Task<PackInstall> first = Task.Run(() => store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None), TestContext.Current.CancellationToken);
        Assert.True(started.Wait(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken)); // the first install holds the gate

        using var cancelled = new CancellationTokenSource();
        Task<PackInstall> second = store.InstallAsync(Book, "en", Info(zip), null, CancellationToken.None, gateCancel: cancelled.Token);
        await cancelled.CancelAsync();
        release.Set();

        Assert.Equal(PackInstall.Cancelled, await second);
        Assert.NotEqual(PackInstall.Cancelled, await first);
        PackInstall later = await store.InstallAsync(Book, "de", Info(zip), null, CancellationToken.None);
        Assert.NotEqual(PackInstall.Cancelled, later);
        Assert.Null(store.InstalledVersion(Book, "en"));
    }

    [Fact]
    public async Task Install_ReportsTheBytesAsTheyArrive()
    {
        byte[] zip = Zip();
        var seen = new List<long>();
        var progress = new SyncProgress<long>(seen.Add);

        await Store(new FakeFetcher(zip)).InstallAsync(Book, "fa", Info(zip), progress, CancellationToken.None);

        Assert.Equal(zip.Length, seen.Last());
    }

    [Fact]
    public void SummedProgress_CountsTheBookAndTheListedPackBytesTogether_AndNeverGoesBackOrPastOne()
    {
        var seen = new List<double>();
        var summed = new SummedProgress(new SyncProgress<double>(seen.Add), 100);

        summed.Book(50, 100);
        summed.Book(100, 100);
        summed.Pack(40);
        summed.PackEnded();
        summed.Pack(60);
        summed.PackEnded();

        Assert.Equal(0.25, seen[0], 3);
        Assert.Equal(0.5, seen[1], 3);
        Assert.Equal(seen.Order().ToList(), seen);
        Assert.Equal(1.0, seen.Last(), 3);
        summed.Pack(500);
        Assert.Equal(1.0, seen.Last(), 3);
    }

    [Fact]
    public void SummedProgress_ResetBook_RestartsTheBarForTheStandardFetchAfterAStoppedHighResOne()
    {
        var seen = new List<double>();
        var summed = new SummedProgress(new SyncProgress<double>(seen.Add), 0);

        summed.Book(600, 1000);
        summed.ResetBook();
        summed.Book(100, 200);

        Assert.Equal(0.6, seen[0], 3);
        Assert.Equal(0.0, seen[1], 3);
        Assert.Equal(0.5, seen[2], 3);
    }

    private sealed class SyncProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }

#if DEBUG
    // Slice 310: the Debug failure injection, through the store with the failing fetcher passed in (the static switch is not touched, so parallel tests are not affected).
    [Theory]
    [InlineData(PackFailureInjection.Network, "failed:network")]
    [InlineData(PackFailureInjection.Corrupt, "failed:unzip")]
    [InlineData(PackFailureInjection.DiskFull, "failed:storage")]
    public async Task InjectedFailure_IsCountedAsItsKind_AndLeavesNoTempFile(PackFailureInjection kind, string expected)
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));
        var outcomes = new List<string>();
        store.Outcome += (_, _, detail, _) => outcomes.Add(detail);

        PackInstall result = await store.InstallAsync(Book, "fa", Info(zip), null, CancellationToken.None, new FailingAudioPackFetcher(new FakeFetcher(zip), kind));

        Assert.Equal(PackInstall.Failed, result);
        Assert.Equal(expected, outcomes.Last());
        Assert.Null(store.InstalledVersion(Book, "fa"));
        Assert.Empty(Directory.EnumerateFiles(Cache));
    }

    [Fact]
    public async Task InjectedCorruptFailure_KeepsTheLength_SoOnlyTheUnzipFails()
    {
        byte[] zip = Zip();
        string path = Path.Combine(_dir, "pack.part");
        Directory.CreateDirectory(_dir);

        await new FailingAudioPackFetcher(new FakeFetcher(zip), PackFailureInjection.Corrupt).FetchAsync("u", path, new Progress<long>(), CancellationToken.None);

        Assert.Equal(zip.Length, new FileInfo(path).Length);
        Assert.NotEqual(zip, File.ReadAllBytes(path));
    }

    [Theory]
    [InlineData("network", PackFailureInjection.Network)]
    [InlineData("corrupt", PackFailureInjection.Corrupt)]
    [InlineData("disk-full", PackFailureInjection.DiskFull)]
    [InlineData("stall", PackFailureInjection.Stall)]
    [InlineData("off", PackFailureInjection.None)]
    public void ForcedPackFailures_ParsesEachWord(string word, PackFailureInjection expected)
    {
        Assert.True(ForcedPackFailures.TryParse(word, out PackFailureInjection kind));
        Assert.Equal(expected, kind);
    }

    // Slice 320 item 7: a stalled download neither ends nor fails; only the person's cancel ends it, and it is counted as cancelled with nothing kept.
    [Fact]
    public async Task InjectedStall_HangsUntilCancelled_ThenIsCountedAsCancelled_AndKeepsNothing()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip));
        var outcomes = new List<string>();
        store.Outcome += (_, _, detail, _) => outcomes.Add(detail);
        using var cancel = new CancellationTokenSource();

        var reachedStall = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var progress = new SignalProgress(reachedStall);

        Task<PackInstall> install = store.InstallAsync(Book, "fa", Info(zip), progress, cancel.Token, new FailingAudioPackFetcher(new FakeFetcher(zip), PackFailureInjection.Stall));
        await reachedStall.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken); // the fetch wrote its first bytes and reported them: it is running, about to hang
        Assert.False(install.IsCompleted);

        cancel.Cancel();

        Assert.Equal(PackInstall.Cancelled, await install);
        Assert.Equal("cancelled", outcomes.Last());
        Assert.Null(store.InstalledVersion(Book, "fa"));
        Assert.Empty(Directory.EnumerateFiles(Cache));
    }

    [Fact]
    public void ForcedPackFailures_RefusesAnUnknownWord()
    {
        Assert.False(ForcedPackFailures.TryParse("flaky", out _));
    }
#endif

    // Slice 316 item 3: the failure line names the exception type and the pack's URL, never the exception message.
    [Fact]
    public async Task AFailedDownload_LogsTheTypeAndTheUrl_NotTheMessage()
    {
        byte[] zip = Zip();
        AudioPackStore store = Store(new FakeFetcher(zip) { Throw = new IOException("disk is full") });

        PackInstall result = await store.InstallAsync(Book, "fa", CurrentReader.Pack(1, zip.Length, "https://packs.example/fa.zip"), null, CancellationToken.None);

        Assert.Equal(PackInstall.Failed, result);
        Assert.Contains(_log, line => line.Contains("failed") && line.Contains("IOException; url=https://packs.example/fa.zip") && !line.Contains("disk is full"));
    }

    [Fact]
    public void FailureDetail_ShowsAMarkerForAFileUrl()
    {
        string detail = AudioPackStore.FailureDetail(new IOException("x"), "file:///data/user/0/app/files/x.zip");

        Assert.DoesNotContain("/data/", detail);
        Assert.DoesNotContain("file:", detail);
        Assert.Contains("url=<non-http-url>", detail);
    }

    [Fact]
    public void FailureDetail_NamesOnlyTheTypeAndTheUrl_NeverTheMessage()
    {
        var ex = new IOException(@"Could not find '/data/user/0/my app/files/x.part' or \\server\share\a.zip or C:\Users\Jane Doe\a.zip token=abc");

        string detail = AudioPackStore.FailureDetail(ex, "https://h.example/p.zip");

        Assert.Equal("IOException; url=https://h.example/p.zip", detail);
    }

    [Fact]
    public void FailureDetail_KeepsTheHttpStatusCode()
    {
        var ex = new HttpRequestException("Response status code does not indicate success: 404 (Not Found).", null, System.Net.HttpStatusCode.NotFound);

        string detail = AudioPackStore.FailureDetail(ex, "https://h.example/p/fa.zip");

        Assert.StartsWith("HttpRequestException; status=404; url=", detail);
        Assert.DoesNotContain("Not Found", detail);
    }

    [Fact]
    public void FailureDetail_NamesTheInnerExceptionType()
    {
        var ex = new HttpRequestException("GET https://h/p?token=abc failed", new IOException("secret detail"));

        string detail = AudioPackStore.FailureDetail(ex, "https://h.example/p.zip");

        Assert.Contains("; inner=IOException; url=", detail);
        Assert.DoesNotContain("abc", detail);
        Assert.DoesNotContain("secret", detail);
    }

    [Fact]
    public void FailureDetail_DropsTheUrlUserinfoAndQuery()
    {
        string detail = AudioPackStore.FailureDetail(new IOException("x"), "https://user:secret@cdn.example:8443/p/fa.zip?token=abc#frag");

        Assert.Equal("IOException; url=https://cdn.example:8443/p/fa.zip", detail);
    }

    [Fact]
    public void FailureDetail_ShowsAMarkerForAMalformedUrl()
    {
        string detail = AudioPackStore.FailureDetail(new IOException("x"), "not a url");

        Assert.EndsWith("url=<invalid-url>", detail);
    }

    // Reports synchronously (unlike Progress<T>), so the signal is set before the fetch can go on.
    private sealed class SignalProgress(TaskCompletionSource signal) : IProgress<long>
    {
        public void Report(long value)
        {
            if (value > 0)
            {
                signal.TrySetResult(); // an early Report(0) is only the start; the signal means bytes were written, so the hang is next
            }
        }
    }

    private sealed class FakeFetcher(byte[]? content) : IAudioPackFetcher
    {
        public int Calls { get; private set; }

        public Exception? Throw { get; init; }

        public Action? OnFetch { get; init; }

        public Task FetchAsync(string url, string toPath, IProgress<long> bytesSoFar, CancellationToken cancel)
        {
            Calls++;
            OnFetch?.Invoke();
            cancel.ThrowIfCancellationRequested();
            if (Throw is not null)
            {
                throw Throw;
            }

            File.WriteAllBytes(toPath, content!);
            bytesSoFar.Report(content!.Length);
            return Task.CompletedTask;
        }
    }

    // Slice 572: a missed piece names its pack position (never its text), once however often it is looked up.
    [Fact]
    public void ClipMissesNameTheMissedPositions()
    {
        var misses = new ClipMisses();
        misses.Note(0, ClipMiss.TextMismatch, 7);
        misses.Note(0, ClipMiss.TextMismatch, 7);
        misses.Note(1, ClipMiss.TextMismatch, 3);
        misses.Note(2, ClipMiss.NoClip, 9);
        misses.Note(3, ClipMiss.FileMissing, 2);
        misses.Note(4, ClipMiss.None, 5);
        misses.Note(5, ClipMiss.NoClip, -1);

        Assert.Equal("text_mismatch 3,7; no_clip 9; file_missing 2", misses.Where());
        Assert.Equal(string.Empty, new ClipMisses().Where());
    }

    [Fact]
    public void ClipMissesCutALongListOfPositions()
    {
        var misses = new ClipMisses();
        for (int position = 0; position < ClipMisses.MaxPositionsShown + 3; position++)
        {
            misses.Note(position, ClipMiss.TextMismatch, position);
        }

        Assert.Equal("text_mismatch 0,1,2,3,4,5,6,7+3", misses.Where());
    }
}
