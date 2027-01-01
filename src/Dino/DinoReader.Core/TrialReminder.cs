using System.Globalization;

namespace DinoReader.Core;

/// <summary>What the reminder logic should do now (Slice 777 part B).</summary>
public enum ReminderAction
{
    /// <summary>Nothing is set and nothing should be.</summary>
    None,

    /// <summary>Schedule the reminder at <see cref="ReminderPlan.At"/>.</summary>
    Set,

    /// <summary>The scheduled reminder is right; leave it.</summary>
    Keep,

    /// <summary>A reminder is scheduled for another time: schedule it again at <see cref="ReminderPlan.At"/> (the same identifier, so never two).</summary>
    Move,

    /// <summary>Take the scheduled reminder away.</summary>
    Remove,

    /// <summary>The time passed without a notice, the first payment is still ahead: show it now, once.</summary>
    ShowLate,
}

/// <summary>Why <see cref="TrialReminder.Decide"/> answered as it did (read by tests and the Debug log, never shown).</summary>
public enum ReminderWhy
{
    NotATrial,
    NotConfirmed,
    Cancelled,
    NotAllowed,
    DueNotBeforePayment,
    DuePast,
    Shown,
    Fine,
    Moved,
    New,
    Late,
    Gone,
}

/// <summary>A reminder the system holds: when it will show and the trial (by its end) it was set for.</summary>
public sealed record ScheduledReminder(DateTimeOffset At, DateTimeOffset TrialEnd);

/// <summary>What the logic knows. <paramref name="EndIsExact"/>: the platform's own end date is the store's (Windows); otherwise the end counts only once the Worker confirmed the record. <paramref name="AutoRenewOff"/>: the store said the person cancelled while the trial runs (no platform gives that today, see the slice file).</summary>
public sealed record ReminderFacts(
    SubscriptionRecord? Record,
    bool NotificationsAllowed,
    bool EndIsExact,
    bool AutoRenewOff,
    DateTimeOffset Now,
    TimeZoneInfo Zone,
    ScheduledReminder? Scheduled,
    bool Delivered,
    ReminderMark Mark);

/// <summary>The decision, with the time to set and the first payment's moment for the text.</summary>
public sealed record ReminderPlan(ReminderAction Action, DateTimeOffset? At, DateTimeOffset? FirstPayment, ReminderWhy Why);

/// <summary>The five counts of <c>trial_reminder</c> (Slice 777 part B): each once per real happening.</summary>
public static class TrialReminderDetail
{
    public const string Set = "set";
    public const string NotAllowed = "not_allowed";
    public const string Shown = "shown";
    public const string Opened = "opened";
    public const string Cancelled = "cancelled";

    public static IReadOnlyList<string> All { get; } = [Set, NotAllowed, Shown, Opened, Cancelled];
}

/// <summary>
/// What the device remembers about this trial's reminder: the trial (its end), and which of the five counts were sent for it, so none is sent twice. <see cref="Armed"/> is true once a reminder was set for it
/// (so a later start can tell a notice that was shown from one never set). A different trial end starts a clean mark.
/// </summary>
public sealed record ReminderMark(DateTimeOffset? TrialEnd, IReadOnlySet<string> Counted, bool Armed)
{
    public static ReminderMark Empty { get; } = new(null, new HashSet<string>(), false);

    public bool Has(string detail) => Counted.Contains(detail);

    /// <summary>The mark for <paramref name="trialEnd"/>: this one when it is for the same trial, else a clean one.</summary>
    public ReminderMark For(DateTimeOffset trialEnd) => TrialEnd == trialEnd ? this : new ReminderMark(trialEnd, new HashSet<string>(), false);

    /// <summary>Counts <paramref name="detail"/> once: true (and the new mark) the first time, false after.</summary>
    public (ReminderMark Mark, bool Count) Take(string detail, DateTimeOffset trialEnd)
    {
        ReminderMark mark = For(trialEnd);
        if (mark.Has(detail))
        {
            return (mark, false);
        }

        return (mark with { Counted = new HashSet<string>(mark.Counted) { detail } }, true);
    }

    public ReminderMark Arm(DateTimeOffset trialEnd) => For(trialEnd) with { Armed = true };

    private const char Sep = '|';

    public string Serialize() => TrialEnd is null ? string.Empty : string.Join(Sep, TrialEnd.Value.UtcTicks.ToString(CultureInfo.InvariantCulture), Armed ? "1" : "0", string.Join(',', Counted.Order(StringComparer.Ordinal)));

    public static ReminderMark Parse(string? text)
    {
        string[] parts = (text ?? string.Empty).Split(Sep);
        if (parts.Length != 3 || !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out long ticks) || ticks > DateTime.MaxValue.Ticks)
        {
            return Empty;
        }

        HashSet<string> counted = [.. parts[2].Split(',', StringSplitOptions.RemoveEmptyEntries).Where(d => TrialReminderDetail.All.Contains(d))];
        return new ReminderMark(new DateTimeOffset(ticks, TimeSpan.Zero), counted, parts[1] == "1");
    }
}

/// <summary>
/// The one place that decides the day-5 reminder of the free trial (Slice 777 part B). Pure: the platforms only schedule, list, remove and show. The reminder is for 10:00 local time on day 5 of the trial (two days before the first
/// payment, which is the trial's end), is set only from a confirmed trial, and is moved, not doubled, when the clock, the time zone or the store's end date change.
/// </summary>
public static class TrialReminder
{
    /// <summary>The trial is 7 days (the owner's decision, Slice 777): the stores' own offer, read nowhere else.</summary>
    public static readonly TimeSpan TrialLength = TimeSpan.FromDays(7);

    /// <summary>The reminder is for the morning of day 5: that many days after the trial's start.</summary>
    public const int ReminderDay = 5;

    public static readonly TimeSpan MorningAt = TimeSpan.FromHours(10);

    /// <summary>A confirmed trial: the record says Trial, has an end, and that end is the store's (the Worker confirmed it, or the platform's own end is exact).</summary>
    public static bool IsConfirmedTrial(SubscriptionRecord? record, bool endIsExact) =>
        record is { State: SubscriptionState.Trial, EndsAt: not null } && (record.Confirmed || endIsExact);

    /// <summary>Day 5 of the trial at 10:00 in <paramref name="zone"/>: the trial's start is its end minus <see cref="TrialLength"/>; the day is that start's local day plus 4 days, so the reminder is the morning of the 5th day.</summary>
    public static DateTimeOffset DueOf(DateTimeOffset trialEnd, TimeZoneInfo zone)
    {
        DateTimeOffset start = TimeZoneInfo.ConvertTime(trialEnd - TrialLength, zone);
        DateTime local = start.Date.AddDays(ReminderDay - 1) + MorningAt;
        if (zone.IsInvalidTime(local))
        {
            local = local.AddHours(1); // the hour a clock change skips
        }

        TimeSpan offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local); // the first of two equal hours
        return new DateTimeOffset(local, offset);
    }

    /// <summary>Whether the page's "In 5 days" row shows: the person allows notifications and this platform can really promise a scheduled notice.</summary>
    public static bool RowShown(bool notificationsAllowed, bool canPromise) => notificationsAllowed && canPromise;

    /// <summary>What to do now: set, keep, move, remove, or show late; see the slice file's part B for the rules.</summary>
    public static ReminderPlan Decide(ReminderFacts facts)
    {
        SubscriptionRecord? record = facts.Record;
        bool trial = record is { State: SubscriptionState.Trial };
        if (!trial || record!.EndsAt is not { } end || end <= facts.Now)
        {
            return Without(facts, ReminderWhy.NotATrial);
        }

        if (!IsConfirmedTrial(record, facts.EndIsExact))
        {
            return Without(facts, ReminderWhy.NotConfirmed);
        }

        if (facts.AutoRenewOff)
        {
            return Without(facts, ReminderWhy.Cancelled);
        }

        if (!facts.NotificationsAllowed)
        {
            return Without(facts, ReminderWhy.NotAllowed);
        }

        DateTimeOffset due = DueOf(end, facts.Zone);
        if (due >= end)
        {
            return Without(facts, ReminderWhy.DueNotBeforePayment);
        }

        ReminderMark mark = facts.Mark.For(end);
        if (due > facts.Now)
        {
            return facts.Scheduled switch
            {
                null => new ReminderPlan(ReminderAction.Set, due, end, ReminderWhy.New),
                { } held when held.At == due && held.TrialEnd == end => new ReminderPlan(ReminderAction.Keep, due, end, ReminderWhy.Fine),
                _ => new ReminderPlan(ReminderAction.Move, due, end, ReminderWhy.Moved),
            };
        }

        // The morning has come: what the system holds for it is its own business (it shows it), a missing one is shown late once, never again.
        if (facts.Scheduled is not null)
        {
            return new ReminderPlan(ReminderAction.Keep, due, end, ReminderWhy.Fine);
        }

        bool shownAlready = facts.Delivered || mark.Has(TrialReminderDetail.Shown) || mark.Has(TrialReminderDetail.Opened); // a tapped notice was shown: never again
        if (shownAlready || !mark.Armed)
        {
            return new ReminderPlan(ReminderAction.None, null, end, shownAlready ? ReminderWhy.Shown : ReminderWhy.DuePast);
        }

        return new ReminderPlan(ReminderAction.ShowLate, facts.Now, end, ReminderWhy.Late);
    }

    /// <summary>Whether the notice was shown while the app was closed, read honestly at a later start: the morning is past, a reminder was set for this trial, and the system no longer holds it as waiting. Counted once (the mark).</summary>
    public static bool ShownWhileClosed(ReminderFacts facts, DateTimeOffset trialEnd)
    {
        ReminderMark mark = facts.Mark.For(trialEnd);
        return mark.Armed && !mark.Has(TrialReminderDetail.Shown) && !mark.Has(TrialReminderDetail.Cancelled) && facts.Scheduled is null && facts.Delivered && DueOf(trialEnd, facts.Zone) <= facts.Now;
    }

    private static ReminderPlan Without(ReminderFacts facts, ReminderWhy why) =>
        facts.Scheduled is not null ? new ReminderPlan(ReminderAction.Remove, null, null, why) : new ReminderPlan(ReminderAction.None, null, null, why);

    /// <summary>The first payment's date as the person's culture writes it (never a price).</summary>
    public static string FirstPaymentDate(DateTimeOffset firstPayment, TimeZoneInfo zone, CultureInfo culture) => TimeZoneInfo.ConvertTime(firstPayment, zone).ToString("d", culture);
}
