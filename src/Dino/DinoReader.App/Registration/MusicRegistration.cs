using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Application.Usage;
using Sirous.Reading.Mobile.Shared;

namespace DinoReader.Registration;

public static class MusicRegistration
{
	private const string MusicFolder = "music";
	private const string MusicPackId = "dino-music";
	private static readonly TimeSpan CatalogTimeout = TimeSpan.FromSeconds(30);
	private static readonly HttpClient CatalogHttp = new();

	/// <summary>Slice 484: the background music: its tracks (downloaded one by one, Slice 656c), the native player and the one app-wide music.</summary>
	public static IServiceCollection AddMusic(this IServiceCollection services)
	{
		services.AddSingleton(_ => NewPackStore());
		services.AddSingleton(sp => NewQueue(sp.GetRequiredService<MusicPackStore>()));
		services.AddSingleton<IMusicPlayer, MusicPlayer>();
		services.AddSingleton<BackgroundMusic>();
		// Slice 598: the music page's preview has its own native player, so it never touches the playlist music's player.
		services.AddTransient(sp => new MusicPreview(new MusicPlayer(), sp.GetRequiredService<MusicPackStore>(), sp.GetRequiredService<BackgroundMusic>()));
		return services;
	}

	/// <summary>Slice 656c: starts the music download queue with the app, never waiting for the music page; books go first through <see cref="BookDownloadSignal"/>.</summary>
	public static void StartMusicDownloads(this IServiceProvider services)
	{
		MusicDownloadQueue queue = services.GetRequiredService<MusicDownloadQueue>();
		Connectivity.Current.ConnectivityChanged += (_, e) =>
		{
			if (e.NetworkAccess == NetworkAccess.Internet)
			{
				queue.NetworkBack();
			}
		};
		PackDownloadHost.CancelRequested += id =>
		{
			if (id == MusicPackId)
			{
				queue.CancelFromNotification();
			}
		};
		_ = BackgroundWork.Run(FallbackArea.Pack, () => queue.RunAsync(CancellationToken.None), FallbackReason.PackFailed);
	}

	// Slice 655: a saved order the parent never changed follows a newer list's default order, set right when the new list is read (before the playlist rebuilds).
	private static MusicPackStore NewPackStore()
	{
		var store = new MusicPackStore(Path.Combine(FileSystem.AppDataDirectory, MusicFolder), ReadTextAsync, PackConstants.CatalogUrl, AudioPackLog.Write);
		store.Replaced += MusicSettings.RebaseOrder;
		return store;
	}

	private static MusicDownloadQueue NewQueue(MusicPackStore store) => new(
		store,
		new PlatformMusicTrackFetcher(new MusicPackFetcher(CatalogHttp, AudioPackLog.Write)),
		BookDownloadSignal.Shared,
		MusicSettings.SavedOrder,
		() => DateTimeOffset.UtcNow,
		AudioPackLog.Write,
		new AndroidMusicKeepAlive());

	// The same catalog the audio packs read (packs-N/packs.json) and the track list it names.
	private static async Task<string> ReadTextAsync(string url, CancellationToken cancel)
	{
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
		timeout.CancelAfter(CatalogTimeout);
		return await CatalogHttp.GetStringAsync(url, timeout.Token).ConfigureAwait(false);
	}

	// Slice 656c C5: Android keeps the app alive with the voice packs' foreground service while tracks download; iPhone goes through the background URLSession instead (PlatformMusicTrackFetcher), so there is no scope.
	private sealed class AndroidMusicKeepAlive : IMusicKeepAlive
	{
		public IMusicKeepAliveScope Begin() => new Scope(PackDownloadHost.KeepAlive?.Begin(MusicPackId));

		private sealed class Scope(IPackKeepAliveScope? inner) : IMusicKeepAliveScope
		{
			public void Progress(double fraction) => inner?.Progress(fraction);

			public void Dispose() => inner?.Dispose();
		}
	}
}
