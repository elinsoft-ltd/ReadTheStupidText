using Microsoft.Extensions.DependencyInjection;

namespace DinoReader.Registration;

public static class PreviewRegistration
{
	/// <summary>Slice 648 E3: the free preview's own library and sound-pack store in the cache folder (never the shelf's).</summary>
	public static IServiceCollection AddPreview(this IServiceCollection services)
	{
		services.AddSingleton(provider => new PreviewStore(FileSystem.CacheDirectory, provider.GetRequiredService<StoryTranslator>()));
		return services;
	}
}
