using DinoReader.Core;

namespace DinoReader.Tests;

public class NewBooksPushTests
{
    [Theory]
    [InlineData("en", 60, "dino-new-books-en-p0100")]
    [InlineData("EN", 0, "dino-new-books-en-p0000")]
    [InlineData("fa", 210, "dino-new-books-fa-p0330")]
    [InlineData("de", 330, "dino-new-books-de-p0530")]
    [InlineData("en", -300, "dino-new-books-en-m0500")]
    [InlineData("pt", -210, "dino-new-books-pt-m0330")]
    [InlineData("ja", 570, "dino-new-books-ja-p0930")]
    public void The_topic_names_the_language_and_the_offset_in_quarter_hours(string language, int offsetMinutes, string expected)
    {
        Assert.Equal(expected, NewBooksPushRules.Topic(language, TimeSpan.FromMinutes(offsetMinutes)));
    }

    [Fact]
    public void An_offset_between_quarters_rounds_to_the_nearest_quarter()
    {
        Assert.Equal("dino-new-books-en-p0100", NewBooksPushRules.Topic("en", TimeSpan.FromMinutes(62)));
        Assert.Equal("dino-new-books-en-p0115", NewBooksPushRules.Topic("en", TimeSpan.FromMinutes(70)));
    }

    [Fact]
    public void Every_topic_is_a_valid_firebase_topic_name()
    {
        string topic = NewBooksPushRules.Topic("zh", TimeSpan.FromHours(8));
        Assert.Matches("^[a-zA-Z0-9-_.~%]{1,900}$", topic);
    }

    [Fact]
    public void The_offer_is_due_only_until_the_grown_up_answered()
    {
        Assert.True(NewBooksPushRules.OfferDue(available: true, PushChoice.Unasked, oldPlayAsked: false)); // a new install and a finished one that never answered
        Assert.False(NewBooksPushRules.OfferDue(available: true, PushChoice.Yes, oldPlayAsked: false));
        Assert.False(NewBooksPushRules.OfferDue(available: true, PushChoice.No, oldPlayAsked: false));
        Assert.False(NewBooksPushRules.OfferDue(available: false, PushChoice.Unasked, oldPlayAsked: false));
    }

    [Fact]
    public void An_answer_to_the_old_play_time_pop_up_is_final_and_the_page_is_never_due()
    {
        Assert.False(NewBooksPushRules.OfferDue(available: true, PushChoice.Unasked, oldPlayAsked: true));
        Assert.Equal([UnlockStep.MenuTip], NewBooksPushRules.UnlockSteps(available: true, PushChoice.Unasked, oldPlayAsked: true));
    }

    [Fact]
    public void Notify_ask_details_name_where_and_what_and_the_Worker_takes_exactly_those()
    {
        Assert.Equal("onboarding:not_now", UsageDetail.NotifyAsk(onboarding: true, UsageDetail.NotifyNotNow));
        Assert.Equal("unlock:yes_blocked", UsageDetail.NotifyAsk(onboarding: false, UsageDetail.NotifyYesAnswer(PushSwitchState.BlockedByPhone)));
        Assert.Equal("onboarding:yes_allowed", UsageDetail.NotifyAsk(onboarding: true, UsageDetail.NotifyYesAnswer(PushSwitchState.On)));
        Assert.Equal("notify_ask", UsageEventName.NotifyAsk);

        string source = WorkerEventsSource.Read(RepoRoot());
        Assert.Contains($"NOTIFY_ASK_WHERE = [\"{UsageDetail.NotifyWhereOnboarding}\", \"{UsageDetail.NotifyWhereUnlock}\"]", source);
        Assert.Contains($"NOTIFY_ASK_ANSWERS = [\"{UsageDetail.NotifyYesAllowed}\", \"{UsageDetail.NotifyYesBlocked}\", \"{UsageDetail.NotifyNotNow}\"]", source);
        Assert.Contains($"  {UsageEventName.NotifyAsk}: {{", source);
    }

    [Fact]
    public void New_books_pop_up_and_tap_counts_use_the_names_and_details_the_Worker_takes()
    {
        Assert.Equal("new_books_shown", UsageEventName.NewBooksShown);
        Assert.Equal("new_books_notification_opened", UsageEventName.NewBooksNotificationOpened);
        string source = WorkerEventsSource.Read(RepoRoot());
        Assert.Contains($"NEW_BOOKS_SOURCES = [\"{UsageDetail.NewBooksFromStart}\", \"{UsageDetail.NewBooksFromNotification}\"]", source);
        Assert.Contains($"  {UsageEventName.NewBooksShown}: {{", source);
        Assert.Contains($"  {UsageEventName.NewBooksNotificationOpened}: {{", source);
    }

    [Fact]
    public void The_pop_up_counts_once_after_it_is_shown_with_its_real_total_and_its_way_in()
    {
        string flow = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "NewBooks", "NewBooksFlow.cs"));
        Assert.Equal(1, Count(flow, "CountShown(from, slots.Total);"));
        Assert.True(flow.IndexOf("NewBooksRules.RecordShown(", StringComparison.Ordinal) < flow.IndexOf("CountShown(from, slots.Total);", StringComparison.Ordinal));
        Assert.True(flow.IndexOf("push failed", StringComparison.Ordinal) < flow.IndexOf("CountShown(from, slots.Total);", StringComparison.Ordinal)); // a failed push returns before it
        Assert.Contains("ShowAsync(navigation, books, UsageDetail.NewBooksFromStart)", flow);
        Assert.Contains("NewBooksRules.Since(items, since), UsageDetail.NewBooksFromNotification)", flow);
        Assert.Contains("count: total", flow);
    }

    [Fact]
    public void A_tap_counts_once_when_received_and_a_tap_that_started_the_app_waits_for_the_counter()
    {
        string router = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "NewBooks", "NewBooksPushRouter.cs"));
        Assert.Equal(1, Count(router, "_uncounted++;"));
        Assert.Equal(1, Count(router, "UsageEventName.NewBooksNotificationOpened"));
        Assert.Contains("public static void AttachUsage(UsageCounter usage)", router);
        int reader = router.IndexOf("TryReadSince(read, out DateTimeOffset since))", StringComparison.Ordinal);
        Assert.True(reader >= 0 && router.IndexOf("_uncounted++;", StringComparison.Ordinal) > reader); // a message with no release time never reaches the count
        string app = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "App.xaml.cs"));
        Assert.Contains("NewBooksPushRouter.AttachUsage(", app);
        Assert.Contains("NewBooksFlow.Usage = ", app);
    }

    private static int Count(string text, string part) => text.Split(part).Length - 1;

    [Fact]
    public void Only_the_new_books_push_platform_code_requests_the_notification_permission()
    {
        string root = RepoRoot();
        string allowed = Path.Combine(root, "src", "Dino", "DinoReader.App", "Platforms", "Android", "NewBooksPushPlatform.android.cs");
        string[] markers = ["Permissions.PostNotifications", "Manifest.Permission.PostNotifications", "POST_NOTIFICATIONS", "dino.readaloud.notification.asked"];
        string[] offenders = Directory.EnumerateFiles(Path.Combine(root, "src", "Dino"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(file => !string.Equals(file, allowed, StringComparison.OrdinalIgnoreCase))
            .Where(file => File.ReadAllText(file) is { } text && markers.Any(text.Contains))
            .Select(file => Path.GetRelativePath(root, file))
            .Where(file => !file.EndsWith("NewBooksPushController.cs", StringComparison.Ordinal)) // the old key is read there (and only there), never written
            .ToArray();

        Assert.Empty(offenders);
    }

    [Fact]
    public void The_old_asked_key_is_never_written_in_production_code()
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "NewBooks", "NewBooksPushController.cs"));
        string[] writes = source.Split('\n').Where(line => line.Contains("Preferences.Default.Set(OldPlayAskedKey")).ToArray();

        Assert.Single(writes); // only the setter the Debug hook calls
        Assert.DoesNotContain(".OldPlayAsked = true", File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "OnboardingNotifyPage.cs")));
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root not found.");
    }

    [Fact]
    public void The_first_unlock_shows_the_ask_page_before_the_menu_tip_only_when_it_is_due()
    {
        Assert.Equal([UnlockStep.NotifyAsk, UnlockStep.MenuTip], NewBooksPushRules.UnlockSteps(available: true, PushChoice.Unasked, oldPlayAsked: false));
        Assert.Equal([UnlockStep.MenuTip], NewBooksPushRules.UnlockSteps(available: true, PushChoice.No, oldPlayAsked: false));
        Assert.Equal([UnlockStep.MenuTip], NewBooksPushRules.UnlockSteps(available: false, PushChoice.Unasked, oldPlayAsked: false));
    }

    [Fact]
    public async Task A_yes_the_phone_blocks_is_saved_and_calls_nothing()
    {
        var prefs = new InMemoryNewBooksPushPrefs();
        var service = new FakeService();

        await new NewBooksPushSync(prefs, service).SaveBlockedYesAsync();

        Assert.Equal(PushChoice.Yes, prefs.Choice);
        Assert.Null(prefs.Topic);
        Assert.Empty(service.Calls);
    }

    [Fact]
    public async Task Not_now_saves_no_without_turning_the_service_on()
    {
        var prefs = new InMemoryNewBooksPushPrefs();
        var service = new FakeService();

        await new NewBooksPushSync(prefs, service).TurnOffAsync();

        Assert.Equal(PushChoice.No, prefs.Choice);
        Assert.DoesNotContain("enable", service.Calls);
    }

    [Fact]
    public void A_yes_with_no_topic_joins_the_wanted_one()
    {
        TopicChange change = NewBooksPushRules.Plan(null, "dino-new-books-en-p0100", enabled: true);

        Assert.Null(change.Unsubscribe);
        Assert.Equal("dino-new-books-en-p0100", change.Subscribe);
    }

    [Fact]
    public void A_yes_on_the_wanted_topic_changes_nothing()
    {
        Assert.True(NewBooksPushRules.Plan("dino-new-books-en-p0100", "dino-new-books-en-p0100", enabled: true).IsNone);
    }

    [Fact]
    public void A_new_language_or_offset_leaves_the_old_topic_and_joins_the_new_one()
    {
        TopicChange change = NewBooksPushRules.Plan("dino-new-books-en-p0100", "dino-new-books-de-p0200", enabled: true);

        Assert.Equal("dino-new-books-en-p0100", change.Unsubscribe);
        Assert.Equal("dino-new-books-de-p0200", change.Subscribe);
    }

    [Fact]
    public void A_no_leaves_the_topic_it_holds_and_joins_none()
    {
        TopicChange change = NewBooksPushRules.Plan("dino-new-books-en-p0100", "dino-new-books-en-p0100", enabled: false);

        Assert.Equal("dino-new-books-en-p0100", change.Unsubscribe);
        Assert.Null(change.Subscribe);
        Assert.True(NewBooksPushRules.Plan(null, "dino-new-books-en-p0100", enabled: false).IsNone);
    }

    [Fact]
    public void A_tapped_message_with_a_release_time_is_read_as_utc()
    {
        var data = new Dictionary<string, string> { [NewBooksPushRules.SinceKey] = "2026-12-12T17:00:00Z" };

        bool ok = NewBooksPushRules.TryReadSince(key => data.GetValueOrDefault(key), out DateTimeOffset since);

        Assert.True(ok);
        Assert.Equal(new DateTimeOffset(2026, 12, 12, 17, 0, 0, TimeSpan.Zero), since);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("soon")]
    public void A_message_with_no_usable_release_time_is_not_a_new_books_tap(string? value)
    {
        var data = new Dictionary<string, string?> { [NewBooksPushRules.SinceKey] = value };

        Assert.False(NewBooksPushRules.TryReadSince(key => data.GetValueOrDefault(key), out _));
        Assert.False(NewBooksPushRules.TryReadSince(_ => null, out _));
    }

    [Fact]
    public void The_switch_reads_on_only_with_a_yes_and_a_phone_that_allows_notifications()
    {
        Assert.Equal(PushSwitchState.On, NewBooksPushSwitch.Read(PushChoice.Yes, phoneAllows: true));
        Assert.Equal(PushSwitchState.BlockedByPhone, NewBooksPushSwitch.Read(PushChoice.Yes, phoneAllows: false));
        Assert.Equal(PushSwitchState.Off, NewBooksPushSwitch.Read(PushChoice.Unasked, phoneAllows: false));
        Assert.Equal(PushSwitchState.Off, NewBooksPushSwitch.Read(PushChoice.No, phoneAllows: true));
        Assert.Equal(PushSwitchState.Off, NewBooksPushSwitch.Read(PushChoice.Unasked, phoneAllows: true));
    }

    [Fact]
    public void Turning_the_switch_on_against_a_blocked_phone_is_refused_with_the_reason()
    {
        Assert.Equal(PushSwitchState.On, NewBooksPushSwitch.TurnOn(phoneAllows: true));
        Assert.Equal(PushSwitchState.BlockedByPhone, NewBooksPushSwitch.TurnOn(phoneAllows: false));
    }

    [Fact]
    public void The_in_memory_prefs_start_unasked_and_with_no_topic()
    {
        var prefs = new InMemoryNewBooksPushPrefs();

        Assert.Equal(PushChoice.Unasked, prefs.Choice);
        Assert.Null(prefs.Topic);
        Assert.False(prefs.CleanupPending);
    }

    private const string Wanted = "dino-new-books-en-p0100";

    private sealed class FakeService : INewBooksPushService
    {
        public List<string> Calls { get; } = [];

        public bool Offline { get; set; }

        public Task EnableAsync() => Record("enable");

        public void Disable() => Calls.Add("disable");

        public Task SubscribeAsync(string topic) => Record($"subscribe {topic}");

        public Task UnsubscribeAsync(string topic) => Record($"unsubscribe {topic}");

        public Task DeleteTokenAsync() => Record("delete-token");

        private Task Record(string call)
        {
            Calls.Add(call);
            return Offline ? Task.FromException(new InvalidOperationException("offline")) : Task.CompletedTask;
        }
    }

    [Fact]
    public async Task A_start_with_a_yes_turns_the_service_on_even_when_the_topic_is_unchanged()
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.Yes, Topic = Wanted };
        var service = new FakeService();

        await new NewBooksPushSync(prefs, service).StartAsync(Wanted, phoneAllows: true);

        Assert.Equal(["enable"], service.Calls); // review 1 #2: iOS registers for remote notifications at every launch, not only on a topic change
    }

    [Fact]
    public async Task A_start_with_no_answer_or_a_no_and_nothing_to_clean_up_calls_nothing()
    {
        var service = new FakeService();

        await new NewBooksPushSync(new InMemoryNewBooksPushPrefs(), service).StartAsync(Wanted, phoneAllows: true);
        await new NewBooksPushSync(new InMemoryNewBooksPushPrefs { Choice = PushChoice.No }, service).StartAsync(Wanted, phoneAllows: true);

        Assert.Empty(service.Calls); // review 1 #1: no token and no auto-init before a yes
    }

    [Fact]
    public async Task A_yes_saves_the_topic_only_after_the_subscribe_worked()
    {
        var prefs = new InMemoryNewBooksPushPrefs();
        var service = new FakeService { Offline = true };
        var sync = new NewBooksPushSync(prefs, service);

        await sync.TurnOnAsync(Wanted);

        Assert.Equal(PushChoice.Yes, prefs.Choice);
        Assert.Null(prefs.Topic);

        service.Offline = false;
        await sync.StartAsync(Wanted, phoneAllows: true); // the next start joins again

        Assert.Equal(Wanted, prefs.Topic);
    }

    [Fact]
    public async Task A_no_while_offline_stays_pending_and_the_next_start_finishes_the_clean_up()
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.Yes, Topic = Wanted };
        var service = new FakeService { Offline = true };
        var sync = new NewBooksPushSync(prefs, service);

        await sync.TurnOffAsync();

        Assert.Equal(PushChoice.No, prefs.Choice);
        Assert.True(prefs.CleanupPending);
        Assert.Equal(Wanted, prefs.Topic); // not cleared: the service still holds it

        service.Offline = false;
        service.Calls.Clear();
        await sync.StartAsync(Wanted, phoneAllows: true);

        Assert.Equal([$"unsubscribe {Wanted}", "delete-token", "disable"], service.Calls);
        Assert.Null(prefs.Topic);
        Assert.False(prefs.CleanupPending);
    }

    private sealed class StallingSubscribeService : INewBooksPushService
    {
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource SubscribeStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task EnableAsync() => Task.CompletedTask;

        public void Disable() { }

        public Task UnsubscribeAsync(string topic) => Task.CompletedTask;

        public Task DeleteTokenAsync() => Task.CompletedTask;

        public async Task SubscribeAsync(string topic)
        {
            SubscribeStarted.TrySetResult();
            await Release.Task;
        }
    }

    [Fact]
    public async Task A_no_during_a_stalled_start_up_subscribe_leaves_no_topic_behind()
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.Yes };
        var service = new StallingSubscribeService();
        var sync = new NewBooksPushSync(prefs, service);

        Task start = sync.StartAsync(Wanted, phoneAllows: true);
        await service.SubscribeStarted.Task;
        Task off = sync.TurnOffAsync(); // review 2 #2: waits behind the stalled subscribe
        service.Release.SetResult();
        await Task.WhenAll(start, off);

        Assert.Equal(PushChoice.No, prefs.Choice);
        Assert.Null(prefs.Topic); // without the lock the late subscribe wrote the topic after the no
        Assert.False(prefs.CleanupPending);
    }

    [Fact]
    public async Task A_yes_that_waited_behind_a_stalled_call_does_nothing_when_a_no_came_after_it()
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.Yes };
        var service = new StallingSubscribeService();
        var sync = new NewBooksPushSync(prefs, service);

        Task start = sync.StartAsync(Wanted, phoneAllows: true);
        await service.SubscribeStarted.Task;
        Task on = sync.TurnOnAsync(Wanted); // review 3 #2: queued behind the stalled subscribe
        Task off = sync.TurnOffAsync();     // the last request is a no
        service.Release.SetResult();
        await Task.WhenAll(start, on, off);

        Assert.Equal(PushChoice.No, prefs.Choice); // without the check a queued yes that got the lock after the no set Yes and subscribed
        Assert.Null(prefs.Topic);
    }

    private sealed class StallingEnableService : INewBooksPushService
    {
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource EnableStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public List<string> Calls { get; } = [];

        public async Task EnableAsync()
        {
            EnableStarted.TrySetResult();
            await Release.Task;
        }

        public void Disable() => Calls.Add("disable");

        public Task SubscribeAsync(string topic)
        {
            Calls.Add($"subscribe {topic}");
            return Task.CompletedTask;
        }

        public Task UnsubscribeAsync(string topic) => Task.CompletedTask;

        public Task DeleteTokenAsync() => Task.CompletedTask;
    }

    [Fact]
    public async Task A_no_during_a_stalled_enable_of_a_yes_stays_no_and_the_next_start_does_not_subscribe()
    {
        var prefs = new InMemoryNewBooksPushPrefs();
        var service = new StallingEnableService();
        var sync = new NewBooksPushSync(prefs, service);

        Task on = sync.TurnOnAsync(Wanted);
        await service.EnableStarted.Task; // the yes passed its check and wrote Yes
        Task off = sync.TurnOffAsync();   // review 4 #1: the no comes while the yes is inside EnableAsync
        service.Release.SetResult();
        await Task.WhenAll(on, off);
        await sync.StartAsync(Wanted, phoneAllows: true);

        Assert.Equal(PushChoice.No, prefs.Choice);
        Assert.Null(prefs.Topic);
        Assert.DoesNotContain(service.Calls, call => call.StartsWith("subscribe", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_yes_after_an_earlier_no_still_turns_on()
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.No };
        var sync = new NewBooksPushSync(prefs, new FakeService());

        await sync.TurnOffAsync();
        await sync.TurnOnAsync(Wanted);

        Assert.Equal(PushChoice.Yes, prefs.Choice);
        Assert.Equal(Wanted, prefs.Topic);
    }

    [Fact]
    public async Task A_no_after_a_yes_the_phone_denied_still_deletes_the_token_and_leaves_the_topic()
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.Yes, Topic = Wanted };
        var service = new FakeService();

        await new NewBooksPushSync(prefs, service).TurnOffAsync(); // review 2 #1: what the controller now calls when the permission prompt is denied

        Assert.Contains("delete-token", service.Calls);
        Assert.Null(prefs.Topic);
    }

    [Fact]
    public void A_received_tap_holds_the_cold_start_takeover_back_only_for_the_window()
    {
        var at = new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

        Assert.True(NewBooksPushRules.TapStillPending(at, at + TimeSpan.FromSeconds(59)));
        Assert.False(NewBooksPushRules.TapStillPending(at, at + NewBooksPushRules.TapPendingWindow)); // review 2 #4
    }

    [Fact]
    public async Task A_no_that_worked_leaves_the_topic_deletes_the_token_and_clears_the_pending_flag()
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.Yes, Topic = Wanted };
        var service = new FakeService();

        await new NewBooksPushSync(prefs, service).TurnOffAsync();

        Assert.Equal([$"unsubscribe {Wanted}", "delete-token", "disable"], service.Calls);
        Assert.Null(prefs.Topic);
        Assert.False(prefs.CleanupPending);
    }
}
