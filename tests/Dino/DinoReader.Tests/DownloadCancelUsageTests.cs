using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 739 D4: the three Cancel counts: names, shape (a store book, its language, a closed detail), the Worker's rules, and that the app sends each exactly where the slice says.</summary>
public class DownloadCancelUsageTests
{
    private const string Book = "7ba11686000000000000000000000001";

    [Fact]
    public void The_three_counts_are_about_a_store_book_with_a_closed_detail()
    {
        var at = new DateTimeOffset(2026, 12, 27, 0, 0, 0, TimeSpan.Zero);
        UsageEvent shown = UsageEvent.ForShelfBook(UsageEventName.DownloadCancelShown, Book, "en", string.Empty, 1, "1.0", AppPlatform.Android, at)!;
        UsageEvent tapped = UsageEvent.ForShelfBook(UsageEventName.DownloadCancelTapped, Book, "en", UsageDetail.DownloadCancelTapped(DownloadCancelStage.NetworkWait), 1, "1.0", AppPlatform.Android, at)!;
        UsageEvent ended = UsageEvent.ForShelfBook(UsageEventName.StoreDownloadEnded, Book, "fa", UsageDetail.StoreDownloadEnded(DownloadEndedOutcome.AudioCancelled), 1, "1.0", AppPlatform.Android, at)!;

        Assert.Equal(("download_cancel_shown", "shelf", "", "en"), (shown.Name, shown.Source, shown.Detail, shown.Language));
        Assert.Equal(("download_cancel_tapped", "network_wait"), (tapped.Name, tapped.Detail));
        Assert.Equal(("store_download_ended", "audio_cancelled", "fa"), (ended.Name, ended.Detail, ended.Language));
    }

    [Fact]
    public void The_Worker_has_a_rule_for_each_of_the_three()
    {
        string source = WorkerEventsSource.Read(StarterBuilder.RepoRoot());
        Assert.Contains($"  {UsageEventName.DownloadCancelShown}: {{", source);
        Assert.Contains($"  {UsageEventName.DownloadCancelTapped}: {{", source);
        Assert.Contains($"  {UsageEventName.StoreDownloadEnded}: {{", source);
    }

    [Fact]
    public void Each_count_is_sent_from_one_place_only()
    {
        string app = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        string page = File.ReadAllText(Path.Combine(app, "Store", "StorePage.BookPage.cs"));
        string client = File.ReadAllText(Path.Combine(app, "StoreClient.cs"));

        Assert.Equal(1, Count(page, "RecordDownloadCancelShown("));
        Assert.Equal(1, Count(page, "RecordDownloadCancelTapped("));
        Assert.Equal(1, Count(client, "RecordStoreDownloadEnded("));
        Assert.Matches(@"if \(userStarted\)\s*\{\s*usage\?\.RecordStoreDownloadEnded\(", client); // only a run the store page started, never one it joined
    }

    [Fact]
    public void The_page_cancel_stops_the_row_and_the_run_and_the_queue_leaves_the_book_alone()
    {
        string app = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        string page = File.ReadAllText(Path.Combine(app, "Store", "StorePage.BookPage.cs"));
        string queue = File.ReadAllText(Path.Combine(app, "FirstBookPrefetch.cs"));

        Assert.Contains("row.CancelDownload();", page);
        Assert.Contains("_client.CancelRun(row.Item.Id);", page);
        Assert.Contains("store.WasCancelledByUser(", queue);
    }

    [Fact]
    public void A_tap_on_a_downloading_card_still_opens_its_book_page_where_Cancel_is()
    {
        string card = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Store", "StoreCardView.cs"));
        string tapLine = card.Split('\n').Single(line => line.Contains("tap.Tapped +="));

        Assert.Contains("Opened?.Invoke", tapLine);
        Assert.DoesNotContain("IsDownloading", tapLine);
    }

    // Review 1 finding 1: a queue job with no ride of its own (an earlier launch's) still frees the row the grown-up cancelled, and the run is stopped before the row's own state changes.
    [Fact]
    public void A_cancel_frees_the_row_even_when_the_queue_job_has_no_ride()
    {
        string app = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        string arrivals = File.ReadAllText(Path.Combine(app, "BackgroundBooks.Arrivals.cs"));
        string page = File.ReadAllText(Path.Combine(app, "Store", "StorePage.BookPage.cs"));

        Assert.Matches(@"else if \(store\.WasCancelledByUser\(job\.BookId\)\)\s*\{\s*EndRide\(job\.BookId, null, DownloadOutcome\.Cancelled\)", arrivals);
        Assert.True(arrivals.IndexOf("store.ForgetUserCancel(item.Id);", StringComparison.Ordinal) is > 0 && arrivals.IndexOf("store.ForgetUserCancel(item.Id);", StringComparison.Ordinal) < arrivals.IndexOf("_rides[item.Id] = ride;", StringComparison.Ordinal), "a Get clears the note before its ride exists");
        Assert.True(page.IndexOf("_client.CancelRun(",StringComparison.Ordinal) < page.IndexOf("row.CancelDownload();", StringComparison.Ordinal));
    }

    private static int Count(string text, string needle) => text.Split(needle).Length - 1;
}
