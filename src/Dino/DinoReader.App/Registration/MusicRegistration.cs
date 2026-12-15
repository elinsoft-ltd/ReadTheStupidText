using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application.Reading;

namespace DinoReader.Registration;

public static class MusicRegistration
{
	private const string MusicFolder = "music";
	private static readonly TimeSpan CatalogTimeout = TimeSpan.FromSeconds(30);
	private static readonly HttpClient CatalogHttp = new();

	/// <summary>Slice 484: the background music: its pack (downloaded like an audio pack), the native player and the one app-wide music.</summary>
	public static IServiceCollection AddMusic(this IServiceCollection services)
	{
		services.AddSingleton(_ => NewPackStore());
		services.AddSingleton<IMusicPlayer, MusicPlayer>();
		services.AddSingleton<BackgroundMusic>();
		// Slice 598: the music page's preview has its own native player, so it never touches the playlist music's player.
		services.AddTransient(sp => new MusicPreview(new MusicPlayer(), sp.GetRequiredService<MusicPackStore>(), sp.GetRequiredService<BackgroundMusic>()));
		return services;
	}

	// Slice 655: a saved order the parent never changed follows a newer pack's default order, set right when the update replaces the pack (before the playlist rebuilds).
	private static MusicPackStore NewPackStore()
	{
		var store = new MusicPackStore(Path.Combine(FileSystem.AppDataDirectory, MusicFolder), FileSystem.CacheDirectory, new MusicPackFetcher(CatalogHttp), ReadCatalogAsync, AudioPackLog.Write);
		store.Replaced += MusicSettings.RebaseOrder;
		return store;
	}

	// The same catalog the audio packs read (packs-N/packs.json); the music entry is found in it by MusicPackEntry.Find.
	private static async Task<string> ReadCatalogAsync(CancellationToken cancel)
	{
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
		timeout.CancelAfter(CatalogTimeout);
		return await CatalogHttp.GetStringAsync(PackConstants.CatalogUrl, timeout.Token).ConfigureAwait(false);
	}
}
