using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 826 part G: when the page after the update is due (<see cref="LockWaysUpdateRule"/>), its place first in the unlock queue, its counts (<c>lock_ways_page</c> and <c>lock_method_set</c> with <c>update</c>), and what the MAUI files must keep
/// (read as source, since this project does not build the app).
/// </summary>
public sealed class LockWaysUpdateTests
{
    private static readonly string Root = StarterBuilder.RepoRoot();

    private static string App(params string[] parts) => File.ReadAllText(Path.Combine([Root, "src", "Dino", "DinoReader.App", .. parts]));

    private static LockWaysUpdateFacts OldInstall() => new(FirstRunNeeded: false, SetupPending: false, TourRunning: false, WaysSaved: false);

    private static Func<UnlockQueueStep, bool> Ready(params UnlockQueueStep[] ready) => step => ready.Contains(step);

    // ---- When it is due ------------------------------------------------------------------------------------------------------------

    [Fact]
    public void An_install_that_finished_setup_and_never_saved_ways_is_due()
    {
        Assert.True(LockWaysUpdateRule.IsDue(OldInstall()));
    }

    [Fact]
    public void It_is_not_due_while_the_first_run_or_a_setup_step_is_still_to_do()
    {
        Assert.False(LockWaysUpdateRule.IsDue(OldInstall() with { FirstRunNeeded = true }));
        Assert.False(LockWaysUpdateRule.IsDue(OldInstall() with { SetupPending = true }));
    }

    [Fact]
    public void It_is_not_due_while_the_tour_is_running()
    {
        Assert.False(LockWaysUpdateRule.IsDue(OldInstall() with { TourRunning = true }));
    }

    [Fact]
    public void A_new_install_that_passed_the_setup_step_has_saved_ways_and_never_sees_it()
    {
        Assert.False(LockWaysUpdateRule.IsDue(OldInstall() with { WaysSaved = true }));
    }

    [Fact]
    public void Leaving_without_Continue_saves_nothing_so_it_is_due_again_at_the_next_unlock()
    {
        // The page saves only at Continue (saveAtOnce: false); a left page leaves the facts as they were.
        LockWaysUpdateFacts before = OldInstall();
        LockWaysUpdateFacts afterLeaving = before;

        Assert.True(LockWaysUpdateRule.IsDue(before));
        Assert.True(LockWaysUpdateRule.IsDue(afterLeaving));
        Assert.False(LockWaysUpdateRule.IsDue(afterLeaving with { WaysSaved = true })); // after Continue it is never due again
    }

    // ---- The queue ------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void The_page_takes_the_unlock_and_the_notifications_question_and_the_tour_wait_for_the_next_one()
    {
        var queue = new UnlockQueue();
        var ready = Ready(UnlockQueueStep.ChooseWays, UnlockQueueStep.NotifyAsk, UnlockQueueStep.Message, UnlockQueueStep.RateCard);

        Assert.True(queue.TryTake(UnlockQueueStep.ChooseWays, ready));
        Assert.False(queue.TryTake(UnlockQueueStep.NotifyAsk, ready)); // never two of our pages after one unlock
        Assert.False(queue.TryTake(UnlockQueueStep.Message, ready));
        Assert.False(queue.TryTake(UnlockQueueStep.RateCard, ready));
    }

    [Fact]
    public void After_Continue_the_next_unlock_gives_its_place_to_the_notifications_question()
    {
        var queue = new UnlockQueue();
        queue.BeginUnlock();
        Assert.True(queue.TryTake(UnlockQueueStep.ChooseWays, Ready(UnlockQueueStep.ChooseWays, UnlockQueueStep.NotifyAsk)));

        queue.BeginUnlock();
        var ready = Ready(UnlockQueueStep.NotifyAsk, UnlockQueueStep.RateCard); // ways saved: the page is not ready any more
        Assert.False(queue.TryTake(UnlockQueueStep.ChooseWays, ready));
        Assert.True(queue.TryTake(UnlockQueueStep.NotifyAsk, ready));
    }

    [Fact]
    public void After_leaving_the_page_it_is_first_again_at_the_next_unlock()
    {
        var queue = new UnlockQueue();
        var ready = Ready(UnlockQueueStep.ChooseWays, UnlockQueueStep.NotifyAsk);
        Assert.True(queue.TryTake(UnlockQueueStep.ChooseWays, ready));

        queue.BeginUnlock();
        Assert.False(queue.TryTake(UnlockQueueStep.NotifyAsk, ready));
        Assert.True(queue.TryTake(UnlockQueueStep.ChooseWays, ready));
    }

    [Fact]
    public void The_host_makes_the_step_ready_only_on_the_shelf_and_the_gallery_takes_it_before_every_other_step()
    {
        string host = App("UnlockQueueHost.cs");
        Assert.Contains("UnlockQueueStep.ChooseWays => ChooseWaysReady()", host);
        Assert.Contains("GalleryShowing && !SuppressedForTest() && LockWaysUpdateRule.IsDue", host);
        Assert.Contains("LockWaysStore.Read() is not null", host);

        string gallery = App("NewBooks", "GalleryPage.NotifyAsk.cs");
        int chooseWays = gallery.IndexOf("TryTake(UnlockQueueStep.ChooseWays)", StringComparison.Ordinal);
        Assert.True(chooseWays > 0);
        Assert.True(chooseWays < gallery.IndexOf("TryTake(UnlockQueueStep.NotifyAsk)", StringComparison.Ordinal));
        Assert.Contains("ShelfIsFreeAsync()", gallery[chooseWays..]);
        Assert.Contains("page.Leave()", gallery); // a lock closes the page and calls ForgetUnlock first
    }

    [Fact]
    public void A_lock_that_closes_while_the_page_is_made_or_while_Make_a_passcode_is_over_it_leaves_no_page_up()
    {
        string gallery = App("NewBooks", "GalleryPage.NotifyAsk.cs");
        int subscribed = gallery.IndexOf("_mode.PropertyChanged += CloseOnLock;", gallery.IndexOf("ShowChooseWaysAsync()", StringComparison.Ordinal), StringComparison.Ordinal);
        int push = gallery.IndexOf("PushModalAsync(page)", subscribed, StringComparison.Ordinal);
        Assert.True(subscribed > 0 && push > subscribed);
        Assert.Contains("!_mode.IsGrownUp", gallery[subscribed..push]); // checked after subscribing: a lock before the push is not lost
        Assert.Contains("ClosePageAsync(page)", gallery);
        string close = gallery[gallery.IndexOf("Task ClosePageAsync", StringComparison.Ordinal)..];
        Assert.Contains("ModalStack.LastOrDefault() == page", close); // the page is popped only when it is on top; the passcode page above it closes itself first
        Assert.Contains("ChooseWaysCloseTries", close);
    }

    // ---- The counts -----------------------------------------------------------------------------------------------------------------

    [Fact]
    public void The_page_counts_shown_continue_and_left_each_with_the_update_place()
    {
        var counted = new List<(string Name, string Detail)>();
        var events = new LockWaysEvents((name, detail) => counted.Add((name, detail)));

        events.Page(LockWaysWhere.Update, LockWaysEnd.Shown);
        events.Page(LockWaysWhere.Update, LockWaysEnd.Continue);
        events.Page(LockWaysWhere.Update, LockWaysEnd.Left);

        Assert.Equal(
            [("lock_ways_page", "update:shown"), ("lock_ways_page", "update:continue"), ("lock_ways_page", "update:left")],
            counted);
    }

    [Fact]
    public void Continue_counts_lock_method_set_with_the_update_place_and_no_passcode()
    {
        var counted = new List<(string Name, string Detail)>();
        var events = new LockWaysEvents((name, detail) => counted.Add((name, detail)));

        events.MethodSet(LockWays.AllOn, LockWaysWhere.Update);

        Assert.Equal([("lock_method_set", "face-passcode-sum:face:update")], counted);
        Assert.DoesNotMatch(@"\d", counted[0].Detail);
    }

    [Fact]
    public void The_Worker_lists_already_hold_the_update_words()
    {
        string worker = File.ReadAllText(Path.Combine(Root, "worker", "events", "dino.ts"));
        Assert.Contains("const LOCK_WAYS_WHERES = [\"setup\", \"update\", \"settings\"]", worker);
        Assert.Contains("lock_ways_page: { sources: [NO_BOOK], detail: pairDetail(LOCK_WAYS_WHERES, LOCK_WAYS_ENDS) }", worker);
        Assert.Contains("lock_method_set:", worker);
    }

    [Fact]
    public void The_page_counts_each_end_once_and_its_Continue_and_the_session_save_once()
    {
        string page = App("Lock", "LockWaysUpdatePage.cs");
        Assert.Contains("_events.Page(LockWaysWhere.Update, LockWaysEnd.Shown)", page);
        Assert.Contains("if (_ended.TrySetResult(saved))", page); // continue and left are counted only by the call that ended it
        Assert.Contains("saved ? LockWaysEnd.Continue : LockWaysEnd.Left", page);
        Assert.Contains("UiUsage.Press(new CoralButton", page); // the tap is counted
        Assert.Contains("LockWaysWhere.Update, saveAtOnce: false, firstShown: true", page); // the session saves and counts lock_method_set (update) only at Continue
        Assert.Contains("PasscodeWhere.Update", page); // Make a passcode: passcode_shown and passcode_set with update, no step bar (no step given)
        Assert.DoesNotContain("step:", page);
        Assert.Contains("extraWarning: AppResources.LockWays_ChangeAnyTime", page); // the board's last sentence, "You can change this any time in Settings."
        Assert.Contains("_session.ContinueAsync()", page); // no iPhone sum before the box: beforeFaceBox stays null, they just passed it
    }

    // ---- The page's rules -----------------------------------------------------------------------------------------------------------

    [Fact]
    public void The_page_has_a_heading_for_a_screen_reader_reads_the_ways_once_and_cannot_continue_twice()
    {
        string page = App("Lock", "LockWaysUpdatePage.cs");
        Assert.Contains("SemanticProperties.SetHeadingLevel(heading, SemanticHeadingLevel.Level1)", page);
        Assert.Contains("if (!_loaded)", page); // Make a passcode coming back raises OnAppearing again: the ways are not read again
        Assert.Contains("_continueBusy.RunAsync", page);
        Assert.Contains("!_session.Working", page);
        Assert.Contains("OnBackButtonPressed", page);
        Assert.Contains("FlowDirection = UiFlow.ForText(title)", page); // the words read right to left, the layout never mirrors
    }

    [Fact]
    public void Esc_on_Windows_leaves_the_page_since_it_answers_the_keyboard_itself()
    {
        string page = App("Lock", "LockWaysUpdatePage.cs");
        Assert.Contains("ContentPage, IDinoKeyTarget", page); // a modal page that is no key target gets no Back from Esc
        Assert.Contains("DinoScreen IDinoKeyTarget.Screen => DinoScreen.Other", page);
        Assert.Contains("if (action != DinoKeyAction.Back)", page);
        Assert.Equal(DinoKeyAction.Back, DinoKeyMap.Resolve(DinoKey.Escape, DinoScreen.Other, textFieldFocused: false, keyDown: true));
    }

    // ---- The test hooks -------------------------------------------------------------------------------------------------------------

    [Fact]
    public void The_queue_reads_the_test_switch_only_in_Debug_and_test_builds()
    {
        string host = App("UnlockQueueHost.cs");
        int at = host.IndexOf("LockWaysUpdateSuppress", StringComparison.Ordinal);
        Assert.True(at > 0);
        Assert.Equal(1, Count(host, "LockWaysUpdateSuppress"));
        Assert.Contains("#if DEBUG || DINO_TEST_BOOKS", host[..at]);
        Assert.Contains("#else", host[at..]);
    }

    [Fact]
    public void Skipping_the_first_run_suppresses_the_page_and_seed_old_install_lifts_it()
    {
        string app = App("App.xaml.cs");
        Assert.Equal(2, Count(app, "Testing.LockWaysUpdateSuppress.Set(true)")); // CompleteFirstRun and ClearPendingOnboarding, next to TourHook.MarkDoneUnlessStarted

        string hook = App("Testing", "DinoTestCommands.SeedOldInstall.cs");
        Assert.StartsWith("#if DEBUG || DINO_TEST_BOOKS", hook);
        Assert.Contains("SeedOldInstallName = \"seed-old-install\"", hook);
        Assert.Contains("LockWaysUpdateSuppress.Set(skip)", hook);
        Assert.Contains("LockWaysStore.Clear()", hook);
        Assert.Contains("SeedModeSkip = \"skip\"", hook);
        Assert.Contains("RunSeedOldInstallRequest(name, get)", App("Testing", "DinoTestCommands.LockWays.cs")); // reached by the launch argument, the iOS address and Windows' passcode.request
        Assert.DoesNotContain("LockWaysStore.Save", hook); // the flows clear ways with lock-ways on=none: suppressing is never done by saving ways
    }

    [Fact]
    public void Every_language_has_the_two_new_words()
    {
        // The 21 language files and the English one, named one by one (this test lists no folder).
        string[] codes = ["ar", "da", "de", "es", "fa", "fi", "fr", "hi", "it", "ja", "ko", "nb", "nl", "pl", "pt", "ro", "ru", "sv", "tr", "uk", "zh"];
        string[] names = ["LockWays.resx", .. codes.Select(code => $"LockWays.{code}.resx")];
        Assert.Equal(22, names.Length);
        foreach (string name in names)
        {
            string text = File.ReadAllText(Path.Combine(Root, "src", "Dino", "DinoReader.App", "Resources", "Strings", "Features", name));
            Assert.Contains("name=\"LockWays_UpdateTitle\"", text);
            Assert.Contains("name=\"LockWays_UpdateIntro\"", text);
        }
    }

    private static int Count(string text, string word) => text.Split(word).Length - 1;
}
