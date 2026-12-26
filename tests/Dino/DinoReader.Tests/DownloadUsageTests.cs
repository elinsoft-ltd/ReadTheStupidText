using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 596 item 9: the four background-download counts: their closed details, the same lists in the Worker, a row in the catalogue, and the one place that sends each.</summary>
public class DownloadUsageTests
{
    private static string Read(params string[] path) => File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), .. path]));

    private static string App(string file) => Read("src", "Dino", "DinoReader.App", file);

    [Theory]
    [InlineData(0, 3, BookVariant.Standard, "none:standard")]
    [InlineData(1, 3, BookVariant.Quick, "some:quick")]
    [InlineData(3, 3, BookVariant.High, "all:hd")]
    [InlineData(0, 0, BookVariant.Standard, null)] // no book was added: nothing is counted yet
    public void Shelf_arrived_says_how_many_books_open_and_the_first_ones_quality(int ready, int added, BookVariant first, string? expected) =>
        Assert.Equal(expected, DownloadUsage.ShelfArrived(ready, added, first));

    [Fact]
    public void The_plan_names_the_device_and_what_was_judged()
    {
        Assert.Equal("phone:slow", DownloadUsage.Plan(PictureDeviceClass.Phone, LinkSpeed.Slow, onlyHigh: false));
        Assert.Equal("tablet:normal", DownloadUsage.Plan(PictureDeviceClass.Desktop, LinkSpeed.Normal, onlyHigh: false));
        Assert.Equal("tablet:high_only", DownloadUsage.Plan(PictureDeviceClass.Tablet, LinkSpeed.Unjudged, onlyHigh: true));
    }

    [Fact]
    public void A_first_download_says_done_failed_or_retried()
    {
        Assert.Equal("standard:done", DownloadUsage.First(BookVariant.Standard, done: true, earlierFailures: 0));
        Assert.Equal("quick:retried", DownloadUsage.First(BookVariant.Quick, done: true, earlierFailures: 2));
        Assert.Equal("hd:failed", DownloadUsage.First(BookVariant.High, done: false, earlierFailures: 2));
    }

    [Fact]
    public void A_quality_upgrade_names_both_copies_and_its_end()
    {
        Assert.Equal("quick:standard:done", DownloadUsage.Upgrade(BookVariant.Quick, BookVariant.Standard, done: true));
        Assert.Equal("standard:hd:failed", DownloadUsage.Upgrade(BookVariant.Standard, BookVariant.High, done: false));
    }

    [Fact]
    public void The_Worker_keeps_the_same_closed_lists()
    {
        string lists = Read("worker", "events", "lists.ts");

        AssertList(lists, "SHELF_READY", DownloadUsage.Ready);
        AssertList(lists, "BOOK_QUALITIES", DownloadUsage.Qualities);
        AssertList(lists, "PLAN_DEVICES", DownloadUsage.Devices);
        AssertList(lists, "DOWNLOAD_PLANS", DownloadUsage.Plans);
        AssertList(lists, "FIRST_DOWNLOAD_RESULTS", DownloadUsage.FirstResults);
        AssertList(lists, "UPGRADE_FROM", DownloadUsage.UpgradeFrom);
        AssertList(lists, "UPGRADE_TO", DownloadUsage.UpgradeTo);
        AssertList(lists, "UPGRADE_RESULTS", DownloadUsage.UpgradeResults);
    }

    private static void AssertList(string lists, string name, IReadOnlyList<string> values) =>
        Assert.Contains($"export const {name} = [{string.Join(", ", values.Select(value => $"\"{value}\""))}] as const;", lists);

    [Theory]
    [InlineData(UsageEventName.ShelfArrived)]
    [InlineData(UsageEventName.DownloadPlan)]
    [InlineData(UsageEventName.FirstDownload)]
    [InlineData(UsageEventName.QualityUpgrade)]
    public void Each_count_has_its_Worker_rule_its_row_and_its_privacy_line(string name)
    {
        Assert.Contains($"  {name}: {{ sources: [NO_BOOK]", Read("worker", "events", "dino.ts"));
        Assert.Contains($"| `{name}` |", Read("docs", "analytics", "events.md"));
        Assert.Contains($"`{name}`", Read("STORE.md"));
    }

    [Fact]
    public void Shelf_arrived_is_sent_once_and_only_on_an_install_that_saw_the_tour()
    {
        string arrivals = App("GalleryPage.Arrivals.cs");
        int start = arrivals.IndexOf("private void CountShelfArrived()", StringComparison.Ordinal);
        string body = arrivals[start..arrivals.IndexOf("private string? ArrivedDetail", start, StringComparison.Ordinal)];

        Assert.True(body.IndexOf("if (DownloadQuality.ArrivalCounted)", StringComparison.Ordinal) < body.IndexOf("UiUsage.Downloads(UsageEventName.ShelfArrived, detail);", StringComparison.Ordinal));
        Assert.Contains("DownloadQuality.ArrivalDue &&", body);
        Assert.True(body.IndexOf("DownloadQuality.ArrivalCounted = true;", StringComparison.Ordinal) < body.IndexOf("UiUsage.Downloads(", StringComparison.Ordinal), "marked before it is sent, so it is never sent twice");
        Assert.Contains("TourSession.Current is not null", body);
        Assert.Contains("\t\tCheckFirstLook();", App("GalleryPage.xaml.cs"));
    }

    [Fact]
    public void The_plan_is_sent_when_the_first_book_is_judged_and_once_when_only_high_skips_it()
    {
        string queue = App("BackgroundBooks.Arrivals.cs");

        Assert.Contains("UiUsage.Downloads(UsageEventName.DownloadPlan, DownloadUsage.Plan(now.Device, speed, onlyHigh: false));", queue);
        Assert.Contains("Interlocked.Exchange(ref _highOnlyCounted, 1) == 0", queue);
        Assert.Contains("UiUsage.Downloads(UsageEventName.DownloadPlan, DownloadUsage.Plan(now.Device, now.Speed, onlyHigh: true));", queue);
    }

    [Fact]
    public void Every_try_of_a_first_download_is_counted_but_not_a_cancel()
    {
        string queue = App("BackgroundBooks.Arrivals.cs");

        Assert.Contains("CountFirst(job, outcome, landed, tried);", queue);
        Assert.Contains("done: false, job.Attempts)", queue);
        Assert.Contains("done: true, job.Attempts)", queue);
        Assert.DoesNotContain("DownloadOutcome.Cancelled => UiUsage", queue);
    }

    [Fact]
    public void A_better_copys_end_is_counted_on_the_shelf_and_when_its_fetch_fails()
    {
        Assert.Contains("UsageEventName.QualityUpgrade", App("StagedBookUpdates.cs"));
        Assert.Contains("UsageEventName.QualityUpgrade", App("HighResUpgradeRunner.cs"));
    }

    [Fact]
    public void The_pop_up_and_the_new_presses_are_counted()
    {
        string card = App("SlowInternetCard.cs");
        string arrivals = App("GalleryPage.Arrivals.cs");

        Assert.Contains(UiScreens.SlowPopup, UiScreens.All);
        Assert.Contains("UiScreen.Show(UiScreens.SlowPopup);", arrivals);
        Assert.Contains("UiUsage.Press(_ok, UiControls.Ok,", card);
        Assert.Contains("UiUsage.Press(_onlyHigh, UiControls.HighOnly,", card);
        Assert.Contains("UiUsage.Tap(UiControls.NotReady);", arrivals);
        Assert.Contains("Taps.AddTap(pill, RetryFailedAsync, UiControls.Retry);", arrivals);
        Assert.Contains("Taps.AddTap(badge, RetryAsync, UiControls.CoverRetry);", App("ArrivingCover.cs"));
    }
}
