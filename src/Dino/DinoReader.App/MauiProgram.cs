using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
#if IOS || (DEBUG && ANDROID)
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
#if DINO_STALL_SPANS && (ANDROID || IOS)
		DinoReader.Testing.MainThreadStallTrace.Start(); // Slice 631 item 1: first of all, so the stall meter's first window holds the app object's build too (not on Windows: the tick posts to a main thread that does not exist yet there; the Debug hooks start it later)
#endif
#if DEBUG
		DinoReader.Testing.StartupMarks.Mark("CreateMauiApp.Begin");
#endif
		// Slice 227: first of all, so even a crash during start-up leaves a pending report; it follows the grown-up's usage switch.
		CrashReporter.Start(CrashApp.Dino, UsageCounter.EnabledKey);
		// Before anything reads the culture (services, resources, the first page), including the UI thread's own.
		System.Globalization.CultureInfo preferredCulture = LanguageChoice.Preferred();
		bool deviceLanguageUnsupported = !UiLanguage.IsSupported(preferredCulture.Name); // Slice 273 part C: reported once the sink exists, below
		UiCulture.Apply(UiCulture.Resolve(preferredCulture));
		TextFlowHandlers.Register();
		var builder = MauiApp.CreateBuilder();
		DinoReader.Testing.StallSpanProbe.Start(builder); // Slice 672: nothing unless built with DINO_STALL_SPANS
#if DINO_BOOK_DATABASE_PROBE && !DEBUG
		DinoReader.Testing.BookDatabaseProbe.StartOnce(); // Slice 789 A1: only a build made with -p:DinoBookDatabaseProbe=true
#endif
		builder
			.UseMauiApp<DinoApp>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("Fredoka.ttf", DinoFonts.Ui);
				fonts.AddFont("Fredoka-Medium.ttf", DinoFonts.UiMedium);
				fonts.AddFont("Fredoka-SemiBold.ttf", DinoFonts.UiSemiBold);
				fonts.AddFont("Andika-Regular.ttf", DinoFonts.Reading);
				fonts.AddFont("Andika-Bold.ttf", DinoFonts.ReadingBold);
				fonts.AddFont("Vazirmatn.ttf", DinoFonts.Persian);
				fonts.AddFont("Vazirmatn-ExtraBold.ttf", DinoFonts.PersianExtraBold);
				fonts.AddFont("NotoSansKR-Regular.otf", DinoFonts.Korean);
				fonts.AddFont("NotoSansDevanagari-Regular.ttf", DinoFonts.Hindi);
			});

#if IOS
		builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<ContentPage, StatusBarPageHandler>()); // Slice 325 A4: per-page status-bar icon colour
#endif
#if WINDOWS
		builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<ToggleSwitch, ToggleSwitchHandler>()); // Slice 826 part E: Windows reads the switch as a toggle (on or off, enabled or not)
#endif
		// Slice 278 part B: this registers the shared speech reader and voice services too, but nothing in Dino ever resolves them (ReadingSessionNeverAsksForASpeechEngineTests scans the sources for that).
		builder.AddMobileSharedServices();
		builder.Services.AddSingleton<ILanguageChangeNotifier, InertLanguageNotifier>(); // replaces the shared one (last registration wins): a language change must never start a voice pack download in Dino
		builder.Services.AddSingleton<DinoReader.Core.IDeviceUnlock>(sp => MakeDeviceUnlock(sp.GetRequiredService<ExternalActivityGuard>())); // Slice 826 part A: the phone's own face, fingerprint or code box; no page uses it yet
		// Slice 560: one Add<Area> per file in Registration/, in the order the registrations always had. A new feature adds its own file and one call here.
		builder.Services
			.AddReading()
			.AddRecording()
			.AddShelf()
			.AddPacks()
			.AddMusic() // Slice 484
			.AddPlaylists() // Slice 598
			.AddPurchases()
			.AddStore()
			.AddPreview() // Slice 648 E3
			.AddPages();
#if IOS
		AddSonosLinkHandlers(builder);
#endif

#if DEBUG
		builder.Logging.AddDebug();
		builder.AddTestHooks(TestHookScheme);
#if ANDROID || IOS
		AddStartupMarks(builder); // Slice 631 item 1: the platform's own start-up steps
#endif
		DinoReader.Testing.StartupMarks.Mark("CreateMauiApp.BuilderConfigured");
#endif

#if ANDROID || IOS
		MauiApp app;
		using (DinoReader.Testing.MainThreadSpans.Measure("CreateMauiApp.Build")) // Slice 631 item 1: Debug-only span (nothing in Release); not on Windows, whose main thread does not exist yet
		{
			app = builder.Build();
		}
#else
		MauiApp app = builder.Build();
#endif

#if DEBUG
		DinoReader.Testing.StartupMarks.Mark("CreateMauiApp.Built");
#endif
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
		DinoReader.Testing.DinoTestCommands.ChainTrialReminderHooks(); // Slice 777 part B: the day-5 reminder's set-ahead hook
		DinoReader.Testing.DinoTestCommands.ChainBigShelfHooks(); // Slice 601: the big-shelf and main-stall hooks, and the stall meter's start
		DinoReader.Testing.DinoTestCommands.ChainGateSolveHooks(); // Slice 638: the gate-solve hook
		DinoReader.Testing.DinoTestCommands.ChainDeviceUnlockHooks(); // Slice 826 part A: the device-unlock hook (a fake answer from the phone's own box)
		DinoReader.Testing.DinoTestCommands.ChainMusicDownloadHooks(); // Slice 656d: hold the music queue, fake a track's percent
		CrashTestHook.Install(); // Slice 227: after the app's own Debug commands, so it chains onto them
		DinoReader.Testing.StartupMarks.Mark("CreateMauiApp.End");
		DinoReader.Testing.StartupMarks.Flush(); // Slice 631 item 1: the marks made so far are written now that the services exist
#endif
		return app;
	}

	// Slice 826 part A: the phone's own box; a Debug build, and the Windows test package (part D), wraps it so the device-unlock hook can give a fake answer.
	private static DinoReader.Core.IDeviceUnlock MakeDeviceUnlock(ExternalActivityGuard guard)
	{
		DinoReader.Core.IDeviceUnlock real = new DeviceUnlockService(guard);
#if DEBUG || DINO_TEST_BOOKS
		return new DinoReader.Testing.TestableDeviceUnlock(real);
#else
		return real;
#endif
	}

#if DEBUG && (ANDROID || IOS)
	// Slice 631 item 1: Debug-only marks at the platform's own start-up steps, the one piece of the first stall window no span of ours can wrap. Android: activity created / post-created / resumed; iOS: scene connected / activated.
	private static void AddStartupMarks(MauiAppBuilder builder) =>
		builder.ConfigureLifecycleEvents(events =>
		{
#if ANDROID
			events.AddAndroid(android => android
				.OnCreate((_, _) => DinoReader.Testing.StartupMarks.Mark("Android.Activity.OnCreate"))
				.OnPostCreate((_, _) => DinoReader.Testing.StartupMarks.Mark("Android.Activity.OnPostCreate"))
				.OnResume(_ => DinoReader.Testing.StartupMarks.Mark("Android.Activity.OnResume")));
#else
			events.AddiOS(ios => ios
				.SceneWillConnect((_, _, _) => DinoReader.Testing.StartupMarks.Mark("iOS.Scene.WillConnect"))
				.SceneOnActivated(_ => DinoReader.Testing.StartupMarks.Mark("iOS.Scene.Activated")));
#endif
		});
#endif

	// Slice 273 part C: the config client reports "last good copy used" / "default used" through the app's sink. The sink only queues a count (it never fetches the config),
	// so reporting from the client's own failure path cannot loop. Wired after the build because the sink depends on the counter, which depends on the config client.
	private static void WireConfigFallbacks(IServiceProvider services)
	{
		var sink = services.GetRequiredService<Sirous.Reading.Application.Usage.IFallbackSink>();
		services.GetRequiredService<AppConfigClient>().FallbackReported = reason => sink.Report(Sirous.Reading.Application.Usage.FallbackArea.Config, reason);
	}

	// Slice 227: pending crash reports are posted a little after start-up, once the remote config says crashReports.enabled (default off).
	private static void BeginCrashReports(AppConfigClient config) =>
		CrashReporter.BeginSending(new CrashSendOptions(StoreClient.BaseAddress, () => config.Current.CrashReportsEnabled, () => config.HasCopy, () => config.RefreshAsync(), StoreClient.Label)); // Slice 786 F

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
