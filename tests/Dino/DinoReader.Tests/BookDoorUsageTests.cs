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
    [InlineData(PackWaitEnd.Installed, false, "arrived")]
    [InlineData(PackWaitEnd.Cancelled, false, "left")]
    [InlineData(PackWaitEnd.Left, false, "left")]
    [InlineData(PackWaitEnd.Offline, false, "failed")]
    [InlineData(PackWaitEnd.NotComing, false, "failed")]
    [InlineData(PackWaitEnd.Installed, true, "left")]
    public void A_wait_in_a_book_ends_as_arrived_failed_or_left(PackWaitEnd end, bool overtaken, string expected) =>
        Assert.Equal(expected, BookDoorUsage.StageOf(end, overtaken));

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
