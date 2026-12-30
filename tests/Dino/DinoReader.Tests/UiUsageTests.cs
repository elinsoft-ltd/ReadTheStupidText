using System.Text.Json;
using System.Text.RegularExpressions;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 352: the closed lists of the screen, tap, setting and read-origin counts, and that the app and the Worker keep them equal.
public sealed class UiUsageTests
{
    [Fact]
    public void The_Worker_lists_equal_the_apps_lists()
    {
        string source = WorkerEventsSource.Read(StarterBuilder.RepoRoot());

        Assert.Equal(UiScreens.All.Append("first_books").Order(), ListIn(source, "SCREENS").Order()); // the book picker went with Slice 701; apps released before it still send its name
        Assert.Equal(UiScreenActions.All.Order(), ListIn(source, "SCREEN_ACTIONS").Order());
        Assert.Equal(UiControls.All.Order(), ListIn(source, "CONTROLS").Order());
        Assert.Equal(UiSettings.Values.Keys.Order(), ListIn(source, "SETTINGS").Order());
        Assert.Equal(UiSettings.SpeedBuckets.Order(), ListIn(source, "SPEED_BUCKETS").Order());
        Assert.Equal(UiSettings.Modes.Order(), ListIn(source, "READING_MODES").Order());
        Assert.Equal(new[] { UiSettings.On, UiSettings.Off }.Order(), ListIn(source, "SETTING_SWITCH").Order());
        Assert.Equal(ReadOrigins.All.Order(), ListIn(source, "READ_ORIGINS").Order());
        Assert.Contains($"NO_SCREEN = \"{UiScreens.None}\"", source);
    }

    [Fact]
    public void The_Worker_accepts_every_new_event_name()
    {
        string source = WorkerEventsSource.Read(StarterBuilder.RepoRoot());

        foreach (string name in new[] { UsageEventName.Screen, UsageEventName.Tap, UsageEventName.SettingChanged, UsageEventName.AppBackgrounded, UsageEventName.AppResumed })
        {
            Assert.Matches($@"\n  {name}: \{{ sources: \[NO_BOOK\]", source);
        }
    }

    [Fact]
    public void Every_list_is_lower_case_snake_case_with_no_duplicates_and_no_free_text()
    {
        foreach (IReadOnlyList<string> list in new[] { UiScreens.All, UiScreenActions.All, UiControls.All, UiSettings.SpeedBuckets, UiSettings.Modes, ReadOrigins.All, [.. UiSettings.Values.Keys] })
        {
            Assert.Equal(list.Count, list.Distinct().Count());
            Assert.All(list, value => Assert.Matches("^[a-z][a-z0-9_]*$", value));
        }
    }

    [Fact]
    public void The_wizard_has_one_screen_per_step_and_none_outside_them()
    {
        Assert.Equal(IntroSteps.Count, Enumerable.Range(0, 10).Count(step => UiScreens.IntroOf(step) is not null));
        Assert.Equal(["intro_1", "intro_2", "intro_3", "intro_4"], Enumerable.Range(0, IntroSteps.Count).Select(step => UiScreens.IntroOf(step)!));
        Assert.Null(UiScreens.IntroOf(-1));
        Assert.All(Enumerable.Range(0, IntroSteps.Count), step => Assert.Contains(UiScreens.IntroOf(step)!, UiScreens.All));
    }

    [Fact]
    public void Details_join_two_closed_halves_with_a_colon()
    {
        Assert.Equal("intro_2:next", UiUsageDetail.Screen(UiScreens.Intro2, UiScreenActions.Next));
        Assert.Equal("shelf:book", UiUsageDetail.Tap(UiScreens.Shelf, UiControls.Book));
        Assert.Equal("reading_speed:fast", UiUsageDetail.Setting(UiSettings.ReadingSpeed, "fast"));
    }

    [Theory]
    [InlineData(0.8, "slow")]
    [InlineData(0.9, "slow")]
    [InlineData(1.0, "normal")]
    [InlineData(1.05, "normal")]
    [InlineData(1.1, "fast")]
    [InlineData(1.2, "fast")]
    public void A_speed_is_counted_as_a_bucket_never_a_number(double rate, string expected)
    {
        string bucket = UiSettings.SpeedBucketOf(rate);

        Assert.Equal(expected, bucket);
        Assert.Contains(bucket, UiSettings.Values[UiSettings.ReadingSpeed]);
    }

    [Fact]
    public void Every_reading_mode_has_a_counted_name_on_the_list()
    {
        foreach (ReadingMode mode in Enum.GetValues<ReadingMode>())
        {
            Assert.Contains(UiSettings.ModeOf(mode), UiSettings.Values[UiSettings.ModeSetting]);
        }

        Assert.Equal(3, UiSettings.Modes.Count);
        Assert.Equal(Enum.GetValues<ReadingMode>().Length, UiSettings.Modes.Count);
    }

    [Fact]
    public void The_app_language_setting_takes_exactly_the_twenty_two_app_languages()
    {
        Assert.Equal(UiLanguage.Supported, UiSettings.Values[UiSettings.AppLanguage]);
        Assert.Equal(22,UiSettings.Values[UiSettings.AppLanguage].Count);
    }

    [Fact]
    public void The_queue_sends_at_forty_counts_so_a_batch_never_meets_the_Workers_cap()
    {
        Assert.Equal(40, UsageBatch.FlushAt);
        Assert.True(UsageBatch.FlushAt < UsageBatch.MaxEvents);

        string json = UsageBatch.ToJson(Enumerable.Range(0, UsageBatch.FlushAt).Select(i => Count("tap", "reading:play") with { Seq = i + 1, Session = new string('a', 32), Screen = UiScreens.Reading }).ToList());

        Assert.True(json.Length < 32 * 1024, $"{UsageBatch.FlushAt} counts are {json.Length} bytes");
    }

    [Fact]
    public void The_screen_is_sent_as_a_field_and_left_out_of_an_older_counts_json()
    {
        UsageEvent with = Count("tap", "reading:play") with { Screen = UiScreens.Reading };

        using JsonDocument body = JsonDocument.Parse(UsageBatch.ToJson([with]));
        JsonElement sent = body.RootElement.GetProperty("events")[0];
        Assert.Equal("reading", sent.GetProperty("screen").GetString());
        Assert.False(JsonDocument.Parse(UsageBatch.ToJson([Count("tap", "reading:play")])).RootElement.GetProperty("events")[0].TryGetProperty("screen", out _));
        Assert.Equal("reading", UsageBatch.ParseQueue(UsageBatch.QueueToJson([with]))[0].Screen);
    }

    [Fact]
    public void A_read_says_where_it_started_from_the_shelf_or_the_corner()
    {
        string app = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        string reading = ReadingSources.Page();

        Assert.Contains("name == UsageEventName.ReadStarted ? ReadOrigin", reading);
        Assert.Contains("RecordBookCount(UsageEventName.BookOpened, story, ReadOrigin)", reading);
        Assert.Contains("string origin = ReadOrigins.Shelf", File.ReadAllText(Path.Combine(app, "StoryActions.cs")));
        Assert.Contains("ReadFromShelfAsync(story, ReadOrigins.Corner)", File.ReadAllText(Path.Combine(app, "GalleryPage.xaml.cs")));
    }

    [Fact]
    public void The_listen_step_counts_the_language_the_stop_and_continue_and_never_a_read()
    {
        string app = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        string listen = File.ReadAllText(Path.Combine(app, "OnboardingListenPage.cs"));

        Assert.Contains("UiScreen.Show(UiScreens.Reading, this)", listen);
        Assert.Contains("UiUsage.Press(hit, UiControls.Language,", listen);
        Assert.Contains("UiUsage.CountThenRun(hit, UiControls.Language,", listen);
        Assert.Contains("UiUsage.Tap(reading ? UiControls.Stop : UiControls.Play)", listen);
        Assert.Contains("UiUsage.Press(_continue, UiControls.Continue,", listen);
        Assert.DoesNotContain("UsageEventName.ReadStarted", listen); // Slice 701 part B: the bundled page is no book, so its read is never a read of one
        Assert.DoesNotContain("UsageEventName.BookOpened", listen);
        Assert.Contains("StepDone(services.GetRequiredService<UsageCounter>(), OnboardingStep.Listen)", File.ReadAllText(Path.Combine(app, "OnboardingSteps.Route.cs")));
    }

    [Fact]
    public void The_listen_step_counts_which_language_a_flag_picked_by_tap_or_key()
    {
        string app = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        string listen = File.ReadAllText(Path.Combine(app, "OnboardingListenPage.cs"));

        // ReadIn is what both the tap and the Space press run, so the one record covers both; a press on the flag already read is no switch
        Assert.Matches(@"(?s)void ReadIn\(string code\).*?string before = _language;[^}]*if \(_language != before\)\s*\{\s*_usage\.RecordGeneral\(UsageEventName\.StoryLanguageSwitched, _language\);", listen);
        Assert.Contains("services.GetRequiredService<UsageCounter>(), [.. StoryLanguages.Current().All]", File.ReadAllText(Path.Combine(app, "OnboardingSteps.Route.cs")));
    }

    [Fact]
    public void Skip_on_the_voice_step_is_a_plain_text_link_not_a_filled_pill()
    {
        string steps = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "OnboardingSteps.cs"));
        int start = steps.IndexOf("public static Button SkipStepButton", StringComparison.Ordinal);
        string skip = steps[start..steps.IndexOf("return UiUsage.Press(skip", start, StringComparison.Ordinal)];

        Assert.Contains("TextColor = DinoTokens.Get(DinoTokens.Brand)", skip);
        Assert.Contains("BackgroundColor = Colors.Transparent", skip);
    }

    [Fact]
    public void The_voice_step_counts_record_stop_skip_and_how_it_ended()
    {
        string app = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        string voice = File.ReadAllText(Path.Combine(app, "OnboardingVoicePage.cs"));

        Assert.Contains("UiScreen.Show(UiScreens.RecordIntro, this)", voice);
        Assert.Contains("_state == RecorderState.Recording ? UiControls.Stop : UiControls.Record", voice);
        Assert.Contains("UiUsage.Press(skip, UiControls.Skip, skipped)", File.ReadAllText(Path.Combine(app, "OnboardingSteps.cs")));
        Assert.Contains("LeaveAsync(tried: false)", voice); // Skip and a refused microphone: intro_step voice, skipped
        Assert.Contains("LeaveAsync(saved)", voice);
        Assert.Contains("OnboardingStep.Voice, tried)", File.ReadAllText(Path.Combine(app, "OnboardingSteps.Route.cs")));
    }

    // Device finds: Windows focused Skip first (Enter skipped the step), and MAUI multiplied the font's own line height on Android.
    [Fact]
    public void The_voice_step_gives_Enter_to_Record_and_keeps_the_fonts_line_height()
    {
        string voice = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "OnboardingVoicePage.cs"));

        Assert.Matches(@"_foot\.Children\.Add\(_recordBlock\);[^}]*_foot\.Children\.Add\(_skip\);", voice);
        Assert.Contains("if (action != DinoKeyAction.PickContinue || _skip.IsFocused)", voice);
        Assert.DoesNotContain("LineHeight", voice);
    }

    [Fact]
    public void The_launch_screen_is_claimed_once_when_no_shown_was_recorded()
    {
        var once = new ShownCountedThisLaunch();
        Assert.True(once.TryClaim());
        Assert.False(once.TryClaim());
    }

    [Fact]
    public void The_launch_screen_is_not_claimed_after_a_shown_was_recorded()
    {
        var once = new ShownCountedThisLaunch();
        once.Recorded();
        Assert.False(once.TryClaim());
    }

    [Fact]
    public void A_closed_modal_gives_the_screen_back_to_the_page_beneath()
    {
        var tracker = new UiScreenTracker();
        var gate = new object();
        tracker.Show(UiScreens.Shelf);
        tracker.Show(UiScreens.Gate, gate);
        Assert.Equal(UiScreens.Gate, tracker.Current);

        Assert.Equal(UiScreens.Shelf, tracker.Restore(gate));
        Assert.Equal(UiScreens.Shelf, tracker.Current);
    }

    [Fact]
    public void A_modal_that_did_not_show_the_current_screen_restores_nothing()
    {
        var tracker = new UiScreenTracker();
        var gate = new object();
        var other = new object();
        tracker.Show(UiScreens.Shelf);
        tracker.Show(UiScreens.Gate, gate);

        Assert.Null(tracker.Restore(other));
        Assert.Null(tracker.Restore(null));
        Assert.Equal(UiScreens.Gate, tracker.Current);
        Assert.Equal(UiScreens.Shelf, tracker.Restore(gate));
    }

    [Fact]
    public void Nothing_is_restored_when_the_page_beneath_already_showed_itself()
    {
        var tracker = new UiScreenTracker();
        var close = new object();
        tracker.Show(UiScreens.Shelf);
        tracker.Show(UiScreens.CloseQuestion, close);
        tracker.Show(UiScreens.Shelf);

        Assert.Null(tracker.Restore(close));
        Assert.Equal(UiScreens.Shelf, tracker.Current);
    }

    [Fact]
    public void Wizard_steps_share_one_place_beneath_and_a_nested_modal_returns_to_its_step()
    {
        var tracker = new UiScreenTracker();
        var wizard = new object();
        var close = new object();
        tracker.Show(UiScreens.Shelf);
        tracker.Show(UiScreens.Intro1, wizard);
        tracker.Show(UiScreens.Intro2, wizard);
        tracker.Show(UiScreens.CloseQuestion, close);

        Assert.Equal(UiScreens.Intro2, tracker.Restore(close));
        Assert.Equal(UiScreens.Shelf, tracker.Restore(wizard));
        Assert.Null(tracker.Restore(wizard));
    }

    [Fact]
    public void Showing_the_same_screen_again_is_no_change()
    {
        var tracker = new UiScreenTracker();
        Assert.True(tracker.Show(UiScreens.Shelf));
        Assert.False(tracker.Show(UiScreens.Shelf));
    }

    [Fact]
    public void A_resume_is_counted_only_after_a_counted_background()
    {
        var lifecycle = new UiLifecycle();
        Assert.False(lifecycle.Resumed()); // the cold-start resume

        lifecycle.Backgrounded();
        Assert.True(lifecycle.Resumed());
        Assert.False(lifecycle.Resumed());
    }

    [Theory]
    [InlineData(1.0, 1.05, false)]
    [InlineData(1.0, 1.1, true)]
    [InlineData(0.9, 0.5, false)]
    [InlineData(0.9, 1.0, true)]
    public void A_speed_change_inside_one_bucket_is_not_a_changed_setting(double before, double after, bool changed)
    {
        Assert.Equal(changed, UiSettings.SpeedBucketChanged(before, after));
    }

    private static UsageEvent Count(string name, string detail) =>
        new(name, "none", "und", "none", false, "1.200.0", "android", "2026-11-12", 1, detail);

    private static string[] ListIn(string source, string name)
    {
        Match list = Regex.Match(source, name + @" = \[(?<names>[^\]]*)\]");
        Assert.True(list.Success, name);
        return Regex.Matches(list.Groups["names"].Value, "\"(?<name>[a-z0-9_:]+)\"").Select(m => m.Groups["name"].Value).ToArray();
    }
}

// Slice 724 part B: the rate popup is a modal screen with three counted choices.
public sealed class RatePopupUsageTests
{
    [Fact]
    public void The_rate_popup_and_its_three_choices_are_in_the_closed_lists()
    {
        Assert.Contains(UiScreens.RatePopup, UiScreens.All);
        Assert.Equal(["rate", "not_now", "never"], [UiControls.Rate, UiControls.NotNow, UiControls.Never]);
        Assert.All(new[] { UiControls.Rate, UiControls.NotNow, UiControls.Never }, control => Assert.Contains(control, UiControls.All));
    }

    [Fact]
    public void The_popup_is_shown_once_and_the_screen_beneath_comes_back_when_it_closes()
    {
        var tracker = new UiScreenTracker();
        var popup = new object();
        tracker.Show(UiScreens.CornerStore);

        Assert.True(tracker.Show(UiScreens.RatePopup, popup));
        Assert.False(tracker.Show(UiScreens.RatePopup, popup)); // a second appearing event is no second count
        Assert.Equal(UiScreens.CornerStore, tracker.Restore(popup));
    }

    [Theory]
    [InlineData(UiScreens.CornerStore, LockArea.Store)]
    [InlineData(UiScreens.Shelf, LockArea.None)]
    [InlineData(UiScreens.CornerBooks, LockArea.GrownUp)]
    [InlineData(UiScreens.Reading, LockArea.None)]
    public void The_lock_follows_the_screen_beneath_the_popup(string beneath, LockArea expected)
    {
        var tracker = new UiScreenTracker();
        var popup = new object();
        tracker.Show(beneath);
        tracker.Show(UiScreens.RatePopup, popup);

        Assert.Equal(UiScreens.RatePopup, tracker.Current); // the counts carry the popup's name
        Assert.Equal(beneath, tracker.LockScreen);
        Assert.Equal(expected, LockTapRules.AreaOf(tracker.LockScreen, previewOnTop: false));
        Assert.Equal(LockTapRules.IsGrownUpScreen(beneath), LockTapRules.IsGrownUpKey(tracker.LockScreen, true));
        Assert.False(LockTapRules.IsGrownUpScreen(UiScreens.RatePopup));
        tracker.Restore(popup);
        Assert.Equal(beneath, tracker.LockScreen);
    }

    [Fact]
    public void Closing_a_name_only_pop_up_does_not_count_the_screen_beneath_as_shown_again()
    {
        Assert.False(UiScreens.CountsRestoreAfter(UiScreens.RatePopup));
        Assert.False(UiScreens.CountsRestoreAfter(UiScreens.NewBooks));
        Assert.True(UiScreens.CountsRestoreAfter(UiScreens.Gate)); // a gate or question leaves the page, so coming back is a showing
        Assert.True(UiScreens.CountsRestoreAfter(UiScreens.CloseQuestion));
    }

    // The page is MAUI code that DinoReader.Tests (plain net11.0, Linux) cannot build, so the page's wiring is read from the source; what a press does is tested on RateCardLifecycle.Accepts above.
    [Fact]
    public void Every_press_goes_through_the_one_counted_path_that_asks_the_card_first()
    {
        string page = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "RateReminder", "RatePopupPage.cs"));

        Assert.Contains("RateChoice.Rate => UiControls.Rate", page);
        Assert.Contains("RateChoice.NotNow => UiControls.NotNow", page);
        Assert.Contains("RateChoice.Never => UiControls.Never", page);
        Assert.Matches(@"if \(_life\.Accepts\(choice\)\)\s+\{\s+UiUsage\.Tap\(ControlOf\(choice\)\);", page);
        Assert.Equal(5, System.Text.RegularExpressions.Regex.Matches(page, "CountedPressAsync\\(").Count); // scrim, Back, Esc, the buttons and the method itself
        Assert.DoesNotContain("UiUsage.Tap(UiControls.NotNow)", page); // no count before the card has been asked
        Assert.DoesNotContain("no-tap-count: the reminder has no usage event", page);
    }

    [Fact]
    public void The_grown_up_lock_reads_the_screen_beneath_a_pop_up_never_the_current_name()
    {
        string app = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        string[] allowed = ["UsageCounter.cs", "UiUsage.cs"]; // the count's own stamp and the tracker's wrapper
        string[] readers = Directory.EnumerateFiles(app, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(f => File.ReadAllLines(f).Any(l => l.Contains("UiScreen.Current") && !l.TrimStart().StartsWith("//") && !l.TrimStart().StartsWith("///")))
            .Select(Path.GetFileName)
            .Where(n => !allowed.Contains(n))
            .ToArray()!;

        Assert.Empty(readers); // a lock rule that reads UiScreen.Current sees "rate_popup" while the pop-up is up (reviews/s724b-high.md #4)
        Assert.DoesNotContain("UiScreen.Current", File.ReadAllText(Path.Combine(app, "GrownUpMode.cs")));
        Assert.Contains("UiScreen.ForLock != UiScreens.Reading", File.ReadAllText(Path.Combine(app, "GrownUpMode.cs")));
    }

    // ---- Slice 724 part C: the store's presses ----
    [Theory]
    [InlineData("Store/StorePage.DinoPlus.cs", "OnPlusYearlyClicked", UiControls.PlusYearly)]
    [InlineData("Store/StorePage.DinoPlus.cs", "OnPlusMonthlyClicked", UiControls.PlusMonthly)]
    [InlineData("Store/StorePage.DinoPlus.cs", "OnPlusContinueClicked", UiControls.PlusContinue)]
    [InlineData("StorePage.xaml.cs", "OnSubscriptionTermsTapped", UiControls.Terms)]
    [InlineData("StorePage.xaml.cs", "OnSubscriptionPrivacyTapped", UiControls.Privacy)]
    [InlineData("StorePage.xaml.cs", "OnSubscriptionManageTapped", UiControls.ManageSubscription)]
    [InlineData("Store/StorePage.AllBooks.cs", "OnAllBooksButtonClicked", UiControls.AllBooksOpen)]
    [InlineData("Store/StorePage.AllBooks.cs", "OnAllBooksBackClicked", UiControls.AllBooksClose)]
    [InlineData("Store/StorePage.Filter.cs", "OnFilterPanelClearClicked", UiControls.FilterClear)]
    [InlineData("Store/StorePage.Filter.cs", "OnFilterClearAllTapped", UiControls.FilterClear)]
    [InlineData("Store/StorePage.BookPage.cs", "OnBookLikeSeeAll", UiControls.LikeSeeAll)]
    public void A_store_press_is_counted_in_its_handler_behind_a_guard_and_has_no_marker(string file, string handler, string control)
    {
        string[] lines = File.ReadAllLines(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", file));
        int start = Array.FindIndex(lines, line => line.Contains(" " + handler + "("));
        Assert.True(start >= 0, handler);
        string body = string.Join('\n', lines.Skip(start).Take(14));

        Assert.Contains($"UiUsage.Tap(UiControls.{ControlName(control)})", body);
        Assert.Contains("if (", body.Split("UiUsage.Tap")[0]); // counted only when the press does something
        Assert.DoesNotContain("no-tap-count", lines[start]);
    }

    [Fact]
    public void The_open_filter_sheet_press_is_counted_and_the_store_controls_are_in_the_closed_list()
    {
        string all = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Store", "StorePage.AllBooks.cs"));

        Assert.Contains("UiUsage.Tap(UiControls.FilterOpen)", all);
        Assert.DoesNotContain("opening the filter sheet is navigation", all);
        Assert.All(new[] { UiControls.PlusYearly, UiControls.PlusMonthly, UiControls.PlusContinue, UiControls.Terms, UiControls.Privacy, UiControls.ManageSubscription, UiControls.AllBooksOpen, UiControls.AllBooksClose, UiControls.FilterOpen, UiControls.FilterClear },
            control => Assert.Contains(control, UiControls.All));
    }

    private static string ControlName(string control) => control switch
    {
        UiControls.PlusYearly => nameof(UiControls.PlusYearly),
        UiControls.PlusMonthly => nameof(UiControls.PlusMonthly),
        UiControls.PlusContinue => nameof(UiControls.PlusContinue),
        UiControls.Terms => nameof(UiControls.Terms),
        UiControls.Privacy => nameof(UiControls.Privacy),
        UiControls.ManageSubscription => nameof(UiControls.ManageSubscription),
        UiControls.AllBooksOpen => nameof(UiControls.AllBooksOpen),
        UiControls.AllBooksClose => nameof(UiControls.AllBooksClose),
        UiControls.FilterClear => nameof(UiControls.FilterClear),
        UiControls.LikeSeeAll => nameof(UiControls.LikeSeeAll),
        _ => throw new ArgumentOutOfRangeException(nameof(control)),
    };
}

// Slice 724 part A: the new-books pop-up is a name-only modal screen with four counted presses, no "shown" row, and an origin on the book page that follows.
public sealed class NewBooksPopupUsageTests
{
    [Fact]
    public void The_popup_screen_its_controls_and_origin_are_in_the_closed_lists()
    {
        Assert.Contains(UiScreens.NewBooks, UiScreens.All);
        Assert.All(new[] { UiControls.Book, UiControls.More, UiControls.Main, UiControls.Back }, control => Assert.Contains(control, UiControls.All));
        Assert.Equal(["new_books", "preview_end"], StoreOrigins.All);
        Assert.False(UiScreens.CountsShown(UiScreens.NewBooks)); // Slice 712's new_books_shown is the one count of the showing
        Assert.True(UiScreens.CountsShown(UiScreens.RatePopup));
    }

    [Theory]
    [InlineData(UiScreens.Shelf, LockArea.None)]
    [InlineData(UiScreens.CornerBooks, LockArea.GrownUp)]
    public void The_lock_follows_the_screen_beneath_the_popup_and_a_gate_over_it_puts_it_back(string beneath, LockArea expected)
    {
        var tracker = new UiScreenTracker();
        var popup = new object();
        var gate = new object();
        tracker.Show(beneath);
        tracker.Show(UiScreens.NewBooks, popup);

        Assert.Equal(UiScreens.NewBooks, tracker.Current); // the presses carry the popup's name
        Assert.Equal(beneath, tracker.LockScreen);
        Assert.Equal(expected, LockTapRules.AreaOf(tracker.LockScreen, previewOnTop: false));
        Assert.False(LockTapRules.IsGrownUpScreen(UiScreens.NewBooks));

        tracker.Show(UiScreens.Gate, gate);
        Assert.Equal(UiScreens.Gate, tracker.LockScreen);
        Assert.Equal(UiScreens.NewBooks, tracker.Restore(gate)); // a failed gate puts the popup back
        Assert.Equal(beneath, tracker.LockScreen);
        Assert.Equal(beneath, tracker.Restore(popup));
    }

    [Fact]
    public void Every_press_is_counted_with_its_control_and_no_marker_is_left_but_the_shared_back()
    {
        string page = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "NewBooks", "NewBooksPage.cs"));

        Assert.Contains("UiControls.Book);", page);
        Assert.Contains("UiControls.More);", page);
        Assert.Contains("UiControls.Main);", page);
        Assert.Contains("UiUsage.Tap(UiControls.Back)", page);
        Assert.Contains("OnBackButtonPressed", page);
        Assert.DoesNotContain("the takeover is not in the usage screen list", page);
        Assert.DoesNotContain("no-tap-count: as the covers", page);
    }

    [Fact]
    public void Back_pops_the_pop_up_once_however_it_is_pressed()
    {
        string page = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "NewBooks", "NewBooksPage.cs"));

        // The page is not built here (MAUI), so this reads the source: both Backs go through the one guard, and only a pop that worked ends it.
        Assert.Contains("BackAsync() => _backing.RunAsync(PopOnceAsync);", page);
        Assert.Matches(@"await _back\(\);\s+_popped = true;", page);
        Assert.Contains("FallbackArea.Ui, BackAsync,", page);
    }

    [Fact]
    public void The_origin_goes_only_on_the_first_book_page_of_the_group_and_never_sticks()
    {
        var hold = new StoreOriginHold();
        Assert.Equal(string.Empty, hold.TakeForBookPage(inGroup: true)); // no press, no origin

        hold.Set(StoreOrigins.NewBooks);
        Assert.Equal(StoreOrigins.NewBooks, hold.TakeForBookPage(inGroup: true));
        Assert.Equal(string.Empty, hold.TakeForBookPage(inGroup: true)); // spent

        hold.Set(StoreOrigins.NewBooks);
        Assert.Equal(string.Empty, hold.TakeForBookPage(inGroup: false)); // another book first: spent, no origin
        Assert.Equal(string.Empty, hold.TakeForBookPage(inGroup: true));

        hold.Set(StoreOrigins.NewBooks);
        hold.Clear(); // the lock ended
        Assert.Equal(string.Empty, hold.TakeForBookPage(inGroup: true));
    }

    [Fact]
    public void The_store_page_takes_the_origin_for_book_page_opened()
    {
        string root = StarterBuilder.RepoRoot();
        string store = File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "Store", "StorePage.Preview.cs"));
        string flow = File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "NewBooks", "NewBooksFlow.cs"));

        Assert.Contains("BookPageOpened, item.Id, item.Language, StoreOrigin.Hold.TakeForBook(item.Id, ", store); // Slice 775: also the book "For grown-ups" named
        Assert.Contains("StoreOrigin.Hold.Set(StoreOrigins.NewBooks)", flow);
    }

    [Fact]
    public void Clearing_the_group_clears_the_held_origin_even_when_the_group_is_already_empty()
    {
        // StorePage is MAUI code (not buildable in this project): the order inside ClearJustArrived is read from the source, and the hold's own behaviour is run.
        string source = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "NewBooks", "StorePage.JustArrived.cs"));
        int clear = source.IndexOf("private void ClearJustArrived()", StringComparison.Ordinal);
        string body = source[clear..source.IndexOf("// The rows of the group", clear, StringComparison.Ordinal)];

        Assert.True(body.IndexOf("StoreOrigin.Hold.Clear()", StringComparison.Ordinal) < body.IndexOf("_justArrivedIds.Count == 0", StringComparison.Ordinal));

        var hold = new StoreOriginHold();
        hold.Set(StoreOrigins.NewBooks);
        hold.Clear();
        Assert.Equal(string.Empty, hold.TakeForBookPage(inGroup: true));
    }
}
