using DinoReader.Core;

namespace DinoReader.Tests;

public class LockBadgePlacementTests
{
	[Theory]
	[InlineData(200, 44)]
	[InlineData(100, 22)]
	public void TopOffsetIs22PercentOfTheCoverHeight(double height, double expected) =>
		Assert.Equal(expected, LockBadgePlacement.TopOffset(height), 6);

	[Theory]
	[InlineData(0)]
	[InlineData(-5)]
	[InlineData(double.NaN)]
	[InlineData(double.PositiveInfinity)]
	public void NoRealHeightMeansNoOffset(double height) =>
		Assert.Equal(0, LockBadgePlacement.TopOffset(height));
}
