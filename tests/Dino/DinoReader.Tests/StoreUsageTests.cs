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
            .Concat(Enum.GetValues<StorePriceChoice>().Select(StoreChoice.Price));

    [Fact]
    public void The_Worker_lists_exactly_the_end_choices_and_places_the_app_can_send()
    {
        Assert.Equal(StoreUsage.PreviewEndChoices.Order(), WorkerList("PREVIEW_END_CHOICES").Order());
        Assert.Equal(StoreUsage.PlusOpenedFrom.Order(), WorkerList("PLUS_OPENED_FROM").Order());
    }

    [Fact]
    public void Every_filter_choice_the_app_can_make_is_a_filter_id_the_Worker_accepts()
    {
        string[] accepted = WorkerList("FILTER_IDS");

        foreach (StoreChoice choice in EveryChoice())
        {
            Assert.Contains(StoreUsage.FilterIdOf(choice), accepted);
        }

        Assert.Equal(accepted.Order(), EveryChoice().Select(StoreUsage.FilterIdOf).Order()); // and the Worker lists nothing the app never sends
    }

    [Theory]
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

        foreach (string name in new[] { UsageEventName.DinoPlusOpened, UsageEventName.FilterApplied })
        {
            Assert.Matches($@"\n  {name}: \{{ sources: \[NO_BOOK\]", source);
        }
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
