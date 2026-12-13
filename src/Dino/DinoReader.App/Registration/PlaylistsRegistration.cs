using DinoReader.Playlists;
using Microsoft.Extensions.DependencyInjection;

namespace DinoReader.Registration;

public static class PlaylistsRegistration
{
	/// <summary>Slice 598: the playlists' file and the Playlists tab.</summary>
	public static IServiceCollection AddPlaylists(this IServiceCollection services)
	{
		services.AddSingleton(_ => new PlaylistStore(FileSystem.AppDataDirectory));
		services.AddTransient<PlaylistsTab>();
		return services;
	}
}
