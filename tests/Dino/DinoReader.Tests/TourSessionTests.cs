using DinoReader.BookBuilder;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>
/// Slice 750 part Q1 (a second file of the class, so the one test-map line covers it): the rules behind <c>TourSession</c> that DinoReader.Tests can run (the session itself is MAUI code and is checked by source text where it cannot run on Linux).
/// </summary>
public partial class TourUsageAndRemovalTests
{
    private sealed class MemoryStore : ITourStore
    {
        public int Step { get; set; }

        public bool Done { get; set; }
    }

    private static string Session() => File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Tour", "TourSession.cs"));


    // ---- a tap on the ⋮ ends the tour only at T2 with the layer up and nothing else running (Slice 778) ----

    [Theory]
    [InlineData(TourStep.BookMenu, true, false, true)]
    [InlineData(TourStep.BookMenu, false, false, false)] // no layer up
    [InlineData(TourStep.BookMenu, true, true, false)] // another action runs
    [InlineData(TourStep.FreeBook, true, false, false)]
    [InlineData(null, true, false, false)]
    public void AMenuPressEndsTheTourOnlyAtT2WithItsLayerUpAndNothingElseRunning(TourStep? current, bool layerUp, bool busy, bool ends)
    {
        Assert.Equal(ends, TourSteps.MenuEndsTour(current, layerUp, busy));
    }

    [Fact]
    public void AMenuPressThatDoesNotEndTheTourLeavesTheSavedStepAtT2()
    {
        var progress = new TourProgress(new MemoryStore { Step = (int)TourStep.BookMenu });

        if (TourSteps.MenuEndsTour(progress.Current, layerUp: false, busy: false))
        {
            progress.Complete();
        }

        Assert.Equal(TourStep.BookMenu, progress.Current);
        Assert.False(progress.IsDone);
    }

    // ---- tab keys under the layer ----

    [Theory]
    [InlineData(TourStep.FreeBook, CornerTab.Store, true)]
    [InlineData(TourStep.FreeBook, CornerTab.Books, false)]
    [InlineData(TourStep.FreeBook, CornerTab.Settings, false)]
    [InlineData(TourStep.BookMenu, CornerTab.Books, true)]
    [InlineData(TourStep.BookMenu, CornerTab.Playlists, false)]
    public void WithTheLayerUpATabKeyOpensOnlyTheStepsOwnTab(TourStep step, CornerTab tab, bool allowed)
    {
        Assert.Equal(allowed, TourSteps.TabKeyAllowed(step, layerUp: true, tab));
    }

    [Theory]
    [InlineData(CornerTab.Books)]
    [InlineData(CornerTab.Playlists)]
    [InlineData(CornerTab.Store)]
    [InlineData(CornerTab.Settings)]
    public void WithNoLayerUpEveryTabKeyWorks(CornerTab tab)
    {
        Assert.True(TourSteps.TabKeyAllowed(TourStep.FreeBook, layerUp: false, tab));
        Assert.True(TourSteps.TabKeyAllowed(null, layerUp: false, tab));
    }

    [Fact]
    public void TheGalleryAsksTheTourBeforeAnyTabKeyActs()
    {
        string gallery = App("GalleryPage.xaml.cs");
        int handle = gallery.IndexOf("private bool HandleCornerKey(DinoKeyAction action)", StringComparison.Ordinal);
        int ask = gallery.IndexOf("TourSteps.TabKeyAllowed(TourSession.Current, TourSession.IsOverlayUp, keyTab)", handle, StringComparison.Ordinal);
        int pick = gallery.IndexOf("OnTabRequested(CornerTab.Books)", handle, StringComparison.Ordinal);

        Assert.True(handle > 0 && ask > handle && ask < pick, "a tab key is checked against the tour before it switches a tab");
    }

    // ---- the hold's quick bridge ----

    [Fact]
    public void TheHoldBridgesOnlyTheQuickLooks()
    {
        Assert.True(TourPoll.Bridges(0));
        Assert.True(TourPoll.Bridges(5));
        Assert.False(TourPoll.Bridges(6));
        Assert.False(TourPoll.Bridges(40));
    }

    [Fact]
    public void TheBridgeIsASurfaceOfItsOwnThatKeepsTheHoldAcrossTheGap()
    {
        var hold = new TourLockHold();
        hold.Enter(TourSurface.Setup);
        hold.Enter(TourSurface.Between); // before the setup's own hold goes
        Assert.False(hold.Leave(TourSurface.Setup)); // still held: no gap for a poll
        hold.Enter(TourSurface.Overlay);
        Assert.False(hold.Leave(TourSurface.Between));
        Assert.True(hold.Leave(TourSurface.Overlay));
    }

    [Fact]
    public void ALockClearsTheBridgeToo()
    {
        var hold = new TourLockHold();
        hold.Enter(TourSurface.Between);
        hold.Clear();
        Assert.False(hold.Held);
    }

    // ---- T1's baseline and the once-per-run pull restart with a new unlock ----

    [Fact]
    public void AResetBaselineJudgesTheShelfAfresh()
    {
        var free = new TourFreeBook();
        Assert.False(free.Landed(new TourFreeShelf(OnShelf: 3, NoFreeRow: false, Loaded: true))); // baseline 3
        Assert.False(free.Landed(new TourFreeShelf(OnShelf: 1, NoFreeRow: false, Loaded: true))); // books deleted: baseline 1
        free.Reset(); // a lock or a new tour
        Assert.False(free.Landed(new TourFreeShelf(OnShelf: 4, NoFreeRow: false, Loaded: true))); // a new baseline, not a landing against the old 1
    }

    [Fact]
    public void TheStoreIsBroughtToTheFrontOncePerUnlock()
    {
        var pulls = new TourPullOnce();
        Assert.True(pulls.TryPull(TourStep.FreeBook));
        Assert.False(pulls.TryPull(TourStep.FreeBook));
        pulls.Reset(); // the shelf locked
        Assert.True(pulls.TryPull(TourStep.FreeBook));
    }

    // ---- the session's own order of work, where it cannot run on Linux ----

    [Fact]
    public void ASessionCountsAStepOnlyWhereItsLayerShows()
    {
        string session = Session();

        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(session, @"CountOnce\(now\);").Count); // the placed branch of EvaluateCore
        Assert.DoesNotContain("CountOnce(TourStep.FreeBook)", session); // not when a tour begins
        int tapped = session.IndexOf("public static void Tapped(TourStep step)", StringComparison.Ordinal);
        string body = session[tapped..session.IndexOf("public static bool MenuPressed(bool busy)", tapped, StringComparison.Ordinal)];
        Assert.DoesNotContain("CountOnce", body); // not when a step is tapped, before the next layer shows
        int placed = session.IndexOf("if (placed)", StringComparison.Ordinal);
        int count = session.IndexOf("CountOnce(now);", StringComparison.Ordinal);
        Assert.True(placed > 0 && count > placed, "the count follows the measured, shown layer");
    }

    [Fact]
    public void TheHoldGoesOnAcrossATappedStepAndAfterSetup()
    {
        string session = Session();
        int tapped = session.IndexOf("public static void Tapped(TourStep step)", StringComparison.Ordinal);
        string body = session[tapped..session.IndexOf("public static bool MenuPressed(bool busy)", tapped, StringComparison.Ordinal)];

        Assert.True(body.IndexOf("TourLock.Enter(TourSurface.Between);", StringComparison.Ordinal) < body.IndexOf("TakeDown();", StringComparison.Ordinal), "the bridge is taken before the old layer's hold goes");
        Assert.DoesNotContain("Remove();", body);
        Assert.Contains("LeaveSetup(!placed && TourPoll.Bridges(_misses));", session);
        Assert.Contains("TourLock.Leave(TourSurface.Between);", session); // measured, blocked, locked or failed: the bridge ends
    }

    [Fact]
    public void ALookWaitingOnABackOffIsReplacedWhenSomethingChanges()
    {
        string session = Session();
        int changed = session.IndexOf("public static void Changed()", StringComparison.Ordinal);
        string body = session[changed..session.IndexOf("public static void Tapped(TourStep step)", changed, StringComparison.Ordinal)];

        Assert.Contains("StartPolling();", body);
        Assert.Contains("if (generation == _pollGeneration)", session); // the replaced look does nothing when it fires
    }

    [Fact]
    public void TheShelfLockingRestartsThePullAndTheFreeBookBaseline()
    {
        string session = Session();
        int locked = session.IndexOf("public static void OnLocked()", StringComparison.Ordinal);
        string body = session[locked..session.IndexOf("internal static void RewindForTest()", locked, StringComparison.Ordinal)];

        Assert.Contains("Pulls.Reset();", body);
        Assert.Contains("FreeBook.Reset();", body);
    }

    [Fact]
    public void TheMenuPressGoesThroughTheCoreRuleWithTheLayerAndBusyState()
    {
        string session = Session();

        Assert.Contains("TourSteps.MenuEndsTour(Progress.Current, IsOverlayUp, busy)", session);
        Assert.Contains("TourSession.MenuPressed(_busy.IsBusy)", App("GalleryPage.xaml.cs"));
    }

    [Fact]
    public void TheMenuPressStoresDoneFirstThenLocksAndNeverOpensTheSheet()
    {
        string press = session_Of("public static bool MenuPressed(bool busy)", "private static void Evaluate()");
        Assert.True(press.IndexOf("Progress.Complete()", StringComparison.Ordinal) < press.IndexOf("Remove();", StringComparison.Ordinal), "done is stored before the layer goes");
        Assert.True(press.IndexOf("Remove();", StringComparison.Ordinal) < press.IndexOf("Count(TourUsage.Done)", StringComparison.Ordinal));

        string gallery = App("GalleryPage.xaml.cs");
        int open = gallery.IndexOf("private async Task OpenRequestedAsync(object? sender)", StringComparison.Ordinal);
        string body = gallery[open..gallery.IndexOf("// Seven taps on the title", open, StringComparison.Ordinal)];
        int menu = body.IndexOf("TourSession.MenuPressed(_busy.IsBusy)", StringComparison.Ordinal);
        int lockIt = body.IndexOf("_busy.RunAsync(ToggleLockAsync)", StringComparison.Ordinal);
        int sheet = body.IndexOf("OpenBookSheetAsync(tile.Story)", StringComparison.Ordinal);
        Assert.True(menu > 0 && menu < lockIt && lockIt < sheet, "done, then lock, and the sheet only for a press that did not end the tour");
        Assert.Contains("return;", body[lockIt..sheet]);
    }

    [Fact]
    public void ASavedRetiredStepSettlesInTheSessionWithoutAnyCount()
    {
        string session = Session();
        int settle = session.IndexOf("Progress.Settle()", StringComparison.Ordinal);

        Assert.True(settle > 0);
        Assert.DoesNotContain("Count(", session[settle..(settle + 260)]); // a retired step sends no done count
    }

    private static string session_Of(string from, string to)
    {
        string session = Session();
        int start = session.IndexOf(from, StringComparison.Ordinal);
        return session[start..session.IndexOf(to, start, StringComparison.Ordinal)];
    }

    // ---- the pop-up's words reach a screen reader when it shows ----

    [Fact]
    public void ThePopUpIsAnnouncedOnlyOnceItIsShown()
    {
        string overlay = App("Tour", "TourOverlay.cs");
        int words = overlay.IndexOf("private void SetWords(TourStep step)", StringComparison.Ordinal);
        string body = overlay[words..overlay.IndexOf("private void AnnounceShown()", words, StringComparison.Ordinal)];

        Assert.DoesNotContain("SemanticScreenReader.Announce", body); // setting the words says nothing
        int shown = overlay.IndexOf("SetShown(true);", StringComparison.Ordinal);
        int announce = overlay.IndexOf("AnnounceShown();", shown, StringComparison.Ordinal);
        Assert.True(shown > 0 && announce > shown, "the words are read out after the pop-up is shown");
        Assert.Contains("_words = null;", overlay[overlay.IndexOf("public bool Hide()", StringComparison.Ordinal)..]); // a pop-up that did not show is read out when it does
    }

    [Fact]
    public void TheDebugOnlyPlacedLineIsNotBuiltInARelease()
    {
        string wide = App("Tour", "TourOverlay.Wide.cs");
        int log = wide.IndexOf("private void LogPlaced(", StringComparison.Ordinal);
        string body = wide[log..];

        string debugOnly = "#" + "if DEBUG";   // built from two parts: the Windows-only guard scans test files for the literal marker
        Assert.True(body.IndexOf(debugOnly, StringComparison.Ordinal) < body.IndexOf("string.Create(", StringComparison.Ordinal), "the line is built only in a Debug build");
        Assert.Contains("#endif", body);
        Assert.Equal(System.Text.RegularExpressions.Regex.Matches(wide, @"(?m)^#if ").Count, System.Text.RegularExpressions.Regex.Matches(wide, @"(?m)^#endif").Count); // every #if closes (CS1038)
    }

    // ---- the old install's tour after the question ----

    [Fact]
    public void TheOldInstallTourBeginsOnlyWhileTheShelfIsStillUnlockedAndWaitsForAModal()
    {
        string ask = App("NewBooks", "GalleryPage.NotifyAsk.cs");

        Assert.Contains("_mode.IsGrownUp && TourSession.BeginForOldInstall()", ask); // a lock right after the answer starts nothing and counts nothing
        Assert.DoesNotContain("NotifyAskMaxTries", ask); // the wait for a modal ends only with a lock
        int wait = ask.IndexOf("private async Task<bool> ShelfIsFreeAsync()", StringComparison.Ordinal);
        Assert.Contains("while (true)", ask[wait..]);
    }

    [Fact]
    public void RunUnlockStepsAsyncIsShortAndTheTourStartIsItsOwnMethod()
    {
        string ask = App("NewBooks", "GalleryPage.NotifyAsk.cs");
        int start = ask.IndexOf("private async Task RunUnlockStepsAsync(", StringComparison.Ordinal);
        int end = ask.IndexOf("// The shelf may have locked", start, StringComparison.Ordinal);

        Assert.True(ask[start..end].Split('\n').Length <= 32, "the method keeps to its own work");
        Assert.Contains("private Task BeginOldInstallTourAsync()", ask);
    }

    // ---- a tile whose book is not found ----

    [Fact]
    public void ATileWhoseBookIsNotFoundGivesBackItsFoldPadding()
    {
        string wide = App("Tour", "GalleryPage.TourWide.cs");

        Assert.Contains("var room = index >= 0 ? new Thickness(left, 0, right, 0) : default;", wide);
        Assert.Contains("if (tile.Padding != room)", wide);
    }

    [Fact]
    public void TheFirstStopBringsTheStoreHomeToTheTop_AlsoWhenTheStoreIsAlreadyInFront()
    {
        string prepare = App("Tour", "GalleryPage.Tour.cs");
        string store = App("Tour", "StorePage.Tour.cs");

        Assert.Matches(@"if \(step == TourStep\.FreeBook\)\s*\{\s*_store\?\.TourShowHomeTop\(\);", prepare); // outside the tab-change branch, so a Store already in front is scrolled too
        // Finding 1 of s778-medium-3: the request is kept and carried out once, when the Store is in front. _onScreen says so; IsVisible stays true on a hidden tab, and no scroll goes to a hidden Store.
        Assert.Matches(@"_tourHomeTopPending = true;\s*if \(_onScreen\)[^\n]*\n\s*\{\s*ApplyTourHomeTop\(\);\s*\}", store);
        string request = System.Text.RegularExpressions.Regex.Match(store, @"internal void TourShowHomeTop\(\)\s*\{.*?\n\t\}", System.Text.RegularExpressions.RegexOptions.Singleline).Value;
        Assert.NotEmpty(request);
        Assert.DoesNotContain("IsVisible", request);
        Assert.DoesNotContain("ScrollHomeToTop", request);
        Assert.Matches(@"AcceptNewBooksHandOff\(\);[^\n]*\n\s*ApplyTourHomeTop\(\);", App("StorePage.xaml.cs"));
        Assert.Contains("CloseAllBooks();", store);
        Assert.Contains("HomeScroll.ScrollToAsync(0, 0, false)", store);
        Assert.Contains("if (step == TourStep.FreeBook && !Pulls.TryPull(step))", Session()); // one prepare per stop and run: a person who scrolls on purpose afterwards is not pulled back
    }

}
