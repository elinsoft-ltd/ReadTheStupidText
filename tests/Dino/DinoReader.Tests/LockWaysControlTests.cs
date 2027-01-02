using System.Text.RegularExpressions;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 826 part E: the decisions behind the choose-your-ways control (<see cref="LockWaysPlan"/>), the counts of part E (<see cref="LockWaysUsage"/>), the passcode vault's erase result, and what the MAUI files must keep (read as source, since this
/// project does not build the app). Every mix of ways is checked; the last switch left on cannot be turned off and the default is always a way that is on.
/// </summary>
public sealed class LockWaysControlTests
{
    private static readonly string Root = StarterBuilder.RepoRoot();
    private static readonly string App = Path.Combine(Root, "src", "Dino", "DinoReader.App");
    private static readonly LockWay[] Order = [LockWay.Face, LockWay.Passcode, LockWay.Sum];
    private const int FastIterations = 2;

    public static TheoryData<bool, bool, bool, LockWay> EveryMix()
    {
        var mixes = new TheoryData<bool, bool, bool, LockWay>();
        foreach (bool face in new[] { true, false })
        {
            foreach (bool passcode in new[] { true, false })
            {
                foreach (bool sum in new[] { true, false })
                {
                    foreach (LockWay standard in Order)
                    {
                        mixes.Add(face, passcode, sum, standard);
                    }
                }
            }
        }

        return mixes;
    }

    private static string Read(params string[] parts) => File.ReadAllText(Path.Combine([Root, .. parts]));

    // ---- Start: what the control shows -------------------------------------------------------------------------------------------

    [Fact]
    public void Nothing_saved_in_Settings_is_the_hold_and_the_sum_only()
    {
        LockWays start = LockWaysPlan.Start(null, firstShown: false, faceSaved: true, passcodeExists: true);

        Assert.Equal([LockWay.Sum], start.On);
        Assert.Equal(LockWay.Sum, start.Default);
    }

    [Fact]
    public void The_first_time_setup_or_the_update_page_shows_it_every_way_is_on_with_face_first()
    {
        LockWays start = LockWaysPlan.Start(null, firstShown: true, faceSaved: true, passcodeExists: true);

        Assert.Equal(Order, start.On);
        Assert.Equal(LockWay.Face, start.Default);
    }

    [Fact]
    public void No_face_saved_leaves_the_face_way_out_and_the_passcode_is_the_default_if_it_is_on()
    {
        LockWays start = LockWaysPlan.Start(null, firstShown: true, faceSaved: false, passcodeExists: true);

        Assert.Equal([LockWay.Passcode, LockWay.Sum], start.On);
        Assert.Equal(LockWay.Passcode, start.Default);
        Assert.DoesNotContain(LockWaysPlan.Cards(start, faceOffered: false), card => card.Way == LockWay.Face);
    }

    [Fact]
    public void A_passcode_counts_as_on_only_while_a_code_exists()
    {
        LockWays saved = LockWays.Of(face: false, passcode: true, sum: false, LockWay.Passcode);

        LockWays start = LockWaysPlan.Start(saved, firstShown: false, faceSaved: true, passcodeExists: false);

        Assert.False(start.IsOn(LockWay.Passcode));
        Assert.Equal([LockWay.Sum], start.On); // nothing else is on, so the sum is
        Assert.Equal(LockWay.Sum, start.Default);
    }

    [Fact]
    public void A_saved_choice_is_shown_as_saved_when_the_phone_still_offers_it()
    {
        LockWays saved = LockWays.Of(face: true, passcode: false, sum: true, LockWay.Sum);

        LockWays start = LockWaysPlan.Start(saved, firstShown: true, faceSaved: true, passcodeExists: true);

        Assert.Equal(saved, start);
    }

    [Fact]
    public void A_face_removed_from_the_phone_later_moves_the_default_to_the_first_way_that_is_on()
    {
        LockWays saved = LockWays.Of(face: true, passcode: true, sum: true, LockWay.Face);

        LockWays start = LockWaysPlan.Start(saved, firstShown: false, faceSaved: false, passcodeExists: true);

        Assert.Equal(LockWay.Passcode, start.Default);
        Assert.False(start.IsOn(LockWay.Face));
    }

    [Theory]
    [MemberData(nameof(EveryMix))]
    public void Every_mix_has_a_way_on_and_a_default_that_is_on(bool face, bool passcode, bool sum, LockWay standard)
    {
        LockWays saved = LockWays.Of(face, passcode, sum, standard);

        foreach (bool faceSaved in new[] { true, false })
        {
            foreach (bool code in new[] { true, false })
            {
                LockWays start = LockWaysPlan.Start(saved, firstShown: false, faceSaved, code);

                Assert.NotEmpty(start.On);
                Assert.True(start.IsOn(start.Default));
                Assert.True(faceSaved || !start.IsOn(LockWay.Face));
                Assert.True(code || !start.IsOn(LockWay.Passcode));
            }
        }
    }

    // ---- Cards: the last switch left on is disabled -------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(EveryMix))]
    public void Only_the_last_way_left_on_has_a_disabled_switch_and_exactly_one_card_is_the_default(bool face, bool passcode, bool sum, LockWay standard)
    {
        LockWays ways = LockWays.Of(face, passcode, sum, standard);

        IReadOnlyList<LockWayCard> cards = LockWaysPlan.Cards(ways, faceOffered: true);

        Assert.Equal(3, cards.Count);
        Assert.Equal(1, cards.Count(card => card.IsDefault));
        Assert.True(cards.Single(card => card.IsDefault).On);
        IEnumerable<LockWayCard> disabled = cards.Where(card => !card.SwitchEnabled);
        if (ways.On.Count == 1)
        {
            Assert.Equal(ways.On[0], Assert.Single(disabled).Way);
        }
        else
        {
            Assert.Empty(disabled);
        }

        Assert.All(cards, card => Assert.Equal(card.IsDefault ? LockDefaultLabel.Default : card.On ? LockDefaultLabel.MakeDefault : LockDefaultLabel.TurnedOff, card.Label));
    }

    [Fact]
    public void The_face_card_is_left_out_when_the_phone_has_no_face_or_finger_saved()
    {
        IReadOnlyList<LockWayCard> cards = LockWaysPlan.Cards(LockWays.AllOn.WithoutFace(), faceOffered: false);

        Assert.Equal([LockWay.Passcode, LockWay.Sum], cards.Select(card => card.Way));
    }

    [Fact]
    public void Turning_off_the_default_moves_it_to_the_first_way_that_is_on_in_card_order()
    {
        LockWays ways = LockWays.Of(face: true, passcode: false, sum: true, LockWay.Sum).MakeDefault(LockWay.Sum);

        LockWays after = ways.Turn(LockWay.Sum, false);

        Assert.Equal(LockWay.Face, after.Default);
        Assert.Equal(LockWay.Passcode, LockWays.AllOn.Turn(LockWay.Face, false).Default);
    }

    [Theory]
    [InlineData(LockWay.Face)]
    [InlineData(LockWay.Passcode)]
    [InlineData(LockWay.Sum)]
    public void The_last_way_left_on_cannot_be_turned_off(LockWay last)
    {
        LockWays only = LockWays.Of(last == LockWay.Face, last == LockWay.Passcode, last == LockWay.Sum, last);

        Assert.False(LockWaysPlan.SwitchMayChange(only, last));
        Assert.Equal(only, only.Turn(last, false));
        Assert.Equal([last], only.On);
    }

    [Fact]
    public void Make_default_on_a_way_that_is_off_changes_nothing()
    {
        LockWays ways = LockWays.SumOnly;

        Assert.Equal(ways, ways.MakeDefault(LockWay.Face));
    }

    // ---- What a switch does ---------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(DeviceUnlockResult.Matched, true)]
    [InlineData(DeviceUnlockResult.Cancelled, false)]
    [InlineData(DeviceUnlockResult.NotMatched, false)]
    [InlineData(DeviceUnlockResult.LockedOut, false)]
    [InlineData(DeviceUnlockResult.NotAvailable, false)]
    [InlineData(DeviceUnlockResult.Error, false)]
    public void Only_a_match_turns_face_or_fingerprint_on_and_trusts_the_phone_s_faces(DeviceUnlockResult result, bool on)
    {
        LockWays before = LockWays.SumOnly;

        LockWaysChange change = LockWaysPlan.AfterFaceAsk(before, result);

        Assert.Equal(on, change.Ways.IsOn(LockWay.Face));
        Assert.Equal(on, change.TrustFaces);
        Assert.True(change.Ways.IsOn(LockWay.Sum), "the hold and the sum stays on");
    }

    [Fact]
    public void Make_a_passcode_turns_the_way_on_only_when_it_was_made()
    {
        Assert.True(LockWaysPlan.AfterPasscodeMake(LockWays.SumOnly, made: true).IsOn(LockWay.Passcode));
        Assert.False(LockWaysPlan.AfterPasscodeMake(LockWays.SumOnly, made: false).IsOn(LockWay.Passcode));
    }

    [Fact]
    public void Skip_or_Back_on_Change_passcode_keeps_the_way_on()
    {
        LockWays ways = LockWays.AllOn;

        Assert.Equal(ways, LockWaysPlan.AfterPasscodeMake(ways, made: false)); // turn( on ) of a way already on changes nothing
        Assert.True(LockWaysPlan.ChangePasscodeShown(ways));
        Assert.False(LockWaysPlan.ChangePasscodeShown(LockWays.SumOnly));
    }

    [Fact]
    public void Turning_the_passcode_off_leaves_the_other_ways_and_a_default_that_is_on()
    {
        LockWays ways = LockWays.AllOn.MakeDefault(LockWay.Passcode);

        LockWays after = LockWaysPlan.AfterPasscodeOff(ways);

        Assert.Equal([LockWay.Face, LockWay.Sum], after.On);
        Assert.Equal(LockWay.Face, after.Default);
    }

    // ---- Counts ---------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Saving_counts_lock_method_set_with_the_ways_on_the_default_and_where()
    {
        var sent = new List<(string Name, string Detail)>();
        var events = new LockWaysEvents((name, detail) => sent.Add((name, detail)));

        events.MethodSet(LockWays.AllOn, LockWaysWhere.Settings);
        events.MethodSet(LockWays.Of(face: false, passcode: true, sum: true, LockWay.Sum), LockWaysWhere.Settings);
        events.MethodSet(LockWays.SumOnly, LockWaysWhere.Setup);

        Assert.Equal(
            [("lock_method_set", "face-passcode-sum:face:settings"), ("lock_method_set", "passcode-sum:sum:settings"), ("lock_method_set", "sum:sum:setup")],
            sent);
    }

    [Fact]
    public void The_page_counts_lock_ways_page_shown_continue_and_left_including_the_words_parts_F_and_G_use()
    {
        var sent = new List<string>();
        var events = new LockWaysEvents((name, detail) => sent.Add($"{name} {detail}"));

        events.Page(LockWaysWhere.Settings, LockWaysEnd.Shown);
        events.Page(LockWaysWhere.Settings, LockWaysEnd.Left);
        events.Page(LockWaysWhere.Setup, LockWaysEnd.Continue);
        events.Page(LockWaysWhere.Update, LockWaysEnd.Continue);

        Assert.Equal(["lock_ways_page settings:shown", "lock_ways_page settings:left", "lock_ways_page setup:continue", "lock_ways_page update:continue"], sent);
    }

    [Fact]
    public void A_tap_on_the_settings_row_counts_settings_row_grown_up_lock()
    {
        var sent = new List<(string, string)>();

        new LockWaysEvents((name, detail) => sent.Add((name, detail))).SettingsRowTapped();

        Assert.Equal([("settings_row", "grown_up_lock")], sent);
        Assert.Equal("settings_row", UsageEventName.SettingsRow);
        Assert.Equal("lock_method_set", UsageEventName.LockMethodSet);
        Assert.Equal("lock_ways_page", UsageEventName.LockWaysPage);
    }

    [Theory]
    [MemberData(nameof(EveryMix))]
    public void The_method_set_detail_is_closed_words_and_names_a_default_that_is_on(bool face, bool passcode, bool sum, LockWay standard)
    {
        LockWays ways = LockWays.Of(face, passcode, sum, standard);

        string detail = LockWaysUsage.MethodSetDetail(ways, LockWaysWhere.Settings);

        string[] parts = detail.Split(':');
        Assert.Equal(3, parts.Length);
        Assert.Contains(parts[0], LockWaysUsage.WaysMixes);
        Assert.Contains(parts[1], parts[0].Split(LockWaysUsage.WaysJoiner));
        Assert.Equal("settings", parts[2]);
        Assert.Matches("^[a-z:-]+$", detail); // no number, so no passcode digit can ride in it
    }

    [Fact]
    public void The_app_s_word_lists_equal_the_Worker_s_and_the_new_screen_is_a_closed_screen_name()
    {
        string worker = Read("worker", "events", "dino.ts");
        string mixes = Regex.Match(worker, "LOCK_WAYS_MIXES = \\[(.*?)\\]").Groups[1].Value;
        string wheres = Regex.Match(worker, "LOCK_WAYS_WHERES = \\[(.*?)\\]").Groups[1].Value;
        string ends = Regex.Match(worker, "LOCK_WAYS_ENDS = \\[(.*?)\\]").Groups[1].Value;

        Assert.Equal(LockWaysUsage.WaysMixes, Words(mixes));
        Assert.Equal(LockWaysUsage.Wheres, Words(wheres));
        Assert.Equal(LockWaysUsage.Ends, Words(ends));
        Assert.Contains("lock_method_set:", worker);
        Assert.Contains("lock_ways_page:", worker);
        Assert.Contains("settings_row:", worker);
        Assert.Contains(UiScreens.GrownUpLock, UiScreens.All);
        Assert.Contains($"\"{UiScreens.GrownUpLock}\"", Read("worker", "events", "lists.ts"));
        Assert.Contains("GrownUpLockPage => UiScreens.GrownUpLock", Read("src", "Dino", "DinoReader.App", "UiUsage.cs"));
    }

    private static string[] Words(string list) => [.. Regex.Matches(list, "\"([a-z_-]+)\"").Select(match => match.Groups[1].Value)];

    // ---- The passcode's erase result (Part B's small finding) ------------------------------------------------------------------------

    [Fact]
    public void Clearing_tells_the_caller_when_it_worked()
    {
        var secrets = new MemorySecrets();
        secrets.Values[PasscodeKeys.Hash] = Passcode.Make("1357", FastIterations);
        secrets.Values[PasscodeKeys.Tries] = "v1|3|0|0|0";

        bool erased = new PasscodeVault(secrets).ClearAsync().GetAwaiter().GetResult();

        Assert.True(erased);
    }

    [Fact]
    public void A_code_that_could_not_be_erased_is_seen_by_the_caller_and_opens_nothing()
    {
        var secrets = new MemorySecrets();
        var vault = new PasscodeVault(secrets);
        vault.SaveAsync("1357", FastIterations).GetAwaiter().GetResult();
        secrets.ThrowOnWrite = true; // the tombstone cannot be written
        secrets.IgnoreRemove = true; // and the removal answers false and keeps the value

        bool erased = vault.ClearAsync().GetAwaiter().GetResult();

        Assert.False(erased);
        Assert.True(secrets.Values.ContainsKey(PasscodeKeys.Hash), "the value is still in the store");
        Assert.False(vault.ExistsAsync().Result, "the way is off, so no passcode exists for the lock");
        Assert.False(vault.VerifyAsync("1357").Result, "the old numbers open nothing");
    }

    [Fact]
    public void A_new_passcode_after_a_failed_erase_works_again()
    {
        var secrets = new MemorySecrets();
        var vault = new PasscodeVault(secrets);
        vault.SaveAsync("1357", FastIterations).GetAwaiter().GetResult();
        secrets.ThrowOnWrite = true;
        secrets.IgnoreRemove = true;
        Assert.False(vault.ClearAsync().GetAwaiter().GetResult());
        secrets.ThrowOnWrite = false;
        secrets.IgnoreRemove = false;

        vault.SaveAsync("2468", FastIterations).GetAwaiter().GetResult();

        Assert.True(vault.ExistsAsync().Result);
        Assert.True(vault.VerifyAsync("2468").Result);
        Assert.False(vault.VerifyAsync("1357").Result);
    }

    [Fact]
    public void A_right_try_tells_the_caller_when_the_wrong_tries_could_not_be_erased()
    {
        var secrets = new MemorySecrets();
        var tries = new PasscodeTries(secrets, new FakePasscodeClock(), null);
        tries.RecordWrongAsync().GetAwaiter().GetResult();
        secrets.ThrowOnWrite = true;
        secrets.IgnoreRemove = true;

        bool erased = tries.RecordRightAsync().GetAwaiter().GetResult();

        Assert.False(erased);
        secrets.ThrowOnWrite = false;
        secrets.IgnoreRemove = false;
        Assert.True(tries.RecordRightAsync().GetAwaiter().GetResult());
    }

    private sealed class FakePasscodeClock : IPasscodeClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.FromUnixTimeMilliseconds(1_800_000_000_000);

        public long BootMs => 1_000;
    }

    // ---- The app files (read as source) ----------------------------------------------------------------------------------------------

    [Fact]
    public void The_grown_up_lock_row_is_the_first_row_of_this_phone_and_this_computer_and_opens_its_page()
    {
        string settings = File.ReadAllText(Path.Combine(App, "SettingsPage.cs"));

        Assert.Contains("return [GrownUpLockRow(), BackupRow(), UsageRow(), AboutRow()];", settings); // Windows
        Assert.Contains("return [GrownUpLockRow(), BackupRow(), UsageRow(), AboutRow(), ReportProblemRow()];", settings);
        Assert.Contains("SettingsRows.NavRow(AppResources.LockWays_Title, LockWaysRow.Value(), OpenGrownUpLockAsync", settings);
        int tap = settings.IndexOf("UiUsage.LockWaysEvents().SettingsRowTapped();", StringComparison.Ordinal);
        Assert.True(tap >= 0 && tap < settings.IndexOf("new GrownUpLockPage(", StringComparison.Ordinal), "the row is counted before its page opens");
    }

    [Fact]
    public void The_page_holds_the_control_and_Change_passcode_and_counts_shown_and_left()
    {
        string page = File.ReadAllText(Path.Combine(App, "Lock", "GrownUpLockPage.cs"));

        Assert.Contains("class GrownUpLockPage : SettingsSubPage", page);
        Assert.Contains("new LockWaysControl(_session, _changeCard)", page);
        Assert.Contains("PasscodeMaker.MakeAsync(Nav, mode, how, PasscodeWhere.Settings)", page);
        Assert.Contains("saveAtOnce: true, firstShown: false", page);
        Assert.Contains("_events.Page(LockWaysWhere.Settings, LockWaysEnd.Shown);", page);
        Assert.Contains("_events.Page(LockWaysWhere.Settings, LockWaysEnd.Left);", page);
        Assert.Contains("LockWaysPlan.ChangePasscodeShown(_session.Ways)", page);
        Assert.DoesNotContain("LockWaysStore.Save", page); // nothing is saved because the page was opened
    }

    [Fact]
    public void The_session_saves_only_through_Save_asks_the_phone_s_box_once_and_dismisses_Make_a_passcode_when_the_lock_closes()
    {
        string session = File.ReadAllText(Path.Combine(App, "Lock", "LockWaysSession.cs"));

        Assert.Equal(1, Regex.Matches(session, "LockWaysStore\\.Save\\(").Count);
        Assert.Equal(1, Regex.Matches(session, "AskBiometricAsync\\(").Count);
        Assert.Contains("_events.MethodSet(Ways, _where);", session);
        int commit = session.IndexOf("private void Commit()", StringComparison.Ordinal);
        Assert.True(commit > 0 && session.IndexOf("LockWaysRow.Remember(Phone, Ways.IsOn(LockWay.Passcode));", commit, StringComparison.Ordinal) > commit, "a passcode made or switched off reaches the Settings row's value");
        Assert.Contains("TrustCurrentAsync", session);
        Assert.Contains("page.DismissAsync", session);
        Assert.Contains("if (_saveAtOnce)", session);
        Assert.Contains("new PasscodeMakePage(how, where)", session);
        Assert.DoesNotContain("TestHookLog", session);
    }

    [Fact]
    public void The_control_is_built_once_and_Refresh_adds_and_removes_nothing()
    {
        string control = File.ReadAllText(Path.Combine(App, "Lock", "LockWaysControl.cs"));
        int start = control.IndexOf("public void Refresh()", StringComparison.Ordinal);
        int end = control.IndexOf("private void Show(", StringComparison.Ordinal);
        string refresh = control[start..end];

        Assert.DoesNotContain(".Add(", refresh);
        Assert.DoesNotContain(".Remove(", refresh);
        Assert.DoesNotContain(".Clear(", refresh);
        Assert.DoesNotContain("new ", refresh.Replace("new TimeSpan", string.Empty)); // no view is made in a refresh
        Assert.Contains("_syncing", control);
        Assert.Contains("WorkingDelayMilliseconds = 500", control);
        Assert.Contains("bool enabled = card.SwitchEnabled && !working;", control);
        Assert.Contains("if (toggle.AccessibleName != name)", control); // a name set again fires an accessibility event: only a changed one is set
        Assert.Contains("if (toggle.IsEnabled != enabled)", control);
        Assert.Contains("SemanticProperties.SetDescription(views.Pill.Button,", control);
        Assert.Contains("AppResources.LockWays_Allow", control);
        Assert.Contains("UiUsage.Tap(UiControls.Toggle);", control);
        Assert.Contains("UiUsage.Press(button, UiControls.Pick,", control);
    }

    [Theory]
    [InlineData("Lock/LockWaysControl.cs")]
    [InlineData("Lock/LockWaysSession.cs")]
    [InlineData("Lock/GrownUpLockPage.cs")]
    public void The_new_files_name_no_type_that_only_a_Debug_build_has(string file)
    {
        string text = File.ReadAllText(Path.Combine(App, file));

        foreach (string debugOnly in new[] { "TestHookLog", "DinoTestCommands", "#if " + "DEBUG", "DINO_TEST_" + "BOOKS", "Testing." })
        {
            Assert.DoesNotContain(debugOnly, text);
        }
    }

    [Fact]
    public void Every_language_has_every_new_word_and_the_layout_keeps_text_direction_to_the_text()
    {
        string[] keys =
        [
            "LockWays_Title", "LockWays_Intro", "LockWays_SumName", "LockWays_FaceSub", "LockWays_FaceSubComputer", "LockWays_PasscodeSub", "LockWays_SumSub", "LockWays_Default", "LockWays_MakeDefault", "LockWays_TurnedOff", "LockWays_Change",
            "LockWays_WarnFace", "LockWays_WarnFinger", "LockWays_WarnEither", "LockWays_WarnHello", "LockWays_Allow", "LockWays_MakeDefaultFor", "LockWays_DefaultFor", "LockWays_Working",
        ];
        string folder = Path.Combine(App, "Resources", "Strings", "Features");
        string[] files = [Path.Combine(folder, "LockWays.resx"), .. UiLanguage.Supported.Where(code => code != "en").Select(code => Path.Combine(folder, $"LockWays.{code}.resx"))];

        Assert.Equal(UiLanguage.Supported.Count, files.Length); // the English file and one per other app language
        foreach (string file in files)
        {
            string text = File.ReadAllText(file);
            foreach (string key in keys)
            {
                Assert.Contains($"name=\"{key}\"", text);
            }
        }

        string control = File.ReadAllText(Path.Combine(App, "Lock", "LockWaysControl.cs"));
        Assert.Contains("FlowDirection = UiFlow.Screen;", control); // the layout never mirrors (Decision 100)
        Assert.Contains("UiFlow.ForText(", control); // each text takes its direction from itself
    }

    [Theory]
    [InlineData(BiometricName.WindowsHello, true)]
    [InlineData(BiometricName.FaceId, false)]
    [InlineData(BiometricName.TouchId, false)]
    [InlineData(BiometricName.OpticId, false)]
    [InlineData(BiometricName.FaceOrFingerprint, false)]
    [InlineData(BiometricName.None, false)]
    public void The_face_line_speaks_of_a_computer_only_for_Windows_Hello(BiometricName name, bool computer)
    {
        Assert.Equal(computer, LockWaysPlan.FaceLineIsComputer(name));
    }

    [Fact]
    public void The_face_line_is_chosen_by_name_and_set_again_on_every_refresh()
    {
        string words = Read("src", "Dino", "DinoReader.App", "Resources", "Strings", "AppResources.LockWays.cs");
        Assert.Contains("LockWaysPlan.FaceLineIsComputer(name) ? LockWays_FaceSubComputer : LockWays_FaceSub", words);
        string control = File.ReadAllText(Path.Combine(App, "Lock", "LockWaysControl.cs"));
        Assert.Contains("ShowSub(views.Sub, card.Way, name);", control); // the name is known only after the phone was asked: Show runs on every Refresh
    }

    [Fact]
    public void Every_language_words_the_computer_line_in_its_own_language()
    {
        string folder = Path.Combine(App, "Resources", "Strings", "Features");
        string Value(string file, string key) => Regex.Match(File.ReadAllText(file), $"name=\"{key}\"[^>]*><value>(.*?)</value>", RegexOptions.Singleline).Groups[1].Value;
        string english = Value(Path.Combine(folder, "LockWays.resx"), "LockWays_FaceSubComputer");
        Assert.Equal("Quick, the way you sign in to this computer", english);
        foreach (string code in UiLanguage.Supported.Where(code => code != "en"))
        {
            string file = Path.Combine(folder, $"LockWays.{code}.resx");
            string line = Value(file, "LockWays_FaceSubComputer");
            Assert.NotEmpty(line);
            Assert.NotEqual(english, line);
            Assert.NotEqual(Value(file, "LockWays_FaceSub"), line); // not the phone line
        }
    }

    [Fact]
    public void The_Windows_switch_reports_on_off_and_enabled_as_a_toggle()
    {
        string peer = File.ReadAllText(Path.Combine(App, "ToggleSwitchHandler.windows.cs"));
        Assert.Contains("IToggleProvider", peer);
        Assert.Contains("PatternInterface.Toggle", peer);
        Assert.Contains("ToggleState => panel.Owner.IsOn ? ToggleState.On : ToggleState.Off", peer);
        Assert.Contains("IsEnabledCore() => panel.Owner.IsEnabled", peer);
        Assert.Matches(@"public void Toggle\(\)\s*\{\s*if \(panel\.Owner\.IsEnabled\)", peer); // a screen reader never turns a disabled switch
        Assert.Contains("AutomationControlType.Button", peer);
        Assert.Contains("RaisePropertyChangedEvent(AutomationElementIdentifiers.IsEnabledProperty", peer); // a switch turned disabled or enabled is told to the screen reader, not only on or off (review s826e2-1 #1)
        string program = File.ReadAllText(Path.Combine(App, "MauiProgram.cs"));
        Assert.Contains("AddHandler<ToggleSwitch, ToggleSwitchHandler>()", program);
        string toggle = File.ReadAllText(Path.Combine(App, "ToggleSwitch.cs"));
        Assert.Contains("ToggleSwitchHandler.Announce(this)", toggle);
        Assert.Contains("SemanticProperties.SetDescription(this, _accessibleName)", toggle); // the name stays
        string control = File.ReadAllText(Path.Combine(App, "Lock", "LockWaysControl.cs"));
        Assert.DoesNotContain("SettingsRows.OnOff(card.On)", control); // the name no longer says on or off twice
    }

    [Theory]
    [InlineData("Windows Hello", true, "\u2067Windows Hello\u2069")]
    [InlineData("Face ID", true, "\u2067Face ID\u2069")]
    [InlineData("Windows Hello", false, "Windows Hello")]
    public void A_latin_card_name_sits_on_the_reading_side_of_a_right_to_left_page(string name, bool rightToLeft, string shown)
    {
        Assert.Equal(shown, LockWaysPlan.NameShown(name, rightToLeft));
    }

    [Fact]
    public void The_card_name_takes_the_app_language_direction_not_its_own_first_letter()
    {
        string control = File.ReadAllText(Path.Combine(App, "Lock", "LockWaysControl.cs"));
        Assert.Contains("views.Name.FlowDirection = UiCulture.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;", control);
        Assert.DoesNotContain("views.Name.FlowDirection = UiFlow.ForText(title)", control);
        Assert.Contains("LockWaysPlan.NameShown(title, UiCulture.IsRightToLeft)", control);
        Assert.True(UiLanguage.IsRightToLeft("fa") && UiLanguage.IsRightToLeft("ar")); // the right-to-left languages the app has
    }
}
