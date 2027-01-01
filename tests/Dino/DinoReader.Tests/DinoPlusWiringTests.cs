using System.Text.RegularExpressions;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 777 part A: the Store page is a MAUI page no test project can compile, so its resource lookups and its Dino Plus counts are read from the source.</summary>
public class DinoPlusWiringTests
{
    private static string AppRoot => Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");

    private static readonly string Plus = Regex.Replace(File.ReadAllText(Path.Combine(AppRoot, "Store", "StorePage.DinoPlus.cs")), @"\s+", " ");

    private static string Method(string head, string next)
    {
        int from = Plus.IndexOf(head, StringComparison.Ordinal);
        Assert.True(from >= 0, head);
        int to = Plus.IndexOf(next, from + head.Length, StringComparison.Ordinal);
        Assert.True(to > from, next);
        return Plus[from..to];
    }

    // The keys the page's code reads from its own resources: the names written inside a Resources[...] lookup, and the glyph key constants passed to one by variable.
    private static IEnumerable<string> LookedUpKeys()
    {
        string code = string.Join('\n', Directory.GetFiles(AppRoot, "StorePage*.cs").Concat(Directory.GetFiles(Path.Combine(AppRoot, "Store"), "StorePage*.cs")).Select(File.ReadAllText));
        IEnumerable<string> direct = Regex.Matches(code, @"Resources\[([^\]]*)\]").SelectMany(lookup => Regex.Matches(lookup.Groups[1].Value, "\"(\\w+)\"")).Select(name => name.Groups[1].Value);
        IEnumerable<string> byVariable = Regex.Matches(code, "const string \\w+GlyphKey = \"(\\w+)\"").Select(name => name.Groups[1].Value);
        return direct.Concat(byVariable).Distinct();
    }

    [Fact]
    public void Every_resource_the_store_pages_code_looks_up_is_in_its_XAML()
    {
        string xaml = File.ReadAllText(Path.Combine(AppRoot, "StorePage.xaml"));
        HashSet<string> defined = [.. Regex.Matches(xaml, "x:Key=\"(\\w+)\"").Select(key => key.Groups[1].Value)];
        string[] lookedUp = [.. LookedUpKeys()];

        Assert.Contains("CheckGlyph", lookedUp); // the scan reads the lookups it is meant to read
        Assert.Contains("WifiOffGlyph", lookedUp);
        Assert.Empty(lookedUp.Where(key => !defined.Contains(key)));
    }

    [Fact]
    public void A_plan_picked_by_hand_is_counted()
    {
        Assert.Contains("RecordPlusPlanPicked(DinoPlusPlan.Yearly);", Method("private void OnPlusYearlyClicked(", "private void OnPlusMonthlyClicked("));
        Assert.Contains("RecordPlusPlanPicked(DinoPlusPlan.Monthly);", Method("private void OnPlusMonthlyClicked(", "private void RecordPlusPlanPicked("));
        Assert.Contains("_usage.RecordGeneral(UsageEventName.DinoPlusPlanPicked, UsageEvent.NoLanguage, detail);", Method("private void RecordPlusPlanPicked(", "private void RecordPlusLeft("));
    }

    [Fact]
    public void Leaving_the_page_is_counted_where_it_closes()
    {
        Assert.Contains("RecordPlusLeft(bought);", Method("private void ClosePlusPage(", "private void ChoosePlusPlan("));
        Assert.Contains("_usage.RecordGeneral(UsageEventName.DinoPlusLeft, UsageEvent.NoLanguage, detail);", Method("private void RecordPlusLeft(", "private async void OnPlusTryAgainClicked("));
    }
}
