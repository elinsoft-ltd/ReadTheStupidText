using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 739 D2: the runs in flight. A Cancel from the page stops a run the page only joined, a run that was cancelled is never joined, and a joiner that goes away stops nothing.</summary>
public class DownloadCancelRunsTests
{
    private const string Book = "7ba11686000000000000000000000001";

    private static Task<DownloadOutcome> UntilCancelled(CancellationToken token, TaskCompletionSource? started = null)
    {
        return Task.Run(async () =>
        {
            started?.TrySetResult();
            try
            {
                await Task.Delay(Timeout.Infinite, token);
            }
            catch (OperationCanceledException)
            {
                return DownloadOutcome.Cancelled;
            }

            return DownloadOutcome.Done;
        });
    }

    [Fact]
    public async Task A_cancel_from_the_page_stops_a_run_it_only_joined_and_the_starter_gets_cancelled()
    {
        var runs = new DownloadRuns();
        var started = new TaskCompletionSource();
        Task<DownloadOutcome> starter = await runs.JoinOrStartAsync(Book, CancellationToken.None, token => UntilCancelled(token, started));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Task<DownloadOutcome> joiner = await runs.JoinOrStartAsync(Book, CancellationToken.None, _ => throw new InvalidOperationException("a second run started"));

        Assert.Same(starter, joiner);
        Assert.True(runs.Cancel(Book));
        Assert.Equal(DownloadOutcome.Cancelled, await starter.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.True(runs.WasCancelledByUser(Book));
    }

    [Fact]
    public async Task A_new_get_right_after_a_cancel_starts_a_fresh_run_and_never_joins_the_cancelled_one()
    {
        var runs = new DownloadRuns();
        var release = new TaskCompletionSource();
        int starts = 0;
        Task<DownloadOutcome> first = await runs.JoinOrStartAsync(Book, CancellationToken.None, async token =>
        {
            starts++;
            try
            {
                await Task.Delay(Timeout.Infinite, token);
            }
            catch (OperationCanceledException)
            {
                await release.Task; // the cancelled run is still ending (its part files are being deleted)
                return DownloadOutcome.Cancelled;
            }

            return DownloadOutcome.Done;
        });
        runs.Cancel(Book);

        Task<Task<DownloadOutcome>> second = runs.JoinOrStartAsync(Book, CancellationToken.None, token => { starts++; return Task.FromResult(DownloadOutcome.Done); });
        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.False(second.IsCompleted); // waits for the cancelled run to end first
        release.SetResult();

        Task<DownloadOutcome> fresh = await second.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.NotSame(first, fresh);
        Assert.Equal(DownloadOutcome.Cancelled, await first);
        Assert.Equal(DownloadOutcome.Done, await fresh);
        Assert.Equal(2, starts);
    }

    [Fact]
    public async Task A_joiner_that_goes_away_does_not_stop_a_run_someone_else_started()
    {
        var runs = new DownloadRuns();
        var started = new TaskCompletionSource();
        var finish = new TaskCompletionSource<DownloadOutcome>();
        Task<DownloadOutcome> run = await runs.JoinOrStartAsync(Book, CancellationToken.None, _ => { started.TrySetResult(); return finish.Task; });
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        using var joinerGone = new CancellationTokenSource();
        Task<DownloadOutcome> joined = await runs.JoinOrStartAsync(Book, joinerGone.Token, _ => throw new InvalidOperationException("a second run started"));
        await joinerGone.CancelAsync();

        Assert.Same(run, joined);
        Assert.False(run.IsCompleted);
        Assert.False(runs.WasCancelledByUser(Book));
        finish.SetResult(DownloadOutcome.Done);
        Assert.Equal(DownloadOutcome.Done, await run);
    }

    [Fact]
    public async Task The_starters_own_token_still_stops_its_run()
    {
        var runs = new DownloadRuns();
        using var starterToken = new CancellationTokenSource();
        Task<DownloadOutcome> run = await runs.JoinOrStartAsync(Book, starterToken.Token, token => UntilCancelled(token));
        await starterToken.CancelAsync();

        Assert.Equal(DownloadOutcome.Cancelled, await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.False(runs.WasCancelledByUser(Book)); // the page's own Cancel goes through CancelRun too; a token alone is no "user cancelled" note
    }

    [Fact]
    public async Task A_cancel_after_the_run_ended_does_nothing_and_a_later_get_starts_afresh()
    {
        var runs = new DownloadRuns();
        Task<DownloadOutcome> run = await runs.JoinOrStartAsync(Book, CancellationToken.None, _ => Task.FromResult(DownloadOutcome.Done));
        await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        await Task.Delay(50, TestContext.Current.CancellationToken);

        Assert.False(runs.Cancel(Book));
        Assert.False(runs.IsRunning(Book));
        Assert.False(runs.WasCancelledByUser(Book));
        Task<DownloadOutcome> next = await runs.JoinOrStartAsync(Book, CancellationToken.None, _ => Task.FromResult(DownloadOutcome.Done));
        Assert.NotSame(run, next);
    }

    [Fact]
    public async Task Asking_for_the_book_again_ends_the_cancelled_note()
    {
        var runs = new DownloadRuns();
        var started = new TaskCompletionSource();
        Task<DownloadOutcome> run = await runs.JoinOrStartAsync(Book, CancellationToken.None, token => UntilCancelled(token, started));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        runs.Cancel(Book);
        await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.True(runs.WasCancelledByUser(Book));

        runs.ForgetUserCancel(Book);

        Assert.False(runs.WasCancelledByUser(Book));
    }
}
