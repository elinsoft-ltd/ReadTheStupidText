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
}
