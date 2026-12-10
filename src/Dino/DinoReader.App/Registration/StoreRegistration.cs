using Microsoft.Extensions.DependencyInjection;

namespace DinoReader.Registration;

public static class StoreRegistration
{
	/// <summary>The book store and what talks to the Worker: the store client, the remote config, usage counts and fallback reports.</summary>
	public static IServiceCollection AddStore(this IServiceCollection services)
	{
		services.AddSingleton<StoreClient>(provider =>
		{
			StoreClient client = ActivatorUtilities.CreateInstance<StoreClient>(provider);
			client.Background.BookLanded += item => provider.GetRequiredService<UsageCounter>().RecordStoreDownload(item, ageFilterSet: false, authorFilterSet: false); // Slice 459: a book the background queue lands counts as a store download, like the ones the picker fetched
			return client;
		});
		services.AddSingleton<FirstBookPrefetch>(); // Slice 459: the one owner of the first book's prefetch (started when the intro's story language is saved)
		services.AddSingleton<AppConfigClient>();
		services.AddSingleton<UsageCounter>();
		services.AddSingleton<Sirous.Reading.Application.Usage.IFallbackSink, DinoFallbackSink>(); // Slice 273 part B: the reading session and the app's own code report fallbacks through it
		services.AddSingleton<IBookTextSync, BookUpdater>(); // Slice 313: every store listing the shelf audio fetches first brings a behind book's text up to date, so a pack is never installed ahead of its text
		return services;
	}
}
