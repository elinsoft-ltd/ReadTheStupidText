using System.IO.Compression;
using System.Text;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 739 C2: the pack store's side-by-side install: download first, publish only once the book is on the shelf, gates never held while waiting. Driven with signals, never with delays.</summary>
public sealed class AudioPackStoreBesideTests : IDisposable
{
    private const string BookA = "0123456789abcdef0123456789abcdef";
    private const string BookB = "fedcba9876543210fedcba9876543210";
    private const string Text = "a text";
    private static readonly TimeSpan HangGuard = TimeSpan.FromSeconds(20);

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "dino-audio-beside-test-" + Guid.NewGuid().ToString("N"));

    private string Cache => Path.Combine(_dir, "cache");

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    private AudioPackStore Store(IAudioPackFetcher fetcher) => new(Path.Combine(_dir, "packs"), Cache, fetcher, _ => { });

    private static byte[] Zip()
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using (Stream manifest = zip.CreateEntry("manifest.json").Open())
            {
                manifest.Write(Encoding.UTF8.GetBytes($$"""{"version":3,"book":"b","language":"fa","entries":[{"index":0,"hash":"{{PremadeAudio.HashOf(Text + "a.m4a")}}","clip":"a.m4a"}]}"""));
            }

            using Stream clip = zip.CreateEntry("a.m4a").Open();
            clip.Write([1, 2, 3]);
        }

        return stream.ToArray();
    }

    private static AudioPackInfo Info(byte[] zip) => CurrentReader.Pack(1, zip.Length, "u");

    private string PartOf(string book) => Path.Combine(Cache, "audio-packs", PartFiles.PackPart(book, "fa", 1));

    // A fetcher the test steers: it writes the zip, says it started, and waits for Release (or the cancel) before it returns.
    private sealed class GatedFetcher(byte[] content, bool writeSidecar = false) : IAudioPackFetcher
    {
        public readonly TaskCompletionSource Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly TaskCompletionSource Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Calls;
        public bool Hold = true;
        public bool MakePartOld;

        public async Task FetchAsync(string url, string toPath, IProgress<long> bytesSoFar, CancellationToken cancel)
        {
            Interlocked.Increment(ref Calls);
            File.WriteAllBytes(toPath, content);
            if (writeSidecar)
            {
                File.WriteAllText(ResumableDownload.MetaPathOf(toPath), "{}");
            }

            if (MakePartOld)
            {
                File.SetLastWriteTimeUtc(toPath, DateTime.UtcNow.AddDays(-30));
            }

            Started.TrySetResult();
            if (Hold)
            {
                await Release.Task.WaitAsync(cancel);
            }

            bytesSoFar.Report(content.Length);
        }
    }

    private static Task<PackInstall> Beside(AudioPackStore store, string book, byte[] zip, Task<bool> onShelf, CancellationToken cancel, Func<bool>? keep = null, CancellationToken reader = default) =>
        store.InstallBesideAsync(book, "fa", Info(zip), null, cancel, reader, onShelf, keep ?? (() => false));

    private static TaskCompletionSource<bool> Shelf() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static List<string> Counted(AudioPackStore store)
    {
        var details = new List<string>();
        store.Outcome += (_, _, detail, _) => details.Add(detail);
        return details;
    }

    [Fact]
    public async Task BookDroppedAfterThePackStarted_CountsNoEndForThePack()
    {
        byte[] zip = Zip();
        var fetcher = new GatedFetcher(zip);
        AudioPackStore store = Store(fetcher);
        List<string> details = Counted(store);
        using var bookEnded = new CancellationTokenSource();

        Task<PackInstall> install = Beside(store, BookA, zip, Shelf().Task, bookEnded.Token);
        await fetcher.Started.Task.WaitAsync(HangGuard, TestContext.Current.CancellationToken);
        await bookEnded.CancelAsync();

        Assert.Equal(PackInstall.Cancelled, await install.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
        Assert.Equal([AudioPackUsage.PackStarted], details); // neither cancelled nor failed
        Assert.False(store.FailedThisLaunch(BookA, "fa"));
    }

    [Fact]
    public async Task BookThatNeverReachesTheShelf_CountsNoEndForItsDownloadedPack()
    {
        byte[] zip = Zip();
        var fetcher = new GatedFetcher(zip) { Hold = false };
        AudioPackStore store = Store(fetcher);
        List<string> details = Counted(store);

        Assert.Equal(PackInstall.Cancelled, await Beside(store, BookA, zip, Task.FromResult(false), CancellationToken.None).WaitAsync(HangGuard, TestContext.Current.CancellationToken));
        Assert.Equal([AudioPackUsage.PackStarted], details);
    }

    [Theory]
    [InlineData(true)] // while the zip downloads
    [InlineData(false)] // downloaded, waiting for the book
    public async Task ReadersCancel_CountsExactlyOneCancelled(bool whileDownloading)
    {
        byte[] zip = Zip();
        var fetcher = new GatedFetcher(zip) { Hold = whileDownloading };
        AudioPackStore store = Store(fetcher);
        List<string> details = Counted(store);
        using var reader = new CancellationTokenSource();

        Task<PackInstall> install = Beside(store, BookA, zip, Shelf().Task, reader.Token, reader: reader.Token);
        await fetcher.Started.Task.WaitAsync(HangGuard, TestContext.Current.CancellationToken);
        await reader.CancelAsync();

        Assert.Equal(PackInstall.Cancelled, await install.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
        Assert.Equal([AudioPackUsage.PackStarted, AudioPackUsage.PackCancelled], details);
    }

    [Fact]
    public async Task Pack_DownloadsAtOnce_ButPublishesOnlyWhenTheBookIsOnTheShelf()
    {
        byte[] zip = Zip();
        var fetcher = new GatedFetcher(zip) { Hold = false };
        AudioPackStore store = Store(fetcher);
        TaskCompletionSource<bool> shelf = Shelf();

        Task<PackInstall> install = Beside(store, BookA, zip, shelf.Task, CancellationToken.None);
        await fetcher.Started.Task.WaitAsync(HangGuard, TestContext.Current.CancellationToken);
        for (int i = 0; i < 25; i++)
        {
            await Task.Yield();
        }

        Assert.False(install.IsCompleted);
        Assert.Null(store.InstalledVersion(BookA, "fa")); // downloaded, not published

        shelf.SetResult(true);
        Assert.Equal(PackInstall.Installed, await install.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
        Assert.Equal(1, store.InstalledVersion(BookA, "fa"));
        Assert.False(File.Exists(PartOf(BookA)));
    }

    [Fact]
    public async Task BookNotOnTheShelf_PublishesNothing_AndDeletesTheFinishedPart()
    {
        byte[] zip = Zip();
        var fetcher = new GatedFetcher(zip, writeSidecar: true) { Hold = false };
        AudioPackStore store = Store(fetcher);
        TaskCompletionSource<bool> shelf = Shelf();

        Task<PackInstall> install = Beside(store, BookA, zip, shelf.Task, CancellationToken.None, keep: () => true);
        await fetcher.Started.Task.WaitAsync(HangGuard, TestContext.Current.CancellationToken);
        shelf.SetResult(false);

        Assert.Equal(PackInstall.Cancelled, await install.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
        Assert.Null(store.InstalledVersion(BookA, "fa"));
        Assert.False(File.Exists(PartOf(BookA))); // a whole zip is not a resume point
    }

    [Fact]
    public async Task StopWhileDownloading_KeepsTheUnfinishedPart_OnlyWhenTheBookDropped()
    {
        foreach (bool keep in new[] { true, false })
        {
            byte[] zip = Zip();
            var fetcher = new GatedFetcher(zip, writeSidecar: true);
            AudioPackStore store = Store(fetcher);
            using var stop = new CancellationTokenSource();

            Task<PackInstall> install = Beside(store, keep ? BookA : BookB, zip, Shelf().Task, stop.Token, () => keep);
            await fetcher.Started.Task.WaitAsync(HangGuard, TestContext.Current.CancellationToken);
            await stop.CancelAsync();

            Assert.Equal(PackInstall.Cancelled, await install.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
            Assert.Equal(keep, File.Exists(PartOf(keep ? BookA : BookB))); // a drop keeps it for the resume, a Cancel or a bad book deletes it
            Assert.Null(store.InstalledVersion(keep ? BookA : BookB, "fa"));
        }
    }

    [Fact]
    public async Task AnotherBooksAudio_IsNotBlockedByOneWaitingForItsBook()
    {
        byte[] zip = Zip();
        var fetcher = new GatedFetcher(zip) { Hold = false };
        AudioPackStore store = Store(fetcher);
        TaskCompletionSource<bool> shelf = Shelf();

        Task<PackInstall> waiting = Beside(store, BookA, zip, shelf.Task, CancellationToken.None);
        await fetcher.Started.Task.WaitAsync(HangGuard, TestContext.Current.CancellationToken);

        // Book A's pack sits downloaded, waiting for its book. B installs the old way and the new way meanwhile.
        Assert.Equal(PackInstall.Installed, await store.InstallAsync(BookB, "fa", Info(zip), null, CancellationToken.None).WaitAsync(HangGuard, TestContext.Current.CancellationToken));
        await store.DeleteBookAsync(BookB, TestContext.Current.CancellationToken).WaitAsync(HangGuard, TestContext.Current.CancellationToken);
        Assert.Equal(PackInstall.Installed, await Beside(store, BookB, zip, Task.FromResult(true), CancellationToken.None).WaitAsync(HangGuard, TestContext.Current.CancellationToken));
        Assert.False(waiting.IsCompleted);

        shelf.SetResult(true);
        Assert.Equal(PackInstall.Installed, await waiting.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task OnlyOneDownloadRunsAtATime_EvenWhenTheFirstIsWaitingForItsBook()
    {
        byte[] zip = Zip();
        var first = new GatedFetcher(zip);
        AudioPackStore store = Store(first);
        TaskCompletionSource<bool> shelf = Shelf();

        Task<PackInstall> a = Beside(store, BookA, zip, shelf.Task, CancellationToken.None);
        await first.Started.Task.WaitAsync(HangGuard, TestContext.Current.CancellationToken);
        Task<PackInstall> b = Beside(store, BookB, zip, Task.FromResult(true), CancellationToken.None);
        for (int i = 0; i < 25; i++)
        {
            await Task.Yield();
        }

        Assert.Equal(1, Volatile.Read(ref first.Calls)); // B's download has not begun while A's is still going
        first.Hold = false;
        first.Release.SetResult();
        shelf.SetResult(true);

        Assert.Equal(PackInstall.Installed, await a.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
        Assert.Equal(PackInstall.Installed, await b.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task BookDeletedWhileItsAudioDownloaded_DoesNotGetThePackBack()
    {
        byte[] zip = Zip();
        var fetcher = new GatedFetcher(zip);
        AudioPackStore store = Store(fetcher);
        List<string> details = Counted(store);

        Task<PackInstall> install = Beside(store, BookA, zip, Task.FromResult(true), CancellationToken.None);
        await fetcher.Started.Task.WaitAsync(HangGuard, TestContext.Current.CancellationToken);
        await store.DeleteBookAsync(BookA, TestContext.Current.CancellationToken);
        fetcher.Release.SetResult();

        Assert.Equal(PackInstall.Cancelled, await install.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
        Assert.Equal([AudioPackUsage.PackStarted], details); // the reader cancelled nothing
        Assert.Null(store.InstalledVersion(BookA, "fa"));
        Assert.False(File.Exists(PartOf(BookA)));
    }

    [Fact]
    public async Task PackRemovedWhileItDownloaded_DoesNotComeBack_EvenWithNoFolderYet()
    {
        byte[] zip = Zip();
        var fetcher = new GatedFetcher(zip);
        AudioPackStore store = Store(fetcher);
        List<string> details = Counted(store);

        Task<PackInstall> install = Beside(store, BookA, zip, Task.FromResult(true), CancellationToken.None);
        await fetcher.Started.Task.WaitAsync(HangGuard, TestContext.Current.CancellationToken);
        await store.RemoveAsync(BookA, "fa", TestContext.Current.CancellationToken); // no pack folder exists yet: the removal must still count
        fetcher.Release.SetResult();

        Assert.Equal(PackInstall.Cancelled, await install.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
        Assert.Equal([AudioPackUsage.PackStarted], details);
        Assert.Null(store.InstalledVersion(BookA, "fa"));
    }

    [Fact]
    public async Task StopWhileWaitingForTheDownloadGate_LeavesAnEarlierKeptPartAlone()
    {
        byte[] zip = Zip();
        var busy = new GatedFetcher(zip);
        AudioPackStore store = Store(busy);
        TaskCompletionSource<bool> otherShelf = Shelf();
        Task<PackInstall> other = Beside(store, BookA, zip, otherShelf.Task, CancellationToken.None); // holds the download gate
        await busy.Started.Task.WaitAsync(HangGuard, TestContext.Current.CancellationToken);

        Directory.CreateDirectory(Path.GetDirectoryName(PartOf(BookB))!);
        File.WriteAllBytes(PartOf(BookB), [1, 2]); // a part a dropped download of book B left, with its sidecar
        File.WriteAllText(ResumableDownload.MetaPathOf(PartOf(BookB)), "{}");
        using var stop = new CancellationTokenSource();
        Task<PackInstall> waiting = Beside(store, BookB, zip, Shelf().Task, stop.Token, () => true);
        for (int i = 0; i < 25; i++)
        {
            await Task.Yield();
        }

        await stop.CancelAsync(); // the book dropped again while this pack still waited for its turn

        Assert.Equal(PackInstall.Cancelled, await waiting.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
        Assert.True(File.Exists(PartOf(BookB)));
        Assert.True(File.Exists(ResumableDownload.MetaPathOf(PartOf(BookB))));
        busy.Release.SetResult();
        otherShelf.SetResult(false);
        Assert.Equal(PackInstall.Cancelled, await other.WaitAsync(HangGuard, TestContext.Current.CancellationToken)); // both tasks have ended
    }

    [Fact]
    public async Task TheSamePack_IsNeverDownloadedTwiceAtOnce()
    {
        byte[] zip = Zip();
        var fetcher = new GatedFetcher(zip);
        AudioPackStore store = Store(fetcher);

        Task<PackInstall> one = Beside(store, BookA, zip, Task.FromResult(true), CancellationToken.None);
        await fetcher.Started.Task.WaitAsync(HangGuard, TestContext.Current.CancellationToken);
        Task<PackInstall> two = store.InstallAsync(BookA, "fa", Info(zip), null, CancellationToken.None);
        for (int i = 0; i < 25; i++)
        {
            await Task.Yield();
        }

        Assert.Equal(1, Volatile.Read(ref fetcher.Calls));
        fetcher.Release.SetResult();

        Assert.Equal(PackInstall.Installed, await one.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
        Assert.Equal(PackInstall.AlreadyInstalled, await two.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
        Assert.Equal(1, Volatile.Read(ref fetcher.Calls));
    }

    [Fact]
    public async Task CleanupNeverDeletesThePartOfADownloadInFlight()
    {
        byte[] zip = Zip();
        var fetcher = new GatedFetcher(zip, writeSidecar: true) { MakePartOld = true };
        AudioPackStore store = Store(fetcher);
        TaskCompletionSource<bool> shelf = Shelf();

        Task<PackInstall> install = Beside(store, BookA, zip, shelf.Task, CancellationToken.None);
        await fetcher.Started.Task.WaitAsync(HangGuard, TestContext.Current.CancellationToken);

        store.CleanupInterrupted(); // the part is 30 days old: a cleanup would delete it, but it is in flight

        Assert.True(File.Exists(PartOf(BookA)));
        Assert.True(File.Exists(ResumableDownload.MetaPathOf(PartOf(BookA))));
        fetcher.Release.SetResult();
        shelf.SetResult(true);
        Assert.Equal(PackInstall.Installed, await install.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ASweepNeverDeletesAPackInFlight()
    {
        byte[] zip = Zip();
        var fetcher = new GatedFetcher(zip) { Hold = false };
        AudioPackStore store = Store(fetcher);
        await store.InstallAsync(BookB, "fa", Info(zip), null, CancellationToken.None); // gives the sweep a store folder to read
        TaskCompletionSource<bool> shelf = Shelf();

        Task<PackInstall> install = Beside(store, BookA, zip, shelf.Task, CancellationToken.None);
        await fetcher.Started.Task.WaitAsync(HangGuard, TestContext.Current.CancellationToken);
        await store.SweepAsync(() => Task.FromResult<ISet<string>?>(new HashSet<string> { BookB }), TestContext.Current.CancellationToken);
        shelf.SetResult(true);

        Assert.Equal(PackInstall.Installed, await install.WaitAsync(HangGuard, TestContext.Current.CancellationToken));
        Assert.Equal(1, store.InstalledVersion(BookA, "fa"));
    }
}
