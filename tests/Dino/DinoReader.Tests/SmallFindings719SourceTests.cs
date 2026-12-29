using System.Xml.Linq;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 719: app code and project settings the unit tests cannot run, read from the source.</summary>
public class SmallFindings719SourceTests
{
    private static readonly string App = Path.Combine(Books.RepoRoot(), "src", "Dino", "DinoReader.App");

    private static string TestCommand(string name) => File.ReadAllText(Path.Combine(App, "Testing", $"DinoTestCommands.{name}.cs"));

    [Fact]
    public void A_full_shelf_that_is_already_there_is_drawn_again_after_the_bought_records()
    {
        string source = TestCommand("FullShelf");
        int bought = source.IndexOf("await OwnShelfAsync()", StringComparison.Ordinal);
        int redraw = source.IndexOf("await store.RemoveFromShelfAsync(FullShelfName)", StringComparison.Ordinal);
        int done = source.IndexOf("ok already\")", StringComparison.Ordinal);

        Assert.True(bought >= 0 && bought < redraw && redraw < done, $"bought {bought}, redraw {redraw}, done {done}");
    }

    [Fact]
    public void The_held_waits_Cancel_button_hides_it()
    {
        string source = TestCommand("DinoWait");
        int wired = source.IndexOf("overlay.CancelTapped += HideHeldWait;", StringComparison.Ordinal);

        Assert.True(wired >= 0 && wired < source.IndexOf("canCancel: true", StringComparison.Ordinal));
        Assert.Contains("private static void HideHeldWait(", source);
    }

    [Fact]
    public void A_measuring_build_carries_no_Firebase_file_on_either_phone()
    {
        string[] files = [@"Platforms\Android\google-services.json", @"Platforms\iOS\GoogleService-Info.plist"];
        List<XElement> groups = XDocument.Load(Path.Combine(App, "DinoReader.App.csproj")).Descendants("ItemGroup")
            .Where(g => g.Elements().Any(e => files.Contains((string?)e.Attribute("Include"))))
            .ToList();

        Assert.Equal(files.Length, groups.Count);
        Assert.All(groups, g => Assert.Contains("'$(DinoStallSpans)' != 'true'", (string?)g.Attribute("Condition")));
    }
}
