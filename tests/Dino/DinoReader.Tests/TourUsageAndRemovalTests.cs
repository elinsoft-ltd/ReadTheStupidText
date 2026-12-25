using DinoReader.BookBuilder;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 701 part D5 and the analytics: the old tip and highlight are gone for good, and each <c>tour_step</c> count has its place, its Worker rule and its row.</summary>
public class TourUsageAndRemovalTests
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
        int lockPressed = session.IndexOf("public static void LockPressed()", StringComparison.Ordinal);
        string body = session[lockPressed..session.IndexOf("private static void Evaluate()", lockPressed, StringComparison.Ordinal)];
        Assert.True(body.IndexOf("Remove();", StringComparison.Ordinal) < body.IndexOf("Progress.Complete()", StringComparison.Ordinal), "the layer goes before done is stored");
        Assert.True(body.IndexOf("TourLock.ReleaseAll();", StringComparison.Ordinal) < body.IndexOf("Progress.Complete()", StringComparison.Ordinal), "the hold goes before done is stored");
        Assert.True(body.IndexOf("Progress.Complete()", StringComparison.Ordinal) < body.IndexOf("Count(TourUsage.Done)", StringComparison.Ordinal), "done is stored before it is counted");
    }

    [Fact]
    public void TheLockTapEndsTheTourBeforeTheShelfLocks()
    {
        string gallery = App("GalleryPage.xaml.cs");
        int end = gallery.IndexOf("TourSession.LockPressed();", StringComparison.Ordinal);
        int lockNow = gallery.IndexOf("_busy.RunAsync(ToggleLockAsync)", end, StringComparison.Ordinal);

        Assert.True(end > 0 && lockNow > end, "the tour ends (layer and hold gone, done stored) and only then the lock is toggled");
    }

    [Fact]
    public void TheTourCountsTapsOnItsTargetsAsTheOtherPressesAreCounted_NoNewControlName()
    {
        Assert.Contains("UiUsage.Tap(UiControls.Book)", App("Tour", "StorePage.Tour.cs")); // T1
        Assert.Contains("UiUsage.Tap(UiControls.BookMore)", App("GalleryPage.xaml.cs")); // T2
        Assert.Contains("UiControls.TabPlaylists", App("CornerTabs.cs")); // T3
        Assert.Contains("UiControls.TabSettings", App("CornerTabs.cs")); // T4
        Assert.Contains("UiControls.OpenCorner", App("CornerTabs.cs")); // T5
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

        Assert.Contains("IsVisible = false;", overlay[..overlay.IndexOf("public bool IsReady", StringComparison.Ordinal)]); // built hidden
        Assert.Contains("return Hide();", overlay); // nothing measured: hidden
        Assert.Contains("overlay.Hide();", session); // taken down with the hold
        Assert.Contains("Remove(); // no measured target", session);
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
}
