using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 470: the rules of the "new books" takeover (saved times, the 7-day wait, which books are new, the slot layout).</summary>
public class NewBooksTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-09T10:00:00Z");

    private static StoreItem Book(string id, string? addedAt) =>
        new(id, "Title " + id, "en", 1, 1, 12, 6, null, "/d", AddedAt: addedAt is null ? null : DateTimeOffset.Parse(addedAt));

    private static List<StoreItem> Books(int count) =>
        [.. Enumerable.Range(1, count).Select(n => Book("b" + n, Now.AddDays(-n).ToString("O")))];

    [Fact]
    public void Migrate_SetsTheVisitToNow_OnlyOnce()
    {
        var times = new InMemoryNewBooksTimes();
        Assert.True(NewBooksRules.Migrate(times, Now));
        Assert.Equal(Now, times.LastVisit);

        Assert.False(NewBooksRules.Migrate(times, Now.AddDays(3)));
        Assert.Equal(Now, times.LastVisit);
    }

    [Fact]
    public void NewBooks_AreThoseAddedAfterTheLastVisit_NewestFirst()
    {
        var times = new InMemoryNewBooksTimes { LastVisit = Now.AddDays(-5) };
        List<StoreItem> all = [Book("old", Now.AddDays(-9).ToString("O")), Book("a", Now.AddDays(-4).ToString("O")), Book("b", Now.AddDays(-1).ToString("O")), Book("c", Now.AddDays(-2).ToString("O"))];

        Assert.Equal(["b", "c", "a"], NewBooksRules.NewBooks(all, times).Select(i => i.Id));
    }

    [Fact]
    public void NewBooks_AreAddedAfterTheNewestShownToo()
    {
        var times = new InMemoryNewBooksTimes { LastVisit = Now.AddDays(-20), NewestShown = Now.AddDays(-3) };
        List<StoreItem> all = [Book("seen", Now.AddDays(-4).ToString("O")), Book("fresh", Now.AddDays(-2).ToString("O"))];

        Assert.Equal("fresh", Assert.Single(NewBooksRules.NewBooks(all, times)).Id);
    }

    [Fact]
    public void ABookWithNoReleaseTime_IsNeverNew()
    {
        var times = new InMemoryNewBooksTimes();
        Assert.Empty(NewBooksRules.NewBooks([Book("x", null)], times));
    }

    [Fact]
    public void ABookAddedAtTheVisitTime_IsNotNew()
    {
        var times = new InMemoryNewBooksTimes { LastVisit = Now };
        Assert.Empty(NewBooksRules.NewBooks([Book("x", Now.ToString("O"))], times));
    }

    [Fact]
    public void WaitOver_IsTrueWithNoSavedTime_AndAfterSevenDays()
    {
        var times = new InMemoryNewBooksTimes();
        Assert.True(NewBooksRules.WaitOver(times, Now));

        times.LastShownAt = Now.AddDays(-7);
        Assert.True(NewBooksRules.WaitOver(times, Now));

        times.LastShownAt = Now.AddDays(-7).AddSeconds(1);
        Assert.False(NewBooksRules.WaitOver(times, Now));
    }

    [Fact]
    public void ColdStart_ShowsNothing_WhileTheWaitRuns_AndEverythingUnseenAfterIt()
    {
        var times = new InMemoryNewBooksTimes { LastVisit = Now.AddDays(-30), LastShownAt = Now.AddDays(-5), NewestShown = Now.AddDays(-5) };
        List<StoreItem> all = [Book("day3", Now.AddDays(-2).ToString("O")), Book("day4", Now.AddDays(-1).ToString("O"))];

        Assert.Empty(NewBooksRules.DueOnColdStart(all, times, Now)); // day 3 of the wait: a newer book waits
        Assert.Equal(["day4", "day3"], NewBooksRules.DueOnColdStart(all, times, Now.AddDays(3)).Select(i => i.Id)); // day 8: every unseen book, newest first
    }

    [Fact]
    public void ColdStart_ShowsNothing_WhenNothingIsNew()
    {
        var times = new InMemoryNewBooksTimes { LastVisit = Now };
        Assert.Empty(NewBooksRules.DueOnColdStart([Book("old", Now.AddDays(-1).ToString("O"))], times, Now.AddDays(30)));
    }

    [Fact]
    public void RecordShown_SavesTheTimeAndTheNewestRelease_SoTheSameBatchDoesNotShowAgain()
    {
        var times = new InMemoryNewBooksTimes { LastVisit = Now.AddDays(-30) };
        List<StoreItem> all = Books(3);
        IReadOnlyList<StoreItem> shown = NewBooksRules.DueOnColdStart(all, times, Now);
        Assert.Equal(3, shown.Count);

        NewBooksRules.RecordShown(times, shown, Now);

        Assert.Equal((Now, Now.AddDays(-1)), (times.LastShownAt, times.NewestShown));
        Assert.Empty(NewBooksRules.DueOnColdStart(all, times, Now.AddDays(8))); // the second cold start shows none
    }

    [Fact]
    public void RecordShown_NeverMovesTheNewestShownBack()
    {
        var times = new InMemoryNewBooksTimes { NewestShown = Now };
        NewBooksRules.RecordShown(times, [Book("older", Now.AddDays(-2).ToString("O"))], Now);
        Assert.Equal(Now, times.NewestShown);
    }

    [Fact]
    public void OpeningTheStore_ClearsTheNewBooks_ButNotTheWait()
    {
        var times = new InMemoryNewBooksTimes { LastVisit = Now.AddDays(-30), LastShownAt = Now.AddDays(-2) };
        List<StoreItem> all = Books(2);

        NewBooksRules.RecordStoreVisit(times, all);

        Assert.Empty(NewBooksRules.NewBooks(all, times));
        Assert.Equal(Now.AddDays(-2), times.LastShownAt);
    }

    [Fact]
    public void TheVisitTime_IsTheNewestListedRelease_SoABookReleasedAfterTheListStaysNew()
    {
        var times = new InMemoryNewBooksTimes { LastVisit = Now.AddDays(-30) };
        List<StoreItem> listed = Books(2);
        StoreItem later = Book("later", Now.AddMinutes(-5).ToString("O"));

        NewBooksRules.RecordStoreVisit(times, listed);

        Assert.Equal(Now.AddDays(-1), times.LastVisit); // the newest listed release, not "now"
        Assert.Equal("later", Assert.Single(NewBooksRules.NewBooks([.. listed, later], times)).Id);
    }

    [Fact]
    public void TheVisitTime_NeverGoesBack_AndAListWithNoReleaseTimesChangesNothing()
    {
        var times = new InMemoryNewBooksTimes { LastVisit = Now };
        NewBooksRules.RecordStoreVisit(times, Books(2));
        Assert.Equal(Now, times.LastVisit);

        NewBooksRules.RecordStoreVisit(times, [Book("none", null)]);
        NewBooksRules.RecordStoreVisit(times, []);
        Assert.Equal(Now, times.LastVisit);
    }

    [Fact]
    public void ANotificationTap_IgnoresTheWaitAndTheSavedTimes_AndRestartsTheSevenDays()
    {
        var times = new InMemoryNewBooksTimes { LastVisit = Now, NewestShown = Now, LastShownAt = Now.AddHours(-1) };
        List<StoreItem> all = [Book("old", Now.AddDays(-9).ToString("O")), Book("new", Now.AddDays(-1).ToString("O"))];

        IReadOnlyList<StoreItem> books = NewBooksRules.Since(all, Now.AddDays(-2));
        Assert.Equal("new", Assert.Single(books).Id);

        NewBooksRules.RecordShown(times, books, Now);
        Assert.Equal(Now, times.LastShownAt);
        Assert.False(NewBooksRules.WaitOver(times, Now.AddDays(6)));
        Assert.True(NewBooksRules.WaitOver(times, Now.AddDays(7)));
    }

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(2, 2, 0)]
    [InlineData(3, 3, 0)]
    [InlineData(4, 4, 0)]
    [InlineData(5, 5, 0)]
    [InlineData(6, 4, 2)]
    [InlineData(7, 4, 3)]
    [InlineData(12, 4, 8)]
    public void Slots_ShowUpToFiveCovers_ElseFourCoversAndAMoreTile(int total, int covers, int more)
    {
        NewBooksSlots slots = NewBooksRules.Slots(Books(total));
        Assert.Equal((covers, more, total), (slots.Covers.Count, slots.MoreCount, slots.Total));
        Assert.True(slots.SlotCount <= NewBooksRules.MaxSlots);
    }

    [Fact]
    public void WithFirst_MovesTheTappedBookToTheTop_TheRestStayNewestFirst()
    {
        List<StoreItem> books = Books(4);
        Assert.Equal(["b3", "b1", "b2", "b4"], NewBooksRules.WithFirst(books, "b3").Select(b => b.Id));
        Assert.Equal(["b1", "b2", "b3", "b4"], NewBooksRules.WithFirst(books, null).Select(b => b.Id));
        Assert.Equal(["b1", "b2", "b3", "b4"], NewBooksRules.WithFirst(books, "other").Select(b => b.Id));
    }

    [Fact]
    public void Slots_KeepTheNewestFourCovers()
    {
        List<StoreItem> books = [.. Books(7).OrderByDescending(b => b.AddedAt)];
        Assert.Equal(books.Take(4).Select(b => b.Id), NewBooksRules.Slots(books).Covers.Select(b => b.Id));
    }
}
