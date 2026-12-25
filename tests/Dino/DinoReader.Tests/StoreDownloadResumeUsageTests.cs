using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 739 B6: the resume count's name and its closed lists equal the Worker's.</summary>
public class StoreDownloadResumeUsageTests
{
    [Fact]
    public void The_files_and_outcomes_have_the_wire_names_the_Worker_lists()
    {
        string source = WorkerEventsSource.Read(RepoRoot());
        Assert.Equal(Names(source, "STORE_DOWNLOAD_RESUME_FILES").Order(), Enum.GetValues<ResumeFile>().Select(ResumeWire.NameOf).Order());
        Assert.Equal(Names(source, "STORE_DOWNLOAD_RESUME_OUTCOMES").Order(), Enum.GetValues<ResumeOutcome>().Select(ResumeWire.NameOf).Order());
        Assert.Contains($"  {UsageEventName.StoreDownloadResume}: {{", source);
    }

    [Fact]
    public void The_count_is_about_no_book_with_the_file_and_the_outcome_in_its_detail()
    {
        string detail = UsageDetail.StoreDownloadResume(ResumeFile.Book, ResumeOutcome.Resumed);
        UsageEvent count = UsageEvent.ForNoBook(UsageEventName.StoreDownloadResume, UsageEvent.NoLanguage, detail, 1, "1.0", AppPlatform.Android, new DateTimeOffset(2026, 12, 25, 0, 0, 0, TimeSpan.Zero));

        Assert.Equal(("store_download_resume", "none", "none", "book:resumed", "und"), (count.Name, count.Book, count.Source, count.Detail, count.Language));
    }

    private static string[] Names(string source, string list)
    {
        System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(source, list + @" = \[(?<names>[^\]]*)\]");
        Assert.True(match.Success, list);
        return System.Text.RegularExpressions.Regex.Matches(match.Groups["names"].Value, "\"([a-z_]+)\"").Select(m => m.Groups[1].Value).ToArray();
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
