using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 826 part F, the shared seam (also used by part G): what Continue decides when the ways are saved at Continue (setup, the update page), pure in <see cref="LockWaysPlan"/>, and what the session file must keep (read as source,
/// since this project does not build the app). Settings' behaviour is unchanged: its tests are <see cref="LockWaysControlTests"/>.
/// </summary>
public sealed class OnboardingLockStepTests
{
    private static readonly string Session = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Lock", "LockWaysSession.cs")).Replace("\r\n", "\n");

    // ---- The start state: passcode stays on although no code exists yet ---------------------------------------------------------------

    [Fact]
    public void Saved_at_Continue_the_start_keeps_the_passcode_on_with_no_code_yet()
    {
        LockWays start = LockWaysPlan.Start(null, firstShown: true, faceSaved: true, passcodeExists: false, keepPasscodeWithoutCode: true);

        Assert.Equal([LockWay.Face, LockWay.Passcode, LockWay.Sum], start.On);
        Assert.Equal(LockWay.Face, start.Default);
    }

    [Fact]
    public void Saved_at_once_the_start_is_the_plain_one()
    {
        LockWays start = LockWaysPlan.Start(null, firstShown: true, faceSaved: true, passcodeExists: false, keepPasscodeWithoutCode: false);

        Assert.Equal([LockWay.Face, LockWay.Sum], start.On);
        Assert.Equal(start, LockWaysPlan.Start(null, true, true, false));
    }

    [Fact]
    public void With_no_face_saved_the_card_is_out_and_passcode_is_the_default_even_with_no_code_yet()
    {
        LockWays start = LockWaysPlan.Start(null, firstShown: true, faceSaved: false, passcodeExists: false, keepPasscodeWithoutCode: true);

        Assert.Equal([LockWay.Passcode, LockWay.Sum], start.On);
        Assert.Equal(LockWay.Passcode, start.Default);
    }

    // ---- The phone's box at Continue ----------------------------------------------------------------------------------------------------

    [Fact]
    public void A_matched_box_goes_on_with_face_on_and_trusts_the_faces()
    {
        LockContinueChange change = LockWaysPlan.AtFace(LockWays.AllOn, DeviceUnlockResult.Matched);

        Assert.True(change.Proceed);
        Assert.True(change.TrustFaces);
        Assert.Equal(LockWays.AllOn, change.Ways);
    }

    [Theory]
    [InlineData(DeviceUnlockResult.Cancelled)]
    [InlineData(DeviceUnlockResult.NotMatched)]
    [InlineData(DeviceUnlockResult.Error)]
    public void Any_other_box_answer_switches_face_off_and_stays(DeviceUnlockResult result)
    {
        LockContinueChange change = LockWaysPlan.AtFace(LockWays.AllOn, result);

        Assert.False(change.Proceed);
        Assert.False(change.TrustFaces);
        Assert.False(change.Ways.IsOn(LockWay.Face));
        Assert.Equal(LockWay.Passcode, change.Ways.Default);
        Assert.True(change.Ways.IsOn(LockWay.Passcode));
    }

    [Fact]
    public void A_face_that_is_the_only_way_on_and_fails_leaves_the_hold_and_the_sum_on()
    {
        LockContinueChange change = LockWaysPlan.AtFace(LockWays.Of(true, false, false, LockWay.Face), DeviceUnlockResult.Cancelled);

        Assert.Equal([LockWay.Sum], change.Ways.On);
    }

    // ---- Make a passcode at Continue ------------------------------------------------------------------------------------------------------

    [Fact]
    public void A_made_passcode_goes_on_with_the_way_on()
    {
        LockContinueChange change = LockWaysPlan.AtPasscode(LockWays.AllOn, LockMakeEnd.Made);

        Assert.True(change.Proceed);
        Assert.Equal(LockWays.AllOn, change.Ways);
    }

    [Fact]
    public void Skipping_the_passcode_switches_it_off_and_goes_on()
    {
        LockContinueChange change = LockWaysPlan.AtPasscode(LockWays.AllOn, LockMakeEnd.Skipped);

        Assert.True(change.Proceed);
        Assert.Equal([LockWay.Face, LockWay.Sum], change.Ways.On);
        Assert.Equal(LockWay.Face, change.Ways.Default);
    }

    [Fact]
    public void Skipping_the_passcode_as_the_default_moves_the_default_on()
    {
        LockContinueChange change = LockWaysPlan.AtPasscode(LockWays.Of(false, true, true, LockWay.Passcode), LockMakeEnd.Skipped);

        Assert.Equal([LockWay.Sum], change.Ways.On);
        Assert.Equal(LockWay.Sum, change.Ways.Default);
    }

    [Fact]
    public void Skipping_the_passcode_when_it_is_the_only_way_leaves_the_hold_and_the_sum_on()
    {
        LockContinueChange change = LockWaysPlan.AtPasscode(LockWays.Of(false, true, false, LockWay.Passcode), LockMakeEnd.Skipped);

        Assert.True(change.Proceed);
        Assert.Equal([LockWay.Sum], change.Ways.On);
    }

    [Fact]
    public void Leaving_Make_a_passcode_stays_on_the_page_with_the_way_still_on()
    {
        LockContinueChange change = LockWaysPlan.AtPasscode(LockWays.AllOn, LockMakeEnd.Left);

        Assert.False(change.Proceed);
        Assert.Equal(LockWays.AllOn, change.Ways);
    }

    // ---- The session file --------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void The_session_has_one_Continue_that_returns_whether_the_page_may_go_on()
    {
        Assert.Contains("public async Task<bool> ContinueAsync(Func<Task<bool>>? beforeFaceBox = null)", Session);
        Assert.Contains("Func<Task<bool>>? beforeFaceBox", Session);
    }

    [Fact]
    public void Saved_at_Continue_a_switch_only_flips_and_nothing_is_saved_before_Continue_ends()
    {
        int flip = Session.IndexOf("if (!_saveAtOnce)\n\t\t{\n\t\t\tWays = Ways.Turn(way, on);", StringComparison.Ordinal);
        int firstBox = Session.IndexOf("case LockWay.Face when on:", StringComparison.Ordinal);

        Assert.True(flip > 0 && flip < firstBox, "the flip-only branch comes before any box is asked");
        string steps = Session[Session.IndexOf("private async Task<bool> ContinueStepsAsync", StringComparison.Ordinal)..];
        int save = steps.IndexOf("Save();", StringComparison.Ordinal);
        Assert.True(steps.IndexOf("FaceStepAsync", StringComparison.Ordinal) < save && steps.IndexOf("PasscodeStepAsync", StringComparison.Ordinal) < save, "the ways are saved after the box and Make a passcode");
    }

    [Fact]
    public void Make_a_passcode_takes_the_step_bar_as_parameters_and_passes_them_to_the_page()
    {
        Assert.Contains("PasscodeWhere where, int step = 0, int steps = 0)", Session);
        Assert.Contains("new PasscodeMakePage(how, where, step, steps)", Session);
    }

    [Fact]
    public void The_control_takes_an_extra_warning_sentence_and_shows_it_only_with_the_warning()
    {
        string control = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Lock", "LockWaysControl.cs"));

        Assert.Contains("View? belowCards = null, string? extraWarning = null)", control);
        Assert.Contains("LockWaysPlan.JoinSentences(warning, _extraWarning)", control);
        Assert.Contains("_warning.IsVisible = _session.FaceOffered;", control); // the sentence rides on the warning, so it shows where the warning shows
        Assert.Contains("LockWays_ChangeAnyTime", File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings", "AppResources.LockWays.cs")));
    }

    [Fact]
    public void A_double_press_goes_through_the_busy_guard()
    {
        string continueAsync = Session[Session.IndexOf("public async Task<bool> ContinueAsync", StringComparison.Ordinal)..];
        Assert.Contains("await RunAsync(async () => mayGoOn = await ContinueStepsAsync(beforeFaceBox));", continueAsync);
    }

    // ---- A load that never ends, and the joined warning ----------------------------------------------------------------------------------

    [Fact]
    public async Task A_load_that_never_returns_is_given_up_on_after_the_limit()
    {
        Assert.False(await LockWaysPlan.EndsWithinAsync(new TaskCompletionSource().Task, TimeSpan.FromMilliseconds(10)));
        Assert.True(await LockWaysPlan.EndsWithinAsync(Task.CompletedTask, TimeSpan.FromMinutes(1)));
        Assert.True(await LockWaysPlan.EndsWithinAsync(Task.FromException(new IOException()), TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public void After_the_limit_Continue_goes_on_without_the_session_so_the_lock_stays_the_hold_and_the_sum()
    {
        string page = App("OnboardingLockPage.cs");

        Assert.Contains("await LockWaysPlan.EndsWithinAsync(load, LoadLimit)", page);
        Assert.Contains("bool mayGoOn = !_loaded || await _session.ContinueAsync(", page);
    }

    [Fact]
    public void The_two_warning_sentences_join_with_a_space_except_after_a_Japanese_or_Chinese_full_stop()
    {
        Assert.Equal("One. Two.", LockWaysPlan.JoinSentences("One.", "Two."));
        Assert.Equal("一。二。", LockWaysPlan.JoinSentences("一。", "二。"));
    }

    // ---- F1: the step on the path -------------------------------------------------------------------------------------------------------

    private static string App(params string[] parts) => File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. parts]));

    [Fact]
    public void The_lock_step_sits_between_voice_and_notifications_and_is_saved_as_7()
    {
        Assert.Equal(7, (int)OnboardingStep.Lock);
        Assert.Equal([OnboardingStep.Language, OnboardingStep.StoryLanguages, OnboardingStep.Listen, OnboardingStep.Voice, OnboardingStep.Lock, OnboardingStep.Notifications], OnboardingFlow.InOrder);
        Assert.Equal(OnboardingStep.Lock, OnboardingFlow.After(OnboardingStep.Voice, withNotifications: true));
        Assert.Equal(OnboardingStep.Notifications, OnboardingFlow.After(OnboardingStep.Lock, withNotifications: true));
    }

    [Fact]
    public void Phones_count_six_of_six_and_Windows_five_of_five_with_the_lock_step_fifth()
    {
        Assert.Equal(6, OnboardingFlow.Count(withNotifications: true));
        Assert.Equal(5, OnboardingFlow.Count(withNotifications: false));
        Assert.Equal(5, OnboardingFlow.NumberOf(OnboardingStep.Lock));
        Assert.Equal(5, OnboardingFlow.FilledAt(OnboardingStep.Lock));
        Assert.Equal(6, OnboardingFlow.NumberOf(OnboardingStep.Notifications));
        Assert.Null(OnboardingFlow.After(OnboardingStep.Lock, withNotifications: false)); // Windows: the lock step is the last one
        Assert.Null(OnboardingFlow.After(OnboardingStep.Notifications, withNotifications: true));
    }

    [Fact]
    public void The_optional_notifications_step_is_still_the_last_one_so_the_count_holds()
    {
        Assert.Equal(OnboardingStep.Notifications, OnboardingFlow.InOrder[^1]);
    }

    [Fact]
    public void The_lock_step_counts_under_its_own_closed_name_and_only_when_tried()
    {
        Assert.Equal("lock", IntroSteps.Lock);
        Assert.Equal(IntroSteps.Lock, OnboardingFlow.NameOf(OnboardingStep.Lock));
        Assert.Equal(["language", "story_languages", "listen", "voice", "lock", "notifications"], OnboardingFlow.InOrder.Select(OnboardingFlow.NameOf));
        Assert.True(OnboardingFlow.CountedAsTried(OnboardingStep.Lock, tried: true));
        Assert.False(OnboardingFlow.CountedAsTried(OnboardingStep.Lock, tried: false));
        Assert.Equal("lock:tried", UsageDetail.IntroStepAction(OnboardingFlow.NameOf(OnboardingStep.Lock), OnboardingFlow.CountedAsTried(OnboardingStep.Lock, true)));
    }

    // Setup interrupted by an update at each saved step: the number saved is resumed at the right step, and the steps still to come say whether the lock step is among them.
    private static IEnumerable<OnboardingStep> StepsFrom(int stored, bool push)
    {
        for (OnboardingStep? step = OnboardingFlow.Saved(stored); step is { } now; step = OnboardingFlow.After(now, push))
        {
            yield return now;
        }
    }

    [Theory]
    [InlineData(2, true)] // the removed books step: resumes at listen, the lock step still comes
    [InlineData(3, true)] // listen
    [InlineData(4, true)] // voice
    [InlineData(7, true)] // the lock step itself
    public void Setup_saved_at_or_before_the_lock_step_still_meets_it(int stored, bool push)
    {
        Assert.Contains(OnboardingStep.Lock, StepsFrom(stored, push));
        Assert.Contains(OnboardingStep.Lock, StepsFrom(stored, !push));
    }

    [Fact]
    public void Setup_saved_at_notifications_has_no_lock_step_left_and_finishes_without_it()
    {
        Assert.Equal(OnboardingStep.Notifications, OnboardingFlow.Saved(6));
        Assert.Equal([OnboardingStep.Notifications], StepsFrom(6, push: true));
        Assert.DoesNotContain(OnboardingStep.Lock, StepsFrom(6, push: true)); // the after-update page (part G) comes at its first unlock
    }

    [Fact]
    public void The_story_languages_step_is_held_by_its_own_gate_and_the_old_corner_step_is_finished()
    {
        Assert.Null(OnboardingFlow.Saved(1));
        Assert.Null(OnboardingFlow.Saved(OnboardingFlow.OldCornerStep));
        Assert.Null(OnboardingFlow.Saved(8));
    }

    [Fact]
    public void A_kill_after_the_voice_step_resumes_at_the_lock_step_and_not_on_the_shelf()
    {
        string route = App("OnboardingSteps.Route.cs");
        string voiceDone = route[route.IndexOf("public static async Task VoiceDoneAsync", StringComparison.Ordinal)..];
        voiceDone = voiceDone[..voiceDone.IndexOf("OnboardingLog($\"voice done", StringComparison.Ordinal)];

        Assert.Contains("OnboardingState.Begin(OnboardingStep.Lock);", voiceDone);
        Assert.DoesNotContain("OnboardingState.Clear()", voiceDone);
        Assert.True(voiceDone.IndexOf("OnboardingState.Begin(OnboardingStep.Lock);", StringComparison.Ordinal) < voiceDone.IndexOf("DeleteTry()", StringComparison.Ordinal), "saved as the lock step before the try is deleted");
    }

    // ---- F2: the route and the page -------------------------------------------------------------------------------------------------------

    [Fact]
    public void The_route_shows_the_lock_step_after_voice_then_notifications_and_passes_a_failing_lock_step_over()
    {
        string route = App("OnboardingSteps.Route.cs");

        Assert.Contains("case OnboardingStep.Lock:\n\t\t\t\tShowLock(services);", route.Replace("\r\n", "\n"));
        Assert.Contains("await ShowStepAsync(services, OnboardingStep.Lock);", route);
        Assert.Contains("OnboardingStep.Lock => NotificationsOrShelfAsync(services),", route);
        Assert.Contains("_ => ShowStepAsync(services, OnboardingStep.Lock),", route); // a passed-over listen or voice step still reaches the lock step
        Assert.Contains("OnboardingUsage.StepDone(services.GetRequiredService<UsageCounter>(), OnboardingStep.Lock);", route);
    }

    [Fact]
    public void The_page_is_the_shared_control_over_a_session_that_saves_at_Continue_with_the_setup_step_bar()
    {
        string page = App("OnboardingLockPage.cs");

        Assert.Contains("new LockWaysSession(services.GetRequiredService<IDeviceUnlock>(), LockWaysWhere.Setup, saveAtOnce: false, firstShown: true,", page);
        Assert.Contains("PasscodeMaker.MakeAsync(Navigation, mode, how, PasscodeWhere.Setup, step, steps)", page);
        Assert.Contains("new LockWaysControl(_session, belowCards: null, extraWarning: AppResources.LockWays_ChangeAnyTime)", page);
        Assert.Contains("new OnboardingStepBar(OnboardingStep.Lock)", page);
        Assert.Contains("protected override bool OnBackButtonPressed() => true;", page);
        Assert.DoesNotContain("Skip", page.Replace("no skip", string.Empty).Replace("Skip the passcode", string.Empty).Replace("skipped", string.Empty)); // no skip on this step
    }

    [Fact]
    public void Continue_waits_for_the_session_to_load_and_a_double_press_does_nothing()
    {
        string page = App("OnboardingLockPage.cs");

        Assert.Contains("IsEnabled = false };", page.Replace("\r\n", "\n").Replace("\n", " ")); // disabled until loaded
        Assert.Contains("_continue.IsEnabled = true;", page);
        Assert.Contains("if (_left || !_continue.IsEnabled)", page);
        Assert.Contains("_left = true;", page);
    }

    [Fact]
    public void The_page_lays_out_like_the_other_setup_pages_and_adds_no_child_while_laying_out()
    {
        string page = App("OnboardingLockPage.cs");
        string layOut = page[page.IndexOf("private void LayOut", StringComparison.Ordinal)..page.IndexOf("// Continue: the session asks", StringComparison.Ordinal)];

        Assert.Contains("_shell.PlaceLanguages(shape, fits: false);", layOut);
        Assert.Contains("FirstFrameWatch.PlaceFirst(this, _shape is not null, LayOut);", page);
        Assert.DoesNotContain(".Children.Add", layOut);
        Assert.DoesNotContain(".Children.Remove", layOut);
        Assert.DoesNotContain("Children.Clear", layOut);
    }

    [Fact]
    public void The_wrapped_title_and_line_get_their_line_height_again_after_the_font_size()
    {
        string page = App("OnboardingLockPage.cs");
        string place = page[page.IndexOf("private void Place", StringComparison.Ordinal)..page.IndexOf("// Continue: the session asks", StringComparison.Ordinal)];

        Assert.Contains("_heading.FlowDirection = UiFlow.ForText(_heading.Text);", page);

        foreach (string label in new[] { "_heading", "_body" })
        {
            Assert.Contains($"{label}.LineHeight = DesktopTips.LineHeight({label}.LineHeight);", page);
            int size = place.IndexOf($"{label}.FontSize =", StringComparison.Ordinal);
            Assert.True(size >= 0 && place.IndexOf($"{label}.Handler?.UpdateValue(nameof(Label.LineHeight));", StringComparison.Ordinal) > size);
        }
    }

    [Fact]
    public void Nothing_outside_a_debug_build_names_a_debug_only_type_in_the_lock_step()
    {
        foreach (string text in new[] { App("OnboardingLockPage.cs"), Session, App("GrownUpGate.cs") })
        {
            Assert.DoesNotContain("TestHookLog", text);
            Assert.DoesNotContain("DinoTestCommands", text);
        }
    }

    // ---- F3: iPhone only, the hold and the sum before Apple's box -----------------------------------------------------------------------------

    [Fact]
    public void Only_an_iPhone_asks_the_sum_before_the_box_and_through_one_delegate()
    {
        string page = App("OnboardingLockPage.cs");

        Assert.Contains("_session.ContinueAsync(OperatingSystem.IsIOS() ? SumFirstAsync : null)", page);
        Assert.Contains("RequestSumOnlyAsync(Navigation)", page);
        Assert.DoesNotContain("#if IOS", page);
    }

    [Fact]
    public void The_sum_asked_in_setup_brings_no_rate_card_and_never_changes_grown_up_mode()
    {
        string gate = App("GrownUpGate.cs");
        string body = gate[gate.IndexOf("public async Task<bool> RequestSumOnlyAsync", StringComparison.Ordinal)..];

        Assert.DoesNotContain("RateReminderHost", body);
        Assert.DoesNotContain("mode.", body);
        Assert.DoesNotContain("Enter()", body);
        Assert.Contains("page.UseWays(null);", body); // no ways are saved yet: the hold and the sum, as today
    }

    [Fact]
    public void Face_off_asks_no_sum_and_face_on_asks_it_before_the_box_and_a_failed_sum_asks_no_box()
    {
        string steps = Session[Session.IndexOf("private async Task<bool> FaceStepAsync", StringComparison.Ordinal)..];
        steps = steps[..steps.IndexOf("private static async Task<bool> BeforeBoxAsync", StringComparison.Ordinal)];

        Assert.True(steps.IndexOf("beforeFaceBox", StringComparison.Ordinal) < steps.IndexOf("AskFaceAsync()", StringComparison.Ordinal), "the step before the box comes first");
        Assert.Contains("return false;", steps[..steps.IndexOf("AskFaceAsync()", StringComparison.Ordinal)]); // a sum not passed returns before any box
        Assert.Contains("if (Ways.IsOn(LockWay.Face) && !await FaceStepAsync(beforeFaceBox))", Session); // face off: the face step (and its sum) is not reached
    }

    // ---- F4: the counts ----------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void The_ways_are_counted_once_with_where_setup_and_the_page_as_shown_and_continue()
    {
        var sent = new List<(string Name, string Detail)>();
        var events = new LockWaysEvents((name, detail) => sent.Add((name, detail)));

        events.MethodSet(LockWays.AllOn, LockWaysWhere.Setup);
        events.Page(LockWaysWhere.Setup, LockWaysEnd.Shown);
        events.Page(LockWaysWhere.Setup, LockWaysEnd.Continue);

        Assert.Equal([("lock_method_set", "face-passcode-sum:face:setup"), ("lock_ways_page", "setup:shown"), ("lock_ways_page", "setup:continue")], sent);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(Session, @"_events\.MethodSet\("));
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(Session, @"\bSave\(\);").Count); // Commit() in Settings and Continue's one save
    }

    [Fact]
    public void The_page_counts_shown_and_continue_and_never_left_and_its_Continue_counts_its_tap()
    {
        string page = App("OnboardingLockPage.cs");

        Assert.Contains("_events.Page(LockWaysWhere.Setup, LockWaysEnd.Shown);", page);
        Assert.Contains("_events.Page(LockWaysWhere.Setup, LockWaysEnd.Continue);", page);
        Assert.DoesNotContain("LockWaysEnd.Left", page); // no Back on this page: nothing leaves it but Continue
        Assert.Contains("UiUsage.Press(_continue, UiControls.Continue,", page);
        Assert.Contains("UiUsage.Tap(UiControls.Continue);", page); // Enter on Windows
    }

    [Fact]
    public void The_count_for_the_step_is_sent_only_after_Continue_saved()
    {
        string page = App("OnboardingLockPage.cs");
        int saved = page.IndexOf("await _session.ContinueAsync", StringComparison.Ordinal);
        int counted = page.IndexOf("LockWaysEnd.Continue", StringComparison.Ordinal);
        int moved = page.IndexOf("await _done();", StringComparison.Ordinal);

        Assert.True(saved < counted && counted < moved);
        Assert.Contains("if (!mayGoOn || _left)", page);
    }

    [Fact]
    public void The_step_is_in_the_Worker_list_and_the_passcode_never_reaches_a_count()
    {
        string lists = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "worker", "events", "lists.ts"));

        Assert.Contains("\"voice\", \"lock\", \"notifications\"", lists);
        Assert.DoesNotContain("Passcode.", App("OnboardingLockPage.cs").Replace("PasscodeWhere.Setup", string.Empty).Replace("PasscodeMaker.", string.Empty));
    }
}
