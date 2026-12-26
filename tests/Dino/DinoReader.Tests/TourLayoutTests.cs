using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 701 part D1 and D6: the hole and the pop-up come only from the target's measured bounds in the layer's own space, the pop-up never covers its target, and a target that cannot be measured leaves no layer.</summary>
public partial class TourLayoutTests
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
        TourLayout row = TourGeometry.Layout(new TourRect(20, 74, 335, 243), 375, 667, Card, circular: false)!;
        TourLayout button = TourGeometry.Layout(new TourRect(130, 75, 48, 48), 375, 667, Card, circular: true)!;

        Assert.Equal(335 + 6, row.Hole.Width, 6);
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

    [Theory]
    [MemberData(nameof(Layers))]
    public void AFullWidthRowsRingStaysInsideTheSidesAndCentred(double width, double height)
    {
        TourLayout layout = TourGeometry.Layout(new TourRect(0, 112, width, 293), width, height, Card, circular: false)!;

        Assert.Equal(TourGeometry.HoleSideMargin, layout.Hole.X, 6);
        Assert.Equal(width - TourGeometry.HoleSideMargin, layout.Hole.Right, 6);
    }

    [Fact]
    public void ATargetNearOneSideIsCutEquallySoItsRingStaysCentred()
    {
        var lockTab = new TourRect(324.1, 829, 77.9, 64); // the Pixel's lock item: 3 dp more would leave 6.4 dp to the edge

        TourRect hole = TourGeometry.Layout(lockTab, 411.4, 914, Card, circular: false)!.Hole;

        Assert.Equal(411.4 - TourGeometry.HoleSideMargin, hole.Right, 6);
        Assert.Equal(lockTab.X + (lockTab.Width / 2), hole.X + (hole.Width / 2), 6);
        Assert.True(hole.X <= lockTab.X && hole.Right >= lockTab.Right, "the ring still goes round the tab");
    }

    [Theory]
    [InlineData(6, 8, 34, 3, 5, 40)] // the phone's circle: 8 in from the top right of the 48 dp tap area
    [InlineData(18, 4, 26, 17, 3, 28)] // a closed foldable's narrow cover: a 26 circle, 4 in
    public void TheDotsRingIsCentredOnTheWhiteCircleWithRoomForTheHole(double faceX, double faceY, double face, double x, double y, double side)
    {
        TourRect ringed = TourGeometry.CentredWithin(new TourRect(faceX, faceY, face, face), new TourRect(0, 0, 48, 48));

        Assert.Equal(new TourRect(x, y, side, side), ringed);
    }

    // The hole is tap-through: a part of it outside the ⋮'s tap area would hand the tap to the book's cover, which opens the book.
    [Theory]
    [InlineData(6, 8, 34)]
    [InlineData(18, 4, 26)]
    public void TheDotsHoleLiesInsideTheTapArea(double faceX, double faceY, double face)
    {
        var area = new TourRect(100, 60, 48, 48); // clear of the layer's sides, so only the ring's own size is checked
        var circle = new TourRect(area.X + faceX, area.Y + faceY, face, face);

        TourRect hole = TourGeometry.Layout(TourGeometry.CentredWithin(circle, area), 375, 667, Card, circular: true)!.Hole;

        Assert.True(hole.X >= area.X && hole.Y >= area.Y && hole.Right <= area.Right && hole.Bottom <= area.Bottom, $"{hole}");
        Assert.Equal(circle.X + (circle.Width / 2), hole.X + (hole.Width / 2), 6);
        Assert.Equal(circle.Y + (circle.Height / 2), hole.Y + (hole.Height / 2), 6);
    }

    [Fact]
    public void ACircleOutsideItsTapAreaIsRingedAsItIs()
    {
        var face = new TourRect(40, 8, 34, 34);

        Assert.Equal(face, TourGeometry.CentredWithin(face, new TourRect(0, 0, 48, 48)));
    }

    [Theory]
    [InlineData(26, 55, 36)] // the lock chip is 26 high: the 0:30 chip is the board's 36, centred on it
    [InlineData(44, 60, 44)] // words grown by the text size: never lower than the real chip
    public void TheTimeChipIsAsWideAsTheRealChipAndCentredOnIt(double chipHeight, double top, double height)
    {
        TourRect over = TourGeometry.ChipOver(new TourRect(119.7, 60, 115, chipHeight));

        Assert.Equal(new TourRect(119.7, top, 115, height), over);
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
