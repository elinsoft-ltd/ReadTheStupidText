using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 826 part C: one of our pages or cards per unlock, in a fixed order, and a step that is not ready never holds back a later one.</summary>
public class UnlockQueueTests
{
    private static Func<UnlockQueueStep, bool> Ready(params UnlockQueueStep[] ready) => step => ready.Contains(step);

    [Fact]
    public void The_order_is_ways_then_notifications_then_the_message_then_the_rating_card()
    {
        Assert.Equal(
            [UnlockQueueStep.ChooseWays, UnlockQueueStep.NotifyAsk, UnlockQueueStep.Message, UnlockQueueStep.RateCard],
            Enum.GetValues<UnlockQueueStep>());
    }

    [Fact]
    public void The_first_ready_step_is_picked_and_the_others_wait()
    {
        var all = Ready(UnlockQueueStep.ChooseWays, UnlockQueueStep.NotifyAsk, UnlockQueueStep.Message, UnlockQueueStep.RateCard);
        Assert.Equal(UnlockQueueStep.ChooseWays, UnlockQueue.Pick(all));
        Assert.Equal(UnlockQueueStep.NotifyAsk, UnlockQueue.Pick(Ready(UnlockQueueStep.NotifyAsk, UnlockQueueStep.Message, UnlockQueueStep.RateCard)));
        Assert.Equal(UnlockQueueStep.Message, UnlockQueue.Pick(Ready(UnlockQueueStep.Message, UnlockQueueStep.RateCard)));
    }

    [Fact]
    public void A_step_that_is_not_ready_is_passed_over_and_never_holds_back_a_later_one()
    {
        Assert.Equal(UnlockQueueStep.RateCard, UnlockQueue.Pick(Ready(UnlockQueueStep.RateCard))); // the message waits for the free list
        Assert.Equal(UnlockQueueStep.Message, UnlockQueue.Pick(Ready(UnlockQueueStep.Message))); // the rating card is before its 14 days and 10 opens
        Assert.Null(UnlockQueue.Pick(Ready()));
    }

    [Fact]
    public void After_one_unlock_at_most_one_step_shows()
    {
        var queue = new UnlockQueue();
        var ready = Ready(UnlockQueueStep.NotifyAsk, UnlockQueueStep.RateCard);
        Assert.False(queue.TryTake(UnlockQueueStep.RateCard, ready)); // an earlier step is ready: the card waits
        Assert.True(queue.TryTake(UnlockQueueStep.NotifyAsk, ready));
        Assert.False(queue.TryTake(UnlockQueueStep.RateCard, ready));
        Assert.False(queue.TryTake(UnlockQueueStep.NotifyAsk, ready));
    }

    [Fact]
    public void A_step_closed_with_nothing_decided_lets_no_second_page_show_and_comes_back_at_the_next_unlock()
    {
        var queue = new UnlockQueue();
        var ready = Ready(UnlockQueueStep.NotifyAsk, UnlockQueueStep.RateCard);
        Assert.True(queue.TryTake(UnlockQueueStep.NotifyAsk, ready)); // a lock closes it with nothing decided: it is still ready
        Assert.False(queue.TryTake(UnlockQueueStep.RateCard, ready)); // never a second page after the same unlock
        queue.BeginUnlock();
        Assert.True(queue.TryTake(UnlockQueueStep.NotifyAsk, ready)); // back at a later unlock
    }

    [Fact]
    public void The_order_for_an_old_install_is_one_step_per_unlock()
    {
        var queue = new UnlockQueue();
        var ways = true;
        var notify = true;
        var message = true;
        bool Ready(UnlockQueueStep s) => s switch
        {
            UnlockQueueStep.ChooseWays => ways,
            UnlockQueueStep.NotifyAsk => notify,
            UnlockQueueStep.Message => message,
            _ => true,
        };

        var shown = new List<UnlockQueueStep>();
        for (int unlock = 0; unlock < 4; unlock++)
        {
            queue.BeginUnlock();
            foreach (UnlockQueueStep step in Enum.GetValues<UnlockQueueStep>())
            {
                if (queue.TryTake(step, Ready))
                {
                    shown.Add(step);
                    ways &= step != UnlockQueueStep.ChooseWays;
                    notify &= step != UnlockQueueStep.NotifyAsk;
                    message &= step != UnlockQueueStep.Message;
                }
            }
        }

        Assert.Equal([UnlockQueueStep.ChooseWays, UnlockQueueStep.NotifyAsk, UnlockQueueStep.Message, UnlockQueueStep.RateCard], shown);
    }

    [Fact]
    public void The_notifications_question_and_the_old_install_tour_stay_one_step()
    {
        var steps = NewBooksPushRules.UnlockSteps(available: true, PushChoice.Unasked, oldPlayAsked: false, tourNeverStarted: true);
        Assert.Equal([UnlockStep.NotifyAsk, UnlockStep.Tour], steps);
    }
}
