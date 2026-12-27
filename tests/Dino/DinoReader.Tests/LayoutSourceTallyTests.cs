using DinoReader.Testing;
using Xunit;

namespace DinoReader.Tests;

/// <summary>The Debug layout trace's source counts (Slice 690 item 1): which element raised a burst's events.</summary>
public class LayoutSourceTallyTests
{
	[Fact]
	public void NothingCounted_TopIsEmpty()
	{
		Assert.Equal(string.Empty, new LayoutSourceTally().TakeTop());
	}

	[Fact]
	public void BusiestKeyFirst_DeeperFirstAmongEquals()
	{
		var tally = new LayoutSourceTally();
		Record(tally, "Grid#GalleryRoot@1", 1, measure: 3);
		Record(tally, "AspectRatioView@6", 6, measure: 3);
		Record(tally, "Label@7", 7, measure: 9);

		Assert.Equal("Label@7 m=9 s=0; AspectRatioView@6 m=3 s=0; Grid#GalleryRoot@1 m=3 s=0", tally.TakeTop());
	}

	[Fact]
	public void SizeChanges_AreCountedBesideMeasures()
	{
		var tally = new LayoutSourceTally();
		tally.Record("CornerTabs@2", 2, measure: true);
		tally.Record("CornerTabs@2", 2, measure: false);
		tally.Record("CornerTabs@2", 2, measure: false);

		Assert.Equal("CornerTabs@2 m=1 s=2", tally.TakeTop());
	}

	// Slice 704 A6: among equal measure counts the one with more size changes comes first, whatever its depth (the tie-break is ThenByDescending(Size)).
	[Fact]
	public void EqualMeasures_MoreSizeChangesFirst_BeforeDepth()
	{
		var tally = new LayoutSourceTally();
		tally.Record("Deep@9", 9, measure: true);
		tally.Record("Deep@9", 9, measure: false);
		tally.Record("Shallow@1", 1, measure: true);
		tally.Record("Shallow@1", 1, measure: false);
		tally.Record("Shallow@1", 1, measure: false);

		Assert.Equal("Shallow@1 m=1 s=2; Deep@9 m=1 s=1", tally.TakeTop());
	}

	// The same key counted as both kinds stays one row, its two counts side by side, and ranks by its measures first.
	[Fact]
	public void AKeyRecordedAsBothKinds_IsOneRowRankedByMeasuresFirst()
	{
		var tally = new LayoutSourceTally();
		tally.Record("Mixed@3", 3, measure: false);
		tally.Record("Mixed@3", 3, measure: false);
		tally.Record("Mixed@3", 3, measure: false);
		tally.Record("Mixed@3", 3, measure: true);
		tally.Record("Only@4", 4, measure: true);
		tally.Record("Only@4", 4, measure: true);

		Assert.Equal("Only@4 m=2 s=0; Mixed@3 m=1 s=3", tally.TakeTop());
	}

	[Fact]
	public void OnlyTheTopFive_AndTakingStartsAgain()
	{
		var tally = new LayoutSourceTally();
		for (int i = 0; i < LayoutSourceTally.TopCount + 3; i++)
		{
			Record(tally, $"View{i}@1", 1, measure: i + 1);
		}

		Assert.Equal(LayoutSourceTally.TopCount, tally.TakeTop().Split("; ").Length);
		Assert.Equal(string.Empty, tally.TakeTop());
	}

	[Fact]
	public void KeyAndLine_NameTypeIdDepthPageAndPasses()
	{
		Assert.Equal("StackLayout#Rail@4", LayoutSourceTally.KeyOf("StackLayout", "Rail", 4));
		Assert.Equal("Label@2", LayoutSourceTally.KeyOf("Label", null, 2));
		Assert.Equal("[Layout] source page=GalleryPage passes=640 top=Label@7 m=9 s=0", LayoutSourceTally.Format("GalleryPage", 640, "Label@7 m=9 s=0"));
	}

	private static void Record(LayoutSourceTally tally, string key, int depth, int measure)
	{
		for (int i = 0; i < measure; i++)
		{
			tally.Record(key, depth, measure: true);
		}
	}
}
