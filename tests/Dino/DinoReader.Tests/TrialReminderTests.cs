using System.Text.RegularExpressions;
using DinoReader.Core;
using DinoReader.Testing;

namespace DinoReader.Tests;

/// <summary>Slice 777 part B: the day-5 reminder's one decision (<see cref="TrialReminder"/>), its counts and the rules the platform files must keep.</summary>
public class TrialReminderTests
{
    private static readonly TimeZoneInfo Plus1 = TimeZoneInfo.CreateCustomTimeZone("t+1", TimeSpan.FromHours(1), "t+1", "t+1");
    private static readonly TimeZoneInfo Minus8 = TimeZoneInfo.CreateCustomTimeZone("t-8", TimeSpan.FromHours(-8), "t-8", "t-8");

    // A trial that started on 2027-01-10 at 15:30 (UTC+1) and ends 7 days later: the reminder is the morning of the 5th day, 2027-01-14 at 10:00 UTC+1.
    private static readonly DateTimeOffset Start = new(2027, 1, 10, 15, 30, 0, TimeSpan.FromHours(1));
    private static readonly DateTimeOffset End = Start + TrialReminder.TrialLength;
    private static readonly DateTimeOffset Due = new(2027, 1, 14, 10, 0, 0, TimeSpan.FromHours(1));

    private static SubscriptionRecord Trial(DateTimeOffset? end = null, bool confirmed = true) =>
        new(SubscriptionState.Trial, end ?? End, Start, SubscriptionProducts.Yearly, confirmed);

    private static ReminderFacts Facts(SubscriptionRecord? record, DateTimeOffset? now = null, bool allowed = true, ScheduledReminder? scheduled = null, TimeZoneInfo? zone = null, bool delivered = false, ReminderMark? mark = null, bool exact = false, bool renewOff = false) =>
        new(record, allowed, exact, renewOff, now ?? Start.AddHours(1), zone ?? Plus1, scheduled, delivered, mark ?? ReminderMark.Empty);

    [Fact]
    public void Day5_is_ten_in_the_morning_local_time_counted_from_the_trials_start()
    {
        Assert.Equal(Due, TrialReminder.DueOf(End, Plus1));
        Assert.Equal(new DateTimeOffset(2027, 1, 14, 10, 0, 0, TimeSpan.FromHours(-8)), TrialReminder.DueOf(End, Minus8)); // the same trial in another zone: 10:00 there (the trial's start is on the 10th there too)
    }

    [Fact]
    public void A_confirmed_trial_with_notifications_allowed_is_set_once_for_day_5()
    {
        ReminderPlan plan = TrialReminder.Decide(Facts(Trial()));
        Assert.Equal((ReminderAction.Set, Due, End), (plan.Action, plan.At, plan.FirstPayment));
    }

    [Theory]
    [InlineData(SubscriptionState.Active)]
    [InlineData(SubscriptionState.InGrace)]
    [InlineData(SubscriptionState.Expired)]
    [InlineData(SubscriptionState.Unknown)]
    public void Nothing_is_set_unless_the_record_says_trial(SubscriptionState state)
    {
        var record = new SubscriptionRecord(state, End, Start, SubscriptionProducts.Yearly, true);
        Assert.Equal(ReminderAction.None, TrialReminder.Decide(Facts(record)).Action);
        Assert.Equal(ReminderAction.None, TrialReminder.Decide(Facts(null)).Action);
    }

    [Fact]
    public void An_unconfirmed_trial_sets_nothing_except_where_the_platforms_own_end_is_exact()
    {
        Assert.Equal((ReminderAction.None, ReminderWhy.NotConfirmed), Pair(TrialReminder.Decide(Facts(Trial(confirmed: false)))));
        Assert.Equal(ReminderAction.Set, TrialReminder.Decide(Facts(Trial(confirmed: false), exact: true)).Action); // Windows reads the store's end locally
        Assert.Equal(ReminderAction.None, TrialReminder.Decide(Facts(new SubscriptionRecord(SubscriptionState.Trial, null, Start, null, true))).Action); // a trial with no end has no day 5
    }

    [Fact]
    public void Notifications_off_sets_nothing_and_takes_a_held_reminder_away()
    {
        Assert.Equal((ReminderAction.None, ReminderWhy.NotAllowed), Pair(TrialReminder.Decide(Facts(Trial(), allowed: false))));
        Assert.Equal(ReminderAction.Remove, TrialReminder.Decide(Facts(Trial(), allowed: false, scheduled: new ScheduledReminder(Due, End))).Action);
    }

    [Fact]
    public void A_held_reminder_is_removed_when_the_trial_is_cancelled_ended_or_no_longer_a_trial()
    {
        var held = new ScheduledReminder(Due, End);
        Assert.Equal((ReminderAction.Remove, ReminderWhy.Cancelled), Pair(TrialReminder.Decide(Facts(Trial(), scheduled: held, renewOff: true))));
        Assert.Equal(ReminderAction.Remove, TrialReminder.Decide(Facts(new SubscriptionRecord(SubscriptionState.Expired, End, Start, null, true), scheduled: held)).Action);
        Assert.Equal(ReminderAction.Remove, TrialReminder.Decide(Facts(new SubscriptionRecord(SubscriptionState.Active, End.AddYears(1), Start, null, true), scheduled: held)).Action);
        Assert.Equal(ReminderAction.Remove, TrialReminder.Decide(Facts(Trial(), now: End.AddHours(1), scheduled: held)).Action); // the trial's end has passed
    }

    [Fact]
    public void The_same_reminder_is_kept_never_set_twice()
    {
        ReminderPlan plan = TrialReminder.Decide(Facts(Trial(), scheduled: new ScheduledReminder(Due, End)));
        Assert.Equal(ReminderAction.Keep, plan.Action);
        ReminderPlan again = TrialReminder.Decide(Facts(Trial(), scheduled: new ScheduledReminder(plan.At!.Value, End)));
        Assert.Equal(ReminderAction.Keep, again.Action);
    }

    [Fact]
    public void A_clock_or_zone_change_moves_the_reminder_to_the_right_day_and_never_doubles_it()
    {
        var held = new ScheduledReminder(Due, End);
        ReminderPlan zone = TrialReminder.Decide(Facts(Trial(), scheduled: held, zone: Minus8));
        Assert.Equal((ReminderAction.Move, new DateTimeOffset(2027, 1, 14, 10, 0, 0, TimeSpan.FromHours(-8))), (zone.Action, zone.At));
        ReminderPlan endMoved = TrialReminder.Decide(Facts(Trial(End.AddDays(1)), scheduled: held)); // the store moved the end (a restored or changed plan)
        Assert.Equal((ReminderAction.Move, Due.AddDays(1)), (endMoved.Action, endMoved.At));
        Assert.Equal(ReminderAction.Keep, TrialReminder.Decide(Facts(Trial(), scheduled: held, zone: Plus1)).Action);
    }

    [Fact]
    public void The_day_follows_a_clock_change_in_a_zone_with_daylight_saving()
    {
        TimeZoneInfo london = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");
        var end = new DateTimeOffset(2027, 3, 30, 12, 0, 0, TimeSpan.FromHours(1)); // after the clocks went forward on 2027-03-28; the trial began on 03-23 (still UTC+0)
        DateTimeOffset due = TrialReminder.DueOf(end, london);
        Assert.Equal(new DateTimeOffset(2027, 3, 27, 10, 0, 0, TimeSpan.Zero), due); // 5th day counted from the 23rd is the 27th, still winter time
        var late = new DateTimeOffset(2027, 4, 5, 12, 0, 0, TimeSpan.FromHours(1));
        Assert.Equal(new DateTimeOffset(2027, 4, 2, 10, 0, 0, TimeSpan.FromHours(1)), TrialReminder.DueOf(late, london));
    }

    [Fact]
    public void A_due_time_that_is_not_before_the_first_payment_sets_nothing()
    {
        // a trial shorter than day 5 cannot exist with the 7-day length, so the rule is tested through a record whose end is before its own day 5: now is after the end
        Assert.Equal(ReminderAction.None, TrialReminder.Decide(Facts(Trial(), now: End.AddMinutes(1))).Action);
    }

    [Fact]
    public void After_the_due_time_a_missing_reminder_is_shown_late_once_when_it_was_set_and_not_shown()
    {
        DateTimeOffset afterDue = Due.AddHours(5);
        ReminderMark armed = ReminderMark.Empty.Arm(End);
        Assert.Equal(ReminderAction.ShowLate, TrialReminder.Decide(Facts(Trial(), now: afterDue, mark: armed)).Action);
        Assert.Equal(ReminderAction.None, TrialReminder.Decide(Facts(Trial(), now: afterDue)).Action); // never set: nothing promised, nothing shown late
        Assert.Equal((ReminderAction.None, ReminderWhy.Shown), Pair(TrialReminder.Decide(Facts(Trial(), now: afterDue, mark: armed, delivered: true)))); // the system showed it
        ReminderMark shown = armed.Take(TrialReminderDetail.Shown, End).Mark;
        Assert.Equal(ReminderAction.None, TrialReminder.Decide(Facts(Trial(), now: afterDue, mark: shown)).Action); // once
        Assert.Equal(ReminderAction.Keep, TrialReminder.Decide(Facts(Trial(), now: afterDue, mark: armed, scheduled: new ScheduledReminder(Due, End))).Action); // the system still holds it
    }

    [Fact]
    public void A_tapped_notice_is_never_shown_late_again()
    {
        ReminderMark tapped = ReminderMark.Empty.Arm(End).Take(TrialReminderDetail.Opened, End).Mark;
        Assert.Equal((ReminderAction.None, ReminderWhy.Shown), Pair(TrialReminder.Decide(Facts(Trial(), now: Due.AddHours(5), mark: tapped))));
    }

    [Fact]
    public void A_notice_the_app_posted_itself_is_not_posted_again_by_the_start_its_tap_makes()
    {
        // The start after the tap: the notice is gone from the shade and the tap is not counted yet, so only the app's own saved post says it was shown.
        ReminderFacts tapped = Facts(Trial(), now: Due.AddMinutes(1), mark: ReminderMark.Empty.Arm(End)) with { PostedEnd = End };
        Assert.Equal((ReminderAction.None, ReminderWhy.Shown), Pair(TrialReminder.Decide(tapped)));
        Assert.Equal(ReminderAction.ShowLate, TrialReminder.Decide(tapped with { PostedEnd = End.AddDays(-30) }).Action); // another trial's notice says nothing about this one
    }

    [Fact]
    public void A_notice_the_app_posted_itself_is_counted_as_shown_even_when_it_is_gone_from_the_shade()
    {
        ReminderFacts posted = Facts(Trial(), now: Due.AddHours(5), mark: ReminderMark.Empty.Arm(End)) with { PostedEnd = End };
        Assert.True(TrialReminder.ShownWhileClosed(posted, End));
        Assert.False(TrialReminder.ShownWhileClosed(posted with { PostedEnd = End.AddDays(-30) }, End));
        Assert.False(TrialReminder.ShownWhileClosed(posted with { Mark = posted.Mark.Take(TrialReminderDetail.Shown, End).Mark }, End)); // once
    }

    [Fact]
    public void A_due_reminder_the_system_took_is_not_shown_late_but_is_not_counted_as_shown()
    {
        ReminderFacts taken = Facts(Trial(), now: Due.AddMinutes(1), mark: ReminderMark.Empty.Arm(End)) with { TakenBySystem = new ScheduledReminder(Due, End) };
        Assert.Equal((ReminderAction.None, ReminderWhy.Shown), Pair(TrialReminder.Decide(taken)));
        Assert.False(TrialReminder.ShownWhileClosed(taken, End)); // an inference, not a fact
        Assert.Equal(ReminderAction.ShowLate, TrialReminder.Decide(taken with { TakenBySystem = null }).Action); // a platform without the inference
        Assert.Equal(ReminderAction.None, TrialReminder.Decide(taken with { TakenBySystem = null, PostedEnd = End }).Action); // and once: the late show saves its own post
        Assert.Equal(ReminderAction.ShowLate, TrialReminder.Decide(taken with { TakenBySystem = new ScheduledReminder(Due, End.AddDays(-30)) }).Action); // another trial's reminder
        Assert.Equal(ReminderAction.ShowLate, TrialReminder.Decide(taken with { TakenBySystem = new ScheduledReminder(Due.AddDays(1), End) }).Action); // its time had not come
    }

    [Fact]
    public void A_notice_iOS_showed_at_ten_in_a_zone_further_east_is_not_shown_late()
    {
        // Set in UTC+1 (10:00 there is 09:00Z), flown to UTC+3: iOS shows it at 10:00 there, 07:00Z, before the saved instant.
        TimeZoneInfo plus3 = TimeZoneInfo.CreateCustomTimeZone("t+3", TimeSpan.FromHours(3), "t+3", "t+3");
        var afterShow = new DateTimeOffset(2027, 1, 14, 10, 5, 0, TimeSpan.FromHours(3));
        ReminderFacts east = Facts(Trial(), now: afterShow, zone: plus3, mark: ReminderMark.Empty.Arm(End)) with { TakenBySystem = new ScheduledReminder(Due, End) };
        Assert.Equal((ReminderAction.None, ReminderWhy.Shown), Pair(TrialReminder.Decide(east)));
    }

    [Fact]
    public void A_notice_iOS_showed_is_not_set_again_further_west_and_one_lost_before_its_time_is()
    {
        var taken = new ScheduledReminder(Due, End);
        // 11:00 at UTC+1 on day 5 is 02:00 at UTC-8, where 10:00 has not come yet; the system no longer holds the reminder.
        ReminderFacts west = Facts(Trial(), now: Due.AddHours(1), zone: Minus8, mark: ReminderMark.Empty.Arm(End)) with { TakenBySystem = taken };
        Assert.Equal((ReminderAction.None, ReminderWhy.Shown), Pair(TrialReminder.Decide(west)));
        // Missing before both its instant and its wall clock (a phone restored from a backup): set again.
        ReminderFacts lost = Facts(Trial(), now: Due.AddDays(-1), mark: ReminderMark.Empty.Arm(End)) with { TakenBySystem = taken };
        Assert.Equal((ReminderAction.Set, ReminderWhy.New), Pair(TrialReminder.Decide(lost)));
    }

    [Fact]
    public void The_saved_reminder_keeps_the_offset_it_was_set_with_and_a_damaged_one_is_null()
    {
        var set = new ScheduledReminder(Due, End);
        ScheduledReminder back = ScheduledReminder.Parse(set.Serialize())!;
        Assert.Equal((Due.DateTime, Due.Offset, End), (back.At.DateTime, back.At.Offset, back.TrialEnd));
        var west = new ScheduledReminder(TimeZoneInfo.ConvertTime(Due, Minus8), End);
        Assert.Equal(west.At.Offset, ScheduledReminder.Parse(west.Serialize())!.At.Offset);
        foreach (string damaged in new[] { "", "x", "1|2", "1|x|2", "-1|0|2", "1|900|2", "1|-60|2", "99999999999999999999|0|2" })
        {
            Assert.Null(ScheduledReminder.Parse(damaged));
        }

        string host = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Purchases", "TrialReminderHost.cs"));
        Assert.Contains("new ScheduledReminder(TimeZoneInfo.ConvertTime(at, Zone), end).Serialize()", host); // the Debug set-ahead one is saved with the zone's offset too
    }

    [Fact]
    public void A_shown_notice_is_not_set_again_when_day_5_at_ten_is_ahead_again_further_west()
    {
        // 11:00 at UTC+1 on day 5 is 02:00 at UTC-8, where 10:00 has not come yet.
        ReminderMark armed = ReminderMark.Empty.Arm(End);
        ReminderFacts west = Facts(Trial(), now: Due.AddHours(1), zone: Minus8, mark: armed);
        Assert.Equal(ReminderAction.Set, TrialReminder.Decide(west).Action); // not shown yet: 10:00 there
        Assert.Equal(ReminderAction.Set, TrialReminder.Decide(west with { Delivered = true }).Action); // a notice in the shade is tied to no trial
        ReminderFacts[] shown = [west with { PostedEnd = End }, west with { Mark = armed.Take(TrialReminderDetail.Shown, End).Mark }, west with { Mark = armed.Take(TrialReminderDetail.Opened, End).Mark }];
        Assert.All(shown, facts => Assert.Equal((ReminderAction.None, ReminderWhy.Shown), Pair(TrialReminder.Decide(facts))));
    }

    [Fact]
    public void The_Android_receiver_saves_its_post_before_the_alarm_is_cleared_and_only_with_notifications_on()
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Platforms", "Android", "TrialReminder.android.cs"));
        string receiver = source[source.IndexOf("class TrialReminderReceiver", StringComparison.Ordinal)..];
        Assert.Matches(@"if \(end is \{ \} posted && TrialReminderPlatform\.NotificationsOn\(\)\)\s*\{\s*TrialReminderHost\.SaveNoticePosted\(posted\);\s*\}\s*TrialReminderPlatform\.ClearFired\(\);[\s\S]*?TrialReminderPlatform\.Show\(", receiver);
        Assert.Contains("internal static bool NotificationsOn() => Manager.AreNotificationsEnabled();", source);
    }

    [Fact]
    public void Only_iOS_infers_that_a_due_reminder_was_shown_and_the_host_keeps_its_own_post()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string Read(params string[] parts) => File.ReadAllText(Path.Combine([app, .. parts]));
        Assert.Contains("public static partial bool SystemTakesDue() => true;", Read("Platforms", "iOS", "TrialReminder.ios.cs"));
        Assert.Contains("public static partial bool SystemTakesDue() => false;", Read("Platforms", "Android", "TrialReminder.android.cs"));
        Assert.Contains("public static partial bool SystemTakesDue() => false;", Read("Platforms", "Windows", "TrialReminder.windows.cs"));
        string host = Read("Purchases", "TrialReminderHost.cs");
        Assert.Contains("!pending && TrialReminderPlatform.SystemTakesDue() ? set : null", host);
        Assert.Matches(@"case ReminderAction\.ShowLate:[^\r\n]*\r?\n[^\r\n]*ShowNowAsync[^\r\n]*\r?\n\s*SaveNoticePosted\(", host);
        Assert.Contains("Preferences.Default.Remove(PostedKey);", MethodBody(host, "internal static async Task CancelForTestAsync()"));
    }

    [Fact]
    public void ARefusedMovedReminder_DropsTheSavedSetTheSystemNoLongerHolds()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string host = File.ReadAllText(Path.Combine(app, "Purchases", "TrialReminderHost.cs")); // Slice 829 B4
        Assert.Matches(@"TellScheduleFailedOnce\(end\);\s*await DropSavedSetIfSystemLostItAsync\(\);\s*return mark;", host);
        string drop = MethodBody(host, "private static async Task DropSavedSetIfSystemLostItAsync()");
        Assert.Contains("!await TrialReminderPlatform.IsPendingAsync()", drop);
        Assert.Contains("Preferences.Default.Remove(SetKey);", drop);
    }

    [Fact]
    public void ATapOnTheReminder_OpensThePlansAlsoWhenTheStoreTabIsAlreadyOpen()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string tap = MethodBody(File.ReadAllText(Path.Combine(app, "App.xaml.cs")), "private async Task OpenTrialReminderAsync()"); // Slice 829 B1
        Assert.Matches(@"mode\.SelectTab\(CornerTab\.Store\);\s*StorePage\.RequestPlansNow\(\);", tap);
        string store = File.ReadAllText(Path.Combine(app, "Store", "StorePage.DinoPlus.cs"));
        Assert.Contains("public static void RequestPlansNow() => _onScreenStore?.ShowPlansIfRequested();", store);
        Assert.DoesNotContain("RequestPlansNow()\n\t{\n\t\tRequestPlans();", store); // it must not re-arm the request an Appearing already took (two opens)
        Assert.Matches(@"StorePage\.RequestPlans\(\);[^\r\n]*\r?\n\s*mode\.SelectTab\(CornerTab\.Store\);", tap); // the request is made before the switch
    }

    [Fact]
    public void TheItalianNotice_SaysByWhenToCancel()
    {
        string it = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings", "Features", "TrialReminder.it.resx")); // Slice 829 B2
        Assert.Contains("prima di quella data", it);
        Assert.DoesNotContain("apri prima il tuo account", it);
    }

    [Theory]
    [InlineData("2027-01-01T00:00:10Z", 2)]
    [InlineData("2027-01-01T09:58:30Z", 2)]
    [InlineData("2027-01-01T12:34:56Z", 30)]
    [InlineData("2027-01-01T23:59:30Z", 2)]
    public void The_debug_zone_puts_day_5_at_ten_the_asked_minutes_ahead(string at, int minutes)
    {
        DateTimeOffset now = DateTimeOffset.Parse(at, System.Globalization.CultureInfo.InvariantCulture);
        TrialReminderDueIn due = TrialReminderDueIn.From(now, minutes);
        Assert.Equal(due.Due, TrialReminder.DueOf(due.TrialEnd, TrialReminderDueIn.ZoneOf(due.Offset)));
        Assert.InRange(due.Due - now, TimeSpan.FromMinutes(minutes), TimeSpan.FromMinutes(minutes + 1));
    }

    [Fact]
    public void The_fixed_platform_details_stay_fixed()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string ios = File.ReadAllText(Path.Combine(app, "Platforms", "iOS", "TrialReminder.ios.cs"));
        Assert.DoesNotContain("NSError? error = await", ios); // the wrapper is a plain Task and throws when the system refuses
        string android = File.ReadAllText(Path.Combine(app, "Platforms", "Android", "TrialReminder.android.cs"));
        Assert.Contains("TrialReminderPlatform.ClearFired();", android); // a fired one-shot alarm is no longer "pending"
        string appCode = File.ReadAllText(Path.Combine(app, "App.xaml.cs"));
        Assert.Contains("RequestAsync(_navigation!.Navigation, GateOrigin.Other)", appCode); // the gate takes an INavigation
    }

    [Fact]
    public void A_shown_notice_is_read_at_a_later_start_only_when_it_was_set_and_is_gone_from_the_waiting_list()
    {
        DateTimeOffset afterDue = Due.AddHours(5);
        ReminderMark armed = ReminderMark.Empty.Arm(End);
        Assert.True(TrialReminder.ShownWhileClosed(Facts(Trial(), now: afterDue, mark: armed, delivered: true), End));
        Assert.False(TrialReminder.ShownWhileClosed(Facts(Trial(), now: afterDue, mark: armed, delivered: false), End)); // dropped or swiped: not claimed
        Assert.False(TrialReminder.ShownWhileClosed(Facts(Trial(), now: Due.AddHours(-1), mark: armed, delivered: true), End)); // not due yet
        Assert.False(TrialReminder.ShownWhileClosed(Facts(Trial(), now: afterDue, mark: ReminderMark.Empty, delivered: true), End)); // never set
        Assert.False(TrialReminder.ShownWhileClosed(Facts(Trial(), now: afterDue, mark: armed.Take(TrialReminderDetail.Shown, End).Mark, delivered: true), End)); // already counted
    }

    [Fact]
    public void The_row_shows_only_with_notifications_allowed_and_a_platform_that_can_promise()
    {
        Assert.True(TrialReminder.RowShown(true, true));
        Assert.False(TrialReminder.RowShown(false, true));
        Assert.False(TrialReminder.RowShown(true, false));
        Assert.False(TrialReminder.RowShown(false, false));
    }

    [Fact]
    public void The_text_names_the_first_payments_date_in_the_cultures_own_way()
    {
        Assert.Equal("17/01/2027", TrialReminder.FirstPaymentDate(End, Plus1, new System.Globalization.CultureInfo("fr-FR")));
        Assert.Equal("17.01.2027", TrialReminder.FirstPaymentDate(End, Plus1, new System.Globalization.CultureInfo("de-DE")));
    }

    [Fact]
    public void Each_count_is_taken_once_per_trial_and_a_new_trial_starts_clean()
    {
        ReminderMark mark = ReminderMark.Empty;
        foreach (string detail in TrialReminderDetail.All)
        {
            (mark, bool first) = mark.Take(detail, End);
            Assert.True(first, detail);
            Assert.False(mark.Take(detail, End).Count, detail);
        }

        Assert.True(mark.Take(TrialReminderDetail.Set, End.AddDays(30)).Count); // another trial
    }

    [Fact]
    public void The_mark_survives_being_saved_and_a_damaged_one_is_empty()
    {
        ReminderMark mark = ReminderMark.Empty.Arm(End).Take(TrialReminderDetail.Set, End).Mark.Take(TrialReminderDetail.Opened, End).Mark;
        ReminderMark back = ReminderMark.Parse(mark.Serialize());
        Assert.Equal(mark.TrialEnd, back.TrialEnd);
        Assert.True(back.Armed);
        Assert.Equal(mark.Counted.Order(), back.Counted.Order());
        foreach (string damaged in new[] { "", "x", "1|2", "-5|1|set", "99999999999999999999|1|set" })
        {
            Assert.Null(ReminderMark.Parse(damaged).TrialEnd);
        }

        Assert.DoesNotContain("bogus", ReminderMark.Parse($"{End.UtcTicks}|1|set,bogus").Counted);
    }

    [Fact]
    public void The_Worker_accepts_trial_reminder_with_exactly_the_five_details_the_app_sends()
    {
        string source = WorkerEventsSource.Read(RepoRoot());
        Match list = Regex.Match(source, @"export const TRIAL_REMINDER_DETAILS = \[(?<names>[^\]]*)\]");
        Assert.True(list.Success);
        string[] worker = [.. Regex.Matches(list.Groups["names"].Value, "\"([a-z_]+)\"").Select(m => m.Groups[1].Value)];
        Assert.Equal(TrialReminderDetail.All.Order(), worker.Order());
        Assert.Equal("trial_reminder", UsageEventName.TrialReminder);
        Assert.Matches(@"\n  trial_reminder: \{ sources: \[NO_BOOK\], detail: detailIn\(TRIAL_REMINDER_DETAILS\) \}", source);
    }

    [Fact]
    public void Nothing_in_the_reminder_asks_for_the_notification_permission_and_no_text_holds_a_price()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string[] files =
        [
            Path.Combine(app, "Purchases", "TrialReminderHost.cs"),
            Path.Combine(app, "Platforms", "Android", "TrialReminder.android.cs"),
            Path.Combine(app, "Platforms", "iOS", "TrialReminder.ios.cs"),
            Path.Combine(app, "Platforms", "Windows", "TrialReminder.windows.cs"),
        ];
        foreach (string file in files)
        {
            string text = File.ReadAllText(file);
            Assert.DoesNotContain("RequestAuthorization", text);
            Assert.DoesNotContain("RequestAsync<", text);
            Assert.DoesNotContain("RequestPermission", text);
            Assert.DoesNotContain("SetExact", text); // an inexact alarm: no exact-alarm permission
        }

        foreach (string language in new[] { "", ".ar", ".da", ".de", ".es", ".fa", ".fi", ".fr", ".hi", ".it", ".ja", ".ko", ".nb", ".nl", ".pl", ".pt", ".ro", ".ru", ".sv", ".tr", ".uk", ".zh" })
        {
            string text = File.ReadAllText(Path.Combine(app, "Resources", "Strings", "Features", $"TrialReminder{language}.resx"));
            Assert.DoesNotMatch(@"[£$€¥]|\{1\}", text); // the body has one placeholder, the date; never a price
            Assert.Contains("{0}", text);
            if (language.Length > 0)
            {
                Assert.DoesNotContain("<value>Your free trial ends soon.", text); // never the English left in another language's file
            }
        }
    }

    [Theory]
    [InlineData(".fa")]
    [InlineData(".ar")]
    public void No_right_to_left_text_starts_with_a_Latin_letter(string language)
    {
        string text = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings", "Features", $"TrialReminder{language}.resx"));
        MatchCollection rows = Regex.Matches(text, "<data name=\"(?<name>[^\"]+)\"[^>]*>\\s*<value>(?<value>[^<]*)</value>");
        Assert.Equal(6, rows.Count);
        foreach (Match row in rows)
        {
            char first = row.Groups["value"].Value.First(char.IsLetter); // the first letter decides the paragraph's direction: a Latin one puts the full stop on the wrong side
            Assert.False(char.IsAscii(first), $"{language} {row.Groups["name"].Value} starts with a Latin letter");
        }
    }

    [Fact]
    public void The_Android_alarm_is_inexact_immutable_and_set_again_after_a_boot_a_clock_or_a_zone_change()
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Platforms", "Android", "TrialReminder.android.cs"));
        Assert.Contains("SetAndAllowWhileIdle", source);
        Assert.Contains("PendingIntentFlags.Immutable", source);
        Assert.Contains("Intent.ActionBootCompleted, Intent.ActionTimeChanged, Intent.ActionTimezoneChanged", source);
        string manifest = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Platforms", "Android", "AndroidManifest.xml"));
        Assert.Contains("android.permission.RECEIVE_BOOT_COMPLETED", manifest);
        Assert.DoesNotContain("SCHEDULE_EXACT_ALARM", manifest);
    }

    [Fact]
    public void The_Android_restart_receiver_is_off_unless_a_reminder_waits()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string source = File.ReadAllText(Path.Combine(app, "Platforms", "Android", "TrialReminder.android.cs"));
        Assert.Matches(@"\[BroadcastReceiver\(Enabled = false, Exported = true\)\]\s*\[IntentFilter\(\[Intent\.ActionBootCompleted", source);
        Assert.Matches(@"SetAndAllowWhileIdle\([^\r\n]*\r?\n\s*SetRestartReceiver\(waits: true\);", source); // on once the alarm is set
        Assert.Contains("SetRestartReceiver(waits: false);", MethodBody(source, "public static partial Task CancelAsync()"));
        Assert.Contains("SetRestartReceiver(waits: false);", MethodBody(source, "internal static void ClearFired()"));
        Assert.Contains("SetRestartReceiver(waits: false);", MethodBody(source, "static partial void SwitchOffIdleRestartReceiver()")); // an overdue notice after a restart, or nothing set again
        string host = File.ReadAllText(Path.Combine(app, "Purchases", "TrialReminderHost.cs"));
        Assert.Matches(@"await RunAsync\(force\);\s*TrialReminderPlatform\.Settle\(\);", host); // after every run, whatever it did
    }

    [Fact]
    public void A_device_read_that_waits_for_the_Worker_keeps_the_reminder_of_a_confirmed_trial()
    {
        ReminderMark armed = ReminderMark.Empty.Arm(End);
        var held = new ScheduledReminder(Due, End);
        Assert.Equal((ReminderAction.Keep, ReminderWhy.Fine), Pair(TrialReminder.Decide(Facts(Trial(confirmed: false), scheduled: held, mark: armed))));
        Assert.Equal((ReminderAction.Keep, ReminderWhy.Fine), Pair(TrialReminder.Decide(Facts(Trial(End.AddDays(-2), confirmed: false), scheduled: held, mark: armed)))); // the device's own guess of the end moves nothing
    }

    [Fact]
    public void A_restart_offline_sets_the_reminder_of_a_confirmed_trial_again()
    {
        ReminderMark armed = ReminderMark.Parse(ReminderMark.Empty.Arm(End).Serialize());
        ReminderPlan plan = TrialReminder.Decide(Facts(Trial(confirmed: false), mark: armed)); // the restart lost the alarm, no answer came yet
        Assert.Equal((ReminderAction.Set, ReminderWhy.New), Pair(plan));
        Assert.Equal(Due, plan.At);
        Assert.Equal(End, plan.FirstPayment);
        Assert.Equal(ReminderAction.ShowLate, TrialReminder.Decide(Facts(Trial(confirmed: false), now: Due.AddHours(2), mark: armed)).Action); // the phone was off over the morning
    }

    [Fact]
    public void A_trial_the_store_never_confirmed_sets_nothing_whatever_the_mark_holds()
    {
        ReminderMark counted = ReminderMark.Empty.Take(TrialReminderDetail.Cancelled, End).Mark; // knows the end, but no reminder was ever set for it
        Assert.Equal((ReminderAction.None, ReminderWhy.NotConfirmed), Pair(TrialReminder.Decide(Facts(Trial(confirmed: false), mark: counted))));
        Assert.Equal(ReminderAction.None, TrialReminder.Decide(Facts(Trial(End.AddDays(60), confirmed: false), now: End.AddDays(54), mark: ReminderMark.Empty.Arm(End))).Action); // the mark's own trial has passed
        Assert.Equal(ReminderAction.None, TrialReminder.Decide(Facts(null, mark: ReminderMark.Empty.Arm(End))).Action);
    }

    [Fact]
    public void The_Workers_answer_and_the_persons_choice_win_over_the_end_the_mark_holds()
    {
        ReminderMark armed = ReminderMark.Empty.Arm(End);
        var held = new ScheduledReminder(Due, End);
        foreach (SubscriptionState state in new[] { SubscriptionState.Expired, SubscriptionState.Active, SubscriptionState.InGrace })
        {
            Assert.Equal((ReminderAction.Remove, ReminderWhy.NotATrial), Pair(TrialReminder.Decide(Facts(new SubscriptionRecord(state, End, Start, null, true), scheduled: held, mark: armed))));
        }

        ReminderPlan moved = TrialReminder.Decide(Facts(Trial(End.AddDays(1)), scheduled: held, mark: armed)); // the Worker confirmed another end
        Assert.Equal((ReminderAction.Move, ReminderWhy.Moved), Pair(moved));
        Assert.Equal(End.AddDays(1), moved.FirstPayment);
        Assert.Equal((ReminderAction.Remove, ReminderWhy.NotAllowed), Pair(TrialReminder.Decide(Facts(Trial(confirmed: false), allowed: false, scheduled: held, mark: armed))));
        Assert.Equal((ReminderAction.Remove, ReminderWhy.Cancelled), Pair(TrialReminder.Decide(Facts(Trial(confirmed: false), scheduled: held, mark: armed, renewOff: true))));
    }

    [Fact]
    public void A_trial_the_Worker_ended_never_comes_back_at_the_next_unconfirmed_read()
    {
        ReminderMark armed = ReminderMark.Empty.Arm(End).Take(TrialReminderDetail.Set, End).Mark;
        ReminderMark after = armed.After(new SubscriptionRecord(SubscriptionState.Expired, End, Start, null, true));
        Assert.False(after.Armed);
        Assert.True(after.Has(TrialReminderDetail.Set)); // counted once, still
        Assert.Equal(ReminderAction.None, TrialReminder.Decide(Facts(Trial(confirmed: false), mark: after)).Action);
        Assert.True(armed.After(Trial(confirmed: false)).Armed);
        Assert.True(armed.After(Trial()).Armed);
        Assert.True(armed.After(new SubscriptionRecord(SubscriptionState.Expired, End, Start, null, false)).Armed); // no answer yet: a device that reads nothing for a moment ends no trial
    }

    [Fact]
    public void An_end_read_back_in_whole_seconds_is_still_the_same_trial()
    {
        DateTimeOffset exact = End.AddTicks(3_456_789);
        ReminderMark saved = ReminderMark.Parse(ReminderMark.Empty.Arm(exact).Take(TrialReminderDetail.Opened, exact).Mark.Serialize()); // a mark as the app stores it: ticks
        DateTimeOffset readBack = DateTimeOffset.FromUnixTimeSeconds(exact.ToUnixTimeSeconds()); // the record after a process restart
        Assert.NotEqual(exact, readBack);
        Assert.True(saved.For(readBack).Armed);
        Assert.False(saved.Take(TrialReminderDetail.Opened, readBack).Count);
        Assert.Equal(ReminderAction.Keep, TrialReminder.Decide(Facts(Trial(readBack), scheduled: new ScheduledReminder(Due, exact), mark: saved)).Action);
        Assert.Equal(ReminderAction.None, TrialReminder.Decide(Facts(Trial(readBack), now: Due.AddHours(1), mark: saved)).Action); // tapped before the restart: never again
        Assert.False(saved.For(readBack.AddSeconds(1)).Armed); // another end is another trial
    }

    [Fact]
    public void A_tap_counted_while_a_run_worked_on_its_own_mark_is_not_lost()
    {
        ReminderMark run = ReminderMark.Empty.Arm(End).Take(TrialReminderDetail.Set, End).Mark;
        ReminderMark merged = run.WithTapOf(run.Take(TrialReminderDetail.Opened, End).Mark);
        Assert.True(merged.Armed);
        Assert.True(merged.Has(TrialReminderDetail.Set) && merged.Has(TrialReminderDetail.Opened));
        Assert.False(run.WithTapOf(ReminderMark.Empty.Take(TrialReminderDetail.Opened, End.AddDays(30)).Mark).Has(TrialReminderDetail.Opened)); // another trial's tap
    }

    [Fact]
    public void The_Android_restart_receiver_is_saved_at_once_and_never_from_the_main_thread()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string source = File.ReadAllText(Path.Combine(app, "Platforms", "Android", "TrialReminder.android.cs"));
        Assert.Matches(@"IsAndroidVersionAtLeast\(30\)\s*\?\s*ComponentEnableOption\.DontKillApp \| ComponentEnableOption\.Synchronous\s*:\s*ComponentEnableOption\.DontKillApp", source); // without it a restart in the next seconds forgets the switch
        string host = File.ReadAllText(Path.Combine(app, "Purchases", "TrialReminderHost.cs"));
        Assert.Matches(@"RefreshAsync\(bool force[^)]*\) =>\s*Task\.Run\(", host); // the write to disk waits, so never on the main thread
        Assert.Matches(@"(?s)class TrialReminderReceiver.*?OnReceive\(.*?Task\.Run\(.*?ClearFired\(\)", source);
        string commands = File.ReadAllText(Path.Combine(app, "Testing", "DinoTestCommands.Purchases.cs"));
        Assert.Matches(@"(?s)Task\.Delay\(WorkerAnswerDelayMilliseconds\).*?ConfirmPretendEnd\(.*?Raise", commands); // the pretend answer counts for the read that is current when it comes
    }

    private static string MethodBody(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, signature);
        Match end = Regex.Match(source[start..], @"\r?\n\t\}\r?\n");
        Assert.True(end.Success, signature);
        return source.Substring(start, end.Index);
    }

    [Fact]
    public void The_iOS_delegate_forwards_every_other_notice_to_the_one_before_it_and_the_push_one_is_not_replaced()
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Platforms", "iOS", "TrialReminder.ios.cs"));
        Assert.Contains("new TrialReminderCenterDelegate(Center.Delegate)", source);
        Assert.Contains("inner.DidReceiveNotificationResponse(center, response, completionHandler)", source);
        Assert.Contains("inner.WillPresentNotification(center, notification, completionHandler)", source);
        Assert.Contains("UNCalendarNotificationTrigger.CreateTrigger(parts, false)", source); // not repeating
        string appDelegate = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Platforms", "iOS", "AppDelegate.cs"));
        Assert.True(appDelegate.IndexOf("NewBooksPushPlatform.Install()", StringComparison.Ordinal) < appDelegate.IndexOf("TrialReminderPlatform.Install()", StringComparison.Ordinal), "wraps the push delegate, so it runs after it");
    }

    [Fact]
    public void Windows_promises_since_probe_B1_and_its_tap_goes_through_the_router()
    {
        string windows = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Platforms", "Windows", "TrialReminder.windows.cs"));
        Assert.Contains("public static partial bool CanPromise() => true;", windows);
        Assert.Contains("AddToSchedule", windows);
        Assert.Contains("RemoveFromSchedule", windows);
        string host = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Platforms", "Windows", "SingleInstanceHost.cs"));
        Assert.Contains("TrialReminderRouter.Receive()", host);
    }

    [Fact]
    public void A_tap_goes_through_the_grown_up_gate_then_unlocks_the_shelf_before_the_plus_page()
    {
        string app = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "App.xaml.cs"));
        int method = app.IndexOf("private async Task OpenTrialReminderAsync()", StringComparison.Ordinal);
        Assert.True(method > 0);
        string body = app[method..];
        int gate = body.IndexOf("GrownUpGate>().RequestAsync", StringComparison.Ordinal);
        int enter = body.IndexOf("mode.Enter()", StringComparison.Ordinal);
        int plans = body.IndexOf("StorePage.RequestPlans()", StringComparison.Ordinal);
        int store = body.IndexOf("mode.SelectTab(CornerTab.Store)", StringComparison.Ordinal);
        Assert.True(gate > 0 && enter > gate, "the lock comes first, then the shelf is unlocked (a locked shelf shows no Store tab)");
        Assert.True(plans > enter && store > plans, "the page is asked for before the Store tab opens, and after Enter, which puts the tab back on Books");
    }

    // What Google Play's own read says on a phone, for a free trial too, and the Worker's answer to it.
    private static SubscriptionRecord AndroidRead(SubscriptionRecord? held, DateTimeOffset at) =>
        SubscriptionAccess.Merge(held, new SubscriptionAnswer.DeviceRead(new SubscriptionStatus(SubscriptionState.Active, null, SubscriptionProducts.Subscription)), at)!;

    private static SubscriptionRecord WorkerSays(SubscriptionRecord held, DateTimeOffset at, bool? trial, bool? renews, DateTimeOffset? end = null) =>
        SubscriptionAccess.Merge(held, new SubscriptionAnswer.Worker(held.ReadNumber, SubscriptionAccess.WorkerStates.Active, end ?? End, trial, renews), at)!;

    private static ReminderPlan DecideFor(SubscriptionRecord record, DateTimeOffset now, ReminderMark mark, ScheduledReminder? held = null) =>
        TrialReminder.Decide(Facts(record, now: now, mark: mark, scheduled: held, renewOff: record.AutoRenewOff));

    [Fact]
    public void An_Android_trial_is_reminded_after_the_Workers_answer_kept_by_the_next_read_and_taken_away_by_a_cancel()
    {
        SubscriptionRecord bought = AndroidRead(null, Start);
        Assert.Equal(ReminderAction.None, DecideFor(bought, Start, ReminderMark.Empty).Action); // the phone alone does not know it is a trial

        SubscriptionRecord trial = WorkerSays(bought, Start, trial: true, renews: true);
        Assert.True(SubscriptionChangeRule.Differs(true, true, bought, trial)); // Changed is what runs the reminder
        ReminderPlan set = DecideFor(trial, Start, ReminderMark.Empty);
        Assert.Equal((ReminderAction.Set, Due), (set.Action, set.At));

        ReminderMark armed = ReminderMark.Empty.Arm(End).After(trial);
        var held = new ScheduledReminder(Due, End);
        DateTimeOffset nextDay = Start.AddDays(1);
        SubscriptionRecord read = AndroidRead(trial, nextDay);
        Assert.Equal(ReminderAction.Keep, DecideFor(read, nextDay, armed, held).Action); // the next start, before the Worker answers
        Assert.Equal(ReminderAction.Set, DecideFor(read, nextDay, armed).Action); // and after a phone restart, which forgot the alarm

        SubscriptionRecord cancelled = WorkerSays(read, nextDay, trial: true, renews: false);
        Assert.True(SubscriptionChangeRule.Differs(true, true, read, cancelled));
        Assert.Equal((ReminderAction.Remove, ReminderWhy.Cancelled), Pair(DecideFor(cancelled, nextDay, armed, held)));
        ReminderMark after = armed.After(cancelled);
        Assert.Equal(ReminderAction.None, DecideFor(AndroidRead(cancelled, nextDay.AddHours(1)), nextDay.AddHours(1), after).Action); // the next unconfirmed read brings nothing back
    }

    [Fact]
    public void An_old_Worker_that_does_not_say_trial_sets_nothing_on_Android()
    {
        SubscriptionRecord bought = AndroidRead(null, Start);
        Assert.Equal(ReminderAction.None, DecideFor(WorkerSays(bought, Start, trial: null, renews: null), Start, ReminderMark.Empty).Action);
    }

    [Fact]
    public void Renewal_turned_on_again_sets_the_reminder_again_only_while_day_5_is_ahead()
    {
        SubscriptionRecord cancelled = WorkerSays(AndroidRead(null, Start), Start, trial: true, renews: false);
        ReminderMark mark = ReminderMark.Empty.Arm(End).Take(TrialReminderDetail.Cancelled, End).Mark.After(cancelled);
        Assert.False(mark.Armed);
        SubscriptionRecord back = WorkerSays(cancelled, Start.AddDays(1), trial: true, renews: true);
        Assert.Equal(ReminderAction.Set, DecideFor(back, Start.AddDays(1), mark).Action);
        Assert.Equal((ReminderAction.None, ReminderWhy.DuePast), Pair(DecideFor(back, Due.AddHours(1), mark))); // no late notice for a reminder that was taken away

        ReminderMark again = mark.Arm(End);
        Assert.False(again.Take(TrialReminderDetail.Cancelled, End).Count); // counted once per trial
        Assert.True(TrialReminder.ShownWhileClosed(Facts(back, now: Due.AddHours(5), mark: again, delivered: true), End)); // the notice set again and shown is counted as shown
    }

    [Fact]
    public void A_trial_that_became_a_paid_plan_or_expired_takes_the_reminder_away()
    {
        SubscriptionRecord trial = WorkerSays(AndroidRead(null, Start), Start, trial: true, renews: true);
        var held = new ScheduledReminder(Due, End);
        ReminderMark armed = ReminderMark.Empty.Arm(End);
        SubscriptionRecord paid = WorkerSays(trial, End, trial: false, renews: true, end: End.AddYears(1));
        Assert.Equal((ReminderAction.Remove, ReminderWhy.NotATrial), Pair(DecideFor(paid, Start.AddDays(2), armed, held)));
        SubscriptionRecord expired = SubscriptionAccess.Merge(trial, new SubscriptionAnswer.Worker(trial.ReadNumber, SubscriptionAccess.WorkerStates.Expired, End), End)!;
        Assert.Equal(ReminderAction.Remove, DecideFor(expired, Start.AddDays(2), armed, held).Action);
    }

    [Fact]
    public void The_host_hands_the_cancel_on_and_sees_it_as_something_new()
    {
        string host = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Purchases", "TrialReminderHost.cs"));
        Assert.Contains("AutoRenewOff: record?.AutoRenewOff ?? false", host);
        Assert.Matches(new Regex(@"string signature = .*record\?\.AutoRenewOff"), host);
        string purchases = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Purchases", "BookPurchases.cs"));
        Assert.Matches(new Regex(@"new SubscriptionAnswer\.Worker\([^;]*answer\.Trial, answer\.AutoRenew\)"), purchases);
    }

    private static (ReminderAction, ReminderWhy) Pair(ReminderPlan plan) => (plan.Action, plan.Why);

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root (ReadTheStupidText.slnx) not found.");
    }
}
