namespace DinoReader.Tests;

/// <summary>
/// Slice 606 part 2: the Store tab's list reaches the platform as few changes as it can (the iOS simulator laid the Store out for 738 ms after a lapse and 771 ms after a return from the background, in no span of ours).
/// Source guards (StorePage is a MAUI type this project does not build): a filter pass swaps the list once, a same value is never set again.
/// </summary>
public sealed class StoreListChangeGuardTests
{
    private static string Source(string file) => File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", file));

    private static string Between(string source, string start, string end)
    {
        int at = source.IndexOf(start, StringComparison.Ordinal);
        Assert.True(at >= 0, start);
        return source[at..source.IndexOf(end, at, StringComparison.Ordinal)];
    }

    [Fact]
    public void A_filter_pass_swaps_the_list_once_and_never_adds_row_by_row()
    {
        string apply = Between(Source("StorePage.xaml.cs"), "private void ApplyFilter()", "// The four chips");

        Assert.Contains("StoryList.ItemsSource = _rows", apply);
        Assert.DoesNotContain("_rows.Add(", apply);
        Assert.DoesNotContain("_rows.Clear(", apply);
    }

    [Fact]
    public void The_just_arrived_list_is_reset_only_when_its_rows_changed()
    {
        string apply = Between(Source(Path.Combine("NewBooks", "StorePage.JustArrived.cs")), "private void ApplyJustArrived()", "AllBooksHeader.IsVisible");

        Assert.Contains("SequenceEqual(group)", apply);
        Assert.Contains("_shownJustArrivedLanguage != language", apply); // Title and Credits read the language with no change notice: a language switch must rebuild the item views
        Assert.Contains("SetItemsSource", apply);
    }

    [Fact]
    public void A_card_layout_that_did_not_change_sets_nothing_and_a_same_edge_flag_raises_nothing()
    {
        string source = Source("StorePage.xaml.cs");

        Assert.Contains("_cardLayoutKey == (split, column)", Between(source, "private void ApplyCardLayout()", "SubscriptionGrid.ColumnDefinitions"));
        Assert.Contains("_justArrived == value", Between(source, "public bool IsJustArrived", "Raise(nameof(EdgeBrush)"));
    }

    private static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "ReadTheStupidText.slnx")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return dir ?? throw new InvalidOperationException("repo root not found");
    }
}
