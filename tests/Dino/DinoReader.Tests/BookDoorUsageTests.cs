using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 801: the closed detail values of the book_closed count, and the Worker's lists equal the app's.
public sealed class BookDoorUsageTests
{
    [Fact]
    public void The_detail_is_the_reason_word_and_the_stage()
    {
        Assert.Equal("newer_app.shown", BookDoorUsage.Detail(BookDoorReason.NewerApp, BookDoorUsage.Shown));
        Assert.Equal("coming.arrived", BookDoorUsage.Detail(BookDoorReason.Coming, BookDoorUsage.Arrived));
    }

    [Theory]
    [InlineData(PackWaitEnd.Installed, "arrived")]
    [InlineData(PackWaitEnd.Cancelled, "left")]
    [InlineData(PackWaitEnd.Left, "left")]
    [InlineData(PackWaitEnd.Offline, "failed")]
    [InlineData(PackWaitEnd.NotComing, "failed")]
    public void A_wait_in_a_book_ends_as_arrived_failed_or_left(PackWaitEnd end, string expected) =>
        Assert.Equal(expected, BookDoorUsage.StageOf(end));

    private static IReadOnlyDictionary<string, BookDoorReason> Closed(params (string Key, BookDoorReason Reason)[] books) => books.ToDictionary(book => book.Key, book => book.Reason);

    private static readonly IReadOnlySet<string> Shelf = new HashSet<string>(["a|de", "b|de"]);

    [Fact]
    public void A_closed_book_is_shown_once_and_arrives_once_when_its_sound_lands()
    {
        var watch = new ClosedWatch();

        Assert.Equal([("a|de", "coming.shown")], watch.Look(Closed(("a|de", BookDoorReason.Coming)), Shelf));
        Assert.Empty(watch.Look(Closed(("a|de", BookDoorReason.Coming)), Shelf)); // the same look again counts nothing
        Assert.Equal([("a|de", "coming.arrived")], watch.Look(Closed(), Shelf));
        Assert.Empty(watch.Look(Closed(), Shelf));
    }

    [Fact]
    public void A_coming_sound_that_fails_counts_failed_once_and_a_failed_one_that_lands_counts_arrived()
    {
        var watch = new ClosedWatch();
        watch.Look(Closed(("a|de", BookDoorReason.Coming)), Shelf);

        Assert.Equal([("a|de", "coming.failed")], watch.Look(Closed(("a|de", BookDoorReason.Failed)), Shelf));
        Assert.Empty(watch.Look(Closed(("a|de", BookDoorReason.Failed)), Shelf));
        Assert.Equal([("a|de", "failed.arrived")], watch.Look(Closed(), Shelf));
    }

    [Fact]
    public void A_book_gone_from_the_shelf_or_open_only_in_another_language_is_no_arrival()
    {
        var watch = new ClosedWatch();
        watch.Look(Closed(("a|de", BookDoorReason.Coming), ("b|de", BookDoorReason.NewerApp)), Shelf);

        Assert.Empty(watch.Look(Closed(), new HashSet<string>(["b|fr"]))); // "a" was removed, and "b" is now asked in French
    }

    [Fact]
    public void A_new_visit_shows_every_closed_book_again()
    {
        var watch = new ClosedWatch();
        watch.Look(Closed(("a|de", BookDoorReason.NewerApp)), Shelf);

        watch.Reset();

        Assert.Equal([("a|de", "newer_app.shown")], watch.Look(Closed(("a|de", BookDoorReason.NewerApp)), Shelf));
    }

    [Fact]
    public void The_Worker_takes_exactly_the_reasons_and_stages_the_app_sends()
    {
        string source = WorkerEventsSource.Read(RepoRoot());

        Assert.Equal(Enum.GetValues<BookDoorReason>().Select(BookDoor.Word).Order(), ListIn(source, "BOOK_CLOSED_REASONS").Order());
        Assert.Equal(BookDoorUsage.Stages.Order(), ListIn(source, "BOOK_CLOSED_STAGES").Order());
        Assert.Contains(UsageEventName.BookClosed + ": {", source);
    }

    [Fact]
    public void The_demo_read_is_not_a_shelf_visit_so_the_count_is_not_a_reading_count() =>
        Assert.True(DemoReadCounting.Counts(UsageEventName.BookClosed, demoRead: true));

    private static string[] ListIn(string source, string name)
    {
        Match list = Regex.Match(source, name + @" = \[(?<names>[^\]]*)\]");
        Assert.True(list.Success, name);
        return Regex.Matches(list.Groups["names"].Value, "\"(?<name>[a-z_:]+)\"").Select(m => m.Groups["name"].Value).ToArray();
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root not found.");
    }
}
