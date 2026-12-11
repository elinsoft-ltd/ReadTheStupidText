using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 555: the download run's order and outcomes, with a fake fetch: offline, a stalled part, a wrong size, a cancel, a retry that succeeds.</summary>
public class StoreDownloadRunTests
{
    private sealed class Fake
    {
        public bool Installed;
        public Func<Task<PictureSize>> Fetch = () => Task.FromResult(PictureSize.Standard);
        public bool ImportOk = true;
        public Func<Task> Packs = () => Task.CompletedTask;
        public List<string> Calls = [];
        public List<Exception> Logged = [];
        public List<Exception> Reported = [];
        public List<Exception> Recorded = [];

        public StoreDownloadSteps Steps() => new()
        {
            IsInstalled = () => Task.FromResult(Installed),
            Prepare = () => { Calls.Add("prepare"); return Task.CompletedTask; },
            Fetch = () => { Calls.Add("fetch"); return Fetch(); },
            Import = size => { Calls.Add($"import:{size}"); return Task.FromResult(ImportOk); },
            RecordImported = size => Calls.Add($"record:{size}"),
            InstallPacks = () => { Calls.Add("packs"); return Packs(); },
            IsExpectedFailure = ex => ex is HttpRequestException or IOException or OperationCanceledException or InvalidDataException,
            LogFailure = Logged.Add,
            ReportFailure = Reported.Add,
            RecordFailure = Recorded.Add,
        };
    }

    [Fact]
    public async Task AlreadyOnTheShelf_IsDone_WithNothingFetched()
    {
        var fake = new Fake { Installed = true };

        Assert.Equal(DownloadOutcome.Done, await StoreDownloadRun.RunAsync(fake.Steps(), CancellationToken.None));
        Assert.Empty(fake.Calls);
    }

    [Fact]
    public async Task HappyPath_RunsInOrder_AndRecordsTheFetchedSize()
    {
        var fake = new Fake { Fetch = () => Task.FromResult(PictureSize.High) };

        Assert.Equal(DownloadOutcome.Done, await StoreDownloadRun.RunAsync(fake.Steps(), CancellationToken.None));
        Assert.Equal(["prepare", "fetch", "import:High", "record:High", "packs"], fake.Calls);
        Assert.Empty(fake.Reported);
    }

    [Fact]
    public async Task Offline_Fails_ReportsAndRecordsTheError()
    {
        var offline = new HttpRequestException("no route");
        var fake = new Fake { Fetch = () => throw offline };

        Assert.Equal(DownloadOutcome.Failed, await StoreDownloadRun.RunAsync(fake.Steps(), CancellationToken.None));
        Assert.Equal([offline], fake.Reported);
        Assert.Equal([offline], fake.Recorded);
        Assert.DoesNotContain("import:Standard", fake.Calls);
    }

    [Theory]
    [InlineData(System.Net.HttpStatusCode.TooManyRequests)]
    [InlineData(System.Net.HttpStatusCode.PaymentRequired)]
    public async Task ARefusedDownload_Fails_AndIsLoggedReportedAndRecordedOnce_ForTheRowsMessage(System.Net.HttpStatusCode status)
    {
        var refused = new HttpRequestException("refused", null, status);
        var fake = new Fake { Fetch = () => throw refused };

        Assert.Equal(DownloadOutcome.Failed, await StoreDownloadRun.RunAsync(fake.Steps(), CancellationToken.None));
        Assert.Equal([refused], fake.Logged);
        Assert.Equal([refused], fake.Reported);
        Assert.Equal([refused], fake.Recorded);
        Assert.Equal(["prepare", "fetch"], fake.Calls);
    }

    [Fact]
    public async Task AStalledPart_SurfacesAsACancelNobodyAskedFor_SoItFailsAndIsReported()
    {
        var stalled = new OperationCanceledException("no bytes for 30 s");
        var fake = new Fake { Fetch = () => throw stalled };

        Assert.Equal(DownloadOutcome.Failed, await StoreDownloadRun.RunAsync(fake.Steps(), CancellationToken.None));
        Assert.Equal([stalled], fake.Reported);
    }

    [Fact]
    public async Task AWrongSize_RefusedByTheImport_FailsWithoutRecordingABook()
    {
        var fake = new Fake { ImportOk = false };

        Assert.Equal(DownloadOutcome.Failed, await StoreDownloadRun.RunAsync(fake.Steps(), CancellationToken.None));
        Assert.DoesNotContain("record:Standard", fake.Calls);
        Assert.DoesNotContain("packs", fake.Calls);
    }

    [Fact]
    public async Task ACappedPackageThatIsTooLarge_FailsAsAStorageFailure()
    {
        var fake = new Fake { Fetch = () => throw new IOException("bigger than the cap") };

        Assert.Equal(DownloadOutcome.Failed, await StoreDownloadRun.RunAsync(fake.Steps(), CancellationToken.None));
        Assert.Single(fake.Recorded);
    }

    [Fact]
    public async Task ARetryThatSucceeds_ThroughTheLagRetry_IsDone()
    {
        int attempts = 0;
        var fake = new Fake();
        fake.Fetch = () => PurchaseLagRetry.RunAsync(
            () => ++attempts < 3 ? throw new HttpRequestException("403") : Task.FromResult(PictureSize.Standard),
            ex => ex is HttpRequestException,
            (_, _) => Task.CompletedTask,
            _ => { },
            CancellationToken.None);

        Assert.Equal(DownloadOutcome.Done, await StoreDownloadRun.RunAsync(fake.Steps(), CancellationToken.None));
        Assert.Equal(3, attempts);
        Assert.Empty(fake.Reported);
    }

    [Fact]
    public async Task ACancelBeforeTheImport_IsCancelled_AndNotReported()
    {
        using var cts = new CancellationTokenSource();
        var fake = new Fake { Fetch = () => { cts.Cancel(); throw new OperationCanceledException(cts.Token); } };

        Assert.Equal(DownloadOutcome.Cancelled, await StoreDownloadRun.RunAsync(fake.Steps(), cts.Token));
        Assert.Empty(fake.Reported);
        Assert.Empty(fake.Recorded);
    }

    [Fact]
    public async Task ACancelDuringThePacks_StillLeavesTheBookDone()
    {
        using var cts = new CancellationTokenSource();
        var fake = new Fake { Packs = () => { cts.Cancel(); throw new OperationCanceledException(cts.Token); } };

        Assert.Equal(DownloadOutcome.Done, await StoreDownloadRun.RunAsync(fake.Steps(), cts.Token));
    }

    [Fact]
    public async Task ACancelSurfacingAsAnotherException_FailsButIsNotReported()
    {
        using var cts = new CancellationTokenSource();
        var fake = new Fake { Fetch = () => { cts.Cancel(); throw new IOException("stream cut"); } };

        Assert.Equal(DownloadOutcome.Failed, await StoreDownloadRun.RunAsync(fake.Steps(), cts.Token));
        Assert.Empty(fake.Reported);
        Assert.Single(fake.Recorded);
        Assert.Single(fake.Logged); // the debug line is written even when the failure came during a cancel
    }

    [Fact]
    public async Task AnUnexpectedException_GoesToTheCaller()
    {
        var fake = new Fake { Fetch = () => throw new NullReferenceException() };

        await Assert.ThrowsAsync<NullReferenceException>(() => StoreDownloadRun.RunAsync(fake.Steps(), CancellationToken.None));
        Assert.Empty(fake.Reported);
    }
}
