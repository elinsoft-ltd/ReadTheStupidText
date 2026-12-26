using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 647 parts C and D: the end of the retry schedule, a forced run when the network is back, and what the store page says while prices load or after they failed.</summary>
public class PriceRetryEndTests
{
    private static StoreCardPlan Plan(StoreAction action) => new(BookState.Buyable, action, null);

    [Fact]
    public async Task The_end_hook_runs_once_when_the_whole_schedule_found_no_price()
    {
        int ended = 0;
        var retry = new PriceReadRetry(() => Task.CompletedTask, wait: (_, _) => Task.CompletedTask, ended: () => ended++);

        retry.Note(retryable: true, failed: true);
        await retry.Schedule;

        Assert.Equal(1, ended);
        Assert.False(retry.IsRunning);
    }

    [Fact]
    public async Task The_end_hook_does_not_run_when_a_retry_succeeds()
    {
        int ended = 0;
        PriceReadRetry retry = null!;
        retry = new PriceReadRetry(() =>
        {
            retry.Note(retryable: false);
            return Task.CompletedTask;
        }, wait: (_, _) => Task.CompletedTask, ended: () => ended++);

        retry.Note(retryable: true, failed: true);
        await retry.Schedule;

        Assert.Equal(0, ended);
    }

    [Fact]
    public async Task The_end_hook_does_not_run_when_the_retry_is_disposed()
    {
        int ended = 0;
        var retry = new PriceReadRetry(() => Task.CompletedTask, wait: (_, cancel) => Task.Delay(Timeout.Infinite, cancel), ended: () => ended++);

        retry.Note(retryable: true, failed: true);
        retry.Dispose();
        await retry.Schedule;

        Assert.Equal(0, ended);
    }

    [Fact]
    public void A_failed_read_that_is_not_worth_asking_again_ends_the_schedule_at_once()
    {
        int ended = 0;
        var retry = new PriceReadRetry(() => Task.CompletedTask, wait: (_, _) => Task.CompletedTask, ended: () => ended++);

        retry.Note(retryable: false, failed: true);

        Assert.Equal(1, ended);
        Assert.False(retry.IsRunning);
    }

    [Fact]
    public void A_read_that_did_not_fail_and_is_not_retryable_ends_nothing()
    {
        int ended = 0;
        var retry = new PriceReadRetry(() => Task.CompletedTask, wait: (_, _) => Task.CompletedTask, ended: () => ended++);

        retry.Note(retryable: false, failed: false);

        Assert.Equal(0, ended);
    }

    [Fact]
    public async Task A_forced_trigger_runs_the_whole_schedule_again_though_the_last_read_said_stop()
    {
        int reads = 0;
        List<double> waited = [];
        var retry = new PriceReadRetry(() => Task.FromResult(++reads), wait: (delay, _) =>
        {
            waited.Add(delay.TotalSeconds);
            return Task.CompletedTask;
        });
        retry.Note(retryable: false);

        retry.Trigger();
        await retry.Schedule;
        Assert.Equal(0, reads);

        retry.Trigger(force: true);
        await retry.Schedule;

        Assert.Equal(4, reads); // one at once, then 2, 5 and 15 s
        Assert.Equal([2, 5, 15], waited);
    }

    [Fact]
    public void A_throwing_end_hook_never_breaks_the_retry()
    {
        var retry = new PriceReadRetry(() => Task.CompletedTask, wait: (_, _) => Task.CompletedTask, ended: () => throw new InvalidOperationException());

        retry.Note(retryable: false, failed: true);

        Assert.False(retry.IsRunning);
    }

    [Theory]
    [InlineData(true, true, false, false, StoreAnswer.PriceQueryFailed)]
    [InlineData(true, true, false, true, StoreAnswer.PricesLoading)]
    [InlineData(true, false, false, false, StoreAnswer.Answered)]
    [InlineData(true, false, false, true, StoreAnswer.PricesLoading)]
    [InlineData(false, true, false, true, StoreAnswer.NotReached)]
    [InlineData(true, false, true, true, StoreAnswer.Restricted)]
    public void The_answer_says_loading_only_while_the_retries_run(bool hasInternet, bool pricesFailed, bool restricted, bool retrying, StoreAnswer expected) =>
        Assert.Equal(expected, BookAccess.AnswerOf(hasInternet, pricesFailed, restricted, retrying));

    [Fact]
    public void A_book_with_no_price_while_the_retries_run_shows_loading_not_a_red_note()
    {
        StoreCardPlan plan = BookAccess.Plan(true, Paid(), false, new HashSet<string>(), new HashSet<string>(), null, StoreAnswer.PricesLoading);

        Assert.Equal(StoreAction.PricesLoading, plan.Action);
    }

    [Fact]
    public void A_priced_book_shows_Buy_even_while_the_retries_run()
    {
        StoreCardPlan plan = BookAccess.Plan(true, Paid(), false, new HashSet<string>(), new HashSet<string>(), "£0.99", StoreAnswer.PricesLoading);

        Assert.Equal(StoreAction.Buy, plan.Action);
    }

    [Fact]
    public void The_page_says_nothing_when_any_book_has_a_price()
    {
        Assert.Equal(PriceNotice.None, BookAccess.NoticeOf([Plan(StoreAction.Buy), Plan(StoreAction.NotForSaleNow)], StoreAnswer.Answered));
    }

    [Fact]
    public void The_page_says_loading_while_a_row_waits_and_none_has_a_price()
    {
        Assert.Equal(PriceNotice.Loading, BookAccess.NoticeOf([Plan(StoreAction.PricesLoading), Plan(StoreAction.PricesLoading)], StoreAnswer.PricesLoading));
    }

    [Fact]
    public void The_page_says_failed_once_the_retries_are_over_and_no_book_has_a_price()
    {
        Assert.Equal(PriceNotice.Failed, BookAccess.NoticeOf([Plan(StoreAction.NotForSaleNow), Plan(StoreAction.NotForSaleNow)], StoreAnswer.PriceQueryFailed));
    }

    [Fact]
    public void The_page_says_nothing_for_a_store_not_reached_and_a_restricted_device_has_its_own_message() // Slice 754 part D: it said nothing before
    {
        Assert.Equal(PriceNotice.None, BookAccess.NoticeOf([Plan(StoreAction.ConnectToBuy)], StoreAnswer.NotReached));
        Assert.Equal(PriceNotice.PaymentsNotAllowed, BookAccess.NoticeOf([Plan(StoreAction.NotForSaleNow)], StoreAnswer.Restricted));
    }

    [Fact]
    public void The_page_says_nothing_with_no_sold_book()
    {
        Assert.Equal(PriceNotice.None, BookAccess.NoticeOf([Plan(StoreAction.Get)], StoreAnswer.Answered));
    }

    // Slice 648c (check2 finding 1): a trigger from the front or the network that starts the schedule turns "failed" into "loading" with no read ending, so Changed is raised by the trigger itself, once.
    private static async Task<(PriceReadRetry Retry, Func<StoreAnswer> Answer)> FailedAndOverAsync(Func<bool> blocking)
    {
        PriceReadRetry retry = null!;
        retry = new PriceReadRetry(() => Task.CompletedTask, wait: (_, cancel) => blocking() ? Task.Delay(Timeout.Infinite, cancel) : Task.CompletedTask);
        retry.Note(retryable: true, failed: true);
        await retry.Schedule;
        return (retry, () => BookAccess.AnswerOf(hasInternet: true, pricesFailed: true, restricted: false, retrying: retry.IsRunning));
    }

    [Fact]
    public async Task A_trigger_that_starts_the_schedule_after_a_failure_raises_changed_once_and_the_answer_is_loading()
    {
        bool block = false;
        (PriceReadRetry retry, Func<StoreAnswer> answer) = await FailedAndOverAsync(() => block);
        Assert.Equal(StoreAnswer.PriceQueryFailed, answer());
        block = true;
        int changed = 0;

        bool raised = PriceRetryTrigger.TriggerAndTell(retry, force: false, answer, () => changed++);

        Assert.True(raised);
        Assert.Equal(1, changed);
        Assert.Equal(StoreAnswer.PricesLoading, answer());
        retry.Dispose();
    }

    [Fact]
    public async Task The_network_trigger_with_a_missing_price_raises_changed_once()
    {
        bool block = false;
        (PriceReadRetry retry, Func<StoreAnswer> answer) = await FailedAndOverAsync(() => block);
        block = true;
        int changed = 0;

        PriceRetryTrigger.TriggerAndTell(retry, force: true, answer, () => changed++);

        Assert.Equal(1, changed);
        retry.Dispose();
    }

    [Fact]
    public void A_trigger_with_nothing_wanted_raises_nothing()
    {
        var retry = new PriceReadRetry(() => Task.CompletedTask, wait: (_, cancel) => Task.Delay(Timeout.Infinite, cancel));
        int changed = 0;

        bool raised = PriceRetryTrigger.TriggerAndTell(retry, force: false, () => BookAccess.AnswerOf(true, false, false, retrying: retry.IsRunning), () => changed++);

        Assert.False(raised);
        Assert.Equal(0, changed);
        Assert.False(retry.IsRunning);
    }

    [Fact]
    public void A_trigger_while_the_schedule_already_shows_loading_raises_nothing()
    {
        var retry = new PriceReadRetry(() => Task.CompletedTask, wait: (_, cancel) => Task.Delay(Timeout.Infinite, cancel));
        retry.Note(retryable: true, failed: true);
        int changed = 0;

        bool raised = PriceRetryTrigger.TriggerAndTell(retry, force: true, () => BookAccess.AnswerOf(true, true, false, retrying: retry.IsRunning), () => changed++);

        Assert.False(raised);
        Assert.Equal(0, changed);
        Assert.True(retry.IsRunning);
        retry.Dispose();
    }

    private static StoreItem Paid() =>
        new("0123456789abcdef0123456789abcdef", "Goldilocks", "en", 1, 1, 5, 3, null, "/d", Sale: BookSale.Paid, ProductId: "p.goldilocks", UnlockedBy: ["p.goldilocks"]);
}
