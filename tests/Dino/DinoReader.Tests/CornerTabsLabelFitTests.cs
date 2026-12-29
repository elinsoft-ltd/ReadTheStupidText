using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 704e E4: the bottom bar cut "Çalma listeleri" off. The shrink size is the pure <see cref="LabelFit"/> (Slice 750 T2); CornerTabs is MAUI code the test project cannot load, so its wiring is read from the source.</summary>
public class CornerTabsLabelFitTests
{
    private static string Source() => File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "CornerTabs.cs"));

    [Theory]
    [InlineData("_roots[i].SizeChanged += (_, _) => FitBarLabel(index);")]
    [InlineData("FitBarLabel(i);")]
    [InlineData("FitBarLabel(LockIndex);")]
    public void A_bar_label_is_fitted_after_layout_and_after_its_words_change(string call) => Assert.Contains(call, Source());

    [Fact]
    public void A_label_that_fits_keeps_its_full_size()
    {
        Assert.Equal(12, LabelFit.SizeFor(12, natural: 60, room: 60));
        Assert.Equal(12, LabelFit.SizeFor(12, natural: 40, room: 80));
    }

    [Fact]
    public void A_wider_label_shrinks_in_proportion_with_one_unit_spare_and_rounds_down_to_a_tenth()
    {
        // 12 * (79 - 1) / 100 = 9.36 -> 9.3
        Assert.Equal(9.3, LabelFit.SizeFor(12, natural: 100, room: 79), 6);
        Assert.Equal(11.1, LabelFit.SizeFor(12, natural: 100, room: 94), 6);
    }

    [Fact]
    public void The_shrink_stops_at_the_floor_and_the_tail_truncation_takes_over()
    {
        double floor = Math.Floor(12 * LabelFit.FloorShare * 10) / 10;

        Assert.Equal(floor, LabelFit.SizeFor(12, natural: 400, room: 50), 6); // a long word in a narrow column
        Assert.Equal(floor, LabelFit.SizeFor(12, natural: 100, room: 1), 6);
        Assert.True(LabelFit.SizeFor(12, natural: 100, room: 80) >= floor);
    }

    [Theory]
    [InlineData(0, 50, 50)]
    [InlineData(12, 0, 50)]
    [InlineData(12, 50, 0)]
    [InlineData(12, double.NaN, 50)]
    public void Nothing_measured_yet_leaves_the_size_alone(double full, double natural, double room) =>
        Assert.Equal(full, LabelFit.SizeFor(full, natural, room));

    [Fact]
    public void The_stacked_labels_own_spare_is_used()
    {
        Assert.Equal(7.8, LabelFit.SizeFor(10, natural: 60, room: 50, spare: 3), 6); // 10 * 47 / 60 = 7.83
    }

    [Fact]
    public void The_bar_fits_only_while_its_handler_is_there_and_fits_again_when_it_arrives()
    {
        string source = Source();
        Assert.Contains("HandlerChanged += (_, _) => FitAllBarLabels();", source);
        int guard = source.IndexOf("if (Handler is null)", source.IndexOf("private void FitBarLabel(int i)", StringComparison.Ordinal), StringComparison.Ordinal);
        int read = source.IndexOf("label.FontSize = _sizes.TabLabel;", StringComparison.Ordinal);
        Assert.True(guard > 0 && guard < read);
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
