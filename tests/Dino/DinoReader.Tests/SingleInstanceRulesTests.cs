using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 764 item 2: the pure decisions of the Windows single-instance code.</summary>
public class SingleInstanceRulesTests
{
    [Fact]
    public void A_second_start_ends_while_the_owner_lives_whether_or_not_the_redirect_worked() =>
        Assert.Equal(SingleInstanceAction.End, SingleInstanceRules.AfterRedirect(ownerAlive: true));

    [Fact]
    public void A_second_start_opens_the_app_when_the_owner_is_gone() =>
        Assert.Equal(SingleInstanceAction.Run, SingleInstanceRules.AfterRedirect(ownerAlive: false));

    [Fact]
    public void A_failure_of_the_single_instance_code_opens_the_app() =>
        Assert.Equal(SingleInstanceAction.Run, SingleInstanceRules.AfterFailure());

    [Fact]
    public void A_request_before_the_window_exists_is_remembered_and_shown_once_when_it_is_ready()
    {
        var pending = new PendingActivation();
        Assert.False(pending.Request());
        Assert.False(pending.Request());
        Assert.True(pending.WindowReady());
        Assert.False(pending.WindowReady());
    }

    [Fact]
    public void With_no_request_waiting_a_ready_window_shows_nothing() =>
        Assert.False(new PendingActivation().WindowReady());

    [Fact]
    public void A_request_after_the_window_is_ready_is_shown_at_once()
    {
        var pending = new PendingActivation();
        pending.WindowReady();
        Assert.True(pending.Request());
    }

    [Fact]
    public void A_request_while_the_window_is_gone_waits_for_the_next_window()
    {
        var pending = new PendingActivation();
        pending.WindowReady();
        pending.WindowGone();
        Assert.False(pending.Request());
        Assert.True(pending.WindowReady());
    }

    [Fact]
    public async Task Requests_from_many_threads_leave_one_show_for_the_ready_window()
    {
        var pending = new PendingActivation();
        await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => Task.Run(() => pending.Request())));
        Assert.True(pending.WindowReady());
        Assert.False(pending.WindowReady());
    }
}
