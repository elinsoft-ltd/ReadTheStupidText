using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 470: the takeover's sizes per slot count (the Design table) and how the slots split into rows.</summary>
public class NewBooksLayoutTests
{
    [Theory]
    [InlineData(1, 230, 19)]
    [InlineData(2, 160, 15)]
    [InlineData(3, 138, 15)]
    [InlineData(4, 138, 15)]
    [InlineData(5, 104, 13)]
    public void For_GivesTheDesignSizes(int slots, double cover, double title)
    {
        NewBooksLayoutSpec spec = NewBooksLayout.For(slots);
        Assert.Equal((cover, title), (spec.CoverWidth, spec.TitleSize));
    }

    [Theory]
    [InlineData(1, new[] { 1 })]
    [InlineData(2, new[] { 2 })]
    [InlineData(3, new[] { 2, 1 })]
    [InlineData(4, new[] { 2, 2 })]
    [InlineData(5, new[] { 3, 2 })]
    public void Rows_SplitTheSlotsAsTheMockWraps(int slots, int[] expected) =>
        Assert.Equal(expected, NewBooksLayout.Rows(slots));

    [Theory]
    [InlineData(2, 336)]
    [InlineData(4, 292)]
    [InlineData(5, 344)]
    public void TheWidestRow_FitsTheMaxWidthOfTheDesign(int slots, double max)
    {
        NewBooksLayoutSpec spec = NewBooksLayout.For(slots);
        int widest = NewBooksLayout.Rows(slots).Max();
        Assert.True(widest * spec.CoverWidth + (widest - 1) * NewBooksLayout.Gap <= max);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void ARowNeverIsWiderThanTheScreen_OnA360dpPhone(int slots)
    {
        const double available = 360 - 2 * 20;
        NewBooksLayoutSpec spec = NewBooksLayout.For(slots, available);
        int widest = NewBooksLayout.Rows(slots).Max();
        Assert.True(widest * spec.CoverWidth + (widest - 1) * NewBooksLayout.Gap <= available);
        Assert.True(spec.CoverWidth <= NewBooksLayout.For(slots).CoverWidth);
        Assert.Equal(NewBooksLayout.For(slots).TitleSize, spec.TitleSize);
    }

    [Fact]
    public void ANarrowScreen_ScalesTheCoverDown_AndAWideOneKeepsTheMock()
    {
        Assert.Equal(152, NewBooksLayout.For(2, 320).CoverWidth);
        Assert.Equal(96, NewBooksLayout.For(5, 320).CoverWidth);
        Assert.Equal(NewBooksLayout.For(5), NewBooksLayout.For(5, 400));
        Assert.Equal(NewBooksLayout.For(3), NewBooksLayout.For(3, 0));
    }

    [Fact]
    public void For_ClampsOutOfRangeCounts()
    {
        Assert.Equal(NewBooksLayout.For(1), NewBooksLayout.For(0));
        Assert.Equal(NewBooksLayout.For(5), NewBooksLayout.For(9));
    }
}
