#if DEBUG || DINO_TEST_BOOKS // Debug app builds, the Windows test package and the DinoReader.Tests link (it defines DINO_TEST_BOOKS); never in a Release app
using System.Globalization;
using DinoReader.Core;

namespace DinoReader.Testing;

/// <summary>
/// Slice 777 part B, the pure part of the Debug hook's <c>due-in</c>: a made-up trial and a made-up time zone with a fixed offset, chosen so that day 5 at 10:00 there falls the asked minutes ahead (on a whole minute, never earlier).
/// The real decision, alarm, receiver and later start then all run as for a real trial.
/// </summary>
internal sealed record TrialReminderDueIn(DateTimeOffset Due, DateTimeOffset TrialEnd, TimeSpan Offset)
{
    internal static TrialReminderDueIn From(DateTimeOffset now, int minutes)
    {
        const long Minute = TimeSpan.TicksPerMinute;
        DateTimeOffset due = new((now.UtcTicks + minutes * Minute + Minute - 1) / Minute * Minute, TimeSpan.Zero);
        TimeSpan trialEndAfterDue = TrialReminder.TrialLength - TimeSpan.FromDays(TrialReminder.ReminderDay - 1);
        return new TrialReminderDueIn(due, due + trialEndAfterDue, TrialReminder.MorningAt - due.UtcDateTime.TimeOfDay);
    }

    internal static TimeZoneInfo ZoneOf(TimeSpan offset)
    {
        string id = $"dino-due-in{(int)offset.TotalMinutes}"; // the offset in the id: the refresh sees a new zone as something new
        return TimeZoneInfo.CreateCustomTimeZone(id, offset, id, id);
    }
}

/// <summary>What a <c>trial-reminder.request</c> file asks for (Slice 777 part B, probe B1).</summary>
internal enum TrialReminderRequestKind
{
    Bad,
    SetAhead,
    State,
    Cancel,
}

/// <summary>
/// Slice 777 part B, the pure part of the Windows <c>trial-reminder</c> request hook: the text the desktop check writes into <c>trial-reminder.request</c> is <c>set-ahead &lt;minutes&gt;</c> (default 2), <c>state</c> or <c>cancel</c>, the same words as the Debug hook's modes.
/// </summary>
internal sealed record TrialReminderRequestPlan(TrialReminderRequestKind Kind, int Minutes)
{
    internal const string SetAheadWord = "set-ahead";
    internal const string StateWord = "state";
    internal const string CancelWord = "cancel";
    internal const int DefaultMinutes = 2;

    internal static TrialReminderRequestPlan Parse(string text)
    {
        string[] words = text.Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        return words switch
        {
            [SetAheadWord] => new TrialReminderRequestPlan(TrialReminderRequestKind.SetAhead, DefaultMinutes),
            [SetAheadWord, var given] when int.TryParse(given, NumberStyles.None, CultureInfo.InvariantCulture, out int minutes) && minutes > 0 => new TrialReminderRequestPlan(TrialReminderRequestKind.SetAhead, minutes),
            [StateWord] => new TrialReminderRequestPlan(TrialReminderRequestKind.State, 0),
            [CancelWord] => new TrialReminderRequestPlan(TrialReminderRequestKind.Cancel, 0),
            _ => new TrialReminderRequestPlan(TrialReminderRequestKind.Bad, 0),
        };
    }
}

/// <summary>What a refresh does about the Debug hook's made-up reminder.</summary>
internal enum TrialReminderSetAheadStep
{
    /// <summary>It is over, or a real trial took its place: forget it and work the reminder out as always.</summary>
    Drop,

    /// <summary>The system has it (waiting, just fired or shown): touch nothing.</summary>
    Leave,

    /// <summary>It is still to come and the system lost it (a reboot): set it again.</summary>
    PutBack,
}

/// <summary>
/// Slice 777 part B: <c>set-ahead</c> makes a reminder with no trial behind it, which the real decision would take away ("not a trial") in the process a boot or the alarm itself wakes. This says what such a refresh does with it instead, so the probe
/// tests the receivers, the wake and the alarm and not the missing trial.
/// </summary>
internal static class TrialReminderSetAhead
{
    /// <summary>How long after its time the made-up reminder is still left alone: the alarm is inexact and its notice has to stay until the check has pressed it.</summary>
    internal static readonly TimeSpan Grace = TimeSpan.FromMinutes(30);

    internal static TrialReminderSetAheadStep Decide(DateTimeOffset at, DateTimeOffset now, bool realTrial, bool pending, bool delivered)
    {
        if (realTrial || now > at + Grace)
        {
            return TrialReminderSetAheadStep.Drop;
        }

        if (pending || delivered)
        {
            return TrialReminderSetAheadStep.Leave;
        }

        return now < at ? TrialReminderSetAheadStep.PutBack : TrialReminderSetAheadStep.Drop;
    }
}
#endif
