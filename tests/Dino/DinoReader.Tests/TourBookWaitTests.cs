using DinoReader.BookBuilder;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 596: the lock waits while the tour's book downloads. On a slow download the 30 seconds ran out first, the book landed on a locked shelf and T2 was never shown.</summary>
public class TourBookWaitTests
{
    private static ArrivingBook Book(QueuedBookState state) =>
        new(new StoreItem("book", "Book", "en", 1, 1, null, null, null, "https://example.invalid/book"), state, 0);

    [Fact]
    public void ADownloadingBookHoldsTheLockAtT2()
    {
        Assert.True(TourBookWait.Holds(TourStep.BookMenu, booksInFront: true, anyBookReady: false, [Book(QueuedBookState.Downloading)]));
    }

    [Fact]
    public void LeavingTheBooksTabGivesTheNormalClock()
    {
        Assert.False(TourBookWait.Holds(TourStep.BookMenu, booksInFront: false, anyBookReady: false, [Book(QueuedBookState.Downloading)])); // Settings and the Store must not stay open on a frozen clock
    }

    [Theory]
    [InlineData(QueuedBookState.Failed)]
    [InlineData(QueuedBookState.Queued)] // no internet at launch leaves a saved book queued for good: the shelf must still lock
    public void ABookThatIsNotDownloadingLeavesTheNormalClock(QueuedBookState state)
    {
        Assert.False(TourBookWait.Holds(TourStep.BookMenu, booksInFront: true, anyBookReady: false, [Book(state)]));
    }

    [Fact]
    public void ALandedBookEndsTheWait()
    {
        Assert.False(TourBookWait.Holds(TourStep.BookMenu, booksInFront: true, anyBookReady: false, []));
        Assert.False(TourBookWait.Holds(TourStep.BookMenu, booksInFront: true, anyBookReady: true, [Book(QueuedBookState.Downloading)])); // there is a book to ring already
    }

    [Theory]
    [InlineData(TourStep.FreeBook)]
    [InlineData(TourStep.Playlists)]
    [InlineData(TourStep.Settings)]
    [InlineData(TourStep.Lock)]
    public void OnlyT2WaitsForABook(TourStep step)
    {
        Assert.False(TourBookWait.Holds(step, booksInFront: true, anyBookReady: false, [Book(QueuedBookState.Downloading)]));
    }

    [Fact]
    public void TheTourTakesTheWaitHoldBeforeTheLayersGoes_AndLetsItGoOnEveryWayOut()
    {
        string tour = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Tour");
        string session = File.ReadAllText(Path.Combine(tour, "TourSession.cs"));
        string gallery = File.ReadAllText(Path.Combine(tour, "GalleryPage.Tour.cs"));

        int asked = session.IndexOf("TourBookWait.Holds(now, host.BooksInFront(), host.AnyBookReady(), host.Arrivals())", StringComparison.Ordinal);
        int enter = session.IndexOf("TourLock.Enter(TourSurface.BookOnItsWay);", StringComparison.Ordinal);
        int takeDown = session.IndexOf("TakeDown(); // no measured target", StringComparison.Ordinal);
        Assert.True(asked >= 0 && asked < enter && enter < takeDown, "the wait is asked for and held before the layer's hold goes");
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(session, @"TourLock\.Leave\(TourSurface\.BookOnItsWay\);").Count); // blocked or locked, an error, landed or failed
        Assert.Contains("_misses = placed || waiting ? 0 : _misses + 1;", session); // no back-off while waiting
        Assert.Contains("Arrivals = () => Background.Arrivals(),", gallery);
        Assert.Contains("BooksInFront = () => _mode.Tab == CornerTab.Books,", gallery); // a tab change calls TourSession.Changed, so the hold goes with the tab
    }
}
