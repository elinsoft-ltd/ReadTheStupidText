using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 691: the lock's two times (30 seconds in the grown-up places, 120 in the Store), the touch rules and the Books press that must leave the time as it was.</summary>
public class LockClockAreaTests
{
    private sealed class Ms
    {
        public long Now;
    }

    private static LockClock Unlocked(LockArea area, Ms? ms = null)
    {
        ms ??= new Ms();
        var clock = new LockClock(() => ms.Now);
        clock.SetArea(area);
        clock.Unlock();
        return clock;
    }

    private static void Wait(LockClock clock, int seconds) => clock.Tick(TimeSpan.FromSeconds(seconds));

    [Theory]
    [InlineData(LockArea.Store, 120)]
    [InlineData(LockArea.GrownUp, 30)]
    [InlineData(LockArea.None, 30)]
    public void Unlock_gives_the_time_of_the_area(LockArea area, int seconds) =>
        Assert.Equal(seconds, Unlocked(area).SecondsLeft);

    [Fact]
    public void The_store_locks_after_two_minutes()
    {
        LockClock clock = Unlocked(LockArea.Store);

        Wait(clock, 119);
        Assert.False(clock.Locked);
        Assert.True(clock.Tick(TimeSpan.FromSeconds(1)));
        Assert.Equal(LockReason.Timer, clock.LastReason);
    }

    [Fact]
    public void Leaving_the_store_for_settings_keeps_at_most_thirty_seconds()
    {
        LockClock clock = Unlocked(LockArea.Store);
        Wait(clock, 10);

        clock.SetArea(LockArea.GrownUp);

        Assert.Equal(30, clock.SecondsLeft);
    }

    [Fact]
    public void Leaving_the_store_with_little_left_keeps_what_is_left()
    {
        LockClock clock = Unlocked(LockArea.Store);
        Wait(clock, 105);

        clock.SetArea(LockArea.GrownUp);

        Assert.Equal(15, clock.SecondsLeft);
    }

    [Fact]
    public void Reading_a_story_from_the_store_keeps_at_most_thirty_seconds()
    {
        LockClock clock = Unlocked(LockArea.Store);

        clock.SetArea(LockArea.None);

        Assert.Equal(30, clock.SecondsLeft);
    }

    [Fact]
    public void A_story_with_twelve_seconds_left_stays_at_twelve_whatever_is_touched()
    {
        LockClock clock = Unlocked(LockArea.GrownUp);
        Wait(clock, 18);

        clock.SetArea(LockArea.None);
        clock.Touch(LockTouchPhase.Down);
        clock.Touch(LockTouchPhase.Move);

        Assert.Equal(12, clock.SecondsLeft);
    }

    [Fact]
    public void Settings_to_the_store_gives_the_full_two_minutes()
    {
        LockClock clock = Unlocked(LockArea.GrownUp);
        Wait(clock, 25);

        clock.SetArea(LockArea.Store);

        Assert.Equal(120, clock.SecondsLeft);
    }

    [Fact]
    public void A_hold_that_ends_in_the_store_gives_two_minutes()
    {
        LockClock clock = Unlocked(LockArea.GrownUp);
        int token = clock.Hold();
        clock.SetArea(LockArea.Store); // the area changes while a purchase holds the clock
        Wait(clock, 50);

        clock.Release(token);

        Assert.Equal(120, clock.SecondsLeft);
    }

    [Fact]
    public void A_hold_that_ends_in_settings_gives_thirty_seconds()
    {
        LockClock clock = Unlocked(LockArea.Store);
        int token = clock.Hold();
        clock.SetArea(LockArea.GrownUp);

        clock.Release(token);

        Assert.Equal(30, clock.SecondsLeft);
    }

    [Fact]
    public void The_debug_hook_overrides_both_times()
    {
        LockClock clock = Unlocked(LockArea.Store);
        clock.SetTotalSeconds(7);

        Assert.Equal(7, clock.SecondsLeft);
        clock.SetArea(LockArea.GrownUp);
        Assert.Equal(7, clock.SecondsLeft);
        clock.SetArea(LockArea.Store);
        Assert.Equal(7, clock.SecondsLeft);
        Assert.Equal(7, clock.SecondsFor(LockArea.Store));
        Assert.Equal(7, clock.SecondsFor(LockArea.GrownUp));
    }

    [Fact]
    public void Clearing_the_override_brings_back_the_real_times()
    {
        LockClock clock = Unlocked(LockArea.Store);
        clock.SetTotalSeconds(7);

        clock.ClearOverride();

        Assert.Equal(120, clock.SecondsLeft);
        clock.SetArea(LockArea.GrownUp);
        Assert.Equal(30, clock.SecondsLeft);
    }

    [Fact]
    public void While_locked_the_area_is_only_remembered_for_the_next_unlock()
    {
        var clock = new LockClock();
        clock.SetArea(LockArea.Store);

        Assert.Equal(0, clock.SecondsLeft);
        clock.Unlock();
        Assert.Equal(120, clock.SecondsLeft);
    }

    [Fact]
    public void A_touch_in_the_store_restarts_the_full_two_minutes()
    {
        LockClock clock = Unlocked(LockArea.Store);
        Wait(clock, 100);

        clock.Touch(LockTouchPhase.Down);

        Assert.Equal(120, clock.SecondsLeft);
    }

    [Fact]
    public void A_moving_finger_keeps_restarting_the_time()
    {
        LockClock clock = Unlocked(LockArea.GrownUp);
        Wait(clock, 20);

        clock.Touch(LockTouchPhase.Move);

        Assert.Equal(30, clock.SecondsLeft);
    }

    [Fact]
    public void Lifting_a_finger_restarts_nothing()
    {
        LockClock clock = Unlocked(LockArea.GrownUp);
        Wait(clock, 20);

        clock.Touch(LockTouchPhase.Up);

        Assert.Equal(10, clock.SecondsLeft);
    }

    [Fact]
    public void A_touch_never_gives_time_in_a_story_or_while_locked()
    {
        LockClock story = Unlocked(LockArea.None);
        Wait(story, 20);
        story.Touch(LockTouchPhase.Down);
        Assert.Equal(10, story.SecondsLeft);

        var locked = new LockClock();
        locked.SetArea(LockArea.Store);
        locked.Touch(LockTouchPhase.Down);
        Assert.True(locked.Locked);
    }

    [Fact]
    public void A_press_on_a_cover_leaves_the_time_as_it_was_before_the_finger_went_down()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 20);

        clock.Touch(LockTouchPhase.Down);
        Assert.Equal(30, clock.SecondsLeft);
        clock.Touch(LockTouchPhase.Up);
        ms.Now += 50;
        clock.UndoTouch();

        Assert.Equal(10, clock.SecondsLeft);
    }

    [Fact]
    public void A_long_still_press_on_a_cover_gains_no_time_either()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 20);

        clock.Touch(LockTouchPhase.Down);
        ms.Now += 4000; // held still, no move, longer than the grace
        clock.Tick(TimeSpan.FromSeconds(4));
        clock.Touch(LockTouchPhase.Up); // the lift is observed, and the press follows it
        ms.Now += 30;
        clock.UndoTouch();

        Assert.Equal(6, clock.SecondsLeft);
    }

    [Fact]
    public void The_undo_counts_the_time_that_passed_since_the_finger_went_down()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 20);
        clock.Touch(LockTouchPhase.Down);

        clock.Tick(TimeSpan.FromSeconds(1)); // a tick between the finger and the press: no race with it
        ms.Now += 900;
        clock.UndoTouch();

        Assert.Equal(9, clock.SecondsLeft);
    }

    [Fact]
    public void A_move_between_down_and_the_press_does_not_replace_what_was_remembered()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 20);
        clock.Touch(LockTouchPhase.Down);

        clock.Touch(LockTouchPhase.Move);
        clock.UndoTouch();

        Assert.Equal(10, clock.SecondsLeft);
    }

    [Fact]
    public void A_press_with_no_touch_before_it_changes_nothing()
    {
        LockClock clock = Unlocked(LockArea.GrownUp);
        Wait(clock, 20);

        clock.UndoTouch(); // a key, TalkBack or VoiceOver pressed the control

        Assert.Equal(10, clock.SecondsLeft);
    }

    [Fact]
    public void An_old_touch_is_not_undone_by_a_later_press()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 20);
        clock.Touch(LockTouchPhase.Down);
        clock.Touch(LockTouchPhase.Up);
        ms.Now += LockClock.TouchUndoGraceMilliseconds + 1;

        clock.UndoTouch();

        Assert.Equal(30, clock.SecondsLeft);
    }

    [Fact]
    public void A_press_handler_that_runs_before_the_up_after_a_long_still_hold_is_undone()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 20);

        clock.Touch(LockTouchPhase.Down);
        ms.Now += 4000; // held still, no move: the tap fires before the window-level watcher sees the lift
        clock.Tick(TimeSpan.FromSeconds(4));
        clock.UndoTouch();

        Assert.Equal(6, clock.SecondsLeft);
    }

    [Fact]
    public void A_press_with_no_touch_long_after_an_up_leaves_the_time_alone()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 20);
        clock.Touch(LockTouchPhase.Down);
        clock.Touch(LockTouchPhase.Up);
        ms.Now += 10_000; // a long wait after the lift, then a press from a key or a screen reader

        clock.UndoTouch();

        Assert.Equal(30, clock.SecondsLeft);
    }

    [Fact]
    public void A_new_area_forgets_a_finger_that_was_down()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 20);
        clock.Touch(LockTouchPhase.Down);
        clock.SetArea(LockArea.Store);
        clock.Touch(LockTouchPhase.Move);
        ms.Now += 10_000;

        clock.UndoTouch(); // no remembered time and no finger: nothing to put back

        Assert.Equal(120, clock.SecondsLeft);
    }

    [Fact]
    public void Coming_back_from_a_story_to_the_store_adds_no_time()
    {
        LockClock clock = Unlocked(LockArea.Store);
        Wait(clock, 115);
        clock.SetArea(LockArea.None);

        clock.SetArea(LockArea.Store);

        Assert.Equal(5, clock.SecondsLeft);
    }

    [Fact]
    public void Coming_back_from_a_story_to_the_books_tab_and_the_store_adds_no_time_until_a_grown_up_moves_there()
    {
        LockClock clock = Unlocked(LockArea.GrownUp);
        Wait(clock, 25);
        clock.SetArea(LockArea.None);
        clock.SetArea(LockArea.GrownUp);
        Assert.Equal(5, clock.SecondsLeft);

        clock.SetArea(LockArea.Store); // GrownUp to Store: the full two minutes

        Assert.Equal(120, clock.SecondsLeft);
    }

    [Fact]
    public void Unlocking_at_the_gate_and_landing_in_the_store_gives_two_minutes()
    {
        var clock = new LockClock();
        clock.SetArea(LockArea.None);
        clock.Unlock(); // the gate opens the lock while the area is None
        clock.SetArea(LockArea.None);

        clock.SetArea(LockArea.Store);

        Assert.Equal(120, clock.SecondsLeft);
    }

    [Fact]
    public void A_story_between_the_gate_and_the_store_takes_the_gate_allowance_away()
    {
        var clock = new LockClock();
        clock.Unlock();
        clock.SetArea(LockArea.None);
        clock.Tick(TimeSpan.FromSeconds(26));
        clock.SetArea(LockArea.GrownUp);
        clock.SetArea(LockArea.None); // a story: another area was in between

        clock.SetArea(LockArea.Store);

        Assert.Equal(4, clock.SecondsLeft);
    }

    [Fact]
    public void The_store_to_a_preview_and_back_never_drops_to_thirty_seconds()
    {
        LockClock clock = Unlocked(LockArea.Store);
        Wait(clock, 60);

        clock.SetArea(LockArea.Store); // the preview's page: still the Store
        clock.SetArea(LockArea.Store); // back on the Store tab

        Assert.Equal(60, clock.SecondsLeft);
    }

    [Fact]
    public void A_touch_in_the_store_after_coming_back_from_a_story_gives_two_minutes()
    {
        LockClock clock = Unlocked(LockArea.Store);
        Wait(clock, 115);
        clock.SetArea(LockArea.None);
        clock.SetArea(LockArea.Store);

        clock.Touch(LockTouchPhase.Down);

        Assert.Equal(120, clock.SecondsLeft);
    }

    [Fact]
    public void A_grown_up_tap_after_the_touch_keeps_the_full_time()
    {
        LockClock clock = Unlocked(LockArea.GrownUp);
        Wait(clock, 20);
        clock.Touch(LockTouchPhase.Down);

        clock.GrownUpTap(); // the press was a grown-up one
        clock.UndoTouch();

        Assert.Equal(30, clock.SecondsLeft);
    }

    [Fact]
    public void An_undo_is_used_once()
    {
        LockClock clock = Unlocked(LockArea.GrownUp);
        Wait(clock, 20);
        clock.Touch(LockTouchPhase.Down);
        clock.UndoTouch();

        clock.Touch(LockTouchPhase.Move);
        clock.UndoTouch();

        Assert.Equal(30, clock.SecondsLeft);
    }

    [Fact]
    public void An_undo_with_almost_no_time_left_lets_the_next_tick_lock()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 29);
        clock.Touch(LockTouchPhase.Down);
        clock.Tick(TimeSpan.FromSeconds(2));

        clock.UndoTouch();

        Assert.False(clock.Locked);
        Assert.True(clock.Tick(TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void The_throttle_lets_downs_and_ups_through_and_a_move_twice_a_second()
    {
        long now = 0;
        var throttle = new TouchThrottle(500, () => now);

        Assert.True(throttle.Allow(LockTouchPhase.Down));
        Assert.True(throttle.Allow(LockTouchPhase.Move));
        now = 100;
        Assert.False(throttle.Allow(LockTouchPhase.Move));
        Assert.True(throttle.Allow(LockTouchPhase.Down));
        now = 499;
        Assert.False(throttle.Allow(LockTouchPhase.Move));
        now = 500;
        Assert.True(throttle.Allow(LockTouchPhase.Move));
        Assert.True(throttle.Allow(LockTouchPhase.Up));
    }

    [Theory]
    [InlineData(UiScreens.CornerStore, false, LockArea.Store)]
    [InlineData(UiScreens.Reading, true, LockArea.Store)]
    [InlineData(UiScreens.Reading, false, LockArea.None)]
    [InlineData(UiScreens.CornerSettings, false, LockArea.GrownUp)]
    [InlineData(UiScreens.CornerBooks, false, LockArea.GrownUp)]
    [InlineData(UiScreens.Backup, false, LockArea.GrownUp)]
    [InlineData(UiScreens.Shelf, false, LockArea.None)]
    [InlineData(UiScreens.Gate, false, LockArea.None)]
    [InlineData(UiScreens.FirstRun, false, LockArea.None)]
    public void The_area_follows_the_screen(string screen, bool previewOnTop, LockArea expected)
    {
        Assert.Equal(expected, LockTapRules.AreaOf(screen, previewOnTop));
        Assert.Equal(expected != LockArea.None, LockTapRules.TouchCounts(screen, previewOnTop));
    }

    [Theory]
    [InlineData(UiScreens.CornerBooks, UiControls.Book, true)]
    [InlineData(UiScreens.CornerBooks, UiControls.Play, true)]
    [InlineData(UiScreens.CornerBooks, UiControls.Language, true)]
    [InlineData(UiScreens.CornerStore, UiControls.Language, false)]
    [InlineData(UiScreens.CornerSettings, UiControls.Book, false)]
    [InlineData(UiScreens.CornerBooks, UiControls.NextPage, false)]
    public void Only_a_cover_play_or_the_language_button_on_books_is_the_childs(string screen, string control, bool child) =>
        Assert.Equal(child, LockTapRules.IsChildPress(screen, control));

    [Fact]
    public void Every_grown_up_screen_is_in_an_area_that_counts_touches()
    {
        foreach (string screen in UiScreens.All.Where(LockTapRules.IsGrownUpScreen))
        {
            Assert.True(LockTapRules.TouchCounts(screen, false), screen);
        }
    }

    // Slice 704 part A1: review findings of Slice 691.
    [Fact]
    public void A_second_finger_down_keeps_what_the_first_one_remembered()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 20);
        clock.Touch(LockTouchPhase.Down); // finger A on a cover, 10 seconds were left
        ms.Now += 100;
        clock.Touch(LockTouchPhase.Down); // finger B anywhere: the time was put back to 30 by A
        ms.Now += 50;

        clock.UndoTouch();

        Assert.Equal(10, clock.SecondsLeft);
    }

    [Fact]
    public void A_down_long_after_the_last_touch_remembers_anew()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 20);
        clock.Touch(LockTouchPhase.Down);
        clock.Touch(LockTouchPhase.Up);
        ms.Now += LockClock.TouchUndoGraceMilliseconds + 1;
        Wait(clock, 5); // 25 left of 30
        clock.Touch(LockTouchPhase.Down);
        clock.Touch(LockTouchPhase.Up);
        ms.Now += 50;

        clock.UndoTouch();

        Assert.Equal(25, clock.SecondsLeft);
    }

    [Fact]
    public void A_finger_up_that_never_arrives_is_forgotten_after_ten_seconds()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 20);
        clock.Touch(LockTouchPhase.Down); // the Up is lost
        ms.Now += LockClock.StaleFingerMilliseconds + 1;

        clock.UndoTouch(); // a press with no touch near it: nothing to put back

        Assert.Equal(30, clock.SecondsLeft);
    }

    [Fact]
    public void A_new_down_after_a_lost_up_remembers_the_time_it_finds()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 20);
        clock.Touch(LockTouchPhase.Down); // the Up is lost
        ms.Now += LockClock.StaleFingerMilliseconds + 1;
        Wait(clock, 12); // 18 left
        clock.Touch(LockTouchPhase.Down);
        ms.Now += 50;

        clock.UndoTouch();

        Assert.Equal(18, clock.SecondsLeft);
    }

    [Fact]
    public void Reporting_the_same_area_again_keeps_the_open_touch()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 20);
        clock.Touch(LockTouchPhase.Down);
        clock.SetArea(LockArea.GrownUp); // a page appearing reports the area it is in already
        ms.Now += 50;

        clock.UndoTouch();

        Assert.Equal(10, clock.SecondsLeft);
    }

    [Fact]
    public void Reporting_the_same_area_again_keeps_a_finger_that_is_still_down()
    {
        var ms = new Ms();
        LockClock clock = Unlocked(LockArea.GrownUp, ms);
        Wait(clock, 20);
        clock.Touch(LockTouchPhase.Down);
        clock.SetArea(LockArea.GrownUp);
        ms.Now += 4000; // a long still hold
        clock.UndoTouch();

        Assert.Equal(10, clock.SecondsLeft);
    }

    [Fact]
    public void The_grown_up_modes_flag_for_a_preview_is_reset_on_enter_and_leave()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/GrownUpMode.cs");

        Assert.Contains("_previewOnTop = false", SourceText.BodyOf(source, "Enter"));
        Assert.Contains("_previewOnTop = false", SourceText.BodyOf(source, "Leave"));
    }

    [Fact]
    public void Typing_counts_only_in_a_focused_field_and_the_log_is_debug_only()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/GrownUpTouch.cs");

        Assert.Contains("IsFocused: true", SourceText.BodyOf(source, "TypedIn"));
        Assert.Contains("TypedIn(", SourceText.BodyOf(source, "RegisterTyping"));
        Assert.Contains("[System.Diagnostics.Conditional(\"DEBUG\")]\n\tprivate static void Log", source.Replace("\r\n", "\n"));
    }

    [Fact]
    public void The_ios_watcher_fails_only_when_no_finger_remains_and_attaches_once_per_window()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/Platforms/iOS/SceneDelegate.cs");

        string finish = SourceText.BodyOf(source, "FinishWhenNoFingerRemains");
        Assert.Contains("AllTouches", finish);
        Assert.Contains("UIGestureRecognizerState.Failed", finish);
        Assert.DoesNotContain("Failed", SourceText.BodyOf(source, "TouchesEnded"));
        string watch = SourceText.BodyOf(source, "WatchTouches");
        Assert.Contains("_watchedWindow", watch);
        Assert.Contains("no window", watch);
        Assert.Contains("WatchTouches(", SourceText.BodyOf(source, "ObserveSceneStates"));
    }

    [Fact]
    public void A_lost_pointer_capture_is_an_up_only_when_the_pointer_left_the_screen()
    {
        string hook = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs"), "HookPointer");
        int lost = hook.IndexOf("PointerCaptureLostEvent", StringComparison.Ordinal);

        Assert.True(lost > 0);
        Assert.Contains("IsInContact", hook[lost..]);
        Assert.DoesNotContain("PointerCaptureLostEvent, up", hook);
    }
}
