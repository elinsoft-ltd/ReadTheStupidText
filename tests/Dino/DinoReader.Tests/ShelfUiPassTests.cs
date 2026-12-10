using DinoReader.Core;

namespace DinoReader.Tests;

public class ShelfUiPassTests
{
    [Fact]
    public async Task The_shelf_runs_before_the_chrome_and_both_are_taken()
    {
        var pending = new PendingUiWork();
        pending.Request(UiWork.Shelf | UiWork.Chrome);
        var order = new List<string>();
        var pass = new ShelfUiPass(pending, () => true, () => UiWork.Shelf | UiWork.Chrome,
            _ => { order.Add("shelf"); return Task.CompletedTask; }, _ => { order.Add("ui"); return Task.CompletedTask; });

        bool done = await pass.RunAsync(UiWork.Shelf);

        Assert.Equal(["shelf", "ui"], order);
        Assert.True(done);
    }

    [Fact]
    public async Task Without_a_handler_the_shelf_stays_pending_and_the_pass_says_so()
    {
        var pending = new PendingUiWork();
        pending.Request(UiWork.Shelf);
        bool shelfRan = false;
        var pass = new ShelfUiPass(pending, () => false, () => UiWork.None, _ => { shelfRan = true; return Task.CompletedTask; }, _ => Task.CompletedTask);

        bool done = await pass.RunAsync(UiWork.Shelf);

        Assert.False(shelfRan);
        Assert.False(done);
        Assert.True(pending.Has(UiWork.Shelf));
    }

    [Fact]
    public async Task A_pass_that_did_not_ask_for_the_shelf_is_done_even_when_the_shelf_waits()
    {
        var pending = new PendingUiWork();
        pending.Request(UiWork.Shelf);
        var pass = new ShelfUiPass(pending, () => false, () => UiWork.None, _ => Task.CompletedTask, _ => Task.CompletedTask);

        Assert.True(await pass.RunAsync(UiWork.Chrome));
    }

    [Fact]
    public async Task The_rebuild_pass_skips_a_check_when_the_languages_did_not_change()
    {
        var pending = new PendingUiWork();
        bool rebuilt = false;
        var pass = new ShelfRebuildPass(pending, () => true, () => false, () => { rebuilt = true; return Task.FromResult(true); }, _ => { });

        await pass.RunAsync(UiWork.Shelf);

        Assert.False(rebuilt);
    }

    [Fact]
    public async Task A_forced_pass_rebuilds_without_asking_the_languages()
    {
        var pending = new PendingUiWork();
        bool rebuilt = false;
        var pass = new ShelfRebuildPass(pending, () => true, () => throw new InvalidOperationException(), () => { rebuilt = true; return Task.FromResult(true); }, _ => { });

        await pass.RunAsync(UiWork.Shelf | UiWork.ShelfForce);

        Assert.True(rebuilt);
        Assert.False(pending.Any);
    }

    [Fact]
    public async Task A_rebuild_that_did_not_apply_comes_back_once_as_a_retry()
    {
        var pending = new PendingUiWork();
        var pass = new ShelfRebuildPass(pending, () => true, () => true, () => Task.FromResult(false), _ => { });

        await pass.RunAsync(UiWork.Shelf);

        Assert.True(pending.Has(UiWork.ShelfRetried));
        Assert.True(pending.Has(UiWork.Shelf));
    }

    [Fact]
    public async Task A_failure_is_reported_and_the_shelf_is_retried_once()
    {
        var pending = new PendingUiWork();
        Exception? reported = null;
        var pass = new ShelfRebuildPass(pending, () => true, () => true, () => throw new InvalidOperationException("boom"), ex => reported = ex);

        await pass.RunAsync(UiWork.Shelf);

        Assert.IsType<InvalidOperationException>(reported);
        Assert.True(pending.Has(UiWork.ShelfRetried));
    }

    [Fact]
    public async Task A_cancel_after_the_page_went_is_silent_and_keeps_the_shelf_pending()
    {
        var pending = new PendingUiWork();
        bool reported = false;
        var pass = new ShelfRebuildPass(pending, () => false, () => true, () => throw new OperationCanceledException(), _ => reported = true);

        await pass.RunAsync(UiWork.Shelf);

        Assert.False(reported);
        Assert.True(pending.Has(UiWork.Shelf));
    }

    [Fact]
    public async Task A_cancel_with_the_page_alive_is_a_real_failure()
    {
        var pending = new PendingUiWork();
        bool reported = false;
        var pass = new ShelfRebuildPass(pending, () => true, () => true, () => throw new OperationCanceledException(), _ => reported = true);

        await pass.RunAsync(UiWork.Shelf);

        Assert.True(reported);
    }

    [Fact]
    public async Task A_timeout_is_reported_even_without_a_page()
    {
        var pending = new PendingUiWork();
        bool reported = false;
        var timeout = new TaskCanceledException("t", new TimeoutException());
        var pass = new ShelfRebuildPass(pending, () => false, () => true, () => throw timeout, _ => reported = true);

        await pass.RunAsync(UiWork.Shelf);

        Assert.True(reported);
    }
}
