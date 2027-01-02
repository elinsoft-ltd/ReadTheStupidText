using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 830 part B batch 4: a key's word (Delete) is fitted from its measured width (H2), and the card's scroll view is pinned to its content's height while it does not scroll (H1).
/// The app side (MAUI) cannot load here, so the pure rules are tested and the wiring is read from the source.
/// </summary>
public sealed class GateKeyWordFitTests
{
    // Windows enlarges small text more than large text: with the system's scale on, the word is 6 letters * 1.3 * size * 2.25; without it, 6 * 1.3 * size.
    private static double Width(string line, double size, bool followSystem) => line.Length * 1.3 * size * (followSystem ? 2.25 : 1);

    [Fact]
    public void LineFit_KeepsFullSizeWhenTheWordFits()
    {
        var fit = LabelFit.LineFit(16, "OK", 100, Width);
        Assert.Equal(new LabelFit.RailFitResult(true, false, 16, true), fit);
    }

    [Fact]
    public void LineFit_ShrinksUntilTheMeasuredWordFits_WithoutTheSystemScale()
    {
        const double room = 62;
        var fit = LabelFit.LineFit(16, "Delete", room, Width);

        Assert.True(fit.Known);
        Assert.False(fit.FollowSystem);
        Assert.True(Width("Delete", fit.FontSize, false) <= room, "the drawn word must be no wider than the key's room");
        Assert.True(Width("Delete", fit.FontSize + 0.1, false) > room, "and it is the largest tenth that fits");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void LineFit_IsUnknownWhenNothingIsMeasuredYet(double measured)
    {
        Assert.False(LabelFit.LineFit(16, "Delete", 62, (_, _, _) => measured).Known);
        Assert.False(LabelFit.LineFit(16, "Delete", 0, Width).Known);
    }

    [Fact]
    public void ScrollPin_IsTheContentHeightWhileTheCardDoesNotScroll()
    {
        Assert.Equal(498, GateLayout.ScrollPin(false, 497.2));
        Assert.Equal(-1, GateLayout.ScrollPin(true, 900));
        Assert.Equal(-1, GateLayout.ScrollPin(false, 0));
    }

    [Theory]
    [InlineData("FitWordKey(key, key.AutomationId == OkKeyId")]
    [InlineData("LabelFit.LineFit(")]
    [InlineData("GateLayout.ScrollPin(needed, contentHeight)")]
    [InlineData("Card.MaximumHeightRequest - Card.Padding.VerticalThickness")]
    public void GatePage_UsesTheMeasuredFitAndThePinnedScroll(string line)
    {
        string source = File.ReadAllText(Path.Combine(DinoReader.BookBuilder.StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "GatePage.xaml.cs"));
        Assert.Contains(line, source);
    }

    [Fact]
    public void PasscodePad_FitsDeleteFromItsMeasuredWidth()
    {
        string source = File.ReadAllText(Path.Combine(DinoReader.BookBuilder.StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Lock", "PasscodePad.cs"));
        Assert.Contains("GatePage.FitWordKey(_delete", source);
    }
}
