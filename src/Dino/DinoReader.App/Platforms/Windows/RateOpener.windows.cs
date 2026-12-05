using System.Diagnostics;
using Windows.Services.Store;

namespace DinoReader;

internal static partial class RateOpener
{
	private const string ReviewPageUri = "ms-windows-store://review/?ProductId=" + StoreUpdater.WindowsStoreId;

	// The Store's own rating dialog; WasUpdated says whether a rating was saved and is only logged (the reminder stops for good once Rate Dino is tapped). An error status or a throw opens the Store's review page instead;
	// a user-cancelled dialog is the user's answer and opens nothing.
	public static async partial Task OpenAsync(Func<bool> stillAllowed)
	{
		try
		{
			if (StoreUpdater.WindowedContext() is { } context)
			{
				StoreRateAndReviewResult result = await context.RequestRateAndReviewAppAsync();
				Debug.WriteLine($"Dino Reader rate dialog status={result.Status} updated={result.WasUpdated}");
				if (result.Status is StoreRateAndReviewStatus.Succeeded or StoreRateAndReviewStatus.CanceledByUser)
				{
					return;
				}
			}
		}
		catch (Exception ex)
		{
			// no-fallback: whatever the Store API throws (no sign-in, unpackaged, bad window handle), the Store's review page opens instead; not a usage-counted fallback
			Debug.WriteLine($"Dino Reader could not show the Store rating dialog: {ex.Message}");
		}

		if (stillAllowed()) // locked while the dialog was up or failing: no external link for a child
		{
			await OpenReviewPageAsync();
		}
	}

	private static async Task OpenReviewPageAsync()
	{
		try
		{
			await Launcher.Default.OpenAsync(new Uri(ReviewPageUri));
		}
		catch (Exception ex) when (ex is InvalidOperationException or FeatureNotSupportedException)
		{
			// no-fallback: logged only; the review page is not opened
			Debug.WriteLine($"Dino Reader could not open the Store review page: {ex.Message}");
		}
	}
}
