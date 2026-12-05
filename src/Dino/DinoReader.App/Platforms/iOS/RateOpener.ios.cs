using System.Diagnostics;

namespace DinoReader;

internal static partial class RateOpener
{
	// Never requestReview (Apple allows it only a few times a year and not from a button): the App Store's own write-a-review page.
	public static async partial Task OpenAsync(Func<bool> stillAllowed)
	{
		try
		{
			if (!stillAllowed())
			{
				return;
			}

			await Launcher.Default.OpenAsync(new Uri(IosUpdateTarget.WriteReviewPage));
		}
		catch (Exception ex) when (ex is InvalidOperationException or FeatureNotSupportedException)
		{
			// no-fallback: logged only; the review page is not opened
			Debug.WriteLine($"Dino Reader could not open the review page: {ex.Message}");
		}
	}
}
