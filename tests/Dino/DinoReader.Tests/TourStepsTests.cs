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
    public void TheFiveStepsAreInOrderAndNumberedOneToFive()
    {
        Assert.Equal([TourStep.FreeBook, TourStep.BookMenu, TourStep.Playlists, TourStep.Settings, TourStep.Lock], TourSteps.Order);
        Assert.Equal([1, 2, 3, 4, 5], TourSteps.Order.Select(TourSteps.NumberOf));
        Assert.Equal(TourSteps.Count, TourSteps.Order.Count);
    }

    [Fact]
    public void EachStepHasTheOneAfterItAndTheLastHasNone()
    {
        Assert.Equal(TourStep.BookMenu, TourSteps.After(TourStep.FreeBook));
        Assert.Equal(TourStep.Playlists, TourSteps.After(TourStep.BookMenu));
        Assert.Equal(TourStep.Settings, TourSteps.After(TourStep.Playlists));
        Assert.Equal(TourStep.Lock, TourSteps.After(TourStep.Settings));
        Assert.Null(TourSteps.After(TourStep.Lock));
    }

    [Theory]
    [InlineData(-3)]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(99)]
    public void ASavedNumberOutsideOneToFiveMeansTheTourHasNotBegun(int stored)
    {
        Assert.Null(TourSteps.Saved(stored));
    }

    [Theory]
    [InlineData(1, TourStep.FreeBook)]
    [InlineData(3, TourStep.Playlists)]
    [InlineData(5, TourStep.Lock)]
    public void ASavedNumberIsTheStepARestartResumesAt(int stored, TourStep expected)
    {
        var store = new MemoryStore { Step = stored };

        Assert.Equal(expected, new TourProgress(store).Current);
    }

    [Fact]
    public void BeginSavesTheFirstStepOnceAndNeverRestartsARunningOrDoneTour()
    {
        var store = new MemoryStore();
        var progress = new TourProgress(store);

        Assert.True(progress.Begin());
        Assert.Equal(TourStep.FreeBook, progress.Current);
        progress.Reach(TourStep.Playlists);
        Assert.False(progress.Begin()); // a second end of setup does not send a running tour back to T1
        Assert.Equal(TourStep.Playlists, progress.Current);

        progress.Complete();
        Assert.False(progress.Begin());
        Assert.Null(progress.Current);
    }

    [Fact]
    public void ARestartAtThreeResumesAtThree_AndTheStepsAreNeverGoneBack()
    {
        var store = new MemoryStore();
        var first = new TourProgress(store);
        first.Begin();
        first.Advance(TourStep.FreeBook);
        first.Advance(TourStep.BookMenu);

        var afterKill = new TourProgress(store); // a new process reads the same two numbers
        Assert.Equal(TourStep.Playlists, afterKill.Current);
        Assert.False(afterKill.Reach(TourStep.BookMenu)); // an earlier step never comes back
        Assert.Equal(TourStep.Playlists, afterKill.Current);
    }

    [Fact]
    public void AdvanceSavesTheNextStepAndTheLastOneEndsTheTour()
    {
        var progress = new TourProgress(new MemoryStore());
        progress.Begin();

        Assert.Equal(TourStep.BookMenu, progress.Advance(TourStep.FreeBook));
        Assert.Equal(TourStep.Playlists, progress.Advance(TourStep.BookMenu));
        Assert.Equal(TourStep.Settings, progress.Advance(TourStep.Playlists));
        Assert.Equal(TourStep.Lock, progress.Advance(TourStep.Settings));
        Assert.Null(progress.Advance(TourStep.Lock));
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
        Assert.False(progress.Reach(TourStep.Settings));
        Assert.Equal(1, store.Writes.Count(w => w == "done=True"));
        Assert.Null(progress.Current);
    }

    [Fact]
    public void CompleteStoresDoneBeforeItClearsTheStep_SoAKillBetweenTheTwoStillReadsAsDone()
    {
        var store = new MemoryStore();
        var progress = new TourProgress(store);
        progress.Begin();
        progress.Reach(TourStep.Lock);
        store.Writes.Clear();

        progress.Complete();

        Assert.Equal(["done=True", "step=0"], store.Writes);
        var killedBetween = new MemoryStore { Step = (int)TourStep.Lock, Done = true }; // only the first write reached the disk
        Assert.Null(new TourProgress(killedBetween).Current);
        Assert.True(new TourProgress(killedBetween).IsDone);
    }

    [Fact]
    public void AKillBeforeTheLockTapsDoneWasStoredResumesAtTheLock()
    {
        var store = new MemoryStore { Step = (int)TourStep.Lock };

        Assert.Equal(TourStep.Lock, new TourProgress(store).Current);
    }

    [Fact]
    public void EveryStepHasOneUsageNameAndDoneIsTheSixth()
    {
        Assert.Equal(["free_book", "book_menu", "playlists", "settings", "lock"], TourSteps.Order.Select(TourSteps.NameOf));
        Assert.Equal(["free_book", "book_menu", "playlists", "settings", "lock", "done"], TourUsage.All);
        Assert.Equal("tour_step", UsageEventName.TourStep);
    }
}
