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
}
