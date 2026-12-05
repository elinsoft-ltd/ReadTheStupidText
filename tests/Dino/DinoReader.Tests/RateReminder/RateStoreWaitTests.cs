using Xunit;

namespace DinoReader.Tests;

/// <summary>The Windows wait for the Store's rating dialog (Slice 503): a timed-out or dismissed wait must never let the late dialog open the review page.</summary>
public class RateStoreWaitTests
{
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(50);

    [Fact]
    public async Task Finished_dialog_keeps_the_link_allowed()
    {
        Func<bool>? allowed = null;
        var result = await RateStoreWait.RunAsync(a => { allowed = a; return Task.CompletedTask; }, () => true, TimeSpan.FromSeconds(5), CancellationToken.None);

        Assert.Equal(RateStoreWaitResult.Finished, result);
        Assert.True(allowed!());
    }

    [Fact]
    public async Task Timeout_turns_the_late_link_off()
    {
        var never = new TaskCompletionSource();
        Func<bool>? allowed = null;
        var result = await RateStoreWait.RunAsync(a => { allowed = a; return never.Task; }, () => true, Short, CancellationToken.None);

        Assert.Equal(RateStoreWaitResult.TimedOut, result);
        Assert.False(allowed!());
    }

    [Fact]
    public async Task Card_gone_ends_the_wait_at_once_and_turns_the_link_off()
    {
        var never = new TaskCompletionSource();
        using var gone = new CancellationTokenSource();
        Func<bool>? allowed = null;
        Task<RateStoreWaitResult> run = RateStoreWait.RunAsync(a => { allowed = a; return never.Task; }, () => true, TimeSpan.FromMinutes(5), gone.Token);
        gone.Cancel();

        Assert.Equal(RateStoreWaitResult.CardGone, await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.False(allowed!());
    }

    [Fact]
    public async Task Card_already_gone_never_opens_the_store_dialog()
    {
        using var gone = new CancellationTokenSource();
        gone.Cancel();
        bool opened = false;
        var result = await RateStoreWait.RunAsync(_ => { opened = true; return Task.CompletedTask; }, () => true, TimeSpan.FromSeconds(5), gone.Token);

        Assert.Equal(RateStoreWaitResult.CardGone, result);
        Assert.False(opened);
    }

    [Fact]
    public async Task Locked_mode_turns_the_link_off_whatever_the_wait()
    {
        Func<bool>? allowed = null;
        await RateStoreWait.RunAsync(a => { allowed = a; return Task.CompletedTask; }, () => false, TimeSpan.FromSeconds(5), CancellationToken.None);

        Assert.False(allowed!());
    }
}
