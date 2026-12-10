using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
#if IOS
using Microsoft.Maui.LifecycleEvents;
#endif
using DinoReader.Core;
using DinoReader.Registration;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Application.Crashes;
using Sirous.Reading.Mobile.Shared;
using Sirous.Reading.Mobile.Shared.Crashes;
#if DEBUG
using Sirous.Reading.Mobile.Shared.Testing;
#endif

namespace DinoReader;

public static class MauiProgram
{
#if DEBUG
	// Slice 162: the iOS URL scheme of the Debug-only scripted-flow hooks (Android listens for a broadcast instead).
	private const string TestHookScheme = "dino-test";
#endif

	public static MauiApp CreateMauiApp()
	{
		// Slice 227: first of all, so even a crash during start-up leaves a pending report; it follows the grown-up's usage switch.
		CrashReporter.Start(CrashApp.Dino, UsageCounter.EnabledKey);
		// Before anything reads the culture (services, resources, the first page), including the UI thread's own.
		System.Globalization.CultureInfo preferredCulture = LanguageChoice.Preferred();
		bool deviceLanguageUnsupported = !UiLanguage.IsSupported(preferredCulture.Name); // Slice 273 part C: reported once the sink exists, below
		UiCulture.Apply(UiCulture.Resolve(preferredCulture));
		TextFlowHandlers.Register();
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<DinoApp>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("Fredoka.ttf", DinoFonts.Ui);
				fonts.AddFont("Fredoka-Medium.ttf", DinoFonts.UiMedium);
				fonts.AddFont("Andika-Regular.ttf", DinoFonts.Reading);
				fonts.AddFont("Andika-Bold.ttf", DinoFonts.ReadingBold);
				fonts.AddFont("Vazirmatn.ttf", DinoFonts.Persian);
			});

#if IOS
		builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<ContentPage, StatusBarPageHandler>()); // Slice 325 A4: per-page status-bar icon colour
#endif
		// Slice 278 part B: this registers the shared speech reader and voice services too, but nothing in Dino ever resolves them (ReadingSessionNeverAsksForASpeechEngineTests scans the sources for that).
		builder.AddMobileSharedServices();
		builder.Services.AddSingleton<ILanguageChangeNotifier, InertLanguageNotifier>(); // replaces the shared one (last registration wins): a language change must never start a voice pack download in Dino
		// Slice 560: one Add<Area> per file in Registration/, in the order the registrations always had. A new feature adds its own file and one call here.
		builder.Services
			.AddReading()
			.AddRecording()
			.AddShelf()
			.AddPacks()
			.AddMusic() // Slice 484
			.AddPurchases()
			.AddStore()
			.AddPages();
#if IOS
		AddSonosLinkHandlers(builder);
#endif

#if DEBUG
		builder.Logging.AddDebug();
		builder.AddTestHooks(TestHookScheme);
#endif

		MauiApp app = builder.Build();
		StoreClient.InstallProofSource(app.Services.GetRequiredService<StoreClient>()); // Slice 346: store requests for a sold book's files carry the store's purchase proof
		WireConfigFallbacks(app.Services); // before the first config fetch starts (FlushAsync and BeginCrashReports below), so a fast failure is not lost
		// Counts left from an earlier session go out now (Slice 133); the counter does nothing when counting is off.
		_ = app.Services.GetRequiredService<UsageCounter>().FlushAsync();
		BeginCrashReports(app.Services.GetRequiredService<AppConfigClient>());
		if (deviceLanguageUnsupported)
		{
			app.Services.GetRequiredService<Sirous.Reading.Application.Usage.IFallbackSink>().Report(
				Sirous.Reading.Application.Usage.FallbackArea.UiLanguage, Sirous.Reading.Application.Usage.FallbackReason.UiLanguageUnsupported);
		}

		string sessionId = app.Services.GetRequiredService<UsageCounter>().SessionId; // Slice 250: captured now, so the crash path never touches the container
		CrashReporter.SessionProvider = () => sessionId; // a crash or problem report names the launch's usage session
#if DEBUG
		TestHooks.Install(app.Services, TestHookScheme, code => (Microsoft.Maui.Controls.Application.Current as DinoApp)?.CompleteFirstRun(code) ?? false);
		DinoReader.Testing.DinoTestCommands.ChainUserReportHooks(); // Slice 451: chains onto the commands TestHooks.Install just registered, before CrashTestHook wraps them
		DinoReader.Testing.DinoTestCommands.ChainNewBooksHooks(); // Slice 470: the new-books takeover's setup hook
		DinoReader.Testing.DinoTestCommands.ChainBigShelfHooks(); // Slice 601: the big-shelf and main-stall hooks, and the stall meter's start
		CrashTestHook.Install(); // Slice 227: after the app's own Debug commands, so it chains onto them
#endif
		return app;
	}

	// Slice 273 part C: the config client reports "last good copy used" / "default used" through the app's sink. The sink only queues a count (it never fetches the config),
	// so reporting from the client's own failure path cannot loop. Wired after the build because the sink depends on the counter, which depends on the config client.
	private static void WireConfigFallbacks(IServiceProvider services)
	{
		var sink = services.GetRequiredService<Sirous.Reading.Application.Usage.IFallbackSink>();
		services.GetRequiredService<AppConfigClient>().FallbackReported = reason => sink.Report(Sirous.Reading.Application.Usage.FallbackArea.Config, reason);
	}

	// Slice 227: pending crash reports are posted a little after start-up, once the remote config says crashReports.enabled (default off).
	private static void BeginCrashReports(AppConfigClient config) =>
		CrashReporter.BeginSending(new CrashSendOptions(StoreClient.BaseAddress, () => config.Current.CrashReportsEnabled, () => config.HasCopy, () => config.RefreshAsync()));

#if IOS
	// Slice 438: under the UIKit scene lifecycle a link that opens the running app arrives in SceneOpenUrl, one that launches it in the connection options of SceneWillConnect (MAUI does not replay it).
	private static void AddSonosLinkHandlers(MauiAppBuilder builder) =>
		builder.ConfigureLifecycleEvents(events => events.AddiOS(ios => ios
			.SceneOpenUrl((_, contexts) => ReceiveSonosLinks(contexts))
			.SceneWillConnect((_, _, options) =>
			{
				ReceiveSonosLinks(options.UrlContexts);
				ReceiveUniversalLinks(options.UserActivities);
			})
			// Slice 479 A2: an https Universal Link arrives as a browsing-web user activity, on a cold start in the connection options and otherwise here.
			.SceneContinueUserActivity((_, activity) => ReceiveUniversalLink(activity))));

	private static bool ReceiveUniversalLinks(Foundation.NSSet<Foundation.NSUserActivity>? activities)
	{
		foreach (Foundation.NSUserActivity activity in activities?.ToArray() ?? [])
		{
			ReceiveUniversalLink(activity);
		}

		return false;
	}

	private static bool ReceiveUniversalLink(Foundation.NSUserActivity activity)
	{
		SonosLinkRouter.Receive(activity.WebPageUrl?.AbsoluteString); // only a browsing-web activity has a page url; SonosLink.CodeOf drops any other address

		return false;
	}

	private static bool ReceiveSonosLinks(Foundation.NSSet<UIKit.UIOpenUrlContext>? contexts)
	{
		foreach (UIKit.UIOpenUrlContext context in contexts?.ToArray() ?? [])
		{
			SonosLinkRouter.Receive(context.Url?.AbsoluteString);
		}

		return false; // never claims the URL: the Debug test hooks' own handler sees it too
	}
#endif
}
