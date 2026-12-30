using DinoReader.BookBuilder;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 701 part D5 and the analytics: the old tip and highlight are gone for good, and each <c>tour_step</c> count has its place, its Worker rule and its row.</summary>
public partial class TourUsageAndRemovalTests
{
    private static string Root => StarterBuilder.RepoRoot();

    private static string App(params string[] path) => File.ReadAllText(Path.Combine([Root, "src", "Dino", "DinoReader.App", .. path]));

    [Fact]
    public void TheWorkerListsExactlyTheTourNamesTheAppCanSend()
    {
        string lists = File.ReadAllText(Path.Combine(Root, "worker", "events", "lists.ts"));
        string quoted = string.Join(", ", TourUsage.All.Select(name => $"\"{name}\""));

        Assert.Contains($"TOUR_STEPS = [{quoted}] as const;", lists);
        Assert.Contains("  tour_step: { sources: [NO_BOOK], detail: detailIn(TOUR_STEPS) }", File.ReadAllText(Path.Combine(Root, "worker", "events", "dino.ts")));
    }

    [Fact]
    public void TheEventsCatalogueHasARowForTourStep()
    {
        string events = File.ReadAllText(Path.Combine(Root, "docs", "analytics", "events.md"));

        Assert.Contains("| `tour_step` |", events);
        foreach (string name in TourUsage.All)
        {
            Assert.Contains($"`{name}`", events[events.IndexOf("| `tour_step` |", StringComparison.Ordinal)..]);
        }
    }

    [Fact]
    public void EveryStepIsCountedWhenItIsReachedAndDoneWhenTheLockEndsTheTour()
    {
        string session = App("Tour", "TourSession.cs");

        Assert.Contains("RecordGeneral(UsageEventName.TourStep, LanguageChoice.Current(), detail)", session);
        Assert.Contains("Count(TourSteps.NameOf(step))", session); // a step reached
        Assert.Contains("Count(TourUsage.Done)", session); // the tour ending
        int menuPressed = session.IndexOf("public static bool MenuPressed(bool busy)", StringComparison.Ordinal);
        string body = session[menuPressed..session.IndexOf("private static void Evaluate()", menuPressed, StringComparison.Ordinal)];
        Assert.True(body.IndexOf("Progress.Complete()", StringComparison.Ordinal) < body.IndexOf("Remove();", StringComparison.Ordinal), "done is stored before the layer goes");
        Assert.True(body.IndexOf("Progress.Complete()", StringComparison.Ordinal) < body.IndexOf("TourLock.ReleaseAll();", StringComparison.Ordinal), "done is stored before the hold goes");
        Assert.True(body.IndexOf("Progress.Complete()", StringComparison.Ordinal) < body.IndexOf("Count(TourUsage.Done)", StringComparison.Ordinal), "done is stored before it is counted");
    }

    [Fact]
    public void TheMenuTapEndsTheTourBeforeTheShelfLocks()
    {
        string gallery = App("GalleryPage.xaml.cs");
        int end = gallery.IndexOf("TourSession.MenuPressed(_busy.IsBusy)", StringComparison.Ordinal);
        int lockNow = gallery.IndexOf("_busy.RunAsync(ToggleLockAsync)", end, StringComparison.Ordinal);

        Assert.True(end > 0 && lockNow > end, "the tour ends (done stored, layer and hold gone) and only then the lock is toggled");
    }

    [Fact]
    public void TheTourCountsTapsOnItsTargetsAsTheOtherPressesAreCounted_NoNewControlName()
    {
        Assert.Contains("UiUsage.Tap(UiControls.Book)", App("Tour", "StorePage.Tour.cs")); // T1
        string gallery = App("GalleryPage.xaml.cs");
        int more = gallery.IndexOf("UiUsage.Tap(UiControls.BookMore)", StringComparison.Ordinal); // T2
        Assert.True(more > 0 && more < gallery.IndexOf("TourSession.MenuPressed(_busy.IsBusy)", more, StringComparison.Ordinal), "the ⋮ press is counted before the tour ends");
    }

    [Fact]
    public void TheOldTipAndHighlightAreGone()
    {
        string[] gone = ["ShelfMenuTip", "ShelfMenuTipRule", "OnboardingShelfHighlight", "ShelfTipHook"];
        foreach (string file in Directory.EnumerateFiles(Path.Combine(Root, "src", "Dino"), "*.cs", SearchOption.AllDirectories))
        {
            string text = File.ReadAllText(file);
            foreach (string word in gone)
            {
                Assert.DoesNotContain(word, text);
            }
        }

        Assert.Empty(Directory.GetFiles(Path.Combine(Root, "src", "Dino", "DinoReader.App", "Resources", "Strings", "Features"), "ShelfMenuTip*"));
    }

    [Fact]
    public void SetupEndsInTheStoreWhereTheTourBegins()
    {
        string route = App("OnboardingSteps.Route.cs");

        Assert.Contains("TourSession.BeginAfterSetup()", route);
        Assert.Contains("mode.SelectTab(CornerTab.Store)", route);
        Assert.Contains("TourSession.EnterSetup()", route);
    }

    [Fact]
    public void EscAndBackDoNothingWhileTheLayerIsUp()
    {
        string gallery = App("GalleryPage.xaml.cs");
        int back = gallery.IndexOf("protected override bool OnBackButtonPressed()", StringComparison.Ordinal);

        Assert.Contains("TourSession.IsOverlayUp", gallery[back..(back + 400)]);
    }

    [Fact]
    public void TheLayerStandsOnlyAfterATargetWasMeasuredThisPass()
    {
        string overlay = App("Tour", "TourOverlay.cs");
        string session = App("Tour", "TourSession.cs");

        Assert.Contains("SetShown(false);", overlay[..overlay.IndexOf("public bool IsReady", StringComparison.Ordinal)]); // built with every part hidden
        Assert.Contains("return Hide();", overlay); // nothing measured: hidden
        Assert.Contains("overlay?.Hide();", session); // taken down with the hold
        Assert.Contains("TakeDown(); // no measured target", session);
    }

    [Fact]
    public void TheLayerIsLaidOutWhileItIsDownSoATargetCanBeMeasuredIntoIt()
    {
        string overlay = App("Tour", "TourOverlay.cs");
        string session = App("Tour", "TourSession.cs");

        // A hidden MAUI view is never laid out, so the layer itself is never hidden, only its parts, and it takes no input of its own (the parts keep theirs).
        Assert.DoesNotMatch(@"(?m)^\s*(this\.)?IsVisible\s*=", overlay);
        Assert.Contains("CascadeInputTransparent = false;", overlay);
        Assert.Contains("InputTransparent = true;\r\n\t\tSafeAreaEdges", overlay.ReplaceLineEndings("\r\n"));
        Assert.DoesNotContain("AutomationId = \"TourLayer\"", overlay); // nothing to find while down
        Assert.Contains("public bool IsUp => _ring.IsVisible;", overlay); // "up" still means a ring is on screen

        // A hidden view measures 0: the pop-up is shown before it is measured.
        int show = overlay.IndexOf("_card.IsVisible = true;", StringComparison.Ordinal);
        Assert.True(show >= 0 && show < overlay.IndexOf("_card.Measure(", StringComparison.Ordinal), "the card is visible before it is measured");

        // The layer joins the page before the target is looked for, and a pass that measures nothing leaves it there.
        int attach = session.IndexOf("TourOverlay layer = Overlay(host);", StringComparison.Ordinal);
        Assert.True(attach >= 0 && attach < session.IndexOf("host.TargetOf(now)", StringComparison.Ordinal), "the layer is attached before the target is asked for");
        int takeDown = session.IndexOf("private static void TakeDown()", StringComparison.Ordinal);
        Assert.True(takeDown >= 0, "there is a way to take the ring down without leaving the page");
        Assert.DoesNotContain("Children.Remove", session[takeDown..session.IndexOf("private static void Remove()", StringComparison.Ordinal)]);
    }

    [Fact]
    public void TheLockStopAndItsTimeChipAreGoneFromTheTourCode()
    {
        foreach (string file in Directory.EnumerateFiles(Path.Combine(Root, "src", "Dino", "DinoReader.App", "Tour"), "*.cs"))
        {
            string text = File.ReadAllText(file);
            Assert.DoesNotContain("ChipOver", text);
            Assert.DoesNotContain("TourChip", text);
            Assert.DoesNotContain("ChipLocksIn", text);
            Assert.DoesNotContain("TourStep.Playlists", text);
            Assert.DoesNotContain("TourStep.Settings", text);
            Assert.DoesNotContain("TourStep.Lock", text);
        }
    }

    [Fact]
    public void TheFreeBooksStopHasNoBookTitleIdOrCountOfItsOwn_ItFollowsTheLiveList()
    {
        foreach (string name in new[] { "StorePage.Tour.cs", "StorePage.TourHome.cs", "TourSession.cs", "GalleryPage.Tour.cs" })
        {
            string text = File.ReadAllText(Path.Combine(Root, "src", "Dino", "DinoReader.App", "Tour", name));
            Assert.DoesNotMatch(@"[0-9a-f]{32}", text); // no book id
            Assert.DoesNotMatch(@"(?i)little red hen|three little pigs|gingerbread|goldilocks|tortoise|lion and the mouse", text); // no book title
            Assert.DoesNotMatch(@"Count\([^)]*IsFree[^)]*\)+\s*(==|!=|>=|<=|>|<)\s*\d", text); // no fixed number of free books
        }
    }

    [Fact]
    public void TheDotsRingIsMeasuredFromTheWhiteCircle()
    {
        string overlay = App("Tour", "TourOverlay.cs");

        Assert.Contains("return overlay.MoreFace;", App("TileOverlay.xaml.cs"));
        Assert.Contains("rect = step == TourStep.BookMenu ? RoundTheFace(rect, target) : rect;", overlay);
        Assert.Contains("TourGeometry.CentredWithin(", overlay);
    }

    [Fact]
    public void TheFreeRowKeepsRoomUnderTheBadgesWithoutMovingTheRowsBelow()
    {
        string home = App("Store", "StorePage.Home.cs");

        Assert.Contains("freeRow.Padding = new Thickness(0, 0, 0, TourGeometry.FreeRowRoomBelow);", home);
        Assert.Contains("freeRow.Margin = new Thickness(0, 0, 0, -TourGeometry.FreeRowRoomBelow);", home);
    }

    // Slice 701 part E: the five steps and done are counted by the one session every window shares, so Windows and an open foldable count as a phone does; the wide halves of the tour count nothing themselves.
    [Fact]
    public void TheStepsAreCountedOnWindowsAndAnOpenFoldableAsOnAPhone()
    {
        string folder = Path.Combine(Root, "src", "Dino", "DinoReader.App", "Tour");
        string session = App("Tour", "TourSession.cs");

        Assert.Contains("CountOnce(now);", session);
        foreach (string word in new[] { "WINDOWS", "IsWindows", "FoldState", "TourLook", "DevicePlatform" })
        {
            Assert.DoesNotContain(word, session);
        }

        foreach (string file in Directory.GetFiles(folder, "*.cs").Where(f => Path.GetFileName(f) != "TourSession.cs"))
        {
            Assert.DoesNotContain("UsageEventName.TourStep", File.ReadAllText(file));
        }
    }

    [Fact]
    public void TheNarrowRailKeepsTheMenusOwnButtonsAndTheirIds()
    {
        string stacked = App("Tour", "CornerTabs.Stacked.cs");

        Assert.Contains("item.Add(_hits[i], 0, 0);", stacked); // the bar's and the rail's own buttons: counted once, the same AutomationIds, the tour's step moves on
        Assert.DoesNotContain("AutomationId =", stacked);
        Assert.DoesNotContain("NewHit(", stacked);
    }

    [Fact]
    public void EveryBreakOffFindsTheLayerAndTheHoldGone()
    {
        string session = App("Tour", "TourSession.cs");

        Assert.Contains("public static void Detach(TourHost host)", session); // the page leaves
        Assert.Contains("public static void OnLocked()", session); // the shelf locks
        Assert.Contains("DinoFallbacks.Report(FallbackArea.Ui, FallbackReason.TapFailed);", session); // an exception in the layer is reported and the layer goes down
        Assert.Contains("TourLock.Leave(TourSurface.Overlay);", session);
        Assert.Contains("mode.PropertyChanged +=", session); // the unlock renews the hold, the lock releases it
    }

    // Slice 701 part F: old-app users.

    [Fact]
    public void TheFirstUnlockAsksFirstAndBeginsTheTourOnlyAfterAnAnswer()
    {
        string ask = App("NewBooks", "GalleryPage.NotifyAsk.cs");

        int question = ask.IndexOf("!await ShowNotifyAskAsync()", StringComparison.Ordinal);
        int tour = ask.IndexOf("TourSession.BeginForOldInstall()", StringComparison.Ordinal);
        Assert.True(question > 0 && tour > question, "the tour begins after the question, and a question closed by a lock (false) returns before it");
        Assert.Contains("TourSession.NeverStarted", ask); // an install that ran the new setup has a saved step or a done tour: no second question or tour
    }

    // Slice 701 merge review 1: without the question no page closes, so only this call gets an open foldable the tour's narrow rail (part E).
    [Fact]
    public void TheOldInstallTourAsksForTheShelfsChromeWhenItBegins()
    {
        string ask = App("NewBooks", "GalleryPage.NotifyAsk.cs");

        Assert.Matches(@"InvokeOnMainThreadAsync\(\(\) =>\s*\{\s*if \(_mode\.IsGrownUp && TourSession\.BeginForOldInstall\(\)\)\s*\{\s*ApplyShape\(\);", ask);
    }

    [Fact]
    public void AnOldInstallBeginsTheTourOnceAndCountsItsFirstStepOnlyWhenItsLayerShows()
    {
        string session = App("Tour", "TourSession.cs");

        Assert.Contains("if (!Progress.NeverStarted || !Progress.Begin())", session);
        Assert.DoesNotContain("CountOnce(TourStep.FreeBook);", session); // Slice 750 Q1: T1 is counted by the pass that shows its layer (CountOnce(now)), never when the tour begins
    }

    [Fact]
    public void ASkippedFirstRunMarksTheTourDoneUnlessItBeganAndTheTourFlowsOptInWithReset()
    {
        string app = App("App.xaml.cs");

        Assert.Equal(2, app.Split("Testing.TourHook.MarkDoneUnlessStarted();").Length - 1); // both skip-first-run routes
        Assert.Contains("new TourProgress(store).NeverStarted", App("Testing", "TourHook.cs"));
        string flow = File.ReadAllText(Path.Combine(Root, ".maestro", "dino", "notify-ask-unlock.yaml"));
        Assert.Contains("mode: reset", flow);
        Assert.Contains("id: TourCard", flow);
        Assert.Contains("mode=reset", File.ReadAllText(Path.Combine(Root, ".maestro", "dino", "ios-notify-ask-unlock.yaml")));
    }
}
