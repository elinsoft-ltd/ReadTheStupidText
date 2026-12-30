using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 701 part D2: the tour's step list, the saved step a closed app resumes at, and "done" stored once.</summary>
public class TourStepsTests
{
    private sealed class MemoryStore : ITourStore
    {
        public List<string> Writes { get; } = [];

        private int _step;
        private bool _done;

        public int Step
        {
            get => _step;
            set { _step = value; Writes.Add($"step={value}"); }
        }

        public bool Done
        {
            get => _done;
            set { _done = value; Writes.Add($"done={value}"); }
        }
    }

    [Fact]
    public void TheTwoStopsAreInOrderAndNumberedOneAndTwo()
    {
        Assert.Equal([TourStep.FreeBook, TourStep.BookMenu], TourSteps.Order);
        Assert.Equal([1, 2], TourSteps.Order.Select(TourSteps.NumberOf));
        Assert.Equal(TourSteps.Count, TourSteps.Order.Count);
    }

    [Fact]
    public void TheRetiredStepsKeepTheirNumbersAndNames_SoAnOldSavedNumberIsNeverReadAsSomethingElse()
    {
        Assert.Equal(3, (int)TourStep.Playlists);
        Assert.Equal(4, (int)TourStep.Settings);
        Assert.Equal(5, (int)TourStep.Lock);
    }

    [Fact]
    public void TheFirstStopLeadsToTheSecondAndTheSecondEndsTheTour()
    {
        Assert.Equal(TourStep.BookMenu, TourSteps.After(TourStep.FreeBook));
        Assert.Null(TourSteps.After(TourStep.BookMenu));
    }

    [Theory]
    [InlineData(-3)]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(99)]
    public void ASavedNumberOutsideTheKnownOnesMeansTheTourHasNotBegun(int stored)
    {
        Assert.Null(TourSteps.Saved(stored));
        Assert.False(TourSteps.IsRetired(stored));
        var progress = new TourProgress(new MemoryStore { Step = stored });
        Assert.True(progress.NeverStarted);
        Assert.False(progress.Settle());
    }

    [Theory]
    [InlineData(1, TourStep.FreeBook)]
    [InlineData(2, TourStep.BookMenu)]
    public void ASavedNumberIsTheStepARestartResumesAt(int stored, TourStep expected)
    {
        var store = new MemoryStore { Step = stored };

        Assert.Equal(expected, new TourProgress(store).Current);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void ASavedRetiredStepIsFinished_SavedAsDoneOnceAndNeverBeginsAgain(int stored)
    {
        var store = new MemoryStore { Step = stored };
        store.Writes.Clear(); // the saved number above is the older app's, not a write of this run
        var progress = new TourProgress(store);

        Assert.Null(progress.Current); // nothing to show
        Assert.False(progress.NeverStarted); // and no new tour at the next unlock
        Assert.False(progress.Begin()); // a new end of setup does not start it again
        Assert.True(store.Done);
        Assert.Equal(0, store.Step);
        Assert.Equal(["done=True", "step=0"], store.Writes); // done first, then the step cleared, once
        Assert.False(progress.Settle()); // a second look writes nothing
        Assert.Equal(2, store.Writes.Count);
    }

    [Fact]
    public void ASavedRetiredStepSettlesWithoutAnyCountAndWithoutTheSession()
    {
        string session = File.ReadAllText(Path.Combine(DinoReader.BookBuilder.StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Tour", "TourSession.cs"));
        int settle = session.IndexOf("Progress.Settle()", StringComparison.Ordinal);

        Assert.True(settle > 0);
        Assert.DoesNotContain("Count(", session[settle..(settle + 260)]); // a retired step sends no done count
    }

    [Fact]
    public void ARetiredStepIsNeverNamedForACount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TourSteps.NameOf(TourStep.Playlists));
        Assert.Throws<ArgumentOutOfRangeException>(() => TourSteps.NameOf(TourStep.Settings));
        Assert.Throws<ArgumentOutOfRangeException>(() => TourSteps.NameOf(TourStep.Lock));
    }

    [Fact]
    public void BeginSavesTheFirstStepOnceAndNeverRestartsARunningOrDoneTour()
    {
        var store = new MemoryStore();
        var progress = new TourProgress(store);

        Assert.True(progress.Begin());
        Assert.Equal(TourStep.FreeBook, progress.Current);
        progress.Reach(TourStep.BookMenu);
        Assert.False(progress.Begin()); // a second end of setup does not send a running tour back to T1
        Assert.Equal(TourStep.BookMenu, progress.Current);

        progress.Complete();
        Assert.False(progress.Begin());
        Assert.Null(progress.Current);
    }

    [Fact]
    public void AKillBetweenTheTwoStopsResumesAtTheSecond_AndTheStepsAreNeverGoneBack()
    {
        var store = new MemoryStore();
        var first = new TourProgress(store);
        first.Begin();
        first.Advance(TourStep.FreeBook);

        var afterKill = new TourProgress(store); // a new process reads the same two numbers
        Assert.Equal(TourStep.BookMenu, afterKill.Current);
        Assert.False(afterKill.Reach(TourStep.FreeBook)); // an earlier step never comes back
        Assert.Equal(TourStep.BookMenu, afterKill.Current);
    }

    [Fact]
    public void AdvanceSavesTheNextStopAndTheSecondEndsTheTour()
    {
        var progress = new TourProgress(new MemoryStore());
        progress.Begin();

        Assert.Equal(TourStep.BookMenu, progress.Advance(TourStep.FreeBook));
        Assert.Null(progress.Advance(TourStep.BookMenu));
        Assert.True(progress.IsDone);
        Assert.False(progress.IsPending);
    }

    [Fact]
    public void DoneIsStoredOnce_AndNothingMovesAfterIt()
    {
        var store = new MemoryStore();
        var progress = new TourProgress(store);
        progress.Begin();

        Assert.True(progress.Complete());
        Assert.False(progress.Complete());
        Assert.False(progress.Reach(TourStep.BookMenu));
        Assert.Equal(1, store.Writes.Count(w => w == "done=True"));
        Assert.Null(progress.Current);
    }

    [Fact]
    public void CompleteStoresDoneBeforeItClearsTheStep_SoAKillBetweenTheTwoStillReadsAsDone()
    {
        var store = new MemoryStore();
        var progress = new TourProgress(store);
        progress.Begin();
        progress.Reach(TourStep.BookMenu);
        store.Writes.Clear();

        progress.Complete();

        Assert.Equal(["done=True", "step=0"], store.Writes);
        var killedBetween = new MemoryStore { Step = (int)TourStep.BookMenu, Done = true }; // only the first write reached the disk: the next start is locked and the tour is over
        Assert.Null(new TourProgress(killedBetween).Current);
        Assert.True(new TourProgress(killedBetween).IsDone);
    }

    [Fact]
    public void AKillBeforeTheMenuTapsDoneWasStoredResumesAtTheSecondStop()
    {
        var store = new MemoryStore { Step = (int)TourStep.BookMenu };

        Assert.Equal(TourStep.BookMenu, new TourProgress(store).Current);
    }

    [Fact]
    public void ATourNeverStartedIsNeitherSavedNorDone_AndEveryOtherStateIsNot()
    {
        Assert.True(new TourProgress(new MemoryStore()).NeverStarted); // an install from before the tour
        Assert.False(new TourProgress(new MemoryStore { Step = (int)TourStep.BookMenu }).NeverStarted); // half way: it resumes, never begins again
        Assert.False(new TourProgress(new MemoryStore { Done = true }).NeverStarted); // done: never again

        var afterSetup = new MemoryStore();
        new TourProgress(afterSetup).Begin(); // the new setup's end
        Assert.False(new TourProgress(afterSetup).NeverStarted); // so that install gets no second tour at its first unlock
    }

    [Fact]
    public void OnceAnOldInstallBeganTheTourItNeverBeginsAgainAndAKillResumesIt()
    {
        var store = new MemoryStore();
        Assert.True(new TourProgress(store).Begin());
        Assert.False(new TourProgress(store).NeverStarted);
        Assert.False(new TourProgress(store).Begin());
        Assert.Equal(TourStep.FreeBook, new TourProgress(store).Current);
    }

    [Fact]
    public void EveryShownStopHasOneUsageName_AndTheAppSendsOnlyThoseAndDone()
    {
        Assert.Equal(["free_book", "book_menu"], TourSteps.Order.Select(TourSteps.NameOf));
        Assert.Equal(["free_book", "book_menu", "playlists", "settings", "lock", "done"], TourUsage.All); // the Worker's list keeps the old names for older apps
        string[] sent = [.. TourSteps.Order.Select(TourSteps.NameOf), TourUsage.Done];
        Assert.Equal(["free_book", "book_menu", "done"], sent);
        Assert.Equal("tour_step", UsageEventName.TourStep);
    }
}
