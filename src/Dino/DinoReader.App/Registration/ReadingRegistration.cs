using Microsoft.Extensions.DependencyInjection;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader.Registration;

// Slice 560: MauiProgram.cs calls one Add<Area> per file in Registration/. A new feature adds its own file and one call there.
public static class ReadingRegistration
{
	// Stories live under AppDataDirectory/stories/<id>/ and never leave the device.
	private const string StoriesFolder = "stories";

	/// <summary>The reading side: translation, voicing, the book library, the grown-up gate and what a story's actions need.</summary>
	public static IServiceCollection AddReading(this IServiceCollection services)
	{
		services.AddSingleton<StoryTranslator>();
		services.AddSingleton<StoryVoicing>();
		StoryJson.MainLanguageOf = AppLanguageForMigration; // Slice 286: books recorded before recordings had a language are filed under the app language when first read
		services.AddSingleton<IStoryLibrary>(_ => new FileStoryLibrary(Path.Combine(FileSystem.AppDataDirectory, StoriesFolder)));
		services.AddSingleton<GrownUpGate>();
		services.AddSingleton<ExternalActivityGuard>();
		services.AddSingleton<StoryActions>();
		return services;
	}

	// The app's real language, or null when the preference store cannot be read yet: the book is then read without migrating its older recordings (Slice 286).
	private static string? AppLanguageForMigration()
	{
		try
		{
			return LanguageChoice.Current();
		}
		catch (Exception ex) when (ex is InvalidOperationException or PlatformNotSupportedException)
		{
			// no-fallback: the older recordings stay unfiled and the book is migrated on a later read
			return null;
		}
	}
}
