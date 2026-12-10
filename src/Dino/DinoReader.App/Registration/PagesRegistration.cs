using Microsoft.Extensions.DependencyInjection;

namespace DinoReader.Registration;

public static class PagesRegistration
{
	// Pages are transient: each is opened with an explicit Load(story), never a one-shot
	// Shell hand-off to a cached page.
	public static IServiceCollection AddPages(this IServiceCollection services)
	{
		services.AddTransient<SonosLinkPage>(); // Slice 438: opened by SonosLinkRouter with the link code
		services.AddTransient<GalleryPage>();
		services.AddTransient<StorePage>();
		services.AddTransient<UpdatePage>();
		services.AddTransient<BackupPage>();
		services.AddTransient<LanguagePage>();
		services.AddTransient<SettingsTab>();
		services.AddTransient<StoryLanguagesPage>();
		services.AddTransient<ReadingSpeedPage>();
		services.AddTransient<AnimalSoundsPage>();
		services.AddTransient<MusicSettingsPage>(); // Slice 484
		services.AddTransient<UsageCountsPage>();
		services.AddTransient<AboutPage>();
		services.AddTransient<FirstRunPage>();
		services.AddTransient<FirstBooksPage>();
		services.AddSingleton<GrownUpMode>();
		services.AddTransient<RecordPage>();
		services.AddTransient<RecordIntroPage>();
		services.AddTransient<ReadingPage>();
		services.AddTransient<ReadingSession>();
		return services;
	}
}
