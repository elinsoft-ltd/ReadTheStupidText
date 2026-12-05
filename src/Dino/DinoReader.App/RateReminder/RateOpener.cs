namespace DinoReader;

/// <summary>
/// Where Rate Dino goes (Slice 503), one file per platform in <c>Platforms/</c>. Android opens Dino's Play listing, iOS the App Store's write-a-review page (never <c>requestReview</c>), Windows the Store's own rating dialog
/// with the Store's review page as the fallback. Called only after a parent passed the grown-up gate (Apple Kids rules, Slice 504).
/// </summary>
internal static partial class RateOpener
{
	/// <summary><paramref name="stillAllowed"/> is asked again right before any external link opens: false (grown-up mode locked meanwhile) opens nothing.</summary>
	public static partial Task OpenAsync(Func<bool> stillAllowed);
}
