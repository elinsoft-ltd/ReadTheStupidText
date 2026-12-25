using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 704e E4: the bottom bar cut "Çalma listeleri" off. CornerTabs is MAUI code the test project cannot load, so this reads the source.</summary>
public class CornerTabsLabelFitTests
{
    private static string Source() => File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "CornerTabs.cs"));

    [Theory]
    [InlineData("_roots[i].SizeChanged += (_, _) => FitBarLabel(index);")]
    [InlineData("FitBarLabel(i);")]
    [InlineData("FitBarLabel(LockIndex);")]
    public void A_bar_label_is_fitted_after_layout_and_after_its_words_change(string call) => Assert.Contains(call, Source());

    [Fact]
    public void The_fit_shrinks_the_label_to_its_column()
    {
        string source = Source();
        Assert.Contains("label.Measure(double.PositiveInfinity, double.PositiveInfinity).Width", source);
        Assert.Contains("_sizes.TabLabel * (room - 1) / natural", source);
    }

    [Fact]
    public void The_bar_line_and_background_run_edge_to_edge_and_only_the_items_clear_a_side_inset()
    {
        string source = Source();
        Assert.Contains(": new SafeAreaEdges(SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container);", source);
        Assert.Contains("SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.None),", source);
    }

    [Fact]
    public void The_full_width_bar_gets_its_home_bar_inset_back_after_the_shelf_edges_walk()
    {
        string source = Source();
        int apply = source.IndexOf("ShelfEdges.Apply(this, edgeToEdge: true);", StringComparison.Ordinal);
        int restore = source.IndexOf("SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container); // after Apply", StringComparison.Ordinal);
        Assert.True(apply >= 0 && restore > apply);
    }
}
