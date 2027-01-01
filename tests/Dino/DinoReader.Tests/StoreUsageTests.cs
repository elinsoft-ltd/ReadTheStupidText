using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 648 E5b: the app's closed words for the store redesign's counts are exactly the Worker's (worker/events/dino.ts and worker/events/lists.ts): a word the Worker does not list drops the row.
public class StoreUsageTests
{
    private static string[] WorkerList(string name)
    {
        string source = WorkerEventsSource.Read(RepoRoot());
        Match list = Regex.Match(source, @"export const " + name + @" = \[(?<names>[^\]]*)\]");
        Assert.True(list.Success, name);
        return [.. Regex.Matches(list.Groups["names"].Value, "\"([a-z0-9_]+)\"").Select(m => m.Groups[1].Value)];
    }

    private static IEnumerable<StoreChoice> EveryChoice() =>
        Enum.GetValues<StoreTag>().Select(StoreChoice.Highlight)
            .Concat(Enum.GetValues<StoreThemeChoice>().Select(StoreChoice.Theme))
            .Concat(Enum.GetValues<StorePriceChoice>().Select(StoreChoice.Price))
            .Append(StoreChoice.Paperback)
            .Append(StoreChoice.Author("Ashkan Sirous")); // Slice 776 part C

    [Fact]
    public void The_Worker_lists_exactly_the_end_choices_and_places_the_app_can_send()
    {
        Assert.Equal(StoreUsage.PreviewEndChoices.Order(), WorkerList("PREVIEW_END_CHOICES").Order());
        Assert.Equal(StoreUsage.PlusOpenedFrom.Order(), WorkerList("PLUS_OPENED_FROM").Order());
    }

    [Fact]
    public void The_Worker_accepts_the_two_Dino_Plus_page_counts_with_exactly_the_plans_the_app_sends()
    {
        Assert.Equal(StoreUsage.PlusPlans.Order(), WorkerList("PLUS_PLANS").Order()); // Slice 777
        Assert.Equal(["monthly", "yearly"], StoreUsage.PlusPlans.Order());
        Assert.Equal(StoreUsage.PlanYearly, StoreUsage.PlanDetailOf(DinoPlusPlan.Yearly));
        Assert.Equal(StoreUsage.PlanMonthly, StoreUsage.PlanDetailOf(DinoPlusPlan.Monthly));

        string source = WorkerEventsSource.Read(RepoRoot());
        foreach (string name in new[] { UsageEventName.DinoPlusPlanPicked, UsageEventName.DinoPlusLeft })
        {
            Assert.Matches($@"\n  {name}: \{{ sources: \[NO_BOOK\], detail: detailIn\(PLUS_PLANS\) \}}", source);
        }
    }

    [Fact]
    public void Every_filter_choice_the_app_can_make_is_a_filter_id_the_Worker_accepts()
    {
        string[] accepted = WorkerList("FILTER_IDS");

        foreach (StoreChoice choice in EveryChoice())
        {
            Assert.Contains(StoreFilter.UsageIdOf(choice), accepted);
        }

        Assert.Equal(accepted.Order(), EveryChoice().Select(StoreFilter.UsageIdOf).Order()); // and the Worker lists nothing the app never sends
    }

    [Fact]
    public void The_Worker_accepts_store_row_opened_with_exactly_the_rows_the_app_sends_and_the_author_filter_sends_no_name()
    {
        Assert.Equal(StoreHome.RowOpenedDetails.Order(), WorkerList("STORE_ROW_OPENED").Order()); // Slice 776 part C
        Assert.Matches($@"\n  {UsageEventName.StoreRowOpened}: \{{ sources: \[NO_BOOK\], detail: detailIn\(STORE_ROW_OPENED\) \}}", WorkerEventsSource.Read(RepoRoot()));
        Assert.DoesNotContain("Ashkan", StoreFilter.UsageIdOf(StoreChoice.Author("Ashkan Sirous")));
    }

    [Theory]
    [InlineData(1, 5, "age_1_5")]
    [InlineData(6, 9, "age_6_9")]
    [InlineData(3, 5, "age_3_5")]
    [InlineData(0, 18, "age_0_18")]
    [InlineData(8, 10, "age_8_10")]
    public void An_age_choice_is_age_min_max_and_matches_the_Workers_pattern(int min, int max, string expected)
    {
        string id = StoreUsage.FilterIdOf(StoreChoice.Age(min, max));

        Assert.Equal(expected, id);
        Match pattern = Regex.Match(WorkerEventsSource.Read(RepoRoot()), @"FILTER_AGE_PATTERN = /(?<pattern>[^/]+)/");
        Assert.True(pattern.Success);
        Assert.Matches(pattern.Groups["pattern"].Value, id);
    }

    [Fact]
    public void The_Worker_accepts_every_store_redesign_event_name()
    {
        string source = WorkerEventsSource.Read(RepoRoot());

        foreach (string name in new[] { UsageEventName.BookPageOpened, UsageEventName.PreviewStarted, UsageEventName.PreviewFinished, UsageEventName.PreviewEndChoice, UsageEventName.DinoPlusOpened, UsageEventName.FilterApplied })
        {
            Assert.Matches($@"\n  {name}: \{{ sources: ", source);
        }
    }

    [Fact]
    public void The_three_book_counts_name_a_shelf_book_and_the_other_two_name_none()
    {
        string source = WorkerEventsSource.Read(RepoRoot());

        foreach (string name in new[] { UsageEventName.BookPageOpened, UsageEventName.PreviewStarted, UsageEventName.PreviewFinished, UsageEventName.PreviewEndChoice })
        {
            Assert.Matches($@"\n  {name}: \{{ sources: \[SHELF_SOURCE\]", source);
        }

        Assert.Matches($@"\n  {UsageEventName.FilterApplied}: \{{ sources: \[NO_BOOK\]", source);
        Assert.Matches($@"\n  {UsageEventName.DinoPlusOpened}: \{{ sources: \[NO_BOOK, SHELF_SOURCE\][^\n]*sourcesOf: plusOpenedSources", source); // Slice 793: a book only from the two places below
    }

    [Fact]
    public void The_app_names_the_book_of_a_Dino_Plus_opening_from_exactly_the_places_the_Worker_accepts_one()
    {
        const string Book = "0f8fad5b-d9cb-469f-a165-70867728950e";
        Match list = Regex.Match(WorkerEventsSource.Read(RepoRoot()), @"PLUS_OPENED_FROM_BOOK = \[(?<ids>[^\]]+)\]");
        Assert.True(list.Success);
        string[] accepted = [.. Regex.Matches(list.Groups["ids"].Value, "\"([^\"]+)\"").Select(id => id.Groups[1].Value)];

        Assert.Equal([StoreUsage.FromBookPage, StoreUsage.FromPreviewEnd], accepted);
        Assert.Equal(accepted, StoreUsage.PlusOpenedFrom.Where(from => BookAccess.PlanBookOf(from, Book) == Book));
        Assert.All(StoreUsage.PlusOpenedFrom.Except(accepted), from => Assert.Null(BookAccess.PlanBookOf(from, Book))); // an open book page behind the plans link or the badge is not where the opening came from
        Assert.Null(BookAccess.PlanBookOf(StoreUsage.FromBookPage, null));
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
