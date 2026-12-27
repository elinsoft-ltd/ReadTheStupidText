using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 739 part D: the book page's Cancel, in Core. The visibility rule, where a Cancel is counted, the three moments (mid-book, retry wait, audio) and the in-flight runs a Cancel stops.</summary>
public class DownloadCancelTests
{
    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    public void Cancel_shows_for_the_whole_download_and_not_once_pressed(bool downloading, bool cancelling, bool shown)
    {
        Assert.Equal(shown, DownloadCancelRules.IsCancelVisible(downloading, cancelling));
    }

    [Fact]
    public void A_cancel_is_counted_where_the_run_is()
    {
        var run = new DownloadRunState();
        Assert.Equal(DownloadCancelStage.Book, run.StageNow(false));
        Assert.Equal(DownloadCancelStage.PurchaseWait, run.StageNow(true));
        run.SetNetworkWait(true);
        Assert.Equal(DownloadCancelStage.NetworkWait, run.StageNow(false));
        run.SetNetworkWait(false);
        run.BeginAudio();
        Assert.Equal(DownloadCancelStage.Audio, run.StageNow(false));
    }

    [Fact]
    public void A_run_ends_as_done_failed_cancelled_or_audio_cancelled()
    {
        var plain = new DownloadRunState();
        Assert.Equal(DownloadEndedOutcome.Done, plain.EndedAs(DownloadOutcome.Done));
        Assert.Equal(DownloadEndedOutcome.Failed, plain.EndedAs(DownloadOutcome.Failed));
        Assert.Equal(DownloadEndedOutcome.Cancelled, plain.EndedAs(DownloadOutcome.Cancelled));
        var audio = new DownloadRunState();
        audio.MarkAudioCancelled();
        Assert.Equal(DownloadEndedOutcome.AudioCancelled, audio.EndedAs(DownloadOutcome.Done));
        Assert.Equal(DownloadEndedOutcome.Failed, audio.EndedAs(DownloadOutcome.Failed));
    }

    // D3, the retry wait: Cancel ends it at once, with no retry, no tally report and no failure.
    [Fact]
    public async Task Cancel_in_the_retry_wait_ends_it_at_once_and_is_counted_as_a_network_wait()
    {
        var run = new DownloadRunState();
        var reported = new List<ResumeOutcome>();
        using var cancel = new CancellationTokenSource();
        int attempts = 0;
        var waiting = new TaskCompletionSource();
        Task retry = ResumeRetry.RunAsync(
            () => { attempts++; return Task.FromException(new IOException("drop")); },
            ex => ResumeRetry.IsDrop(ex, cancel.IsCancellationRequested),
            (_, token) => { waiting.TrySetResult(); return Task.Delay(Timeout.Infinite, token); },
            token => Task.Delay(Timeout.Infinite, token),
            new ResumeTally(reported.Add, run),
            cancel.Token);

        await waiting.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal(DownloadCancelStage.NetworkWait, run.StageNow(false));
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => retry.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));

        Assert.Equal(1, attempts);
        Assert.Empty(reported);
        Assert.Equal(DownloadCancelStage.Book, run.StageNow(false));
    }

    // D3, mid-book: the run ends Cancelled at once, shows no error, reports no fallback.
    [Fact]
    public async Task Cancel_mid_book_ends_the_run_cancelled_with_no_error_and_no_fallback()
    {
        using var cancel = new CancellationTokenSource();
        var fetching = new TaskCompletionSource();
        var logged = new List<Exception>();
        var reported = new List<Exception>();
        var recorded = new List<Exception>();
        StoreDownloadSteps steps = Steps(logged, reported, recorded, fetch: async () =>
        {
            fetching.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancel.Token);
            return PictureSize.Standard;
        });

        Task<DownloadOutcome> run = StoreDownloadRun.RunAsync(steps, cancel.Token);
        await fetching.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        await cancel.CancelAsync();

        Assert.Equal(DownloadOutcome.Cancelled, await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Empty(logged);
        Assert.Empty(reported);
        Assert.Empty(recorded);
    }

    // D3, mid-audio: the book stays (Done), only the audio stops, and the run says so.
    [Fact]
    public async Task Cancel_mid_audio_keeps_the_book_and_marks_the_audio_cancelled()
    {
        using var cancel = new CancellationTokenSource();
        var run = new DownloadRunState();
        var reported = new List<Exception>();
        StoreDownloadSteps steps = Steps([], reported, [], packs: async () =>
        {
            run.BeginAudio();
            await cancel.CancelAsync();
            cancel.Token.ThrowIfCancellationRequested();
            await Task.CompletedTask;
        }, onAudioCancelled: run.MarkAudioCancelled);

        DownloadOutcome outcome = await StoreDownloadRun.RunAsync(steps, cancel.Token);

        Assert.Equal(DownloadOutcome.Done, outcome);
        Assert.Equal(DownloadEndedOutcome.AudioCancelled, run.EndedAs(outcome));
        Assert.Empty(reported);
    }

    private static StoreDownloadSteps Steps(List<Exception> logged, List<Exception> reported, List<Exception> recorded, Func<Task<PictureSize>>? fetch = null, Func<Task>? packs = null, Action? onAudioCancelled = null) => new()
    {
        IsInstalled = () => Task.FromResult(false),
        Prepare = () => Task.CompletedTask,
        Fetch = fetch ?? (() => Task.FromResult(PictureSize.Standard)),
        Import = _ => Task.FromResult(true),
        RecordImported = _ => { },
        InstallPacks = packs ?? (() => Task.CompletedTask),
        OnAudioCancelled = onAudioCancelled,
        IsExpectedFailure = ex => ex is HttpRequestException or IOException or OperationCanceledException,
        LogFailure = logged.Add,
        ReportFailure = reported.Add,
        RecordFailure = recorded.Add,
    };

    [Fact]
    public void The_wire_names_are_the_ones_the_Worker_lists()
    {
        string lists = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "worker", "events", "lists.ts"));
        Assert.Equal(Names(lists, "DOWNLOAD_CANCEL_STAGES").Order(), Enum.GetValues<DownloadCancelStage>().Select(DownloadCancelWire.NameOf).Order());
        Assert.Equal(Names(lists, "DOWNLOAD_ENDED_OUTCOMES").Order(), Enum.GetValues<DownloadEndedOutcome>().Select(DownloadCancelWire.NameOf).Order());
    }

    private static string[] Names(string source, string list)
    {
        System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(source, list + @" = \[(?<names>[^\]]*)\]");
        Assert.True(match.Success, list);
        return System.Text.RegularExpressions.Regex.Matches(match.Groups["names"].Value, "\"([a-z_]+)\"").Select(m => m.Groups[1].Value).ToArray();
    }
}
