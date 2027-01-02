using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 830 C1: the shelf's word probe was added to the page's Grid from ConfigureTitles, which runs inside an arrange pass, and crashed the first layout ("Collection was modified"). It is declared in the XAML; the page's code never adds, removes or moves a child of <c>GalleryRoot</c> there. MAUI code the test project cannot load, so it is read from the source.</summary>
public class GalleryWordProbeTests
{
    private static string App(string file) => File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", file));

    [Fact]
    public void The_word_probe_is_a_child_declared_in_the_xaml() => Assert.Contains("x:Name=\"WordProbeLabel\"", App("GalleryPage.xaml"));

    [Fact]
    public void The_word_probe_is_handed_to_the_title_label_in_the_constructor() => Assert.Contains("FitTitleLabel.WordProbe = WordProbeLabel;", App("GalleryPage.xaml.cs"));

    [Fact]
    public void Configuring_the_titles_never_changes_the_pages_children()
    {
        string source = App("GalleryPage.xaml.cs").ReplaceLineEndings("\n");
        int start = source.IndexOf("private void ConfigureTitles()", StringComparison.Ordinal);
        int end = source.IndexOf("private void OnTitleProbeSizeChanged", start, StringComparison.Ordinal);
        string body = source[start..end];

        Assert.DoesNotContain("GalleryRoot.Add", body);
        Assert.DoesNotContain("GalleryRoot.Children", body);
        Assert.DoesNotContain("new Label", body);
    }
}
