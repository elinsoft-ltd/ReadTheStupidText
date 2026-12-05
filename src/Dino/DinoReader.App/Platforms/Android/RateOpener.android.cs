namespace DinoReader;

internal static partial class RateOpener
{
	// The Play listing: StoreUpdater opens market://details?id= and falls back to the web listing, so the two addresses live in one place.
	public static partial Task OpenAsync(Func<bool> stillAllowed) => stillAllowed() ? StoreUpdater.OpenStoreAsync() : Task.CompletedTask;
}
