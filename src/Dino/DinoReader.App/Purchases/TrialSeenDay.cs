using DinoReader.Core;

namespace DinoReader;

/// <summary>Slice 512 (Slice 500 review): the day this phone first saw the current subscription trial, which <see cref="UsageContext.PlanStateOf"/> uses when the record has no end date. Pure, so a test pins it; <see cref="SubscriptionStore"/> keeps the day.</summary>
public static class TrialSeenDay
{
    /// <summary>
    /// The day to keep after looking at <paramref name="record"/>. A Trial record keeps the day it was first seen (<paramref name="today"/> when none is kept yet);
    /// a record that has left the trial for good (Active, or Expired with no end date or one already past) clears it, so the next trial starts its own day 1.
    /// InGrace, an Expired record whose end date is still ahead, no record and an unknown one leave it as it was: a store read can show them briefly and then show the Trial again.
    /// </summary>
    public static DateOnly? After(SubscriptionRecord? record, DateOnly? kept, DateOnly today) => record?.State switch
    {
        SubscriptionState.Trial => kept ?? today,
        SubscriptionState.Active => null,
        SubscriptionState.Expired when record.EndsAt is not { } ends || DateOnly.FromDateTime(ends.UtcDateTime) <= today => null,
        _ => kept,
    };
}
