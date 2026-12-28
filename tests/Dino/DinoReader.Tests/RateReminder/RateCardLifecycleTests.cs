using Xunit;

namespace DinoReader.Tests;

/// <summary>The rate card's one state machine (Slice 503): one close path, one recorded outcome, a Rate that reached the Store stays Rate.</summary>
public class RateCardLifecycleTests
{
    private const RateCardEffects PopAndRecord = RateCardEffects.Pop | RateCardEffects.Record;
    private const RateCardEffects CancelAndPop = RateCardEffects.CancelWait | RateCardEffects.Pop;

    [Theory]
    [InlineData(RateChoice.NotNow)]
    [InlineData(RateChoice.Never)]
    [InlineData(RateChoice.Dismissed)]
    [InlineData(RateChoice.Rate)] // a phone: Rate closes at once
    public void A_press_on_the_open_card_records_the_choice_and_pops(RateChoice choice)
    {
        var life = new RateCardLifecycle();

        Assert.Equal(PopAndRecord, life.Press(choice, holdOnRate: false));
        Assert.Equal(RateCardPhase.Closing, life.Phase);
        Assert.Equal(choice, life.Outcome);
    }

    [Theory]
    [InlineData(RateChoice.Rate, true)]
    [InlineData(RateChoice.NotNow, true)]
    [InlineData(RateChoice.Never, true)]
    public void A_person_s_press_on_the_open_card_is_accepted_and_so_counted(RateChoice choice, bool expected)
    {
        Assert.Equal(expected, new RateCardLifecycle().Accepts(choice));
    }

    [Fact]
    public void A_press_the_card_ignores_is_not_accepted_so_it_is_not_counted()
    {
        var closing = new RateCardLifecycle();
        closing.Press(RateChoice.NotNow, holdOnRate: false);
        Assert.All(new[] { RateChoice.Rate, RateChoice.NotNow, RateChoice.Never }, choice =>
        {
            Assert.False(closing.Accepts(choice)); // Back or Esc while the card closes
            Assert.Equal(RateCardEffects.None, closing.Press(choice, holdOnRate: false)); // Accepts says what Press does
        });

        var holding = new RateCardLifecycle();
        holding.Press(RateChoice.Rate, holdOnRate: true);
        Assert.False(holding.Accepts(RateChoice.Rate)); // Rate taps are ignored while the Store's dialog is up
        Assert.True(holding.Accepts(RateChoice.NotNow)); // Not now is the visible Cancel
        Assert.True(holding.Accepts(RateChoice.Never));

        var closed = new RateCardLifecycle();
        closed.Removed();
        Assert.False(closed.Accepts(RateChoice.NotNow));
    }

    [Fact]
    public void A_second_press_while_closing_does_nothing_and_keeps_the_first_outcome()
    {
        var life = new RateCardLifecycle();
        life.Press(RateChoice.Never, holdOnRate: false);

        Assert.Equal(RateCardEffects.None, life.Press(RateChoice.Rate, holdOnRate: false));
        Assert.Equal(RateCardEffects.None, life.Press(RateChoice.NotNow, holdOnRate: false));
        Assert.Equal(RateChoice.Never, life.Outcome);
    }

    [Fact]
    public void Windows_rate_records_rate_at_once_and_holds_the_card()
    {
        var life = new RateCardLifecycle();

        Assert.Equal(RateCardEffects.Record, life.Press(RateChoice.Rate, holdOnRate: true));
        Assert.Equal(RateCardPhase.Holding, life.Phase);
        Assert.Equal(RateChoice.Rate, life.Outcome);
    }

    [Fact]
    public void Rate_taps_while_holding_are_ignored()
    {
        var life = new RateCardLifecycle();
        life.Press(RateChoice.Rate, holdOnRate: true);

        Assert.Equal(RateCardEffects.None, life.Press(RateChoice.Rate, holdOnRate: true));
        Assert.Equal(RateCardPhase.Holding, life.Phase);
    }

    [Theory]
    [InlineData(RateChoice.NotNow)]
    [InlineData(RateChoice.Never)]
    [InlineData(RateChoice.Dismissed)]
    public void Leaving_while_holding_stops_the_wait_and_pops_but_the_rate_stays(RateChoice choice)
    {
        var life = new RateCardLifecycle();
        life.Press(RateChoice.Rate, holdOnRate: true);

        Assert.Equal(CancelAndPop, life.Press(choice, holdOnRate: true));
        Assert.Equal(RateCardPhase.Closing, life.Phase);
        Assert.Equal(RateChoice.Rate, life.Outcome); // finding 1: never rewritten to Dismissed or NotNow
    }

    [Fact]
    public void The_store_wait_ending_pops_a_holding_card_without_recording_again()
    {
        var life = new RateCardLifecycle();
        life.Press(RateChoice.Rate, holdOnRate: true);

        Assert.Equal(RateCardEffects.Pop, life.Finish());
        Assert.Equal(RateCardPhase.Closing, life.Phase);
    }

    [Fact]
    public void Finish_does_nothing_unless_holding()
    {
        var showing = new RateCardLifecycle();
        Assert.Equal(RateCardEffects.None, showing.Finish());
        Assert.Equal(RateCardPhase.Showing, showing.Phase);

        var closing = new RateCardLifecycle();
        closing.Press(RateChoice.NotNow, holdOnRate: true);
        Assert.Equal(RateCardEffects.None, closing.Finish());
    }

    [Fact]
    public void A_card_pulled_off_the_stack_is_dismissed_once()
    {
        var life = new RateCardLifecycle();

        Assert.Equal(RateCardEffects.Record, life.Removed());
        Assert.Equal(RateCardPhase.Closed, life.Phase);
        Assert.Equal(RateChoice.Dismissed, life.Outcome);
        Assert.Equal(RateCardEffects.None, life.Removed());
    }

    [Fact]
    public void A_holding_card_pulled_off_the_stack_stops_the_wait_and_keeps_the_rate()
    {
        var life = new RateCardLifecycle();
        life.Press(RateChoice.Rate, holdOnRate: true);

        Assert.Equal(RateCardEffects.CancelWait, life.Removed());
        Assert.Equal(RateCardPhase.Closed, life.Phase);
        Assert.Equal(RateChoice.Rate, life.Outcome);
    }

    [Fact]
    public void A_pop_that_waited_under_another_modal_finishes_the_card()
    {
        var life = new RateCardLifecycle(); // finding 2: Closing lasts until the card is top and popped
        life.Press(RateChoice.NotNow, holdOnRate: false);
        Assert.Equal(RateCardPhase.Closing, life.Phase);

        life.Popped();

        Assert.Equal(RateCardPhase.Closed, life.Phase);
        Assert.Equal(RateCardEffects.None, life.Press(RateChoice.Rate, holdOnRate: false));
        Assert.Equal(RateChoice.NotNow, life.Outcome);
    }

    [Fact]
    public void Removal_while_closing_closes_without_a_second_record()
    {
        var life = new RateCardLifecycle();
        life.Press(RateChoice.NotNow, holdOnRate: false);

        Assert.Equal(RateCardEffects.None, life.Removed());
        Assert.Equal(RateCardPhase.Closed, life.Phase);
        Assert.Equal(RateChoice.NotNow, life.Outcome);
    }

    [Fact]
    public void Popped_before_closing_changes_nothing()
    {
        var life = new RateCardLifecycle();
        life.Popped();

        Assert.Equal(RateCardPhase.Showing, life.Phase);
    }

    [Fact]
    public void A_throwing_pop_keeps_the_card_closing_so_it_can_be_retried_then_gives_up()
    {
        var life = new RateCardLifecycle();
        life.Press(RateChoice.NotNow, holdOnRate: false);

        for (int i = 1; i < RateCardLifecycle.MaxPopAttempts; i++)
        {
            Assert.True(life.PopFailed());
            Assert.Equal(RateCardPhase.Closing, life.Phase);
        }

        Assert.False(life.PopFailed());
        Assert.Equal(RateCardPhase.Closed, life.Phase);
    }

    [Fact]
    public void A_card_given_up_on_is_closed_but_not_off_the_stack_until_a_recovery_pop_or_removal()
    {
        var life = new RateCardLifecycle();
        life.Press(RateChoice.NotNow, holdOnRate: false);
        for (int i = 0; i < RateCardLifecycle.MaxPopAttempts; i++)
        {
            life.PopFailed();
        }

        Assert.True(life.GivenUp);
        Assert.False(life.IsOffStack);
        Assert.True(life.NeedsPop);
        Assert.True(life.TryAttachWindow(windowAvailable: true)); // the recovery can still watch for the card to be on top

        life.Popped();

        Assert.False(life.GivenUp);
        Assert.True(life.IsOffStack);
        Assert.False(life.NeedsPop);
    }

    [Fact]
    public void A_card_given_up_on_that_is_found_on_no_stack_is_off_for_good()
    {
        var life = new RateCardLifecycle();
        life.Press(RateChoice.NotNow, holdOnRate: false);
        for (int i = 0; i < RateCardLifecycle.MaxPopAttempts; i++)
        {
            life.PopFailed();
        }

        Assert.Equal(RateCardEffects.None, life.Recover(onAnyModalStack: false));

        Assert.True(life.IsOffStack);
        Assert.Equal(RateChoice.NotNow, life.Outcome);
    }

    [Fact]
    public void A_failed_pop_with_a_card_that_is_not_closing_changes_nothing()
    {
        var life = new RateCardLifecycle();

        Assert.False(life.PopFailed());
        Assert.Equal(RateCardPhase.Showing, life.Phase);
    }

    [Fact]
    public void A_window_that_comes_late_attaches_once()
    {
        var life = new RateCardLifecycle();
        life.Press(RateChoice.NotNow, holdOnRate: false);

        Assert.False(life.TryAttachWindow(windowAvailable: false));
        Assert.True(life.TryAttachWindow(windowAvailable: true));
        Assert.False(life.TryAttachWindow(windowAvailable: true));

        life.WindowReleased();
        Assert.True(life.TryAttachWindow(windowAvailable: true));
    }

    [Fact]
    public void No_window_is_attached_to_a_closed_card()
    {
        var life = new RateCardLifecycle();
        life.Removed();

        Assert.False(life.TryAttachWindow(windowAvailable: true));
    }

    [Fact]
    public void A_card_on_a_modal_stack_is_left_alone_by_the_stale_check()
    {
        var life = new RateCardLifecycle();

        Assert.Equal(RateCardEffects.None, life.Recover(onAnyModalStack: true));
        Assert.Equal(RateCardPhase.Showing, life.Phase);
    }

    [Fact]
    public void A_showing_card_on_no_stack_is_closed_once_and_recorded_as_dismissed()
    {
        var life = new RateCardLifecycle();

        Assert.Equal(RateCardEffects.Record, life.Recover(onAnyModalStack: false));
        Assert.Equal(RateCardPhase.Closed, life.Phase);
        Assert.Equal(RateChoice.Dismissed, life.Outcome);
        Assert.Equal(RateCardEffects.None, life.Recover(onAnyModalStack: false));
    }

    [Fact]
    public void A_closing_card_on_no_stack_is_closed_without_a_second_record_and_keeps_its_outcome()
    {
        var life = new RateCardLifecycle();
        life.Press(RateChoice.Never, holdOnRate: false);

        Assert.Equal(RateCardEffects.None, life.Recover(onAnyModalStack: false));
        Assert.Equal(RateCardPhase.Closed, life.Phase);
        Assert.Equal(RateChoice.Never, life.Outcome);
    }

    [Fact]
    public void A_holding_card_on_no_stack_stops_the_store_wait()
    {
        var life = new RateCardLifecycle();
        life.Press(RateChoice.Rate, holdOnRate: true);

        Assert.Equal(RateCardEffects.CancelWait, life.Recover(onAnyModalStack: false));
        Assert.Equal(RateChoice.Rate, life.Outcome);
    }

    [Fact]
    public void The_window_look_is_bounded_and_only_while_closing_with_no_window_attached()
    {
        var life = new RateCardLifecycle();
        Assert.False(life.TryWindowRetry()); // still Showing

        life.Press(RateChoice.NotNow, holdOnRate: false);
        for (int i = 0; i < RateCardLifecycle.MaxWindowRetries; i++)
        {
            Assert.True(life.TryWindowRetry());
        }

        Assert.False(life.TryWindowRetry());
        Assert.True(life.TryAttachWindow(windowAvailable: true));
        Assert.False(life.TryWindowRetry()); // attached: nothing to look for

        life.WindowReleased();
        Assert.True(life.TryWindowRetry()); // the attach reset the count
    }
}
