using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 826 part F, the shared seam (also used by part G): what Continue decides when the ways are saved at Continue (setup, the update page), pure in <see cref="LockWaysPlan"/>, and what the session file must keep (read as source,
/// since this project does not build the app). Settings' behaviour is unchanged: its tests are <see cref="LockWaysControlTests"/>.
/// </summary>
public sealed class OnboardingLockStepTests
{
    private static readonly string Session = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Lock", "LockWaysSession.cs"));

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
        Assert.Contains("$\"{warning} {_extraWarning}\"", control);
        Assert.Contains("_warning.IsVisible = _session.FaceOffered;", control); // the sentence rides on the warning, so it shows where the warning shows
        Assert.Contains("LockWays_ChangeAnyTime", File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings", "AppResources.LockWays.cs")));
    }

    [Fact]
    public void A_double_press_goes_through_the_busy_guard()
    {
        string continueAsync = Session[Session.IndexOf("public async Task<bool> ContinueAsync", StringComparison.Ordinal)..];
        Assert.Contains("await RunAsync(async () => mayGoOn = await ContinueStepsAsync(beforeFaceBox));", continueAsync);
    }
}
