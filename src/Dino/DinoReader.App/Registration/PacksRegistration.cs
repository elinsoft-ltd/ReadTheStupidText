using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Mobile.Shared;

namespace DinoReader.Registration;

public static class PacksRegistration
{
	private const string AudioPackFolder = "audio-packs";

	/// <summary>The audio packs: the pack store and the side languages' pre-made audio for the shelf books.</summary>
	public static IServiceCollection AddPacks(this IServiceCollection services)
	{
		services.AddSingleton(provider => CreateAudioPackStore(provider));
		services.AddSingleton<ShelfAudioPacks>(); // Slice 262: the one owner of the side languages' pre-made audio for the shelf books
		return services;
	}

	// Slice 267: every pack download is counted (book id, language, closed outcome) and, through AudioPackLog, kept in the rolling log; no title or file name is carried.
	private static AudioPackStore CreateAudioPackStore(IServiceProvider services)
	{
		var store = new AudioPackStore(Path.Combine(FileSystem.AppDataDirectory, AudioPackFolder), FileSystem.CacheDirectory, new StoreAudioPackFetcher(), AudioPackLog.Write);
		var counter = services.GetRequiredService<UsageCounter>(); // resolved here, once, not inside the handler: a circular dependency shows at start-up, not at the first download
		store.Outcome += (bookId, language, detail, version) =>
		{
			AudioPackLog.Write($"pack {bookId}/{language}: {detail}");
			counter.RecordShelfBook(UsageEventName.AudioPackDownload, bookId, language, detail, version); // Slice 376 item 5: the pack version asked for is the count
		};
		return store;
	}
}
