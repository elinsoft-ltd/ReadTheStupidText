using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 701 part D1 and D6: the hole and the pop-up come only from the target's measured bounds in the layer's own space, the pop-up never covers its target, and a target that cannot be measured leaves no layer.</summary>
public class TourLayoutTests
{
    // The layers the slice names: iPhone 8, Pixel, iPad, a laptop window, and a folded pair of screens side by side (two 720 x 1080 halves).
    public static TheoryData<double, double> Layers() => new()
    {
        { 375, 667 }, { 412, 915 }, { 834, 1194 }, { 1280, 800 }, { 1440, 1080 },
    };

    private const double Card = 150; // a pop-up of two or three lines

    private static IEnumerable<(string Name, TourRect Target)> EdgeTargets(double width, double height)
    {
        const double tab = 64;
        yield return ("top-left", new TourRect(0, 0, 48, 48));
        yield return ("top-right", new TourRect(width - 48, 0, 48, 48));
        yield return ("bottom-left", new TourRect(0, height - tab, 68, tab));
        yield return ("bottom-right", new TourRect(width - 68, height - tab, 68, tab));
        yield return ("middle", new TourRect((width / 2) - 24, (height / 2) - 24, 48, 48));
        yield return ("left-edge", new TourRect(0, height / 3, 48, 48));
        yield return ("right-edge", new TourRect(width - 48, height / 3, 48, 48));
        yield return ("free-row", new TourRect(8, 74, width - 16, 243));
    }

    [Theory]
    [MemberData(nameof(Layers))]
    public void ThePopUpStaysInsideTheLayerAndNeverCoversTheHole(double width, double height)
    {
        foreach ((string name, TourRect target) in EdgeTargets(width, height))
        {
            TourLayout? layout = TourGeometry.Layout(target, width, height, Card, circular: false);

            Assert.NotNull(layout);
            Assert.True(layout.CardClearOfHole, name);
            Assert.True(layout.Card.X >= TourGeometry.CardMargin - 0.001 && layout.Card.Right <= width - TourGeometry.CardMargin + 0.001, $"{name}: card sides");
            Assert.True(layout.Card.Y >= 0 && layout.Card.Bottom <= height, $"{name}: card top and bottom");
            Assert.True(layout.Card.Height <= Card + 0.001, name);
            Assert.True(layout.PointerX >= layout.Card.X && layout.PointerX <= layout.Card.Right, $"{name}: pointer on the card's edge");
        }
    }

    [Theory]
    [MemberData(nameof(Layers))]
    public void TheHoleIsTheMeasuredTargetGrownByTheRingAndNothingElse(double width, double height)
    {
        var target = new TourRect(width / 4, height / 2, 68, 64);

        TourLayout layout = TourGeometry.Layout(target, width, height, Card, circular: false)!;

        Assert.Equal(target.X - TourGeometry.HoleGrow, layout.Hole.X, 6);
        Assert.Equal(target.Y - TourGeometry.HoleGrow, layout.Hole.Y, 6);
        Assert.Equal(target.Width + (2 * TourGeometry.HoleGrow), layout.Hole.Width, 6);
        Assert.Equal(target.Height + (2 * TourGeometry.HoleGrow), layout.Hole.Height, 6);
    }

    [Fact]
    public void ABigTargetGetsAHoleOfItsOwnSizeNotAFixedOne()
    {
        TourLayout row = TourGeometry.Layout(new TourRect(8, 74, 359, 243), 375, 667, Card, circular: false)!;
        TourLayout button = TourGeometry.Layout(new TourRect(130, 75, 48, 48), 375, 667, Card, circular: true)!;

        Assert.Equal(359 + 6, row.Hole.Width, 6);
        Assert.Equal(243 + 6, row.Hole.Height, 6);
        Assert.Equal(48 + 6, button.Hole.Width, 6);
        Assert.Equal((48 + 6) / 2.0, button.HoleRadius, 6); // a round button gets a round ring
    }

    [Fact]
    public void ATargetInTheUpperHalfPutsThePopUpBelowAndOneInTheLowerHalfAbove()
    {
        TourLayout upper = TourGeometry.Layout(new TourRect(130, 75, 48, 48), 375, 667, Card, circular: true)!;
        TourLayout lower = TourGeometry.Layout(new TourRect(78, 603, 68, 64), 375, 667, Card, circular: false)!;

        Assert.Equal(TourSide.Below, upper.Side);
        Assert.True(upper.Card.Y >= upper.Hole.Bottom + TourGeometry.CardGap - 0.001);
        Assert.Equal(TourSide.Above, lower.Side);
        Assert.True(lower.Card.Bottom <= lower.Hole.Y - TourGeometry.CardGap + 0.001);
    }

    [Fact]
    public void ThePointerPointsAtTheTargetsCentreWhereTheCardAllowsIt()
    {
        TourLayout layout = TourGeometry.Layout(new TourRect(78, 603, 68, 64), 375, 667, Card, circular: false)!;

        Assert.Equal(112, layout.PointerX, 6);
    }

    [Fact]
    public void ACardTooTallForEitherSideIsCutToTheRoomAndStillClearsTheHole()
    {
        TourLayout layout = TourGeometry.Layout(new TourRect(8, 74, 359, 243), 375, 667, 600, circular: false)!;

        Assert.True(layout.CardClearOfHole);
        Assert.True(layout.Card.Height < 600);
        Assert.True(layout.CardMaxHeight >= layout.Card.Height - 0.001);
        Assert.True(layout.Card.Bottom <= 667 && layout.Card.Y >= 0);
    }

    [Fact]
    public void TheCardIsAtMost420WideAndCentresOnTheTargetOnAWideLayer()
    {
        TourLayout layout = TourGeometry.Layout(new TourRect(600, 1110, 68, 64), 834, 1194, Card, circular: false)!;

        Assert.Equal(TourGeometry.CardMaxWidth, layout.Card.Width, 6);
        Assert.True(layout.Card.X <= 600 + 34 && layout.Card.Right >= 600 + 34);
    }

    [Theory]
    [InlineData(double.NaN, 0, 10, 10)]
    [InlineData(0, 0, 0, 10)]
    [InlineData(0, 0, 10, 0)]
    [InlineData(0, 0, -5, 10)]
    [InlineData(-100, 0, 50, 10)]
    [InlineData(400, 0, 10, 10)]
    [InlineData(0, 700, 10, 10)]
    [InlineData(double.PositiveInfinity, 0, 10, 10)]
    public void ATargetThatCannotBeMeasuredOrIsOffTheLayerGivesNoLayout(double x, double y, double width, double height)
    {
        Assert.Null(TourGeometry.Layout(new TourRect(x, y, width, height), 375, 667, Card, circular: false));
    }

    [Fact]
    public void ALayerWithNoSizeGivesNoLayout()
    {
        Assert.Null(TourGeometry.Layout(new TourRect(10, 10, 50, 50), 0, 0, Card, circular: false));
    }

    [Fact]
    public void ARowScrolledPartlyOffIsRingedWhereItShowsAndOneAlmostGoneNot()
    {
        TourRect? partly = TourGeometry.Visible(new TourRect(8, -200, 359, 243), 375, 667);
        TourRect? sliver = TourGeometry.Visible(new TourRect(8, -240, 359, 243), 375, 667);

        Assert.Equal(new TourRect(8, 0, 359, 43), partly);
        Assert.Null(sliver);
    }

    [Fact]
    public void ARowPartlyBelowTheFoldIsCutAtTheBottom()
    {
        TourRect? visible = TourGeometry.Visible(new TourRect(8, 600, 359, 243), 375, 667);

        Assert.Equal(new TourRect(8, 600, 359, 67), visible);
    }

    [Fact]
    public void ARotationReplacesTheLayoutFromTheNewMeasure()
    {
        TourLayout portrait = TourGeometry.Layout(new TourRect(228, 603, 68, 64), 375, 667, Card, circular: false)!;
        TourLayout landscape = TourGeometry.Layout(new TourRect(4, 100, 68, 64), 667, 375, Card, circular: false)!;

        Assert.NotEqual(portrait.Hole, landscape.Hole);
        Assert.True(landscape.CardClearOfHole);
        Assert.True(landscape.Card.Right <= 667 - TourGeometry.CardMargin + 0.001);
    }
}
