namespace DinoReader.Core;

/// <summary>Slice 398 (mock SB6) and Slice 690: where a locked book's lock badge sits on its cover. The offset is applied as a translation (it never enters measure), because a margin derived from the cover's own height made the tile's height depend on the badge and the tile re-laid itself out for ever beside the side rail.</summary>
public static class LockBadgePlacement
{
	/// <summary>The badge's top edge is 22% of the cover's height down.</summary>
	public const double TopShare = 0.22;

	/// <summary>How far down the badge is moved for a cover of this height; 0 until the cover has a real height.</summary>
	public static double TopOffset(double coverHeight) =>
		double.IsFinite(coverHeight) && coverHeight > 0 ? coverHeight * TopShare : 0;
}
