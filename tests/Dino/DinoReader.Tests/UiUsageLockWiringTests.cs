using System.Text.RegularExpressions;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>
/// Slice 774 part A: the wiring of the visit rule (the pure rule is in <see cref="LockVisitTests"/>). The pages and platform heads are MAUI, UIKit and WinUI code this test project does not build, so their source is read.
/// The class name starts with <c>UiUsage</c> so the test map runs it with the other source scanners.
/// </summary>
public sealed class UiUsageLockWiringTests
{
    private static readonly string[] DeletedNames =
    [
        "LockClock", "LockTapRules", "LockTimer", "LockHolds", "GrownUpTouch", "TourLockHold", "TourLock.", "SetTotalSeconds", "UseRealTimes",
        "CountdownChanged", "Lock_Countdown", "Lock_TapToLock", "Lock_LockedAgain", "Playlists_UnlockedCountdown", "IosTouchWatcher", "lock-seconds",
        "GrownUpTap", "_reorder.Activity", "Activity?.Invoke", // review 1 #1 (s774a-high.md): the page still subscribed to a member the slice deleted
    ];

    [Fact]
    public void Nothing_of_the_old_timers_the_touch_watchers_or_their_holds_is_left_in_the_app()
    {
        string app = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino");
        string[] files = Directory.EnumerateFiles(app, "*.*", SearchOption.AllDirectories)
            .Where(f => (f.EndsWith(".cs") || f.EndsWith(".resx") || f.EndsWith(".xaml")) && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToArray();

        foreach (string name in DeletedNames)
        {
            string[] found = files.Where(f => File.ReadAllText(f).Contains(name, StringComparison.Ordinal)).Select(Path.GetFileName).ToArray()!;
            Assert.True(found.Length == 0, $"{name} is still in {string.Join(", ", found)}");
        }
    }

    [Fact]
    public void The_grown_up_mode_has_no_clock_and_counts_through_the_visit_rule()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/GrownUpMode.cs");

        Assert.Contains("new(UiUsage.LockClosed)", source);
        Assert.Contains("Visit.Close(detail)", source);
        Assert.DoesNotContain("Tick", source);
        Assert.DoesNotContain("Stopwatch", source);
    }

    [Fact]
    public void The_gallery_asks_the_rule_before_telling_a_lock_and_tells_a_waiting_one_when_it_appears()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/GalleryPage.xaml.cs");

        Assert.Contains("ShelfLockRules.TellsNow(detail)", SourceText.BodyOf(source, "OnLocked"));
        Assert.Contains("ShowPendingLockMessage()", SourceText.BodyOf(source, "OnAppearingAsync"));
    }

    [Fact]
    public void Store_sheets_are_inside_the_guard_and_websites_are_not()
    {
        string store = SourceText.Read("src/Dino/DinoReader.App/StorePage.xaml.cs");
        string settings = SourceText.Read("src/Dino/DinoReader.App/SettingsPage.cs");
        string purchases = SourceText.Read("src/Dino/DinoReader.App/Purchases/BookPurchases.cs");

        Assert.Contains("_external.RunSheetAsync(_client.Sales.Purchases.ManageSubscriptionAsync)", store);
        Assert.Contains("_external.RunSheetAsync(_client.Sales.Purchases.RedeemCodeAsync)", store);
        Assert.Contains("external.RunSheetAsync(Sales.Purchases.ManageSubscriptionAsync)", settings);
        Assert.Contains("external.RunSheetAsync(purchases.RedeemCodeAsync)", settings);
        Assert.Contains("VisitGuard.Begin(\"purchase\")", purchases);
        Assert.DoesNotContain("_external.RunAsync(() => Launcher.Default", store); // Terms and Privacy are websites: they lock
    }

    [Fact]
    public void The_camera_and_file_picker_keep_the_two_minute_away_rule_and_a_sheet_is_not_one_of_them()
    {
        string guard = SourceText.Read("src/Dino/DinoReader.App/ExternalActivityGuard.cs");
        string app = SourceText.Read("src/Dino/DinoReader.App/App.xaml.cs");

        Assert.Contains("RunCoreAsync(work, sheet: false)", guard);
        string stopped = SourceText.BodyOf(app, "OnStopped");
        Assert.True(stopped.IndexOf("Visit.IsGuarded", StringComparison.Ordinal) < stopped.IndexOf("external.IsActive", StringComparison.Ordinal), "a store sheet is checked before the picker's 2-minute rule");
        Assert.Contains("AwayTracker", SourceText.Read("src/Dino/DinoReader.Core/AwayTracker.cs"));
    }

    [Fact]
    public void A_story_opened_to_read_locks_and_a_preview_or_recording_does_not()
    {
        string actions = SourceText.Read("src/Dino/DinoReader.App/StoryActions.cs");
        string preview = SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Preview.cs");
        string recording = SourceText.Read("src/Dino/DinoReader.App/RecordingAudio.cs");

        Assert.Contains("mode.Lock(LockCloseDetail.Story)", SourceText.BodyOf(actions, "ReadAsync"));
        Assert.DoesNotContain("LockCloseDetail.Story", preview);
        Assert.DoesNotContain("_actions.ReadAsync", preview); // a preview page is its own ReadingPage and returns to the book page
        Assert.DoesNotContain("VisitGuard", recording);
        Assert.DoesNotContain("Visit.", recording);
    }

    [Fact]
    public void The_rate_card_waiting_for_its_tap_is_not_inside_the_guard_only_the_stores_own_sheet_is()
    {
        string host = SourceText.Read("src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs");

        int result = host.IndexOf("await page.Result;", StringComparison.Ordinal);
        int guard = host.IndexOf("VisitGuard.WhileAsync(\"rate-reminder\"", StringComparison.Ordinal);
        Assert.True(result > 0 && guard > result, "the guard starts after the card was answered (review 1 #2, s774a-high.md): Home during the card must lock");
        Assert.Contains("OpenStoreAsync(page, chosen", host[guard..]);
    }

    [Fact]
    public void The_gate_lets_an_open_visit_through_on_every_path()
    {
        string gate = SourceText.Read("src/Dino/DinoReader.App/GrownUpGate.cs");

        Assert.Contains("GrownUpGate(GrownUpMode mode)", gate);
        string request = SourceText.BodyOf(gate, "RequestAsync");
        Assert.True(request.IndexOf("mode.IsGrownUp", StringComparison.Ordinal) < request.IndexOf("new GatePage", StringComparison.Ordinal), "the gate shows nothing while unlocked");
        Assert.Contains("new GatePage(ScreenReader.IsOn(), origin)", request);
    }

    // Slice 774 B4: every place that opens the gate says which one it is. Store, Settings and Playlists have no gate of their own: a tap on a faded tab only points at the lock.
    [Theory]
    [InlineData("GalleryPage.xaml.cs", "GateOrigin.Lock")]
    [InlineData("Reading/PlaylistScreen.cs", "GateOrigin.Lock")]
    [InlineData("GalleryPage.ShelfPreview.cs", "GateOrigin.PreviewEnd")]
    [InlineData("UpdatePage.cs", "GateOrigin.Other")]
    [InlineData("SonosLinkPage.xaml.cs", "GateOrigin.Other")]
    [InlineData("NewBooks/NewBooksFlow.cs", "GateOrigin.Other")]
    public void Every_caller_of_the_gate_says_where_it_was_opened_from(string file, string origin)
    {
        string source = SourceText.Read($"src/Dino/DinoReader.App/{file}");

        Match call = Assert.Single(Regex.Matches(source, @"\b_?gate\.RequestAsync\(([^)]*)\)"));
        Assert.EndsWith($", {origin}", call.Groups[1].Value);
    }

    [Fact]
    public void No_other_file_opens_the_gate()
    {
        string app = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        string[] callers = Directory.EnumerateFiles(app, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && Regex.IsMatch(File.ReadAllText(f), @"\b_?gate\.RequestAsync\("))
            .Select(Path.GetFileName).Order(StringComparer.Ordinal).ToArray()!;

        Assert.Equal(["GalleryPage.ShelfPreview.cs", "GalleryPage.xaml.cs", "NewBooksFlow.cs", "PlaylistScreen.cs", "SonosLinkPage.xaml.cs", "UpdatePage.cs"], callers);
    }

    [Fact]
    public void The_lock_taps_and_the_background_each_close_with_their_own_detail()
    {
        Assert.Contains("_mode.Lock(LockCloseDetail.Tap)", SourceText.Read("src/Dino/DinoReader.App/GalleryPage.xaml.cs"));
        Assert.Contains("_grownUp.Lock(LockCloseDetail.Tap)", SourceText.Read("src/Dino/DinoReader.App/Reading/PlaylistScreen.cs"));
        Assert.Contains("CloseVisit(LockCloseDetail.Background)", SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/GrownUpMode.cs"), "Leave"));
    }
}
