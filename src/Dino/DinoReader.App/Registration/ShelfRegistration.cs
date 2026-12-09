using Microsoft.Extensions.DependencyInjection;

namespace DinoReader.Registration;

public static class ShelfRegistration
{
	/// <summary>The books on the shelf: launch clean-ups, the starter books, the high-resolution upgrades and staged book updates.</summary>
	public static IServiceCollection AddShelf(this IServiceCollection services)
	{
		services.AddSingleton<OldVoicePacksCleanup>(); // Slice 278 part B review: deletes the old voice packs once, started at launch
		services.AddSingleton<OwnBooksCleanup>(); // Slice 278 A3: deletes the families' own books once, started by GalleryPage.OnAppearing, once per app run
		services.AddSingleton<StarterStories>();
		services.AddSingleton<HighResUpgrades>(); // Slice 375 D: the books waiting for their high-res pack
		services.AddSingleton<PictureSizeSource>(); // Slice 375 C: this device's class and connection for the picture size
		services.AddSingleton<HighResUpgradeRunner>();
		services.AddSingleton<StagedBookUpdates>();
		return services;
	}
}
