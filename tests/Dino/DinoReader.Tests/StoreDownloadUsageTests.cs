using DinoReader.Core;
using UsageBuckets = Sirous.Reading.Application.Usage.UsageBuckets;

namespace DinoReader.Tests;

/// <summary>Slice 739 part A: the store download time count's name, stage names (matching the Worker) and detail.</summary>
public class StoreDownloadUsageTests
{
    [Fact]
    public void The_five_stages_have_the_wire_names_the_Worker_lists_and_total_is_not_one_of_them()
    {
        string[] app = Enum.GetValues<StoreDownloadStage>().Select(StoreDownloadStages.NameOf).ToArray();
        Assert.Equal(["purchase_check", "book_fetch", "book_import", "audio_fetch", "audio_unpack"], app);
        Assert.DoesNotContain(StoreDownloadStages.TotalName, app);

        string source = WorkerEventsSource.Read(RepoRoot());
        System.Text.RegularExpressions.Match list = System.Text.RegularExpressions.Regex.Match(source, @"STORE_DOWNLOAD_STAGES = \[(?<names>[^\]]*)\]");
        Assert.True(list.Success);
        string[] inWorker = System.Text.RegularExpressions.Regex.Matches(list.Groups["names"].Value, "\"([a-z_]+)\"").Select(m => m.Groups[1].Value).ToArray();
        Assert.Equal(app.Order(), inWorker.Order());
        Assert.Contains($"  {UsageEventName.StoreDownloadTime}: {{", source);
    }

    [Fact]
    public void The_count_is_about_no_book_with_the_stage_and_the_wait_buckets_in_its_detail()
    {
        string detail = UsageDetail.StoreDownloadTime(StoreDownloadStages.NameOf(StoreDownloadStage.BookFetch), UsageBuckets.Duration(TimeSpan.FromSeconds(3)));
        UsageEvent count = UsageEvent.ForNoBook(UsageEventName.StoreDownloadTime, UsageEvent.NoLanguage, detail, 1, "1.0", AppPlatform.Android, new DateTimeOffset(2026, 12, 25, 0, 0, 0, TimeSpan.Zero));

        Assert.Equal(("store_download_time", "none", "none", "book_fetch:2-5", "und"), (count.Name, count.Book, count.Source, count.Detail, count.Language));
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root (ReadTheStupidText.slnx) not found.");
    }
}
