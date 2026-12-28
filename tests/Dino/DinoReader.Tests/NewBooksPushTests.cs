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
        Assert.Equal([UnlockStep.Tour], NewBooksPushRules.UnlockSteps(available: true, PushChoice.Unasked, oldPlayAsked: true, tourNeverStarted: true));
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
    public void Only_the_new_books_push_platform_code_requests_the_notification_permission()
    {
        string root = RepoRoot();
        string allowed = Path.Combine(root, "src", "Dino", "DinoReader.App", "Platforms", "Android", "NewBooksPushPlatform.android.cs");
        string[] offenders = ProductionSources(root)
            .Where(file => !string.Equals(file, allowed, StringComparison.OrdinalIgnoreCase))
            .Where(file => AsksForNotifications(ScannedText(file)))
            .Select(file => Path.GetRelativePath(root, file))
            .ToArray();

        Assert.Empty(offenders);
    }

    // Slice 704 A3: the scan has teeth (a marker that is missing from it would let the play-time ask come back).
    [Theory]
    [InlineData("Permissions.PostNotifications", true)]
    [InlineData("Manifest.Permission.PostNotifications", true)]
    [InlineData("\"android.permission.POST_NOTIFICATIONS\"", true)]
    [InlineData("\"dino.readaloud.notification.asked\"", true)]
    [InlineData("ActivityCompat.RequestPermissions(activity, perms, 1)", true)]
    [InlineData("await Permissions.RequestAsync<Permissions.PostNotifications>()", true)]
    [InlineData("await Permissions.RequestAsync<MyNotificationPermission>()", true)]
    [InlineData("await Permissions.RequestAsync<Permissions.Microphone>()", false)] // the voice step and the record page ask for the microphone
    [InlineData("var status = Permissions.CheckStatusAsync<Permissions.Microphone>()", false)]
    public void The_permission_scan_knows_each_way_to_ask(string line, bool asks) => Assert.Equal(asks, AsksForNotifications(line));

    [Fact]
    public void The_controller_file_is_scanned_too_except_the_old_keys_one_place()
    {
        string controller = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "NewBooks", "NewBooksPushController.cs");
        string text = File.ReadAllText(controller);

        Assert.Contains(ProductionSources(RepoRoot()), file => string.Equals(file, controller, StringComparison.OrdinalIgnoreCase));
        Assert.True(AsksForNotifications(text), "the controller holds the old key's literal, so only the scan's cut of the OldPlayAskedKey line keeps it clean");
        Assert.False(AsksForNotifications(ScannedText(controller)));
    }

    [Fact]
    public void The_old_asked_key_is_written_only_by_its_setter_and_the_debug_hook()
    {
        string root = RepoRoot();
        string[] allowed = [Path.Combine("NewBooks", "NewBooksPushController.cs"), Path.Combine("Testing", "DinoTestCommands.NewBooks.cs")];
        string[] offenders = ProductionSources(root)
            .Where(file => !allowed.Any(a => file.EndsWith(a, StringComparison.OrdinalIgnoreCase)))
            .Where(file => OldKeyWrite.IsMatch(File.ReadAllText(file)) || File.ReadAllText(file).Contains("OldPlayAskedKey"))
            .Select(file => Path.GetRelativePath(root, file))
            .ToArray();
        string controller = File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "NewBooks", "NewBooksPushController.cs"));

        Assert.Empty(offenders);
        Assert.Single(controller.Split('\n').Where(line => line.Contains("Preferences.Default.Set(OldPlayAskedKey"))); // only the setter the Debug hook calls
        Assert.Matches(OldKeyWrite, "NewBooksPushController.Prefs.OldPlayAsked = true;"); // the scan sees a write from another file
        Assert.DoesNotMatch(OldKeyWrite, "if (NewBooksPushController.Prefs.OldPlayAsked == true)");
    }

    // Slice 750 part P: MAUI page code cannot run on Linux, so these are source checks.
    [Fact]
    public void The_notify_panel_is_hidden_when_the_bell_has_no_room_instead_of_staying_an_empty_tinted_box()
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/OnboardingNotifyPage.cs");
        Assert.Contains("_panel.IsVisible = shape.Paired || circle > 0 || _card.IsVisible;", page);
        Assert.Contains("_panel.MinimumHeightRequest = _panel.IsVisible ? free : 0;", page);
    }

    [Fact]
    public void The_voice_pages_skip_button_is_capped_beside_the_record_button()
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/OnboardingVoicePage.cs");
        Assert.Contains("_skip.MaximumWidthRequest", page);
        Assert.Contains("_foot.SizeChanged += (_, _) => CapSkip();", page);
    }

    [Fact]
    public void A_flag_after_Continue_restarts_nothing_and_Enter_as_Continue_is_counted()
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/OnboardingListenPage.cs");
        int readIn = page.IndexOf("private void ReadIn(string code)", StringComparison.Ordinal);
        Assert.True(readIn > 0);
        Assert.Contains("if (_left)", page.Substring(readIn, 200));
        int enter = page.IndexOf("case DinoKeyAction.PickContinue when !_continue.IsFocused:", StringComparison.Ordinal);
        Assert.True(enter > 0);
        Assert.Contains("UiUsage.Tap(UiControls.Continue)", page.Substring(enter, 250));
        Assert.Contains("Math.Ceiling(_text.Measure(inner, double.PositiveInfinity).Height)", page);
    }

    [Fact]
    public void The_Android_sentence_boxes_are_short_methods()
    {
        string[] lines = SourceText.Read("src/Dino/DinoReader.App/SentenceBoxes.cs").ReplaceLineEndings("\n").Split('\n');
        int start = Array.FindIndex(lines, l => l.Contains("#if ANDROID", StringComparison.Ordinal));
        int end = Array.FindIndex(lines, start, l => l.Contains("#elif IOS", StringComparison.Ordinal));
        int open = -1;
        for (int i = start; i < end; i++)
        {
            if (lines[i].StartsWith("\tpublic static", StringComparison.Ordinal) || lines[i].StartsWith("\tprivate static", StringComparison.Ordinal)) { open = i; }
            if (lines[i] == "\t}") { Assert.True(i - open <= 31, $"the method at line {open + 1} is {i - open + 1} lines"); }
        }
    }

    // One notify_ask per answer: counted in the Yes and Not now paths only, never in the blocked page's Done and never for a page the lock or the back button closed.
    [Fact]
    public void One_answer_gives_one_notify_ask_and_a_closed_page_none()
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/OnboardingNotifyPage.cs");

        Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(page, @"CountAnswer\(").Count); // its definition and the two calls
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(SourceText.BodyOf(page, "YesAsync"), @"CountAnswer\(").Count);
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(SourceText.BodyOf(page, "NotNowAsync"), @"CountAnswer\(").Count);
        Assert.DoesNotContain("CountAnswer(", SourceText.BodyOf(page, "DoneBlockedAsync"));
        Assert.DoesNotContain("CountAnswer(", SourceText.BodyOf(page, "OnBackButtonPressed"));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(page, @"UsageEventName\.NotifyAsk"));
        Assert.Contains("UsageEventName.NotifyAsk", SourceText.BodyOf(page, "CountAnswer"));
    }

    private static readonly System.Text.RegularExpressions.Regex OldKeyWrite = new(@"OldPlayAsked\s*=(?!=)", System.Text.RegularExpressions.RegexOptions.Compiled);

    // Every ask for the notification permission (the typed ones, a built name, a native call, the old key's literal); the microphone's request is another permission.
    private static readonly System.Text.RegularExpressions.Regex[] AskMarkers =
    [
        new(@"Permissions\.PostNotifications"),
        new(@"Manifest\.Permission\.PostNotifications"),
        new(@"POST_NOTIFICATIONS"),
        new(@"dino\.readaloud\.notification\.asked"),
        new(@"RequestPermissions\("),
        new(@"Permissions\.RequestAsync(?!<Permissions\.Microphone>)"),
    ];

    private static bool AsksForNotifications(string text) => AskMarkers.Any(marker => marker.IsMatch(text));

    // The controller keeps the old key's name for its read (and the Debug setter): the line that names OldPlayAskedKey is the one allowed place there.
    private static string ScannedText(string file) =>
        string.Join('\n', File.ReadAllLines(file).Where(line => !line.Contains("OldPlayAskedKey")));

    private static IEnumerable<string> ProductionSources(string root) =>
        Directory.EnumerateFiles(Path.Combine(root, "src", "Dino"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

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
    public void The_first_unlock_shows_the_ask_page_before_the_tour_only_when_each_is_due()
    {
        // never asked, tour never began: the question, then the tour
        Assert.Equal([UnlockStep.NotifyAsk, UnlockStep.Tour], NewBooksPushRules.UnlockSteps(available: true, PushChoice.Unasked, oldPlayAsked: false, tourNeverStarted: true));
        // asked before: the tour alone
        Assert.Equal([UnlockStep.Tour], NewBooksPushRules.UnlockSteps(available: true, PushChoice.No, oldPlayAsked: false, tourNeverStarted: true));
        Assert.Equal([UnlockStep.Tour], NewBooksPushRules.UnlockSteps(available: true, PushChoice.Yes, oldPlayAsked: false, tourNeverStarted: true));
        // Windows (no push): the tour alone, no question
        Assert.Equal([UnlockStep.Tour], NewBooksPushRules.UnlockSteps(available: false, PushChoice.Unasked, oldPlayAsked: false, tourNeverStarted: true));
    }

    [Fact]
    public void An_install_that_ran_the_new_setup_or_whose_tour_is_going_or_done_gets_no_second_tour()
    {
        // tourNeverStarted false covers: the tour saved half way (it resumes by itself), done, and the new setup having run (its end always begins the tour)
        Assert.Empty(NewBooksPushRules.UnlockSteps(available: true, PushChoice.No, oldPlayAsked: false, tourNeverStarted: false));
        Assert.Empty(NewBooksPushRules.UnlockSteps(available: false, PushChoice.Unasked, oldPlayAsked: false, tourNeverStarted: false));
        Assert.Equal([UnlockStep.NotifyAsk], NewBooksPushRules.UnlockSteps(available: true, PushChoice.Unasked, oldPlayAsked: false, tourNeverStarted: false));
    }

    [Fact]
    public void A_yes_the_phone_blocks_is_saved_and_calls_nothing()
    {
        var prefs = new InMemoryNewBooksPushPrefs();
        var service = new FakeService();

        new NewBooksPushSync(prefs, service).SaveBlockedYes();

        Assert.Equal(PushChoice.Yes, prefs.Choice);
        Assert.Null(prefs.Topic);
        Assert.Empty(service.Calls);
    }

    [Fact]
    public async Task Not_now_on_a_fresh_install_calls_nothing_then_or_at_a_later_start()
    {
        var prefs = new InMemoryNewBooksPushPrefs();
        var service = new FakeService();

        await new NewBooksPushSync(prefs, service).TurnOffAsync();

        Assert.Equal(PushChoice.No, prefs.Choice);
        Assert.False(prefs.CleanupPending);
        Assert.True(prefs.InstallationSettled);
        Assert.Empty(service.Calls); // Slice 744: before, the clean-up registered an iPhone with Google

        await new NewBooksPushSync(prefs, service).StartAsync(Wanted, phoneAllows: true); // a new process: only the saved values are left

        Assert.Empty(service.Calls);
    }

    [Fact]
    public async Task A_no_after_a_yes_the_phone_blocked_still_cleans_up()
    {
        var prefs = new InMemoryNewBooksPushPrefs();
        var service = new FakeService();
        var sync = new NewBooksPushSync(prefs, service);
        sync.SaveBlockedYes();

        await sync.TurnOffAsync();

        Assert.Equal(["disable", "delete-token"], service.Calls);
        Assert.False(prefs.CleanupPending);
        Assert.True(prefs.InstallationSettled);
    }

    [Fact]
    public async Task A_second_no_keeps_a_clean_up_that_is_still_pending()
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.No, CleanupPending = true };
        var service = new FakeService { Offline = true };

        await new NewBooksPushSync(prefs, service).TurnOffAsync();

        Assert.Equal(["disable", "delete-token"], service.Calls);
        Assert.True(prefs.CleanupPending);
        Assert.False(prefs.InstallationSettled);
    }

    [Fact]
    public async Task A_no_of_an_older_version_deletes_the_leftover_installation_once_and_tries_again_after_a_failure()
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.No };
        var service = new FakeService { Offline = true };

        await new NewBooksPushSync(prefs, service).StartAsync(Wanted, phoneAllows: true);

        Assert.Equal(["delete-leftover"], service.Calls);
        Assert.False(prefs.InstallationSettled);

        service.Offline = false;
        await new NewBooksPushSync(prefs, service).StartAsync(Wanted, phoneAllows: true);
        await new NewBooksPushSync(prefs, service).StartAsync(Wanted, phoneAllows: true);

        Assert.Equal(["delete-leftover", "delete-leftover"], service.Calls); // the failed one and the one that worked, none after it
        Assert.True(prefs.InstallationSettled);
    }

    [Theory]
    [InlineData(PushChoice.Unasked)]
    [InlineData(PushChoice.Yes)]
    public async Task A_start_with_no_answer_or_a_yes_never_deletes_a_leftover_installation(PushChoice choice)
    {
        var service = new FakeService();

        await new NewBooksPushSync(new InMemoryNewBooksPushPrefs { Choice = choice }, service).StartAsync(Wanted, phoneAllows: true);

        Assert.DoesNotContain("delete-leftover", service.Calls);
    }

    [Fact]
    public void Only_a_saved_yes_hands_the_push_token_to_firebase()
    {
        Assert.True(NewBooksPushRules.TakesPushToken(PushChoice.Yes));
        Assert.False(NewBooksPushRules.TakesPushToken(PushChoice.No));
        Assert.False(NewBooksPushRules.TakesPushToken(PushChoice.Unasked));
    }

    [Fact]
    public void The_iphone_file_checks_the_answer_before_the_push_token_and_deletes_the_installation_after_the_data()
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Platforms", "iOS", "NewBooksPushPlatform.ios.cs")); // iOS code no test can load, so the source is read
        string setToken = MethodBody(source, "void SetApnsToken(");
        string delete = MethodBody(source, "Task DeleteTokenAsync()");

        AssertInOrder(setToken, "!NewBooksPushRules.TakesPushToken(NewBooksPushController.Prefs.Choice)", "return;", ".ApnsToken = ");
        AssertInOrder(delete, "Messaging.SharedInstance.DeleteData(", "await DeleteInstallationAsync()", "UnregisterForRemoteNotifications");
        Assert.Contains("Installations.DefaultInstance.Delete(", source);
        Assert.Single(source.Split('\n'), line => line.Contains(".ApnsToken = "));
    }

    private static string MethodBody(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"{signature} not found");
        return source[start..source.IndexOf("\n\t}", start, StringComparison.Ordinal)];
    }

    private static void AssertInOrder(string text, params string[] parts)
    {
        int from = 0;
        foreach (string part in parts)
        {
            int at = text.IndexOf(part, from, StringComparison.Ordinal);
            Assert.True(at >= 0, $"{part} is missing or out of order");
            from = at + part.Length;
        }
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

        public Task DeleteLeftoverInstallationAsync() => Record("delete-leftover");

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
        await new NewBooksPushSync(new InMemoryNewBooksPushPrefs { Choice = PushChoice.No, InstallationSettled = true }, service).StartAsync(Wanted, phoneAllows: true);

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

        Assert.Equal([$"unsubscribe {Wanted}", "disable", "delete-token"], service.Calls);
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

        public Task DeleteLeftoverInstallationAsync() => Task.CompletedTask;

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

        public Task DeleteLeftoverInstallationAsync() => Task.CompletedTask;
    }

    [Fact]
    public async Task A_no_during_a_stalled_enable_of_a_yes_stays_no_and_the_next_start_does_not_subscribe()
    {
        var prefs = new InMemoryNewBooksPushPrefs();
        var service = new StallingEnableService();
        var sync = new NewBooksPushSync(prefs, service);

        Task on = sync.TurnOnAsync(Wanted);
        await service.EnableStarted.Task; // the yes passed its check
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

        Assert.Equal([$"unsubscribe {Wanted}", "disable", "delete-token"], service.Calls);
        Assert.Null(prefs.Topic);
        Assert.False(prefs.CleanupPending);
    }

    /// <summary>Slice 709: a push service that records its calls; the one named <see cref="StallOn"/> does not finish until <see cref="Release"/>, the ones in <see cref="FailOn"/> fail.</summary>
    private sealed class SlowService : INewBooksPushService
    {
        public string? StallOn { get; init; }

        public HashSet<string> FailOn { get; } = [];

        public List<string> Calls { get; } = [];

        public TaskCompletionSource Stalled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task EnableAsync() => RunAsync("enable", "enable");

        public void Disable() => Calls.Add("disable");

        /// <summary>The topics the push service holds for this phone: only a call that worked changes it.</summary>
        public HashSet<string> Held { get; } = [];

        public Task SubscribeAsync(string topic) => RunAsync("subscribe", $"subscribe {topic}", () => Held.Add(topic));

        public Task UnsubscribeAsync(string topic) => RunAsync("unsubscribe", $"unsubscribe {topic}", () => Held.Remove(topic));

        public Task DeleteTokenAsync() => RunAsync("delete-token", "delete-token", Held.Clear); // the subscriptions go with the token

        public Task DeleteLeftoverInstallationAsync() => RunAsync("delete-leftover", "delete-leftover");

        private async Task RunAsync(string name, string call, Action? worked = null)
        {
            Calls.Add(call);
            if (name == StallOn)
            {
                Stalled.TrySetResult();
                await Release.Task;
            }

            if (FailOn.Contains(name))
            {
                throw new InvalidOperationException("offline");
            }

            worked?.Invoke();
        }
    }

    [Theory]
    [InlineData("enable")]
    [InlineData("subscribe")]
    public void A_yes_is_saved_when_the_call_returns_though_the_push_service_never_answers(string stallOn)
    {
        // This guards only that the yes is stored before the service answers (it would fail if the save waited for the call). It cannot tell a save before the first await from one after the gate was taken
        // (the gate is free here): A_yes_behind_a_stalled_start_up_call_is_saved_at_once guards that, with the gate held.
        var prefs = new InMemoryNewBooksPushPrefs();

        Task join = new NewBooksPushSync(prefs, new SlowService { StallOn = stallOn }).TurnOnAsync(Wanted); // Slice 709: not awaited, as in the app

        Assert.Equal(PushChoice.Yes, prefs.Choice);
        Assert.False(join.IsCompleted);
        Assert.Null(prefs.Topic); // joined only when the service says so
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_yes_behind_a_stalled_start_up_call_is_saved_at_once(bool phoneAllows)
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.No, CleanupPending = true };
        var service = new SlowService { StallOn = "delete-token" };
        var sync = new NewBooksPushSync(prefs, service);
        _ = sync.StartAsync(Wanted, phoneAllows: true);
        await service.Stalled.Task;

        if (phoneAllows)
        {
            _ = sync.TurnOnAsync(Wanted);
        }
        else
        {
            sync.SaveBlockedYes();
        }

        Assert.Equal(PushChoice.Yes, prefs.Choice); // before: only once the start-up call let go of the lock
    }

    [Fact]
    public async Task A_no_behind_a_stalled_join_is_saved_at_once_with_its_clean_up_pending()
    {
        var prefs = new InMemoryNewBooksPushPrefs();
        var service = new SlowService { StallOn = "subscribe" };
        var sync = new NewBooksPushSync(prefs, service);
        _ = sync.TurnOnAsync(Wanted);
        await service.Stalled.Task;

        _ = sync.TurnOffAsync();

        Assert.Equal(PushChoice.No, prefs.Choice);
        Assert.True(prefs.CleanupPending); // an app closed now cleans up at its next start
    }

    [Fact]
    public async Task A_no_while_the_join_of_a_yes_stalls_ends_with_no_topic()
    {
        var prefs = new InMemoryNewBooksPushPrefs();
        var service = new SlowService { StallOn = "subscribe" };
        var sync = new NewBooksPushSync(prefs, service);

        Task on = sync.TurnOnAsync(Wanted);
        await service.Stalled.Task;
        Task off = sync.TurnOffAsync();
        service.Release.SetResult();
        await Task.WhenAll(on, off);

        Assert.Equal(PushChoice.No, prefs.Choice);
        Assert.Null(prefs.Topic);
        Assert.False(prefs.CleanupPending);
        Assert.Equal(["enable", $"subscribe {Wanted}", $"unsubscribe {Wanted}", "disable", "delete-token"], service.Calls);
    }

    [Theory]
    [InlineData("unsubscribe")]
    [InlineData("delete-token")]
    public async Task A_yes_while_a_clean_up_stalls_ends_joined(string stallOn)
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.Yes, Topic = Wanted };
        var service = new SlowService { StallOn = stallOn };
        var sync = new NewBooksPushSync(prefs, service);

        Task off = sync.TurnOffAsync();
        await service.Stalled.Task;
        Task on = sync.TurnOnAsync(Wanted);
        service.Release.SetResult();
        await Task.WhenAll(off, on);

        Assert.Equal(PushChoice.Yes, prefs.Choice);
        Assert.Equal(Wanted, prefs.Topic);
        Assert.False(prefs.CleanupPending);
        Assert.Equal($"subscribe {Wanted}", service.Calls[^1]);
    }

    [Fact]
    public async Task A_clean_up_that_waited_behind_a_stalled_call_does_nothing_when_a_yes_came_after_it()
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.Yes };
        var service = new SlowService { StallOn = "subscribe" };
        var sync = new NewBooksPushSync(prefs, service);

        Task start = sync.StartAsync(Wanted, phoneAllows: true);
        await service.Stalled.Task;
        Task off = sync.TurnOffAsync();
        Task on = sync.TurnOnAsync(Wanted); // the last request is a yes
        service.Release.SetResult();
        await Task.WhenAll(start, off, on);

        Assert.Equal(PushChoice.Yes, prefs.Choice);
        Assert.Equal(Wanted, prefs.Topic);
        Assert.False(prefs.CleanupPending);
        Assert.DoesNotContain("delete-token", service.Calls);
    }

    [Fact]
    public async Task A_yes_whose_join_never_finished_is_joined_by_the_next_app_start()
    {
        var prefs = new InMemoryNewBooksPushPrefs();
        var stalled = new SlowService { StallOn = "subscribe" };
        _ = new NewBooksPushSync(prefs, stalled).TurnOnAsync(Wanted);
        await stalled.Stalled.Task;

        await new NewBooksPushSync(prefs, new FakeService()).StartAsync(Wanted, phoneAllows: true); // a new process: only the saved values are left

        Assert.Equal(Wanted, prefs.Topic);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_yes_after_a_clean_up_that_deleted_the_token_but_kept_the_topic_really_joins_again(bool onlyAtTheNextStart)
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.Yes, Topic = Wanted };
        var service = new SlowService();
        service.FailOn.Add("unsubscribe");
        var sync = new NewBooksPushSync(prefs, service);
        await sync.TurnOffAsync();
        Assert.Null(prefs.Topic); // the leave failed, but the token and its subscriptions are gone, so the topic is dropped with them
        service.Calls.Clear();

        if (onlyAtTheNextStart)
        {
            sync.SaveBlockedYes();
            await new NewBooksPushSync(prefs, service).StartAsync(Wanted, phoneAllows: true);
        }
        else
        {
            await sync.TurnOnAsync(Wanted);
        }

        Assert.Equal(["enable", $"subscribe {Wanted}"], service.Calls); // before: "topic unchanged", a yes that gets no notification
        Assert.Equal(Wanted, prefs.Topic);
        Assert.False(prefs.CleanupPending);
    }

    private const string Other = "dino-new-books-fa-p0100";

    [Fact]
    public async Task A_failed_join_after_a_failed_clean_up_still_leaves_the_old_topic_when_the_wanted_one_changes()
    {
        var prefs = new InMemoryNewBooksPushPrefs();
        var service = new SlowService();
        var sync = new NewBooksPushSync(prefs, service);
        await sync.TurnOnAsync(Wanted);
        service.FailOn.UnionWith(["unsubscribe", "delete-token"]); // offline
        await sync.TurnOffAsync();
        service.FailOn.Add("subscribe");
        await sync.TurnOnAsync(Wanted);
        string? keptAfterTheFailedJoin = prefs.Topic;

        service.FailOn.Clear(); // online, with another language or clock offset
        await new NewBooksPushSync(prefs, service).StartAsync(Other, phoneAllows: true);

        Assert.Equal([Other], service.Held); // before: the old topic too, so every new book was announced twice
        Assert.Equal(Wanted, keptAfterTheFailedJoin); // the phone may still hold it
        Assert.Equal(Other, prefs.Topic);
        Assert.False(prefs.CleanupPending);
    }

    private sealed record FailureMix(bool OffLeave, bool OffDelete, bool OnLeave, bool OnJoin, string OnTopic, string LaterTopic, bool OnAtNextStart);

    private static IEnumerable<FailureMix> FailureMixes()
    {
        bool[] either = [false, true];
        string[] topics = [Wanted, Other];
        return from offLeave in either
               from offDelete in either
               from onLeave in either
               from onJoin in either
               from onTopic in topics
               from laterTopic in topics
               from onAtNextStart in either
               select new FailureMix(offLeave, offDelete, onLeave, onJoin, onTopic, laterTopic, onAtNextStart);
    }

    private static void Fail(SlowService service, params (bool Fails, string Call)[] calls)
    {
        service.FailOn.Clear();
        service.FailOn.UnionWith(calls.Where(call => call.Fails).Select(call => call.Call));
    }

    /// <summary>Joined, then a no and a yes with the mix's calls failing, then a start online: true when the phone holds the wanted topic and no other.</summary>
    private static async Task<bool> EndsOnTheWantedTopicOnlyAsync(FailureMix mix)
    {
        var prefs = new InMemoryNewBooksPushPrefs();
        var service = new SlowService();
        var sync = new NewBooksPushSync(prefs, service);
        await sync.TurnOnAsync(Wanted);
        Fail(service, (mix.OffLeave, "unsubscribe"), (mix.OffDelete, "delete-token"));
        await sync.TurnOffAsync();

        Fail(service, (mix.OnLeave, "unsubscribe"), (mix.OnJoin, "subscribe"));
        if (mix.OnAtNextStart)
        {
            sync.SaveBlockedYes();
            await new NewBooksPushSync(prefs, service).StartAsync(mix.OnTopic, phoneAllows: true);
        }
        else
        {
            await sync.TurnOnAsync(mix.OnTopic);
        }

        service.FailOn.Clear();
        await new NewBooksPushSync(prefs, service).StartAsync(mix.LaterTopic, phoneAllows: true);

        return service.Held.SetEquals([mix.LaterTopic]) && prefs.Topic == mix.LaterTopic && !prefs.CleanupPending;
    }

    [Fact]
    public async Task Every_mix_of_a_failed_leave_delete_and_join_ends_on_the_wanted_topic_only()
    {
        var wrong = new List<FailureMix>();
        foreach (FailureMix mix in FailureMixes())
        {
            if (!await EndsOnTheWantedTopicOnlyAsync(mix))
            {
                wrong.Add(mix);
            }
        }

        Assert.Empty(wrong);
    }

    [Fact]
    public void The_answers_run_the_push_service_calls_in_the_background_and_the_switch_shows_no_spinner()
    {
        string folder = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "NewBooks");
        string controller = File.ReadAllText(Path.Combine(folder, "NewBooksPushController.cs"));

        string turnOn = MethodBody(controller, "Task<PushSwitchState> TurnOnAsync()"); // MAUI code no test can load, so the sources are read
        string turnOff = MethodBody(controller, "void TurnOff()");

        Assert.Contains("InBackground(() => Sync.TurnOnAsync(topic));", turnOn);
        Assert.DoesNotContain("await Sync.TurnOnAsync", turnOn);
        Assert.Contains("InBackground(() => Sync.TurnOffAsync());", turnOff);
        Assert.DoesNotContain("await Sync.TurnOffAsync", turnOff);
        Assert.Contains("_ = BackgroundWork.Run(", MethodBody(controller, "static void InBackground(")); // every background call goes through the one place that reports a failure
        Assert.DoesNotContain("ActivityIndicator", File.ReadAllText(Path.Combine(folder, "NewBooksPushCard.cs")));
    }

    [Theory]
    [InlineData(PushSwitchState.On, null, false, true)] // a yes saved while the phone blocked it
    [InlineData(PushSwitchState.On, "t", true, true)] // a clean-up of an older no is still pending
    [InlineData(PushSwitchState.On, "t", false, false)]
    [InlineData(PushSwitchState.Off, null, true, false)]
    [InlineData(PushSwitchState.BlockedByPhone, null, false, false)]
    public void The_switch_read_joins_the_topic_only_for_an_on_switch_with_no_topic_or_a_pending_clean_up(PushSwitchState state, string? topic, bool pending, bool expected)
    {
        Assert.Equal(expected, NewBooksPushSwitch.NeedsJoin(state, topic, pending));
    }

    [Fact]
    public void The_controller_asks_the_core_rule_when_the_switch_is_read()
    {
        string controller = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "NewBooks", "NewBooksPushController.cs"));

        Assert.Contains("NewBooksPushSwitch.NeedsJoin(state, Prefs.Topic, Prefs.CleanupPending)", MethodBody(controller, "Task<PushSwitchState> ReadSwitchAsync()"));
    }

    [Fact]
    public void A_tap_is_counted_through_the_taps_counter_and_only_then_queued()
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "NewBooks", "NewBooksPushRouter.cs"));

        AssertInOrder(MethodBody(source, "static void Receive(Func<string, string?> read)"), "Taps.TryReceive(read, out DateTimeOffset since)", "return;", "Queue(since);");
        AssertInOrder(MethodBody(source, "static void Receive(DateTimeOffset since)"), "Taps.Receive();", "Queue(since);");
    }

    [Fact]
    public void The_counter_records_the_notification_opened_event_and_the_app_attaches_it_at_start()
    {
        string folder = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string router = File.ReadAllText(Path.Combine(folder, "NewBooks", "NewBooksPushRouter.cs"));

        Assert.Contains("usage.RecordGeneral(DinoReader.Core.UsageEventName.NewBooksNotificationOpened", MethodBody(router, "static void AttachUsage(UsageCounter usage)"));
        Assert.Contains("NewBooksPushRouter.AttachUsage(services.GetRequiredService<UsageCounter>())", File.ReadAllText(Path.Combine(folder, "App.xaml.cs")));
    }

    [Theory]
    [InlineData("Platforms/Android/MainActivity.cs")]
    [InlineData("Platforms/iOS/NewBooksPushPlatform.ios.cs")]
    public void The_platform_hands_a_tapped_notification_to_the_router(string file)
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", file));

        Assert.Single(source.Split('\n'), line => line.Contains("NewBooksPushRouter.Receive(key =>"));
    }

    private sealed class WriteOrderPrefs : INewBooksPushPrefs
    {
        private readonly InMemoryNewBooksPushPrefs _inner = new();

        public List<string> Writes { get; } = [];

        public PushChoice Choice { get => _inner.Choice; set { Writes.Add("choice"); _inner.Choice = value; } }

        public string? Topic { get => _inner.Topic; set { Writes.Add("topic"); _inner.Topic = value; } }

        public bool CleanupPending { get => _inner.CleanupPending; set { Writes.Add("cleanup"); _inner.CleanupPending = value; } }

        public bool InstallationSettled { get => _inner.InstallationSettled; set { Writes.Add("settled"); _inner.InstallationSettled = value; } }

        public bool OldPlayAsked { get => _inner.OldPlayAsked; set => _inner.OldPlayAsked = value; }
    }

    [Fact]
    public void A_no_writes_the_clean_up_mark_before_the_choice()
    {
        var prefs = new WriteOrderPrefs();
        prefs.Choice = PushChoice.Yes;
        prefs.Writes.Clear();

        _ = new NewBooksPushSync(prefs, new SlowService { StallOn = "unsubscribe" }).TurnOffAsync();

        Assert.Equal(["cleanup", "choice"], prefs.Writes.Take(2)); // killed between the two writes, the clean-up is still owed
    }

    [Fact]
    public async Task A_delete_that_worked_drops_the_topic_even_when_leaving_it_failed()
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.Yes, Topic = Wanted };
        var service = new SlowService();
        service.FailOn.Add("unsubscribe");

        await new NewBooksPushSync(prefs, service).TurnOffAsync();

        Assert.Null(prefs.Topic);
        Assert.False(prefs.CleanupPending);
        await new NewBooksPushSync(prefs, service).StartAsync(Wanted, phoneAllows: true);
        Assert.Single(service.Calls, call => call == $"unsubscribe {Wanted}"); // the start did not try to leave it again
    }

    [Fact]
    public async Task A_delete_that_failed_keeps_the_topic_and_the_mark_for_the_next_start()
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.Yes, Topic = Wanted };
        var service = new SlowService();
        service.FailOn.Add("unsubscribe");
        service.FailOn.Add("delete-token");

        await new NewBooksPushSync(prefs, service).TurnOffAsync();

        Assert.Equal(Wanted, prefs.Topic);
        Assert.True(prefs.CleanupPending);
    }

    [Fact]
    public async Task A_yes_that_came_during_a_clean_up_whose_leave_failed_still_ends_joined()
    {
        var prefs = new InMemoryNewBooksPushPrefs { Choice = PushChoice.Yes, Topic = Wanted };
        var service = new SlowService { StallOn = "delete-token" };
        service.FailOn.Add("unsubscribe");
        var sync = new NewBooksPushSync(prefs, service);
        Task off = sync.TurnOffAsync();
        await service.Stalled.Task;

        Task on = sync.TurnOnAsync(Wanted);
        service.Release.SetResult();
        await Task.WhenAll(off, on);

        Assert.Equal(PushChoice.Yes, prefs.Choice);
        Assert.Equal(Wanted, prefs.Topic);
        Assert.False(prefs.CleanupPending);
        Assert.Contains(Wanted, service.Held);
    }

    [Theory]
    [InlineData("FirstRunPage.xaml.cs")]
    [InlineData("OnboardingSteps.Languages.cs")]
    [InlineData("OnboardingListenPage.cs")]
    [InlineData("OnboardingNotifyPage.cs")]
    public void Slice_750_P2_a_page_on_the_shell_is_placed_before_its_first_draw_and_marks_its_first_size(string file)
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", file));
        Assert.Contains("OnHandlerChanged", source);
        Assert.Contains("FirstFrameWatch.PlaceFirst(this, _shape is not null, LayOut)", source);
        Assert.Contains("_firstFrame.Seen(width, height, _shape is not null)", source);
    }

    [Fact]
    public void Slice_750_P2_the_windows_keyboard_swallows_a_held_one_shot_key_through_the_rule()
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Platforms", "Windows", "DinoKeyboard.cs"));
        Assert.Contains("HeldKeyRule.SwallowRepeat(e.KeyStatus.WasKeyDown, IsOneShotKey(key), _used.Contains(e.Key), TextFieldHasFocus(sender))", source);
    }
}
