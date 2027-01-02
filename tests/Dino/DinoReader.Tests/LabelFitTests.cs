using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 841: at a large text size on a short window the side menu's rows scroll above the foot, so no row is drawn over another. CornerTabs is MAUI code the test project cannot load, so its wiring is read from the source.</summary>
public class LabelFitTests
{
    private static string Source() => File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "CornerTabs.cs"));

    [Theory]
    [InlineData("build.RowDefinitions = [new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)];")] // the rows take what the foot leaves
    [InlineData("var scroll = new ScrollView { Orientation = ScrollOrientation.Vertical, VerticalOptions = LayoutOptions.Fill, Content = rows };")]
    [InlineData("build.Add(scroll, 0, 0);")]
    [InlineData("CornerLayout.RailSpacingFor(Height, _sizes, ownLock, grownLock, grown)")] // Slice 841: the gaps and rows tighten by the Core rule before the menu scrolls
    [InlineData("ScrollBarVisibility.Always")] // when it does scroll, the scroll bar says so
    [InlineData("rows.SizeChanged += (_, _) => ShowRailScrollsIfMore();")] // and is asked again when the rows change height
    [InlineData("build.Add(_railMore, 0, 0);")] // and a shade over the bottom edge says there is more, on iOS too
    [InlineData("build.Add(foot, 0, 1);")] // the foot is never drawn over a row
    public void The_side_menu_rows_scroll_above_the_foot(string text) => Assert.Contains(text, Source());
}
