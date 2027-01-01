using DinoReader.Testing;

namespace DinoReader.Tests;

/// <summary>Slice 777 part B, probe B1: the Windows request file's words, and what a refresh does about the Debug hook's made-up reminder.</summary>
public sealed class TrialReminderRequestPlanTests
{
    private static readonly DateTimeOffset At = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("set-ahead 3\r\n", TrialReminderRequestKind.SetAhead, 3)]
    [InlineData("set-ahead", TrialReminderRequestKind.SetAhead, TrialReminderRequestPlan.DefaultMinutes)]
    [InlineData(" state ", TrialReminderRequestKind.State, 0)]
    [InlineData("cancel", TrialReminderRequestKind.Cancel, 0)]
    [InlineData("set-ahead soon", TrialReminderRequestKind.Bad, 0)]
    [InlineData("set-ahead 0", TrialReminderRequestKind.Bad, 0)]
    [InlineData("", TrialReminderRequestKind.Bad, 0)]
    public void The_request_reads_as_the_check_writes_it(string text, object kind, int minutes) =>
        Assert.Equal(new TrialReminderRequestPlan((TrialReminderRequestKind)kind, minutes), TrialReminderRequestPlan.Parse(text));

    [Fact]
    public void A_reminder_still_to_come_that_a_reboot_lost_is_put_back() =>
        Assert.Equal(TrialReminderSetAheadStep.PutBack, Step(-2, pending: false, delivered: false));

    [Theory]
    [InlineData(-2, true, false)]
    [InlineData(3, true, false)] // an inexact alarm that is late
    [InlineData(3, false, true)] // the notice is up and must stay for the press
    public void A_reminder_the_system_has_is_left_alone(int minutesAfter, bool pending, bool delivered) =>
        Assert.Equal(TrialReminderSetAheadStep.Leave, Step(minutesAfter, pending, delivered));

    [Fact]
    public void A_reminder_that_is_over_is_forgotten()
    {
        Assert.Equal(TrialReminderSetAheadStep.Drop, Step(3, pending: false, delivered: false));
        Assert.Equal(TrialReminderSetAheadStep.Drop, Step(31, pending: false, delivered: true));
    }

    [Fact]
    public void A_real_trial_always_takes_over() =>
        Assert.Equal(TrialReminderSetAheadStep.Drop, TrialReminderSetAhead.Decide(At, At.AddMinutes(-2), realTrial: true, pending: true, delivered: false));

    private static TrialReminderSetAheadStep Step(int minutesAfter, bool pending, bool delivered) =>
        TrialReminderSetAhead.Decide(At, At.AddMinutes(minutesAfter), realTrial: false, pending, delivered);
}
