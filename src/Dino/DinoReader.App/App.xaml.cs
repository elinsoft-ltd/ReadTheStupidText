using System.Diagnostics;
using System.Globalization;
using DinoReader.Core;
using DinoReader.Registration;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Application.Settings;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;
using Sirous.Reading.Mobile.Shared;
using Sirous.Reading.Mobile.Shared.Crashes;
using MainThreadSpans = DinoReader.Testing.MainThreadSpans; // Slice 601: Debug-only spans for the stall lines (a no-op in Release)

namespace DinoReader;

// Named DinoApp (not App) so it never collides with the "App" in DinoReader.App.
public partial class DinoApp : Microsoft.Maui.Controls.Application
{
	private readonly IServiceProvider _services;
	private readonly AwayTracker _away = new();
	private readonly AppConfigClient _config;
	private CancellationTokenSource? _capTimer;
	private NavigationPage? _navigation;
	private Window? _liveWindow; // Slice 780: the window that was activated last; Sonos opens a second one over the first, so "the first window" is not always the one in front

	// The window in front, else the first one open (Slice 780: a language change, the first run and a forced update act on this one, not on whichever window came first).
	private Window? LiveWindow() => _liveWindow is { } live && Windows.Contains(live) ? live : Windows.FirstOrDefault();

	// A late stop of a window that is no longer the live one (Android stops the old window only after the new one is in front) is not the app going to the background.
	private bool IsLive(Window window) => _liveWindow is not { } live || !Windows.Contains(live) || ReferenceEquals(live, window); // a live window that is no longer open is not the one in front
	private string? _uiScriptFont;
	private bool _launchCounted;
	private readonly CancellationTokenSource _bookUpdateCancel = new();
	private bool _bookUpdateStarted;

	public DinoApp(IServiceProvider services, AppConfigClient config)
	{
		InitializeComponent();
		// The kids' palette is light; night colours belong to ReadingTheme on the reading screen only.
		UserAppTheme = AppTheme.Light;
#if WINDOWS
		DinoReader.Resources.Strings.AppResources.UseClickWording = true; // Slice 235 part C: a hint that names the keyboard is read from its "...Windows" twin
#endif
		ApplyScriptFonts();
		_services = services;
		_config = config;
		ChangesMessageHost.WriteInstallMark(services.GetRequiredService<ISettingsStore>().Language is not null); // Slice 828: before anything here can store a language
		PasscodeStore.ResetOnFreshInstall(); // Slice 826 B3: a reinstall starts clean, also where the iPhone Keychain outlived the app
#if DINO_TEST_BOOKS
		DinoReader.Testing.ChangesMessageHook.Install();
#endif
#if DEBUG
		DinoReader.Testing.DinoTestCommands.ChainPasscodeHooks(); // Slice 826 B4: the Debug hook that opens Make a passcode
#endif
		NewBooksFlow.Usage = services.GetRequiredService<UsageCounter>(); // Slice 712: the pop-up's count
		NewBooksPushRouter.AttachUsage(services.GetRequiredService<UsageCounter>()); // Slice 712: a tap that started the app is counted now
		services.GetRequiredService<PictureSizeSource>().InitializeDevice(); // Slice 375 C: the display is read once here, on the main thread, never blocking later
		services.GetRequiredService<PictureSizeSource>().StartWatching(); // Slice 375 review #5: starts the iOS connection watcher now, so the first download already knows Wi-Fi from limited
		BackgroundWork.UseSink(new DinoFallbackSink(services.GetRequiredService<UsageCounter>())); // Slice 554: a failed background task is counted as a fallback with its area
		_ = services.GetRequiredService<ShelfAudioPacks>(); // Slice 313: its constructor subscribes to StagedBookUpdates.Swapped, so it must exist before the cold-start apply (GalleryPage) can swap a text
		StoreClient downloads = services.GetRequiredService<StoreClient>();
		StartTrialReminder(services.GetRequiredService<UsageCounter>(), downloads.Sales.Purchases); // Slice 777 part B: the day-5 reminder follows the subscription record
		_ = BackgroundWork.Run(FallbackArea.Store, () => Task.Run(downloads.SweepDownloadPartsAfterFirstLayoutAsync), FallbackReason.StoreFailed); // Slice 739b review 2: old book download parts go at app start, as the audio folder's do; Slice 775 C1d: after the first layout
		services.StartMusicDownloads(); // Slice 656c: the music tracks download from the first launch, below the books, never waiting for the music page
		services.GetRequiredService<StagedBookUpdates>().DiscardPartialFiles(); // Slice 375 D: once, here, before anything can stage: a later call would delete a staging in flight
		if (services.GetService<IStoryLibrary>() is FileStoryLibrary shelf)
		{
			shelf.Fallbacks = new DinoFallbackSink(services.GetRequiredService<UsageCounter>()); // Slice 273 part D: an unreadable book or shelf order is counted
		}

		// Contract: AppConfigClient raises Changed only on the main thread, so this handler may touch UI directly.
		_config.Changed += (_, _) => ShowUpdateIfRequired();
		PageAppearing += (_, page) => OnPageAppearing(page);
	}

	private static void OnPageAppearing(Page page)
	{
		if (UiScreen.ScreenOf(page) is { } screen)
		{
			UiScreen.Show(screen, page); // Slice 352: the gallery and the wizard name their own screens, every other page is named here
		}

		SystemBarIcons.ForPage(page);
#if DEBUG
		DinoReader.Testing.LayoutPassTrace.Attach(page); // Slice 400 item 3: Debug-only per-page layout trace
#endif
#if WINDOWS
		DinoTitleBar.ForPage(page); // Slice 235 part B: the title bar takes the page's colour
#endif
	}

	// Slice 775 C1d: once, at the page's first non-empty layout (no Loaded subscription), on every platform and in Release; it unsubscribes itself. A second window or a recreated activity builds its own page and calls the same
	// idempotent FirstLayoutDone.
	private static void OpenSavedListAtFirstLayout(Page page, StoreClient store)
	{
		void OnSizeChanged(object? sender, EventArgs e)
		{
			if (page.Width > 0 && page.Height > 0)
			{
				page.SizeChanged -= OnSizeChanged;
				store.FirstLayoutDone();
			}
		}

		page.SizeChanged += OnSizeChanged;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		// A new window (activity recreated, second desktop window) always starts locked.
		NewBooksFlow.Migrate(); // Slice 470: before anything can read the saved times
		_services.GetRequiredService<GrownUpMode>().Background(); // a store sheet that is open keeps the visit open (the activity may be recreated under it)
		using var span = MainThreadSpans.Measure(nameof(CreateWindow)); // Slice 606 (item e): app start's main-thread part, with its first page built inside
		var navigation = _navigation = BuildNavigation(RootPage());
		var window = new Window(navigation);
#if DEBUG
		DinoReader.Testing.StartupMarks.Mark("CreateWindow.PageBuilt"); // Slice 631 item 1: the first page is built; its handler and first layout follow
		DinoReader.Testing.StartupMarks.WatchFirstPage(window, navigation);
#endif
#if WINDOWS && !DEBUG
		StartTimeWatch.Watch(navigation, _services.GetRequiredService<UsageCounter>()); // Slice 764 item 4: the start's seconds, once per launch
#endif
		Action<string> openLink = code => OpenSonosLink(NavigationOf(window), code); // Slice 766: captures the window, so an ending window's Detach never equals (and removes) the live window's handler
		window.Created += (_, _) => SonosLinkRouter.Attach(openLink); // Slice 438: a link that started the app waits for the window
		window.Destroying += (_, _) => SonosLinkRouter.Detach(openLink); // a link arriving while the window is gone waits for the next one
		Func<DateTimeOffset, Task> openNewBooks = OpenNewBooksFromPushAsync;
		window.Created += (_, _) => NewBooksPushRouter.Attach(openNewBooks); // Slice 470 P3, P4: a notification tap that started the app waits for the window
		window.Destroying += (_, _) => NewBooksPushRouter.Detach(openNewBooks);
		Func<Task> openReminder = OpenTrialReminderAsync;
		window.Created += (_, _) => TrialReminderRouter.Attach(openReminder); // Slice 777 part B: a tap on the reminder that started the app waits for the window
		window.Destroying += (_, _) => TrialReminderRouter.Detach(openReminder);
		window.Activated += (_, _) => TrialReminderRouter.Attach(openReminder);
		window.Activated += (_, _) => MakeLive(window, openLink, openNewBooks);
		_ = BackgroundWork.Run(FallbackArea.Store, NewBooksPushController.RefreshAtStartAsync, FallbackReason.StoreFailed); // Slice 470 P6a: the topic follows the language and the UTC offset at every start
		StoreClient store = _services.GetRequiredService<StoreClient>();
		OpenSavedListAtFirstLayout(navigation, store); // Slice 775 C1d: the saved store list is read after the first layout, not beside the start
		_ = BackgroundWork.Run(FallbackArea.Store, store.StartPriceReadAsync, FallbackReason.StoreFailed); // Slice 647a: prices from the saved listing's ids, before any page or server list
		window.Resumed += (_, _) => ResumedWork(window, "App.RetryPrices", store.RetryPrices);
		AttachLockHandler(); // Slice 774: a lock closes the grown-up pages over the shelf
#if WINDOWS
		StartPicture.Follow(window, navigation); // Slice 764 item 6: the start picture goes when the first page has its first layout
		SingleInstanceHost.Attach(window); // Slice 764 item 2: shows a start that waited for the window; the key is given back when it is destroyed
		DinoWindowFrame.Attach(window); // Slice 235: size, minimum, remembered place and title bar of the desktop window
		DinoTitleBar.Watch(window); // Slice 235 part B: the title bar follows the top-most page, a modal opening or closing included
#endif
		var external = _services.GetRequiredService<ExternalActivityGuard>();
		CountRateOpenOnce(); // Slice 503: one open per app start
		window.Stopped += (_, _) => RateReminderHost.WindowStopped();
		window.Resumed += (_, _) => ResumedWork(window, "RateReminderHost.WindowResumed", RateReminderHost.WindowResumed); // Slice 601: the foreground event's main-thread subscribers each get a Debug-only span
		window.Stopped += (_, _) => OnStopped(NavigationOf(window), external, IsLive(window)); // Slice 766: its own pages; Android stops the old window only after the new one is in front
		window.Stopped += (_, _) => { if (IsLive(window)) { CountBackgroundAndFlush(); } };
		window.Destroying += (_, _) => FlushUsage("destroying"); // Slice 352: a Windows window close that raised no Stopped still sends what is queued (FlushAsync joins an overlapping call)
		window.Resumed += (_, _) => ResumedWork(window, "UiUsage.Resumed", UiUsage.Resumed); // Slice 352: counted only after a counted background, so the cold-start resume is not a return
		window.ModalPopped += (_, e) => UiScreen.ModalClosed(e.Modal); // Slice 352: a closed modal gives the screen back to the page beneath
		window.Stopped += (_, _) => { if (IsLive(window)) { _bookUpdateCancel.Cancel(); } };
		window.Stopped += (_, _) => { if (IsLive(window)) { _services.GetRequiredService<ShelfAudioPacks>().Repair.StopTicking(); } }; // Slice 360: the tick is a foreground one; Slice 780: a late stop of an ending Sonos window leaves the live one's work running
		CrashReporter.AttachTo(window); // Slice 227: the run marker for the unclean-exit report
		window.Resumed += (_, _) => ResumedWork(window, "App.OnWindowResumed", () => { if (IsLive(window)) { OnWindowResumed(NavigationOf(window)); } }); // Slice 774a: only the window's real Resumed, never the sheet's end below
		window.Resumed += (_, _) => ResumedWork(window, "App.OnResumed", () => OnResumed(NavigationOf(window), external));
		window.Resumed += (_, _) => ResumedWork(window, "App.ConfigRefresh", () => BackgroundWork.Run(FallbackArea.Config, () => _config.RefreshAsync(), FallbackReason.ConfigDefault));
		window.Resumed += (_, _) => ResumedWork(window, "App.ResumeShelfAudio", () => ResumeShelfAudio(force: false));
		var resume = _services.GetRequiredService<Sirous.Reading.Mobile.Shared.Network.PackResumeWatcher>(); // Slice 182: created and started with the window, not when a page first asks for it
		resume.Start();
		window.Resumed += (_, _) => ResumedWork(window, "PackResumeWatcher.NotifyForeground", resume.NotifyForeground);
		Action ended = () => OnResumed(_navigation!, external);
		external.Ended += ended;
		window.Destroying += (_, _) => external.Ended -= ended;
		// Resumed does not fire on a cold start, so the launch fetch is made here; the client joins an overlapping call.
		BackgroundWork.Run(FallbackArea.Config, CountLaunchAsync, FallbackReason.ConfigDefault);
		return window;
	}

	// The window's page now: RebuildRoot, ReplaceRoot and the update page replace the one it was created with.
	private NavigationPage NavigationOf(Window window) => window.Page as NavigationPage ?? _navigation!;

	// Slice 766: Sonos opens a second window over the app's own. When it ends, the first one is in front again, so the lock and a link or notification tap must reach that one. With one window this changes nothing.
	private void MakeLive(Window window, Action<string> openLink, Func<DateTimeOffset, Task> openNewBooks)
	{
		NavigationPage navigation = NavigationOf(window);
		_liveWindow = window;
#if DEBUG
		if (!ReferenceEquals(_navigation, navigation))
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[Window] another window is live again");
		}
#endif
		_navigation = navigation;
		SonosLinkRouter.Attach(openLink);
		NewBooksPushRouter.Attach(openNewBooks);
	}

	// Slice 777 part B: the reminder is worked out at every start and whenever a store read changes what the phone holds; the platform decides nothing (TrialReminder.Decide, Core).
	private void StartTrialReminder(UsageCounter usage, BookPurchases purchases)
	{
		TrialReminderHost.Attach(usage);
		TrialReminderPlatform.Install();
		purchases.Changed += (_, _) => _ = BackgroundWork.Run(FallbackArea.Store, () => TrialReminderHost.RefreshAsync(force: false), FallbackReason.StoreFailed);
		_ = BackgroundWork.Run(FallbackArea.Store, () => TrialReminderHost.RefreshAsync(force: true), FallbackReason.StoreFailed);
	}

	private const int ReminderTapShelfSeconds = 300; // how long a tap waits for the shelf (a first-run page can sit for a while)

	// Slice 777 part B: a tap on the reminder goes through the grown-up lock (never around it), then opens the Dino Plus page through the Store tab, as "See plans" does.
	private async Task OpenTrialReminderAsync()
	{
		for (int second = 0; second < ReminderTapShelfSeconds; second++)
		{
			bool done = await MainThread.InvokeOnMainThreadAsync(async () =>
			{
				if (!NewBooksFlow.OnShelf(_navigation))
				{
					return false;
				}

				if (await _services.GetRequiredService<GrownUpGate>().RequestAsync(_navigation!.Navigation, GateOrigin.Other)) // OnShelf has just checked it is not null
				{
					GrownUpMode mode = _services.GetRequiredService<GrownUpMode>();
					mode.Enter(); // the gate only answers yes; a shelf that is still locked shows no Store tab
					StorePage.RequestPlans(); // before the tab switch, so the Store's Appearing finds it
					mode.SelectTab(CornerTab.Store);
					StorePage.RequestPlansNow(); // Slice 829 B1: the Store tab was already open, so no Appearing comes
				}

				return true; // a wrong answer or a closed gate ends the tap: nothing opens
			});
			TrialReminderLog.Write($"tap second={second} done={done}");
			if (done)
			{
				return;
			}

			await Task.Delay(TimeSpan.FromSeconds(1));
		}
	}

	private bool _rateOpenCounted;

	// A second window (activity recreated) is not another app start.
	private void CountRateOpenOnce()
	{
		if (!_rateOpenCounted)
		{
			_rateOpenCounted = true;
			RateReminderHost.CountStart();
		}
	}

	// Slice 438: Sonos opened the app with a link code; the Link screen goes over whatever is showing. A second link while the screen is open gives it the new code.
	private void OpenSonosLink(NavigationPage navigation, string code)
	{
		if (navigation.CurrentPage is SonosLinkPage open)
		{
			open.Load(code);
			return;
		}

		var page = _services.GetRequiredService<SonosLinkPage>();
		page.Load(code);
		BackgroundWork.Run(FallbackArea.Ui, () => navigation.PushAsync(page), FallbackReason.TapFailed);
	}

	// Slice 774: when the shelf locks (a tap on the lock, "Back to the shelf" after buying) every grown-up page over the gallery closes (a Settings sub-page, the Record intro, ...), the way leaving the app does;
	// the gallery shows "Locked." when it is the page in front again (GrownUpMode keeps the reason until it has). A story opened to read keeps the page it was opened over: the reader is pushed on top of it.
	private void AttachLockHandler()
	{
		if (_lockHandlerAttached)
		{
			return;
		}

		_lockHandlerAttached = true;
		_services.GetRequiredService<GrownUpMode>().Locked += detail => MainThread.BeginInvokeOnMainThread(() =>
		{
			if (detail != LockCloseDetail.Story && _navigation is { } navigation)
			{
				BackgroundWork.Run(FallbackArea.Ui, () => CloseGrownUpPagesAsync(navigation), FallbackReason.TapFailed);
			}
		});
	}

	private bool _lockHandlerAttached;

	// Slice 470: the "new books" takeover, once per cold start, after the config fetch (it needs the update screen's verdict). The page goes up on the main thread.
	private Task ShowNewBooksAsync() => MainThread.InvokeOnMainThreadAsync(() =>
		new NewBooksFlow(_services.GetRequiredService<StoreClient>(), _services.GetRequiredService<GrownUpGate>(), _services.GetRequiredService<GrownUpMode>())
			.ShowOnColdStartAsync(_navigation, _config.UpdateRequired));

	private const int NewBooksTapShelfSeconds = 300; // review 3 #3: how long a tap waits for the shelf to come up (a first-run or language page can sit for a while)
	private const int NewBooksTapShelfAttempts = 3;  // tries once the shelf is up (a failed catalogue fetch is retried a little)
	private static readonly TimeSpan NewBooksTapRetry = TimeSpan.FromSeconds(1);

	// Slice 470 P3, P4: a tapped "new books" notification shows the takeover for the books since its release time, with no lock, even when it was seen before. The shelf may not be up yet (cold start, a modal open), so it tries
	// for a few seconds; a takeover already on screen, or a tap that never finds the shelf, ends it. The flow saves the shown time, so the 7 days restart.
	private async Task OpenNewBooksFromPushAsync(DateTimeOffset since)
	{
		int shelfTries = 0;
		for (int second = 0; second < NewBooksTapShelfSeconds && shelfTries < NewBooksTapShelfAttempts && !NewBooksFlow.IsShowing; second++)
		{
			(bool onShelf, bool shown) = await MainThread.InvokeOnMainThreadAsync(async () =>
				NewBooksFlow.OnShelf(_navigation)
					? (true, await new NewBooksFlow(_services.GetRequiredService<StoreClient>(), _services.GetRequiredService<GrownUpGate>(), _services.GetRequiredService<GrownUpMode>())
						.ShowSinceAsync(_navigation, since))
					: (false, false));
			NewBooksPushRouter.Log($"tap second={second} onShelf={onShelf} shown={shown}");
			if (shown)
			{
				return;
			}

			shelfTries += onShelf ? 1 : 0; // review 3 #3: only a try made with the shelf up counts; waiting for the shelf is not limited to 10 seconds
			await Task.Delay(NewBooksTapRetry);
		}

		if (!NewBooksFlow.IsShowing)
		{
			// Review 3 #3: the shelf was up and the books since the tap came back empty (or the catalogue failed), or the shelf never came up in five minutes: the tap stops holding the cold-start takeover back and that takeover runs as it would have without the tap.
			NewBooksPushRouter.Abandon(since);
			NewBooksPushRouter.Log("tap gave up, cold-start takeover runs");
			await ShowNewBooksAsync();
		}
	}

	// The launch count waits for the first config fetch, which says whether counting is on at all (Slice 134); the fetch is joined, not repeated.
	// Then the queue is sent, so a session with no reading still reports (the start-up flush ran before this count existed).
	private async Task CountLaunchAsync()
	{
		try
		{
			await _config.RefreshAsync();
			_ = BackgroundWork.Run(FallbackArea.Store, ShowNewBooksAsync, FallbackReason.UpdateCheckFailed); // Slice 470
			_ = BackgroundWork.Run(FallbackArea.Store, CheckBookUpdatesAsync, FallbackReason.UpdateCheckFailed);
			_ = BackgroundWork.Run(FallbackArea.Pack, () => _services.GetRequiredService<OldVoicePacksCleanup>().RunOnceAsync(), FallbackReason.PackSyncFailed); // never throws; a failed delete is reported and retried at the next start
			ResumeShelfAudio(force: true);
			if (_launchCounted)
			{
				return;
			}

			_launchCounted = true;
			var usage = _services.GetRequiredService<UsageCounter>();
			usage.RecordGeneral(UsageEventName.AppOpened, LanguageChoice.Current());
			UiScreen.CountLaunchScreen(); // Slice 352: the launch screen is counted once, here, unless a screen:shown was already recorded
			await usage.FlushAsync();
		}
		catch (Exception ex)
		{
			// no-fallback: counting is best effort and never reports itself
			Debug.WriteLine($"Dino Reader could not count the launch: {ex.Message}");
		}
	}

	// Slice 181: on a cold start, after the config fetch, the store's newer versions of the shelf's catalogue books are downloaded and staged, at most once every 7 days (BookUpdater keeps the time); the next cold start applies them (GalleryPage, StagedBookUpdates).
	// Once per process, never on resume. The token is cancelled when the window stops (the app goes to the background), even before the check starts, so a late start does not run;
	// it is never disposed (it has no timer), so a stop can never race a dispose. A forced-update screen skips the check.
	private async Task CheckBookUpdatesAsync()
	{
		if (_config.UpdateRequired || _bookUpdateStarted || _bookUpdateCancel.IsCancellationRequested)
		{
			return;
		}

		_bookUpdateStarted = true;
		try
		{
			var updater = new BookUpdater(
				_services.GetRequiredService<StoreClient>(), _services.GetRequiredService<StarterStories>(), _services.GetRequiredService<StagedBookUpdates>());
			CancellationToken token = _bookUpdateCancel.Token;
			await Task.Run(() => updater.RunIfDueAsync(token));
		}
		catch (OperationCanceledException)
		{
			// no-fallback: a cancelled check (the window stopped or a forced-update screen showed) is not a failed one
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Dino Reader could not check for book updates: {ex.Message}");
			ReportGeneralFallback(FallbackArea.Store, FallbackReason.UpdateCheckFailed); // Slice 273 part D: no update is staged this launch
		}
	}

	// Slice 262: at launch and when the app returns, a side language that still lacks packs the store has carries on (a cancelled one does not); a forced-update screen skips it.
	private void ResumeShelfAudio(bool force)
	{
		if (_config.UpdateRequired)
		{
			return;
		}

		try
		{
			var shelfAudio = _services.GetRequiredService<ShelfAudioPacks>();
			try
			{
				shelfAudio.Resume(force);
			}
			finally
			{
				shelfAudio.Repair.StartTicking(); // Slice 360: the hourly retry and the network-back watch run while the app is in the foreground, even when this resume threw
			}
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Dino Reader could not resume the shelf audio: {ex.Message}");
			ReportGeneralFallback(FallbackArea.Pack, FallbackReason.PackSyncFailed); // Slice 273 part D: the shelf audio is tried again at the next check
		}
	}

	// Slice 273 part D: a fallback about no book, from a launch-time catch. Counting never throws.
	private void ReportGeneralFallback(string area, string reason)
	{
		try
		{
			_services.GetRequiredService<UsageCounter>().RecordGeneralFallback(area, reason, LanguageChoice.Current());
		}
		catch (Exception)
		{
			// no-fallback: counting is best effort and never reports itself
		}
	}

	// Slice 352: app_backgrounded is queued first, in this one method, so the flush that follows always sends it.
	private void CountBackgroundAndFlush()
	{
		UiUsage.Backgrounded();
		FlushUsage("stopped");
	}

	// Counts made in a session with no reading are sent when the window stops, as the app goes to the background.
	private void FlushUsage(string reason = "other")
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Usage] flush on window {reason}"); // Slice 352: which window event sent the queue (stopped, destroying)
#endif
		// Run never throws; a failed send is counted as a fallback, which only queues locally and goes out with the next flush.
		BackgroundWork.Run(FallbackArea.Config, () => _services.GetRequiredService<UsageCounter>().FlushAsync(), FallbackReason.ConfigDefault);
	}

	private static NavigationPage BuildNavigation(Page root)
	{
#if DEBUG
		DinoReader.Testing.LayoutPassTrace.Attach(root); // Slice 400 item 3: before the first layout, so the cold-start burst is counted
#endif
		var navigation = new NavigationPage(root)
		{
			BarBackgroundColor = DinoTokens.Get(DinoTokens.Cream),
			BarTextColor = DinoTokens.Get(DinoTokens.Ink),
			FlowDirection = UiFlow.Screen,
		};
#if DEBUG
		navigation.Pushed += (_, e) => DinoReader.Testing.LayoutPassTrace.Attach(e.Page); // a pushed page; PageAppearing below still covers the rest
#endif
		return navigation;
	}

	// The language's own UI font (Farsi/Arabic, Korean, Hindi) is written into the shared styles before the pages of that language are built.
	private void ApplyScriptFonts()
	{
		string? family = UiCulture.IsRightToLeft ? DinoFonts.Persian : DinoFonts.ForLanguage(DinoReader.Resources.Strings.AppResources.Culture.Name);
		if (family != _uiScriptFont)
		{
			DinoFonts.UseForUi(Resources, family);
			_uiScriptFont = family;
		}
	}

	/// <summary>
	/// Replaces the whole page stack with a fresh gallery in the language just picked (the first run's hand-over, or a change on the
	/// Language page): XAML text is read when a page is built, so only new pages speak the new language, and the flow direction
	/// belongs to the new root. The window's stop/resume handlers follow its current page (<see cref="NavigationOf"/>).
	/// </summary>
	public void RebuildRoot()
	{
		UiCulture.Apply(LanguageChoice.Preferred());
		ApplyScriptFonts();
		if (Windows.FirstOrDefault() is not { } window)
		{
			return;
		}

		// A forced update raised while a pack downloaded must not be undone by the hand-over to the gallery.
		Page root = _config.UpdateRequired ? _services.GetRequiredService<UpdatePage>() : _services.GetRequiredService<GalleryPage>();
		window.Page = _navigation = BuildNavigation(root);
	}

#if DEBUG
	/// <summary>
	/// Debug test hook (Slice 162): finishes first run for <paramref name="code"/> like the first-run page (screen language, stored language, no
	/// intro, a fresh gallery root) and, since Slice 261, puts the four test books on the shelf (the app bundles none); false when there is no window. Difference, on purpose: it stays in kids' mode with no hand-over
	/// (flows tap the shelf's tiles).
	/// </summary>
	public bool CompleteFirstRun(string code)
	{
		// Acts only while the first-run page is showing: before that (no window, page not built yet) the caller retries, after it main is up and there is nothing to do.
		if (LiveWindow()?.Page is not NavigationPage { RootPage: FirstRunPage })
		{
			return false;
		}

		_services.GetRequiredService<ISettingsStore>().Language = LanguageChoice.ApplyScreens(code);
		OnboardingState.Clear(); // Slice 362: the hook skips the whole onboarding path
		FirstBooksGate.Pending = false;
		FirstBooksGate.StoryLanguagesPending = false;
		Testing.TourHook.MarkDoneUnlessStarted(); // Slice 701 part F: a skipped first run stays out of the tour (a flow opts in with `tour mode=reset`)
		Testing.LockWaysUpdateSuppress.Set(true); // Slice 826 part G: a skipped first run saves no ways, so the page after the update stays away (`seed-old-install` lifts it)
		Testing.TestBooks.StartAll(_services.GetRequiredService<StoreClient>()); // Slice 261: no book ships in the app, so a flow that skips the first run gets the four test books; the gallery waits for them
		RebuildRoot();
		return true;
	}

	/// <summary>
	/// Slice 376 item 2: <c>skip-first-run</c> on an install that already has a language. A persisted first-run or onboarding state left by an interrupted onboarding flow (the books pick, the story
	/// languages step, a saved listen/voice step) would show onboarding again on the next launch, so it is cleared. The hook log says which state forced it (likely cause of the "onboarding again
	/// after relaunch" reports of 2026-11-13; a device run proves it). There is no tour step any more (Slice 418). True when nothing was pending or the
	/// root was rebuilt; false when something was pending but there is no window yet (nothing is cleared, so the caller's retry sees the same state).
	/// </summary>
	public bool ClearPendingOnboarding()
	{
		var pending = new List<string>();
		if (FirstBooksGate.Pending) { pending.Add("books"); }
		if (FirstBooksGate.StoryLanguagesPending) { pending.Add("story-languages"); }
		bool clearStep = OnboardingState.Step is not null;
		if (clearStep) { pending.Add($"step-{OnboardingState.Step}"); }
		if (pending.Count > 0 && Windows.FirstOrDefault() is null)
		{
			return false;
		}

		Testing.TourHook.MarkDoneUnlessStarted(); // Slice 701 part F: as CompleteFirstRun
		Testing.LockWaysUpdateSuppress.Set(true); // Slice 826 part G: as CompleteFirstRun

		if (pending.Count > 0)
		{
			ClearAndRebuild(clearStep);
		}

		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"HOOK skip-first-run past-first-run pending={(pending.Count == 0 ? "none" : string.Join(',', pending))}");
		return true;
	}

	// The flags are cleared before the root is built (RootPage reads them); a rebuild that throws puts them back, so a later skip still sees what was pending.
	private void ClearAndRebuild(bool clearStep)
	{
		var savedStep = OnboardingState.Step;
		bool savedBooks = FirstBooksGate.Pending;
		bool savedLanguages = FirstBooksGate.StoryLanguagesPending;
		if (clearStep) { OnboardingState.Clear(); }
		FirstBooksGate.Pending = false;
		FirstBooksGate.StoryLanguagesPending = false;
		try
		{
			RebuildRoot();
		}
		catch
		{
			if (clearStep && savedStep is { } step) { OnboardingState.Begin(step); }
			FirstBooksGate.Pending = savedBooks;
			FirstBooksGate.StoryLanguagesPending = savedLanguages;
			throw;
		}
	}
#endif

	// A build below the config's minVersion opens on the "Please update" page and nothing else (Slice 132); a fresh install opens
	// on the first-run language page (Slice 93); every later start opens on the kids' gallery.
	private Page RootPage()
	{
		if (_config.UpdateRequired)
		{
			return _services.GetRequiredService<UpdatePage>();
		}

		if (FirstRunState.IsNeeded(_services.GetRequiredService<ISettingsStore>()))
		{
			return _services.GetRequiredService<FirstRunPage>();
		}

		if (FirstBooksGate.StoryLanguagesPending)
		{
			return ActivatorUtilities.CreateInstance<OnboardingLanguagesPage>(_services); // Slice 362: killed on step 2: it opens again; its Continue goes on to the listen step
		}

		FirstBooksGate.LeaveOldPicker(); // Slice 701: an install that updated while it stood on the removed book picker goes on at the listen step

		// Slice 362: a kill after the languages resumes the onboarding at its saved step (listen or voice). A step saved by the removed corner tour is no step any more (Slice 418): onboarding finishes normally
		// (the saved step is cleared and intro_ended is sent, so the intro does not stay open in the counts) and the shelf opens.
		if (OnboardingState.SavedOnOldCornerStep)
		{
			OnboardingRoute.Finish(_services);
		}

		if (OnboardingState.Step is { } step)
		{
			return new OnboardingResumePage(_services, step);
		}

		return _services.GetRequiredService<GalleryPage>();
	}

	/// <summary>
	/// Replaces the whole page stack with <paramref name="root"/> (Slice 362, Slice 701: every onboarding step is a root of its own, so nothing, the iOS edge swipe included, can return to an earlier step).
	/// The fresh root speaks the language applied at the first run.
	/// </summary>
	public void ReplaceRoot(Page root)
	{
		UiCulture.Apply(LanguageChoice.Preferred());
		ApplyScriptFonts();
		if (LiveWindow() is not { } window)
		{
			return;
		}

		foreach (ReadingPage replaced in _navigation?.Navigation.NavigationStack.OfType<ReadingPage>() ?? [])
		{
			replaced.ReleaseWhenReplaced(); // Slice 362: a reading page replaced as the root is never popped, so it stops its read and lets go of its handlers here
		}

		window.Page = _navigation = BuildNavigation(root);
	}

	// A fetched config can raise minVersion while the app is open: the update page then replaces everything, grown-up mode included.
	// Lowering it again never takes the page away; the next launch opens normally.
	private void ShowUpdateIfRequired()
	{
		if (!_config.UpdateRequired || LiveWindow() is not { } window || window.Page is NavigationPage { RootPage: UpdatePage })
		{
			return;
		}

		_services.GetRequiredService<GrownUpMode>().Leave();
		BackgroundWork.Run(FallbackArea.Ui, () => ReplaceWithUpdatePageAsync(window), FallbackReason.TapFailed);
	}

	// Modals are dismissed and the stack popped first, so a reading page stops its narration and a record page its recording
	// instead of carrying on behind the update page.
	private async Task ReplaceWithUpdatePageAsync(Window window)
	{
		if (_navigation is { } old)
		{
			for (int open = old.Navigation.ModalStack.Count; open > 0; open--)
			{
				await TryAsync(() => old.Navigation.PopModalAsync(animated: false));
			}

			await TryAsync(() => old.PopToRootAsync(animated: false));
			RateReminderHost.RecoverStaleCard(); // a rate card popped with them never told itself: close it now so its visit guard is released
		}

		window.Page = _navigation = BuildNavigation(_services.GetRequiredService<UpdatePage>());
	}

	// A grown-up area never stays open behind a locked phone or another app: leaving the app
	// returns to the gallery, so the gate is needed again. An activity the app started itself
	// (the file picker) stops the window too, so it is timed instead: a quick pick keeps the
	// grown-up pages, one that lasts past AwayTracker.DefaultThreshold (Home pressed, another
	// app) resets like any other absence. If the process is killed, the app restarts at the
	// gallery anyway: CreateWindow builds a fresh stack and nothing restores the old one.
	private void OnStopped(NavigationPage navigation, ExternalActivityGuard external, bool live)
	{
		if (_services.GetRequiredService<GrownUpMode>().Visit.IsGuarded)
		{
			CancelCapReset(); // a timer or an away time left by an earlier stop must not reset the pages under the sheet
			_away.Clear();
			if (live)
			{
				_services.GetRequiredService<GrownUpMode>().Visit.StoppedWhileGuarded(); // Slice 774a: a late stop of an ending window never marks the live one
			}

			return; // Slice 774: a store sheet (buying, redeem, manage) is open: the visit stays open, however long the sheet stays; its own call ends the guard
		}

		if (external.IsActive)
		{
			_away.Stopped(DateTimeOffset.UtcNow);
			ScheduleCapReset(navigation);
			return;
		}

		CancelCapReset();
		_away.Clear();
		BackgroundWork.Run(FallbackArea.Ui, () => CloseGrownUpPagesAsync(navigation), FallbackReason.TapFailed);
	}

	// The picker deferral is bounded: if the window is still away after the cap, reset anyway.
	private void ScheduleCapReset(NavigationPage navigation)
	{
		CancelCapReset();
		var timer = _capTimer = new CancellationTokenSource();
		BackgroundWork.Run(FallbackArea.Ui, () => ResetAfterCapAsync(navigation, timer.Token), FallbackReason.TapFailed);
	}

	private void CancelCapReset()
	{
		_capTimer?.Cancel();
		_capTimer = null;
	}

	private async Task ResetAfterCapAsync(NavigationPage navigation, CancellationToken token)
	{
		try
		{
			await Task.Delay(AwayTracker.ExternalActivityCap, token);
		}
		catch (OperationCanceledException)
		{
			// no-fallback: the away timer was cancelled
			return;
		}

		_away.Clear();
		await MainThread.InvokeOnMainThreadAsync(() => CloseGrownUpPagesAsync(navigation));
	}

	// Slice 819: on Windows MAUI raises Resumed inside the window's activation, before IWindow.Activated(); a subscriber that lets Windows deliver a message there (a network check) can let a deactivation reach IWindow.Deactivated() first, which throws "Window was already deactivated". So the subscriber runs after the activation, in subscription order, and not for a window that closed meanwhile. Android and iOS run it at once, as before.
	private static void ResumedWork(Window window, string name, Action action)
	{
#if WINDOWS
		AfterActivation.Run(post => window.Dispatcher.Dispatch(post), () => window.Handler is not null, () => Spanned(name, action));
#else
		Spanned(name, action);
#endif
	}

	// Slice 601: runs a main-thread subscriber of the foreground event inside a Debug-only span (the stall lines name it); Release compiles the measuring out and just calls the subscriber.
#if DEBUG
	private static void Spanned(string name, Action action)
	{
		using var span = MainThreadSpans.Measure(name);
		action();
	}
#else
	[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
	private static void Spanned(string name, Action action) => action();
#endif

	private void OnResumed(NavigationPage navigation, ExternalActivityGuard external)
	{
		CancelCapReset();
		if (_away.ReturnedTooLate(DateTimeOffset.UtcNow))
		{
			BackgroundWork.Run(FallbackArea.Ui, () => CloseGrownUpPagesAsync(navigation), FallbackReason.TapFailed);
		}
	}

	// Slice 774a: the window came back for real. A sheet that ended while it was stopped (and not just before this) means the buyer is long gone: lock now, pages closed, before a child can touch anything.
	private void OnWindowResumed(NavigationPage navigation)
	{
		if (_services.GetRequiredService<GrownUpMode>().Visit.Resumed(DateTimeOffset.UtcNow, LockVisit.ResumeGrace))
		{
			BackgroundWork.Run(FallbackArea.Ui, () => CloseGrownUpPagesAsync(navigation), FallbackReason.TapFailed);
		}
	}

	// Each step is attempted whatever the one before did: a modal that will not dismiss must
	// not leave the grown-up pages open behind it.
	private async Task CloseGrownUpPagesAsync(NavigationPage navigation)
	{
		// First and synchronous: kids' mode must hold whatever the navigation steps below do.
		_services.GetRequiredService<GrownUpMode>().Leave();
		await TryAsync(() => DismissGatesAsync(navigation));
		bool popped = await TryAsync(() => PopGrownUpPagesAsync(navigation));
#if DEBUG
		if (popped)
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[GrownUps] closed on stop"); // the settings-page-survives-background flow's expect-log marker: the same process ran the pop (RTST-TEST tag)
		}
#endif
	}

	private static async Task DismissGatesAsync(NavigationPage navigation)
	{
		foreach (GatePage gate in navigation.Navigation.ModalStack.OfType<GatePage>().ToList())
		{
			await TryAsync(gate.DismissAsync);
		}
	}

	private static async Task PopGrownUpPagesAsync(NavigationPage navigation)
	{
		if (navigation.Navigation.NavigationStack.Any(p => p is IGrownUpPage))
		{
			await navigation.PopToRootAsync(animated: false);
		}
	}

	private static async Task<bool> TryAsync(Func<Task> step)
	{
		try
		{
			await step();
			return true;
		}
		catch (Exception ex)
		{
			// no-fallback: logged only; the next reset step is still tried
			Debug.WriteLine($"Dino Reader grown-up reset step failed: {ex}");
			return false;
		}
	}
}
