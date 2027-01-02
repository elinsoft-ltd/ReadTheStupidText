using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using DinoReader.Core;
using DinoReader.Core.Playlists;
using DinoReader.Playlists;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Application.Settings;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;
using Sirous.Reading.Domain.Reading;
using Sirous.Reading.Mobile.Shared.Crashes;
using Sirous.Reading.Mobile.Shared.Waiting;
using MainThreadSpans = DinoReader.Testing.MainThreadSpans; // Slice 601: Debug-only spans for the stall lines (a no-op in Release)

namespace DinoReader;

public partial class GalleryPage : ContentPage, IDinoKeyTarget, IInkUnderStatusBar
{
	// Slice 418: there is no ink corner header any more, so the status bar's clock and battery are always dark on the cream (Slice 325 A4 made them light over the corner's ink).
	bool IInkUnderStatusBar.InkUnderStatusBar => false;

	private const double LanguageMenuGap = 6;
	private const string TileTitleHeightKey = "TileTitleHeight";
	private const string TileWidthKey = "TileWidth";
	private const string TileTitleLinesKey = "TileTitleLines";
	private const string TileSpacingKey = "TileSpacing";
	private const string TileTitleSizeKey = "TileTitleSize";
	private const string TileMenuCircleKey = "TileMenuCircle";
	private const string TileMenuRadiusKey = "TileMenuRadius";
	private const string TileMenuMarginKey = "TileMenuMargin";
	private const string TileMenuGlyphKey = "TileMenuGlyph";
	private const string ProbeLine = "\u00A0"; // one line of TitleProbe
	private const string TileCoverRadiusKey = "TileCoverRadius";
	private const string TileShadowOpacityKey = "TileShadowOpacity";
	private const string TileShadowOffsetKey = "TileShadowOffset";
	private const double ShelfCoverShadowOpacity = 0.08;
	private const long TapSuppressMilliseconds = 800;

	private readonly IStoryLibrary _library;
	private readonly GrownUpGate _gate;
	private readonly GrownUpMode _mode;
	private readonly StoryActions _actions;
	private readonly StarterStories _starters;
	private readonly IServiceProvider _services;
	private readonly BusyGuard _busy = new();
	private readonly ShelfReorderView _reorder = new();
	private WindowShapeSeam.ShelfGeometry _shelfGeometry = new(LandscapeLayout.PhoneShelfSidePadding, 0, LandscapeLayout.PhoneShelfSidePadding, 3, 12, 12); // the shelf list's margins, columns and gaps from the last layout pass (ApplyShape); the Reorder layer copies it (Slice 319)
	private WindowShapeSeam.ReorderLayerShape _reorderGeometry = WindowShapeSeam.ReorderLayerShelf(default); // the Reorder layer's own grid and hint, from the mock per platform (Slice 321); a tablet copies the shelf's geometry, moved right by the rail's width
	private ShelfTileSizes _tileSizes = new(); // Slice 714: the tile's title and menu button at the last layout; the Reorder tiles and the menu tip take them from here
	private bool _savingOrder; // Done is saving the order
	private long _suppressTapUntil; // Environment.TickCount64: the release that ends a 1 s hold must not open a sheet
	private readonly ShelfItems _items = []; // the list's source, edited in place (ShelfTileSync), never swapped
	private bool _listHidden; // Slice 601: the one source for "the books list is hidden behind the Store or Settings tab"; the list's own IsVisible is never set (PlatformHidden), so no reader asks it
	private readonly ShelfTileSync _tileSync = new(); // Slice 601: which tiles a rebuild must edit, replace or leave alone
	private Story? _sheetStory; // the book the "This book" sheet is open on
	private CancellationTokenSource? _sheetCountCts; // the sheet's background count of each language's recordings: cancelled when the sheet closes or another book opens
	private string? _reopenSheetFor; // the book whose Record flow is open: the sheet opens again on it when the flow is left
	private bool _sheetChanged; // a switch was saved while the sheet was open: the tiles are rebuilt when it closes
	private readonly SemaphoreSlim _sheetSaveLock = new(1, 1);
	private readonly StoryLanguageButton _languageButton; // Slice 173 (mock 79): the reading-language button, at the header's end (the title row's end beside a rail), with two or three story languages
	private readonly CornerTabs _tabs = new(); // Slice 418: Books, Store, Settings and the lock: the bottom bar under 600 dp wide, rows in the rail from 600
	private readonly ShelfHeader _shelfHeader; // the one header (a bar) or the rail's name row
	private readonly UnlockChip _chip = new(); // "Unlocked · 24s" next to the title while unlocked (decision 15)
	private readonly LockOverlay _lockOverlay = new(); // the dark hint and the dark "Locked again" message
	private ChromeShape _chrome = CornerLayout.ChromeOf(393, 852, false); // the chrome the last layout pass built
	private StorePage? _store; // Slice 325 part B: the Store tab's view, made the first time the tab shows and kept, so a download and the filters survive a switch to another tab
	private PlaylistsTab? _playlists; // Slice 598: the Playlists tab's view, kept the same way
	private SettingsTab? _settingsTab;// the Settings tab's view, kept the same way
	private ICornerTabView? _shownTab; // the tab view last told it is on screen (SyncTabViews)
	private bool _appeared; // the gallery is the page on screen (OnAppearing to OnDisappearing)

	public GalleryPage(IStoryLibrary library, GrownUpGate gate, GrownUpMode mode, StoryActions actions, StarterStories starters, IServiceProvider services)
	{
		using var buildSpan = MainThreadSpans.Measure("GalleryPage.Build"); // Slice 606: the constructor on the main thread (app start: item e)
		InitializeComponent();
		FitTitleLabel.WordProbe = WordProbeLabel;
		WordProbeLabel.HandlerChanged += (_, _) => FitTitleLabel.RefitAll();
		_passes = new LatestWinsQueue<UiWork>((a, b) => a | b, new ShelfUiPass(_pending, () => Handler is not null, RunnableUiWork, RunShelfPassAsync, ui => PostToUiThreadAsync(() => ApplyChromeAndTab(ui))).RunAsync, ReportPassFailure);
		_library = library;
		_gate = gate;
		_mode = mode;
		_actions = actions;
		_starters = starters;
		_services = services;
		StoryList.ItemsSource = _items;
		StoryList.HandlerChanged += (_, _) => PlatformHidden.Apply(StoryList, _listHidden); // a new native list starts shown
		BuildQueueBanner();
		WireDesktopShelf();
		StoryList.Scrolled += (_, e) =>
		{
			TileOverlay.NotifyScrollStarted(); // the platform scroller may have taken a touch that a cover's 1 s hold is still timing
			RememberFirstBook(e.FirstVisibleItemIndex);
		};
		BookInfo.VoiceChanged += SaveUseVoiceAsync;
		BookInfo.ReadRequested += ReadSheetBookAsync;
		BookInfo.RecordRequested += OpenSheetRecordAsync;
		BookInfo.ExportRequested += ExportSheetBookAsync;
		BookInfo.RemoveRequested += RemoveSheetBookAsync;
		BookInfo.Dismissed += OnBookSheetDismissed;
		BookInfo.ReorderRequested += OpenSheetReorderAsync;
		_languageButton = new StoryLanguageButton(ShelfTitleRules.SizesOf(_chrome).FlagButton, OpenLanguageMenuAsync) { IsVisible = false, AutomationId = "GalleryLanguage" };
		_shelfHeader = new ShelfHeader(_languageButton, _chip);
		AddChrome();
		AddLockOverlay();
		AddReorderView();
		AddSlowInternetCard();
		WaitOverlay overlay = DinoWait.OverPage();
		Grid.SetRowSpan(overlay, GalleryRoot.RowDefinitions.Count);
		Grid.SetColumnSpan(overlay, GalleryRoot.ColumnDefinitions.Count);
		GalleryRoot.Children.Add(overlay);
		_wait = new WaitController(overlay);
	}

	// Slice 325, Slice 418: the header and the menu sit in the root grid under everything else (the sheet, the reorder layer and the wait overlay are added after them). ApplyShape places the header (row 0, or
	// the rail in column 0) and moves the menu between the page's bottom row and the rail.
	private void AddChrome()
	{
		GalleryRoot.Children.Insert(0, _shelfHeader);
		_shelfHeader.TitleTapped += OnTitleTapped;
		_shelfHeader.Fitted += LogShelf;
		_tabs.TabRequested += OnTabRequested;
		_tabs.LockRequested += OnLockRequested;
		_tabs.SizeChanged += OnTabsSizeChanged;
		_tabs.SizeChanged += (_, _) => ReapplyShapeIfLeftInsetMoved();
		_tabs.HandlerChanged += (_, _) => { if (_tabs.Handler is not null) { Replay(); } }; // work that waited for the tabs' native side
		GalleryRoot.Children.Insert(0, _tabs);
		_tabs.IsVisible = false;
	}

	// Slice 418: the hint and the "Locked again" message lie over the content's lower edge; they never take a touch.
	private void AddLockOverlay()
	{
		Grid.SetRowSpan(_lockOverlay, 1);
		Grid.SetRow(_lockOverlay, 1);
		Grid.SetColumnSpan(_lockOverlay, GalleryRoot.ColumnDefinitions.Count);
		GalleryRoot.Children.Add(_lockOverlay);
	}

	// Slice 264: the reorder mode is a layer over the whole page (its own ink bar, hint and grid), above the sheet's scrim so it never shows through, below the wait overlay added after it.
	private void AddReorderView()
	{
		Grid.SetRowSpan(_reorder, GalleryRoot.RowDefinitions.Count);
		Grid.SetColumnSpan(_reorder, GalleryRoot.ColumnDefinitions.Count);
		_reorder.SafeAreaEdges = SafeAreaEdges.Container; // Slice 646 item 4: the root is edge to edge now, so this layer keeps itself clear of the notch and the home indicator as before
		GalleryRoot.Children.Add(_reorder);
		_reorder.DoneRequested += DoneReorderAsync;
		_reorder.CancelRequested += CancelReorder;
	}

	// The same list as the reading page (88): one pick for all books, remembered. The tile titles follow it (Slice 323, Decision 173).
	private async Task OpenLanguageMenuAsync()
	{
		if (_store is { } store && HeaderLanguageNow() == HeaderLanguageButton.Shop)
		{
			await store.ChooseHeaderLanguageAsync(GalleryRoot, _languageButton); // Slice 698 B1: on the Store home the header's button is the shop's (its menu, rule and counts)
			return;
		}

		UiUsage.Tap(UiControls.Language); // Slice 750 R2: the shelf's flag tap is counted as a press, as the shop's is
		await _busy.RunAsync(async () =>
		{
			StoryLanguageSet set = StoryLanguages.Current();
			string current = StoryLanguages.Pick();
			_languageButton.SetOpen(true);
			string? picked = await StoryLanguageMenu.PickAsync(GalleryRoot, _languageButton, ChoosableLanguages(set), current, LanguageMenuGap);
			_languageButton.SetOpen(false);
			if (picked is null || picked == current)
			{
				return;
			}

			StoryLanguages.SetPick(picked); // raises PickChanged: OnStoryPickChanged redraws the button and asks for the shelf check once
			_services.GetRequiredService<UsageCounter>().RecordGeneral(UsageEventName.StoryLanguageSwitched, picked);
		});
	}

	// Slice 418: shown locked or unlocked (the lock leaves the reading language alone), when two or three story languages are on offer. The shelf's rules take "grown-up mode" as false: there is one shelf now.
	private void ApplyLanguageButton()
	{
		StoryLanguageSet set = StoryLanguages.Current();
		IReadOnlyList<string> choosable = ChoosableLanguages(set);
		HeaderLanguageButton role = HeaderLanguageNow();
		_languageButton.IsVisible = HeaderLanguage.Shown(role, set.All, LanguagePick.ShelfButtonShown(grownUp: false, choosable));
		_languageButton.SetLanguage(role == HeaderLanguageButton.Shop ? StoryLanguages.Pick() : LanguagePick.ShelfShown(choosable, StoryLanguages.Pick(), set.Main));
		_shelfHeader.SetFlagShop(role == HeaderLanguageButton.Shop);
		_shelfHeader.SetFlagShown(_languageButton.IsVisible); // the flag gives the title less room, so the header fits again
	}

	// Slice 698 B1: the Store home's header button is the shop's; the shelf's own on every other tab.
	private HeaderLanguageButton HeaderLanguageNow() => HeaderLanguage.Of(ShownTab, _store is not { HeaderStepsAside: false }); // no Store page yet: no shop button either

	private bool _pageAppeared; // the first appearing started; before it a check-only trigger never builds the first shelf
	private string? _shelfTitleLanguage; // the language the tile titles were built in (Slice 323); set only after a build finished, so a failed one is tried again

	// Slice 325, "Rebuild/chrome design after the third strike": every shelf rebuild and every chrome re-layout is a request to this ONE queue. One pass runs at a time, a request during a pass replaces
	// the single pending one (flags OR-ed, so a forced rebuild is never downgraded), a pass that throws is reported once and the next request rebuilds from scratch. No skip-if-unchanged memory; the one retry is Core's PassRetry (Slice 746 line g: at most 3 in a row, after a short delay).
	// ONE model for "work that still has to be done" (the review's stale marks were set and replayed in several places and each round found a path that lost one): every request ORs its bit into _pending
	// and posts a pass; a pass takes the bits it can run now and gives back every bit whose work did not finish (it could not run, or it threw); Replay posts a pass when anything is waiting.
	private readonly PendingUiWork _pending = new();
	private readonly PassRetry _passRetry = new();
	private bool _chromeApplying; // ApplyChrome detaches and attaches the tabs: their HandlerChanged must not replay while it runs
	private bool _replayWanted; // a Replay asked for while the chrome was applied: run once when it ends

	protected override void OnHandlerChanged()
	{
		base.OnHandlerChanged();
		if (Handler is not null)
		{
			Replay();
		}
	}

	private readonly LatestWinsQueue<UiWork> _passes;

	// Called when something that work may have waited for happened: the page's handler, the tabs' handler, a real window size. Posts a pass only when work is waiting, and never while the chrome is being applied.
	private void Replay()
	{
		if (_chromeApplying)
		{
			_replayWanted = true; // run right after the chrome is applied, so a HandlerChanged during it is not lost
			return;
		}

		if (UiWorkRules.ShouldReplay(_pending.Snapshot(), RunnableUiWork()))
		{
			_ = _passes.Request(UiWork.None);
		}
	}

	private Task<bool> RequestWork(UiWork work)
	{
		_pending.Request(work);
		return _passes.Request(work);
	}

	// The one shelf refresh path (Slice 323): every trigger (appearing, library change, staged update, mode, pick, pack change) comes here. A check-only request (force false) is skipped by the pass
	// when the languages the tiles were built in are still the current ones. The task never faults; its result is false when the shelf pass failed or was dropped (a torn-down page).
	private Task<bool> RequestShelfRefresh(bool force) =>
		RequestWork(force ? UiWork.Shelf | UiWork.ShelfForce : UiWork.Shelf);

	private void RequestChrome() => _ = RequestWork(UiWork.Chrome);

	private void RequestTab() => _ = RequestWork(UiWork.Tab);

	// One pass (Slice 556: the order and the result are Core's ShelfUiPass): the shelf first (the list loads off the UI thread, one dispatch applies it), then the chrome, the tabs and the tab view, applied on the UI thread as one piece.

	private UiWork RunnableUiWork()
	{
		return UiWorkRules.Runnable(Handler is not null, _tabs.Handler is not null, _windowSize.Width > 0);
	}

	// Every bit this piece does not finish (a part that cannot run, or an exception that leaves it) goes back to _pending. An exception is not swallowed: it reaches the queue's onError.
	private void ApplyChromeAndTab(UiWork taken)
	{
		using var span = MainThreadSpans.Measure(nameof(ApplyChromeAndTab));
		UiWork left = taken;
		bool threw = true;
		try
		{
			if (Handler is null)
			{
				threw = false;
				return;
			}

			if ((left & UiWork.Chrome) != UiWork.None && _windowSize.Width > 0)
			{
				ApplyShapeOnce();
				left &= ~UiWork.Chrome;
				LogChromeState("chrome-applied"); // a shelf-pass line may say pending on a healthy page: this one shows the header and tabs were placed later
			}

			left = RebuildTabs(left);
			if ((left & UiWork.Tab) != UiWork.None)
			{
				ApplyTab();
				left &= ~UiWork.Tab;
			}

			threw = false;
		}
		finally
		{
			EndUiPass(left, threw);
		}
	}

	private void EndUiPass(UiWork left, bool threw)
	{
		_pending.Restore(left);
		if ((left & UiWork.Chrome) != UiWork.None)
		{
			LogChromeState("chrome-waits");
		}

		if (!threw && !_pending.Has(PassRetryWork) && _passRetry.Succeeded())
		{
			LogPassRetry("recovered");
		}

		bool replay = _replayWanted && !threw; // a pass that threw is asked for again by its bounded retry only
		_replayWanted = false;
		if (replay) // a handler event during the chrome: decided now that the unfinished bits are back in the record
		{
			Replay();
		}
	}

	// The corner tabs change their Grid only while their own handler is attached (a Grid with no native side is rebuilt when it attaches, by Replay).
	private UiWork RebuildTabs(UiWork left)
	{
		if (!_tabs.NeedsRebuild)
		{
			return left & ~UiWork.TabBuild;
		}

		if (_tabs.Handler is null)
		{
			return left | UiWork.TabBuild;
		}

		_tabs.RebuildIfNeeded();
		return left & ~UiWork.TabBuild;
	}

	// Always posts to the dispatcher (never inline), so a chrome or tab change asked from OnAppearing or a layout callback runs after that callback returned, not inside it.
	private Task PostToUiThreadAsync(Action action)
	{
		var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		bool queued = Dispatcher.Dispatch(() =>
		{
			try
			{
				action();
				done.SetResult();
			}
			catch (Exception ex)
			{
				// no-fallback: handed back to the queue's pass, whose onError reports it
				done.SetException(ex);
			}
		});
		if (!queued)
		{
			done.SetException(new InvalidOperationException("The dispatcher did not accept the chrome pass."));
		}

		return done.Task;
	}

	private static Task OnUiThreadAsync(Action action)
	{
		if (MainThread.IsMainThread)
		{
			action();
			return Task.CompletedTask;
		}

		return MainThread.InvokeOnMainThreadAsync(action);
	}

	// A failed pass leaves the half-built chrome uncounted (the next pass builds it again) and is reported once per streak of failures through the app's fallback reporting.
	private void ReportPassFailure(Exception ex)
	{
		_shapeKey = null;
		_pending.Request(PassRetryWork); // owed again from now on, also when the page is torn down before the retry: its next handler replays it
		PassFailure failure = _passRetry.Failed();
		Debug.WriteLine($"Dino Reader gallery pass failed: {ex}");
		if (failure.Report)
		{
			DinoFallbacks.Report(FallbackArea.Ui, FallbackReason.LayoutFailed);
		}

#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Redesign] pass=failed {ex.GetType().Name}: {ex.Message.ReplaceLineEndings(" ")}"); // Slice 698 C: a swallowed layout fault names itself, for the fold flow
#endif
		LogPassRetry(failure.Retry ? "asked" : "given-up");
		if (failure.Retry)
		{
			Dispatcher.DispatchDelayed(PassRetry.Delay, Replay); // after the failing pass; Replay posts nothing when the page is gone or another pass did the work meanwhile
		}
	}

	// Slice 746 line g: what a failed pass owes. The chrome too, not only the tabs: the shape was forgotten, and the pass that failed may have given back only the part it was in.
	private const UiWork PassRetryWork = UiWork.Chrome | UiWork.TabBuild;

	// Debug-only marker (Slice 746 line g): which way the retry went.
	[Conditional("DEBUG")]
	private static void LogPassRetry(string outcome)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Redesign] pass-retry={outcome}");
#endif
	}

	// The shelf bits are given back (as a forced rebuild) unless the rebuild was applied, so the next pass of any kind rebuilds, even a check-only one.
	// Slice 556: the decisions (skip a check, give the bits back, silent teardown cancel) are Core's ShelfRebuildPass. A cancel with the page alive is an HttpClient timeout or a cancelled inner wait (Slice 317 item 6),
	// a real failure, reported like any other; an HttpClient timeout is never silent, handler or not.
	private async Task RunShelfPassAsync(UiWork taken)
	{
		await new ShelfRebuildPass(_pending, () => Handler is not null,
			() => ShelfRefreshRule.ShouldRebuild(_shelfLanguage, _shelfTitleLanguage, LanguageChoice.Current(), ShelfTitleLanguage(), _pageAppeared),
			RebuildShelfAsync, ReportShelfRefreshFailure).RunAsync(taken);
		LogChromeState("shelf-pass");
	}

	// Debug-only marker (Slice 646 item 5: a shelf shot without header and tabs): whether this page's header and tabs were placed (chrome=applied) when the shelf was filled, and why a chrome pass waited.
	private void LogChromeState(string when)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Shelf] {when} chrome={(_shapeKey is null ? "pending" : "applied")} items={_items.Count} handler={(Handler is null ? "no" : "yes")} window={_windowSize.Width:0}x{_windowSize.Height:0}");
#endif
	}

	private static void ReportShelfRefreshFailure(Exception ex)
	{
		Debug.WriteLine($"Dino Reader gallery refresh failed: {ex}");
		DinoFallbacks.Report(FallbackArea.Library, FallbackUsage.ShelfRebuildReasonOf(ex)); // Slice 325: the shelf keeps what it showed and is rebuilt on the next request; the same for every merged requester
	}

	// Slice 698 A4: the story language changed elsewhere (the shop): the button and the tile titles follow, on the UI thread.
	private void OnStoryPickChanged(string language) => MainThread.BeginInvokeOnMainThread(() =>
	{
		ApplyLanguageButton();
		_ = BackgroundWork.Run(FallbackArea.Library, RequestShelfCheckAsync, FallbackReason.ShelfRebuildOther);
	});

	// A trigger nobody waits for. RequestShelfRefresh never faults, so it needs no catch.
	private async Task RequestShelfCheckAsync() => await RequestShelfRefresh(false);

	// A book is named the same way on its tile, its sheet and its delete prompt (Slice 323): the title its tile shows; a book not on the shelf is named by the same rule.
	private string ShelfTitleOf(Story story) =>
		_items.OfType<StoryTile>().FirstOrDefault(tile => tile.Story.Id == story.Id)?.Title
		?? _services.GetRequiredService<StoryTranslator>().ShelfTitle(story, ShelfTitleLanguage());

	// The tile titles' language right now (Slice 323).
	private string ShelfTitleLanguage()
	{
		StoryLanguageSet set = StoryLanguages.Current();
		return LanguagePick.ShelfTitles(grownUp: false, ChoosableLanguages(set), StoryLanguages.Pick(), set.Main); // Slice 418: one shelf, so the titles follow the reading language locked or unlocked
	}

	// The child can pick only a language whose audio is installed for a book on the shelf (Slice 173): a download starts from Settings or the intro, behind the gate. The one rule and the one
	// snapshot are ShelfAudioPacks' (Slice 278 part B): this page reads no pack folder and does not look at a running download, so the reading page gives the same list.
	private IReadOnlyList<string> ChoosableLanguages(StoryLanguageSet set) =>
		_services.GetRequiredService<ShelfAudioPacks>().ShelfLanguages(set);

	// Changed is raised on the main thread; the snapshot is already updated.
	private void OnShelfAudioChanged(object? sender, EventArgs e)
	{
		ApplyLanguageButton();
		RefreshClosedCovers(); // Slice 801: a sound that landed or failed opens or re-draws a closed book's cover
		BackgroundWork.Run(FallbackArea.Library, RequestShelfCheckAsync, FallbackReason.ShelfRebuildOther);
	}

	protected override void OnAppearing() => BackgroundWork.Run(FallbackArea.Ui, OnAppearingAsync, FallbackReason.TapFailed); // Slice 556: the override must be void; the work is tracked, and a failure is reported once

	private async Task OnAppearingAsync()
	{
		base.OnAppearing();
		_appeared = true;
		WatchTextScale();
		AttachTour(); // Slice 701 part D: this page carries the tour while it is on screen
		FoldState.Changed -= OnFoldChanged;
		FoldState.Changed += OnFoldChanged;
		StoryLanguages.PickChanged -= OnStoryPickChanged; // Slice 698 A4: a pick made in the shop redraws the shelf
		StoryLanguages.PickChanged += OnStoryPickChanged;
		ApplyBarColours(); // first appearance: the colours and bar icons stand before any size is known
		string? reopenSheetFor = _reopenSheetFor; // taken now: only this appearing (the return from the Record push) may reopen the sheet; any other one clears it
		_reopenSheetFor = null;
		_mode.PropertyChanged -= OnModeChanged;
		_mode.PropertyChanged += OnModeChanged;
		if (!_mode.IsGrownUp)
		{
			ForgetUnlock(); // Slice 629: a lock that came while another page was in front was not heard
		}

		_mode.Locked -= OnLocked;
		_mode.Locked += OnLocked;
		StoreClient store = _services.GetRequiredService<StoreClient>();
		store.LibraryChanged -= OnLibraryChanged;
		store.LibraryChanged += OnLibraryChanged;
		store.Sales.Purchases.Changed -= OnPurchasesChanged; // Slice 384: a subscription that ended or came back locks or opens its books
		store.Sales.Purchases.Changed += OnPurchasesChanged;
		Connectivity.Current.ConnectivityChanged -= OnNetworkChanged; // Slice 398: the offline notice follows the network
		Connectivity.Current.ConnectivityChanged += OnNetworkChanged;
		StartBannerTimer();
		WatchArrivals(); // Slice 596: the queue's books show as dark covers; Slice 313: while the shelf is shown and free, a newly staged text is swapped in at once
		_ = BackgroundWork.Run(FallbackArea.Store, () => store.Background.ResumeAsync(), FallbackReason.TapFailed); // Slice 459 (kill recovery): once per launch, the first run's saved jobs go on; it never throws
#if DEBUG
		NetworkProbe.OverrideChanged -= OnNetworkOverrideChanged;
		NetworkProbe.OverrideChanged += OnNetworkOverrideChanged;
#endif
		ShelfAudioPacks shelfAudio = _services.GetRequiredService<ShelfAudioPacks>();
		shelfAudio.Changed -= OnShelfAudioChanged;
		shelfAudio.Changed += OnShelfAudioChanged;
		shelfAudio.Repair.Changed -= OnShelfSoundProgress; // Slice 801: a closed book's cover brightens with its sound's download
		shelfAudio.Repair.Changed += OnShelfSoundProgress;
		_ = BackgroundWork.Run(FallbackArea.Pack, () => shelfAudio.RescanAsync(), FallbackReason.PackSyncFailed); // the gallery is shown: a pack that changed meanwhile shows in the child's list
		ApplyMode();
		SyncTabViews();
		ShowScreen();
		_ = BackgroundWork.Run(FallbackArea.Library, () => OnboardingRoute.DeleteAbandonedTryAsync(_services), FallbackReason.TapFailed); // Slice 362: a recorded try left behind (setup abandoned, or an earlier delete failed) is deleted now, under the store's one lock
		_ = BackgroundWork.Run(FallbackArea.Library, CleanOwnBooksAsync, FallbackReason.TapFailed); // started on its own, so a failing starter install or refresh never keeps it from running
		_services.GetRequiredService<HighResUpgradeRunner>().Start(); // Slice 375 D: once per process; swaps high-res pictures in on Wi-Fi, in the background
		try
		{
			// The starters are on the shelf before the first list is read (Slice 91); a later call is a no-op.
			await _starters.InstallOnceAsync();
			_pageAppeared = true; // only now may a check-only trigger build a first shelf
			await RequestShelfRefresh(true); // forced on every appearing, so a stale shelf heals here
			ApplyStagedInBackground(); // Slice 596: the shelf is up first; what an earlier run staged is swapped in behind it
			await ReopenSheetAfterRecordAsync(reopenSheetFor);
		}
		catch (Exception ex)
		{
			// no-fallback: logged only; the shelf stays as it was until the next refresh
			Debug.WriteLine($"Dino Reader gallery refresh failed: {ex}");
		}
		finally
		{
			ShowPendingLockMessage(); // Slice 418: a lock that happened while another page was in front is told now, also when the refresh failed
		}
	}

	// Back from the Record intro lands on the book sheet it was opened from (mock frame 178), on Android, iOS and Windows.
	private async Task ReopenSheetAfterRecordAsync(string? id)
	{
		if (id is null || !_mode.IsGrownUp || await _library.GetAsync(id) is not { } story)
		{
			return;
		}

		await _busy.RunWhenFreeAsync(() => OpenBookSheetAsync(story)); // queued behind a running grown-up action, never dropped
	}

	// Slice 278 A3: the one-time deletion of the families' own books runs in the background, once per app run; the library never lists them, so the shelf needs no reload.
	private async Task CleanOwnBooksAsync()
	{
		try
		{
			await _services.GetRequiredService<OwnBooksCleanup>().RunOnceAsync();
		}
		catch (Exception ex)
		{
			// no-fallback: the cleanup reports its own failures; this only guards the fire-and-forget task
			Debug.WriteLine($"Dino Reader own-books cleanup failed: {ex}");
		}
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		_appeared = false;
		UnwatchTextScale();
#if DEBUG
		ForgetTabSettled(); // Slice 704 A6: a later visit to the same tab writes its settled line again
#endif
		_reorder.StopFrames(); // Slice 604: the app in the background or a locked phone is no dropped frame
		DetachTour(); // the layer and the tour's hold go with the page; the saved step stays
		FoldState.Changed -= OnFoldChanged;
		StoryLanguages.PickChanged -= OnStoryPickChanged;
		SyncTabViews();
		CancelSheetCount();
		_mode.PropertyChanged -= OnModeChanged;
		_mode.Locked -= OnLocked;
		_lockOverlay.HideAll();
		_services.GetRequiredService<StoreClient>().LibraryChanged -= OnLibraryChanged;
		_services.GetRequiredService<StoreClient>().Sales.Purchases.Changed -= OnPurchasesChanged;
		Connectivity.Current.ConnectivityChanged -= OnNetworkChanged;
		StopBannerTimer();
		UnwatchArrivals();
#if DEBUG
		NetworkProbe.OverrideChanged -= OnNetworkOverrideChanged;
#endif
		_services.GetRequiredService<ShelfAudioPacks>().Changed -= OnShelfAudioChanged;
		_services.GetRequiredService<ShelfAudioPacks>().Repair.Changed -= OnShelfSoundProgress;
	}

	// Slice 384: the store said something new (raised on any thread); the shelf is built again so a lapsed subscription's books grey out or leave, and a renewed one's come back.
	// Slice 601: only a real change of the locked books rebuilds, and only while the list shows; a hidden list (the buy starts on the Store tab) is checked again by ApplyTab when Books returns (CheckLockedShelf), so
	// the phone never lays out every tile behind a buying sheet (the 10 s watchdog kill). The banners are cheap and follow the answer either way.
	private void OnPurchasesChanged(object? sender, EventArgs e) => MainThread.BeginInvokeOnMainThread(() =>
	{
		using var span = MainThreadSpans.Measure(nameof(OnPurchasesChanged));
		if (_lastShelfStories is { } shelfNow)
		{
			_services.GetRequiredService<BookSales>().StampShelf(shelfNow); // Slice 666: a completed read stamps Bought for the owned shelf books here, not only when the shelf rebuilds, so a buyer is open at the next cold start offline
		}

		ShelfPurchaseAction action = ShelfPurchaseRefresh.Decide(_lockedShelfKey, LockedShelfKey(_services.GetRequiredService<BookSales>()), ShelfFreeForSwap());
#if DEBUG
		DinoReader.Testing.LayoutPassTrace.Note($"[Subscription] store changed shelf action={action}"); // the freeze flow's marker: which branch ran (hook log and layout-trace.log)
#endif
		if (action != ShelfPurchaseAction.Keep)
		{
			// The same gate as the minute tick: one rebuild at a time, a second Changed while it runs only marks one more (latest wins), and never while a reorder, a sheet, a sheet action, another page or a hidden list (Store or Settings tab) is in the way.
			// Slice 601: a change that finds the shelf not free is owed, not dropped: it runs when the shelf is next free (RunOwedRebuild: a sheet, sheet action or reorder ending, the Books tab returning, the running action ending).
			if (_owedRebuild.Request(action == ShelfPurchaseAction.Rebuild))
			{
				BackgroundWork.Run(FallbackArea.Library, RebuildLockedShelfAsync, FallbackReason.ShelfRebuildOther);
			}
			else
			{
				BackgroundWork.Run(FallbackArea.Library, RunOwedRebuildWhenIdleAsync, FallbackReason.ShelfRebuildOther);
			}
		}
		else if (!_listHidden)
		{
			ApplyShelfBanners();
		}
	});

	private readonly OwedShelfRebuild _owedRebuild = new(); // Slice 601 (Core): the rebuild a busy shelf owes

	// Called when something that kept the shelf busy ended (a sheet or the reorder mode closed): runs the owed rebuild if the shelf is free now and the locked books still differ.
	private void RunOwedRebuild() => MainThread.BeginInvokeOnMainThread(() =>
	{
		if (_owedRebuild.TakeIfFree(ShelfFreeForSwap()) && LockedShelfKey(_services.GetRequiredService<BookSales>()) != _lockedShelfKey)
		{
			BackgroundWork.Run(FallbackArea.Library, RebuildLockedShelfAsync, FallbackReason.ShelfRebuildOther);
		}

		ApplyStagedInBackground(); // Slice 596: a text staged while the shelf was busy waits for this moment too
		CheckFirstLook();
	});

	private async Task RunOwedRebuildWhenIdleAsync()
	{
		await _busy.WhenFreeAsync(); // a buy in flight holds the busy guard; its end is the moment the shelf may be free
		RunOwedRebuild();
	}

	// Slice 313: a newer book text was staged while the shelf shows (raised on a background thread). It is swapped in behind the shelf when that is free (Slice 596: no overlay);
	// the packs made for the new text follow through StagedBookUpdates.Swapped (ShelfAudioPacks plans again), so nothing is retried here: a text that could not be applied waits for the next appearing.
	private void OnBookUpdateStaged(object? sender, EventArgs e) => MainThread.BeginInvokeOnMainThread(ApplyStagedInBackground);

	// Slice 596: at least one book on the shelf has a new copy (and a new id), so the tiles are built again.
	private void OnBooksSwapped(object? sender, EventArgs e) => MainThread.BeginInvokeOnMainThread(async () =>
	{
		// One refresh at a time for staged updates (main thread only): a second signal while one runs only asks for one more pass after it, so two refreshes never swap and reload the shelf at once.
		if (_stagedRefreshRunning)
		{
			_stagedRefreshAgain = true;
			return;
		}

		_stagedRefreshRunning = true;
		try
		{
			do
			{
				_stagedRefreshAgain = false;
				await RefreshAfterStagedUpdateAsync();
			}
			while (_stagedRefreshAgain); // a failed pass still gets the pass a later signal asked for
		}
		finally
		{
			_stagedRefreshRunning = false;
		}
	});

	// RequestShelfRefresh never throws and reports its own failure; this caller keeps the event Slice 313 counts: a rebuild that left the shelf stale is an UpdateCheckFailed. The shelf stays as it was until the next refresh.
	private async Task RefreshAfterStagedUpdateAsync()
	{
		if (!await RequestShelfRefresh(true))
		{
			DinoFallbacks.Report(FallbackArea.Store, FallbackReason.UpdateCheckFailed); // Slice 313
		}
	}

	private bool _stagedRefreshRunning;
	private bool _stagedRefreshAgain;

	// A store download can finish on a background thread while the gallery shows; reload the list on the UI thread (Slice 92).
	private void OnLibraryChanged(object? sender, EventArgs e) => MainThread.BeginInvokeOnMainThread(async () =>
	{
		await RefreshShelfAsync();
	});

	// The tiles follow the mode through their binding; only the chrome changes here. A tab change swaps what the content area shows (ApplyTab).
	// Slice 352: the child's shelf, or the corner's open tab, is the screen while this page is the one on show.
	private void ShowScreen()
	{
		if (_appeared)
		{
			UiScreen.Show(UiScreen.OfGallery(_mode.IsGrownUp, _mode.Tab));
		}
	}

	private void OnModeChanged(object? sender, PropertyChangedEventArgs e) => MainThread.BeginInvokeOnMainThread(() =>
	{
		if (e.PropertyName == nameof(GrownUpMode.Tab))
		{
			_tabs.Selected = _mode.Tab;
			_shelfHeader.SetTab(_mode.Tab);
			RequestTab();
			LogCorner();
			ShowScreen();
			TourSession.Changed(); // Slice 701 part D: a tab came to the front, so the tour looks for its target again
			return;
		}

		ApplyMode();
		ShowScreen();
		BackgroundWork.Run(FallbackArea.Library, () => RequestShelfRefresh(true), FallbackReason.ShelfRebuildOther); // Slice 384: a locked shelf leaves out the books a lapsed subscription locked; an unlocked one shows them greyed, so the tiles are built again for the new state
		if (!_mode.IsGrownUp)
		{
			_settingsTab?.Reset(); // Slice 418 decision 14: a sub-page closes, and the next unlock starts at the Settings list
			CloseReorder("locked"); // Slice 264: locking cancels the reorder mode; nothing was saved
			BookInfo.Dismiss(); // also refreshes the tiles when a switch was saved
			_slowInternet.Dismiss(); // Slice 596: a child never gets the grown-ups' pop-up
			ForgetUnlock();
			TourSession.OnLocked(); // Slice 701 part D: the tour's layer goes and its hold with it; the saved step stays
		}
		else if (!_unlockSeen)
		{
			_unlockSeen = true;
			AfterFirstUnlock(); // Slice 629: the notification question at the first unlock (only on the locked-to-unlocked change, never on a later property change while unlocked)
		}

		TourSession.Changed(); // Slice 701 part D: unlocked, a saved tour looks for its step's control; locked, the layer is already gone
	});

	private bool _unlockSeen; // the first unlock of this lock: the notifications question once (Slice 629)

	// The shelf is locked: the next unlock counts as a first one again.
	private void ForgetUnlock() => _unlockSeen = false;

	private void ApplyMode()
	{
		BackgroundWork.Run(FallbackArea.Library, RequestShelfCheckAsync, FallbackReason.ShelfRebuildOther); // the app language or the title language changed: the shelf titles (and the Add tile, rebuilt with them) follow it

		ApplyTexts();

		ApplyModeChrome(_mode.IsGrownUp);
		ApplyLockState();
	}

	// Slice 418: what the lock changes in the chrome: Store and Settings fade, the lock is the open one, the chip shows with the seconds left.
	private void ApplyLockState()
	{
		bool unlocked = _mode.IsGrownUp;
		_tabs.Locked = !unlocked;
		ShowChip();
		_chip.ShowText();
		_shelfHeader.SetChipShown();
		LockLog(unlocked ? "unlocked" : "locked");
	}

	// A story locks just before the reading page covers the shelf: its message stays pending and OnAppearing tells it after Back (ShelfLockRules.TellsNow).
	private void OnLocked(LockCloseDetail detail)
	{
		if (ShelfLockRules.TellsNow(detail))
		{
			MainThread.BeginInvokeOnMainThread(ShowPendingLockMessage);
		}
	}

	// "Locked." after a tap on the lock, after buying or after a story (mock L7). Told once; a lock that happened under another page is told when this page appears.
	private void ShowPendingLockMessage()
	{
		LockCloseDetail? reason = _mode.TakePendingMessage();
		if (ShelfLockRules.MessageFor(reason) == ShelfLockMessage.None)
		{
			return;
		}

		_lockOverlay.ShowToast(AppResources.Lock_LockedByHand);
		LockLog($"message reason={reason}");
	}

	private static void LockLog(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Lock] {line}"); // the lock flow's expect-log markers (RTST-TEST tag)
#endif
		Debug.WriteLine($"Dino Reader lock {line}");
	}

	// The lock was tapped (Slice 418 decisions 11 and 12): locked opens the unlock popup (hold 1 second, then the sum); unlocked locks at once, with no question.
	private void OnLockRequested()
	{
		BackgroundWork.Run(FallbackArea.Ui, () => _busy.RunAsync(ToggleLockAsync), FallbackReason.TapFailed);
	}

	private async Task ToggleLockAsync()
	{
		if (_mode.IsGrownUp)
		{
			await CloseSettingsSubPageAsync(); // a language change made on a sub-page is saved through its own Back; a busy one is closed by the lock all the same
			_mode.Lock(LockCloseDetail.Tap);
			return;
		}

		if (await _gate.RequestAsync(Navigation, GateOrigin.Lock))
		{
			_mode.Enter();
		}
	}

	// Windows Ctrl+L (Slice 418): the same as a tap on the lock; nothing while another action runs.
	internal bool TryToggleLockFromKeyboard()
	{
		if (_busy.IsBusy || _reorder.IsVisible || BookInfo.IsVisible || StoryLanguageMenu.IsOpenIn(GalleryRoot))
		{
			return false;
		}

		OnLockRequested();
		return true;
	}

	// A tap on a faded Store or Settings tab (decision 9): the dark hint over the lock and an amber pulse of 2 seconds (none with reduce motion).
	private void ShowLockedHint()
	{
		_lockOverlay.ShowHint(AppResources.Lock_GrownUpsHint);
		_tabs.PulseLock();
		LockLog("hint");
	}

	private string? _textLanguage; // the app language the fixed labels were set in

	// The labels are x:Static (bound once on this cached page), so a language change re-applies them here.
	private void ApplyTexts()
	{
		string language = LanguageChoice.Current();
		if (_textLanguage == language)
		{
			return;
		}

		_textLanguage = language;
		_shelfHeader.ApplyTexts();
		_tabs.ApplyTexts(); // only marks the tabs: the queue's next pass rebuilds them (TabBuild), never from here: this runs inside OnAppearing
		_pending.Request(UiWork.TabBuild);
		ApplyContentHeaderTexts();
		if (_windowSize.Width > 0)
		{
			_shapeKey = null; // the words changed: the corner's button text and the shelf's title are placed again
		}

		ApplyShape();
	}

	private readonly WaitController _wait;

	private string? _shelfLanguage; // the app language the shelf titles were built in

	private async Task RefreshShelfAsync()
	{
		await RequestShelfRefresh(true); // never faults: the loop reports a failed build itself
	}

	// Slice 596: the shelf never waits for an update. A staged book is swapped in behind it (ApplyStagedAsync), and only the one book being written this moment is waited for, so it is not listed twice.
	private async Task ReadyToListAsync()
	{
		var clock = Stopwatch.StartNew();
		await _starters.InstallOnceAsync();
		await _services.GetRequiredService<StagedBookUpdates>().SwapEnded;
		Debug.WriteLine($"[BookUpdate] gallery waited {clock.ElapsedMilliseconds} ms before reading the shelf");
	}

	// Slice 313: a book is swapped (deleted and imported again under a new id) only while the shelf really is the page in front with nothing open over it: no book opening, no sheet, no modal,
	// no other page pushed. Otherwise the staged text waits for the next refresh (the next appearing).
	// The sheet input is the sheet really on screen (BookInfo.IsVisible), never _sheetStory: that field stays set after a normal dismiss (the sheet's actions read it once it is closed). The one gate for every rebuild and swap (Slice 601).
	private bool ShelfFreeForSwap() => ShelfFreeForSwap(_busy.IsBusy);

	// Slice 794: a caller that itself holds the busy guard (the shelf download that opens its book) passes false for it; every other input is read as always.
	private bool ShelfFreeForSwap(bool busy) =>
		ShelfPageRules.FreeForSwap(busy, BookInfo.IsVisible, _reorder.IsVisible, Navigation.ModalStack.Count,
			Navigation.NavigationStack.LastOrDefault() is not { } top || top == this, !_listHidden, _sheetActionsRunning > 0);

	// Slice 601: sheet rows that hide the sheet and then await their action (read, record, reorder, export, remove) count here from the tap to the end of the action, so a swap or rebuild never runs in the gap between
	// the sheet hiding and the action taking the busy guard. Main thread only; the BookSheet hides and calls the page's handler in the same synchronous step, so the count is up before the main thread yields.
	private int _sheetActionsRunning;

	private async Task RunSheetActionAsync(Func<Task> action, bool hideSheet)
	{
		_sheetActionsRunning++;
		try
		{
			if (hideSheet)
			{
				BookInfo.Hide();
			}

			await action();
		}
		finally
		{
			_sheetActionsRunning--;
			RunOwedRebuild(); // a store change that arrived during the action
		}
	}

	// True when the built list was applied; false when the page was torn down meanwhile (the job is dropped and the shelf stays stale).
	private async Task<bool> RebuildShelfAsync()
	{
		await ReadyToListAsync();
		IReadOnlyList<Story> stories = await _library.ListAsync();
		_ = BackgroundWork.Run(FallbackArea.Pack, () => _services.GetRequiredService<ShelfAudioPacks>().RescanAsync(), FallbackReason.PackSyncFailed); // the shelf list changed: the snapshot of installed audio follows it
		string appLanguage = LanguageChoice.Current();
		string titleLanguage = ShelfTitleLanguage();
		// The awaits above can resume on the thread that finished the file read (the 0xc0000005 stack: ListAsync completing straight into this method), and everything below touches the shelf's
		// WinUI children: hop to the UI thread (a no-op when already there), and stop for a page whose window is gone. (Slice 325)
		bool applied = false;
		Dictionary<string, string> stamps = await Task.Run(() => ShelfTileSync.StampsOf(stories)); // off the main thread: a hash of each story, to tell which tiles really changed (Slice 601)
#if DEBUG
		var rebuildClock = Stopwatch.StartNew();
#endif
		await OnUiThreadAsync(() =>
		{
			using var span = MainThreadSpans.Measure(nameof(RebuildShelfAsync)); // the main-thread part of RefreshShelfAsync/RebuildShelfAsync (the rest of both awaits)
			applied = ApplyBuiltShelf(stories, appLanguage, titleLanguage, stamps);
		});
#if DEBUG
		DinoReader.Testing.LayoutPassTrace.Note($"[Subscription] shelf rebuild ms={rebuildClock.ElapsedMilliseconds} applied={applied}"); // Slice 601: the main-thread time of one rebuild, next to the [Layout] slow lines the layout trace writes
		if (applied)
		{
			await NoteShelfSettledAsync(rebuildClock);
		}
#endif
		return applied;
	}

#if DEBUG
	// Slice 601: the freeze was in the layout pass that follows the rebuild, after the clock above stopped. A main-thread job queued after a short wait only runs once that pass is over, so the time from the
	// rebuild's start to that job (less the wait) is the rebuild plus its layout; the flip verdict fails the run when it is 500 ms or more.
	private static async Task NoteShelfSettledAsync(Stopwatch rebuildClock)
	{
		await Task.Delay(100);
		await OnUiThreadAsync(() => { });
		DinoReader.Testing.LayoutPassTrace.Note($"[Subscription] shelf settled ms={rebuildClock.ElapsedMilliseconds - 100}");
	}
#endif

	private bool ApplyBuiltShelf(IReadOnlyList<Story> stories, string appLanguage, string titleLanguage, IReadOnlyDictionary<string, string> stamps)
	{
		if (Handler is null)
		{
			return false; // a torn-down page drops the job
		}

		using var span = MainThreadSpans.Measure(nameof(ApplyBuiltShelf));
#if DEBUG
		ReorderLog($"shelf order {string.Join(",", stories.Select(s => s.Id))}");
#endif
		BookSales sales = _services.GetRequiredService<BookSales>();
		sales.StampShelf(stories); // Slice 666: a completed store read's records for the sold books actually on the shelf (buyers become Bought, the rest FromBefore); never changes who is locked
		_lastShelfStories = stories;
		_lockedShelfKey = LockedShelfKey(sales);
		IReadOnlyList<Story> shown = _mode.IsGrownUp ? stories : [.. stories.Where(story => !sales.IsLocked(story))]; // Slice 384: a lapsed subscription's books are removed from the child's shelf, greyed on the parents'; their files stay
#if DEBUG
		DinoReader.Testing.LayoutPassTrace.Note($"[Subscription] shelf total={stories.Count} shown={shown.Count} lapsed={stories.Count(story => sales.IsLocked(story))} grownUp={_mode.IsGrownUp}"); // the subscription flow's expect-log markers
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Shelf] built total={stories.Count} onShelf={shown.Count} grownUp={_mode.IsGrownUp}"); // Slice 834 A2: the iPhone run prints [Shelf] lines, which say whether an imported book reached this shelf
#endif
		List<StoryTile> built;
		using (MainThreadSpans.Measure("GalleryItems.Build"))
		{
			(IReadOnlyList<ArrivingBook> dark, _shelfClosed) = DarkCovers(stories); // Slice 596: the books on their way come first, locked or unlocked, where their own tiles will stand
			IReadOnlyList<Story> onShelf = _mode.IsGrownUp ? shown : ChildShelfBooks(stories, sales); // Slice 805: the child's shelf is the family's own books (Core's ShelfBooks.Own), a book just bought first; never a store book
			List<StoryTile> books = GalleryItems.Build(WithoutArriving(onShelf, dark), _library, _mode, story => _services.GetRequiredService<StoryTranslator>().ShelfTitle(story, titleLanguage), story => sales.IsLocked(story), story => LockedBookPrice(sales, story), story => sales.IsUnbought(story), story => IsLockedFinishing(sales, story), story => IsLockedOnlyInPlus(sales, story));
			built = [.. ArrivingTiles(dark, titleLanguage), .. books.Select(MarkClosed)];
		}

		ApplyShelfEdit(built, stamps);
		ApplyShelfBanners();

#if DEBUG
		if (_shelfTitleLanguage is not null && _shelfTitleLanguage != titleLanguage)
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[ShelfTitles] {_shelfTitleLanguage} -> {titleLanguage}"); // the shelf-titles-follow-story-language flow's expect-log markers (RTST-TEST tag)
		}
#endif
		_shelfLanguage = appLanguage; // recorded only now: a build that failed leaves them stale, so the next ask retries
		_shelfTitleLanguage = titleLanguage;

		ApplyModeChrome(_mode.IsGrownUp);
		return true;
	}

	// Slice 601: the bound list is edited, not cleared and refilled: no event when nothing changed, one Replace per tile whose shown state changed, removes and inserts for books that came or went, and a clear plus adds on the same collection only when a kept book moved
	// (see ShelfTileSync and ShelfTileEdit). The list's ItemsSource is never swapped.
	private void ApplyShelfEdit(IReadOnlyList<StoryTile> built, IReadOnlyDictionary<string, string> stamps)
	{
		ShelfSyncResult result = _tileSync.Apply(_items, built, stamps);
#if ANDROID
		// Slice 753: every edit of the bound list goes through here (a rebuild after an add, a remove, a swap, a saved reorder), so this is the one place that asks for the covers' column insets again;
		// Keep moves no tile (a replaced tile keeps its cell), Edit inserts and removes, Reset clears and adds.
		if (result.Kind != ShelfEditKind.Keep)
		{
			ShelfSpacingRefresh.Request(StoryList);
		}
#endif
#if DEBUG
		DinoReader.Testing.LayoutPassTrace.Note($"[Subscription] shelf edit={result.Kind} events={result.Events} updated={result.Updated}"); // the subscription flow's expect-log marker (Slice 601)
#endif
	}

	// Slice 398: the store's own price for a locked book's "Buy · price" pill; null for any other book or while the store has not given one (the pill then says "Buy this book").
	private string? LockedBookPrice(BookSales sales, Story story)
	{
		return ShelfLockRules.LockedBookPrice(sales.IsLocked(story), story.SourceId, id => _services.GetRequiredService<StoreClient>().ListedItem(id), sales.Purchases.Snapshot.Prices);
	}

	// Slice 793: only Dino Plus has the locked book: its tile offers the subscription and no Buy.
	private bool IsLockedOnlyInPlus(BookSales sales, Story story) =>
		ShelfLockRules.LockedOnlyInPlus(sales.IsLocked(story), story.SourceId, id => _services.GetRequiredService<StoreClient>().ListedItem(id));

	// What a locked tile's pills show, for the key that rebuilds the shelf when it changes.
	private string? LockedPillState(BookSales sales, Story story) =>
		IsLockedFinishing(sales, story) ? nameof(BookState.Finishing) : IsLockedOnlyInPlus(sales, story) ? nameof(ShelfBuyEnd.OnlyInPlus) : LockedBookPrice(sales, story);

	// Slice 754 part D: the locked book was just bought and the store has not listed it yet: its tile says so instead of offering Buy again.
	private bool IsLockedFinishing(BookSales sales, Story story) =>
		sales.IsLocked(story) && story.SourceId is { } id && _services.GetRequiredService<StoreClient>().ListedItem(id) is { } item && sales.IsFinishing(item);

	// Locking and unlocking restyle the one chrome (Store and Settings fade or open, the lock and the chip change) and rebuild the tiles; the chrome's shape follows the window size only, never the lock.
	private void ApplyModeChrome(bool grownUp)
	{
		ApplyShelfRing();
		ApplyLanguageButton();
		ApplyShape(); // the key holds the chrome and the open tab, so another shape lays everything out again and the same one does nothing (a shelf rebuild must not relayout the chrome)
		ApplyBarColours(); // at once, even before the first window size: the chrome kind depends on the window size only, never on the lock
	}

	// The tab on show: Books while locked (a locked shelf has no other), else the open one.
	private CornerTab ShownTab => _mode.IsGrownUp ? _mode.Tab : CornerTab.Books;

	// Slice 349, Slice 418: the one place that sets what sits behind the system bars: the page colour, the content host's colour, the bar icons and (Windows) the title bar.
	// Asked on every lock change, after every chrome pass and on first appearance, never behind ApplyShapeOnce's size gate. Books is cream (mock L1, L4) and so is the Store (the Slice 648 boards); Playlists and Settings are the sand of their own pages (L6).
	private void ApplyBarColours()
	{
		if (CurrentChrome() is null)
		{
			return; // no layout pass yet: the first SizeChanged / ApplyShapeOnce paints, with no guessed window size
		}

		string content = ShelfPageRules.ContentIsCream(ShownTab) ? DinoTokens.Cream : DinoTokens.Sand;
		BackgroundColor = DinoTokens.Get(content);
		ContentHost.BackgroundColor = DinoTokens.Get(content);
		SystemBarIcons.ForPage(this);
#if WINDOWS
		DinoTitleBar.Refresh(this); // Slice 235 part B: the title bar reads the page colour set just above
#endif
	}

	// The chrome the layout last built: the one value the bar colours, the status-bar icons and the layout all read (never _windowSize on its own, which runs ahead of the layout between a resize and its pass). Null until the first pass.
	private ChromeShape? CurrentChrome() => _chromeBuilt ? _chrome : null;

	private bool _chromeBuilt;

	private Size _windowSize;
	private string? _shapeKey; // what the last layout pass built, so a pass that changes nothing does nothing
	private double _textScale = 1; // Slice 830 A1: the system's text size at the last layout pass; a larger one gives the titles more lines (ShelfTitleRules.ExtraTitleLines)
	private Window? _resumeWindow;

	/// <summary>The system's text size as the words are drawn: Windows' setting, Android's font scale, iOS' preferred size against its 16 pt body; 1 when unknown.</summary>
	private static double SystemTextScale()
	{
#if ANDROID
		return Platform.AppContext.Resources?.Configuration?.FontScale ?? 1;
#elif IOS || MACCATALYST
		return UIKit.UIFontMetrics.DefaultMetrics.GetScaledValue(16) / 16;
#else
		return DesktopTips.TextScale;
#endif
	}

	// Slice 830 A1/A2: no platform tells the page that the text size changed while the app is open, but the settings are changed outside the app, so the app comes back to the front afterwards: the shape is asked again then.
	private void WatchTextScale()
	{
		UnwatchTextScale();
		_resumeWindow = Window;
		if (_resumeWindow is not null)
		{
			_resumeWindow.Resumed += OnWindowBackInFront;
			_resumeWindow.Activated += OnWindowBackInFront;
		}
	}

	private void UnwatchTextScale()
	{
		if (_resumeWindow is not null)
		{
			_resumeWindow.Resumed -= OnWindowBackInFront;
			_resumeWindow.Activated -= OnWindowBackInFront;
			_resumeWindow = null;
		}
	}

	private void OnWindowBackInFront(object? sender, EventArgs e)
	{
		if (_appeared && Math.Abs(SystemTextScale() - _textScale) > 0.01)
		{
			RequestChrome();
			_tabs.RefitLabels(); // A2: the side menu's names grow back too
		}
	}
	private string? _anchorBookId; // the first book on screen (its id, not an index), kept across a rotation; null means the first book
	private ScrollSwapPhase _swapPhase; // the list raises Scrolled itself when its layout is replaced and for the ScrollTo that follows; those events are not the user scrolling
	private int _swapGeneration; // bumped by every layout swap, so a swap's timeout never ends a newer swap
	private static readonly TimeSpan SwapTimeout = TimeSpan.FromMilliseconds(400);
	private bool _shapeGrownUp;
	private double _shapedLeftInset; // Slice 821: the left strip the last layout pass was made for

	// A turn from one landscape to the other keeps the window's size and moves only the side strips, so OnSizeAllocated never sees it; the menu's own width does change, its column still having the old one.
	private void ReapplyShapeIfLeftInsetMoved()
	{
		if (_chromeBuilt && SideInsets.Of(this).Left != _shapedLeftInset)
		{
			ApplyShape();
		}
	}

	protected override void OnSizeAllocated(double width, double height)
	{
		using var span = MainThreadSpans.Measure(nameof(OnSizeAllocated)); // Slice 606: the first size and every rotation; the layout pass itself is PageMeasure/PageArrange
		base.OnSizeAllocated(width, height);
		(width, height) = WindowShapeSeam.Effective(DesktopTips.IsWindows, width, height);
		if (width > 0 && height > 0 && (width != _windowSize.Width || height != _windowSize.Height))
		{
			_windowSize = new Size(width, height);
			ApplyShape();
			return;
		}

		if (_windowSize.Width > 0)
		{
			Replay(); // work that waited for a real window size (or any other part) is served now
		}
	}

	// Slice 232 part B (mock Batch 44 frames 110, 111, 125, 126): every size comes from one pure call on the window size (LandscapeLayout.ShelfLayout / CornerLayout); this page only applies it.
	// Rotation changes the layout only: grown-up mode, the open sheet and the first book on screen are kept.
	// Asked from anywhere (a size or mode change, even from inside a pass): it is a request to the one queue, which applies it on the UI thread as one piece, after the running pass.
	private void ApplyShape() => RequestChrome();

	private void ApplyShapeOnce()
	{
		using var span = MainThreadSpans.Measure(nameof(ApplyShapeOnce));
		if (_windowSize.Width <= 0)
		{
			return;
		}

		_shapedLeftInset = SideInsets.Of(this).Left;
		bool grownUp = _mode.IsGrownUp;
		FoldScreen fold = FoldState.Screen; // Slice 403 items 6 and 7: a foldable's screens take the drawn rails and columns; FoldScreen.None keeps every answer
		ChromeShape chrome = TourChrome(grownUp) ?? DuoChrome() ?? (grownUp // Slice 701 part E: the tour's narrow rail on an open foldable; Slice 698 C: the same rail on an unfolded Duo, always
			? CornerLayout.CornerChromeOf(_windowSize.Width, _windowSize.Height, DesktopTips.IsWindows, fold) // Slice 648 F2: the corner's menu is the bottom bar on a tablet (the iPad boards), the kids' shelf keeps its rail
			: CornerLayout.ChromeOf(_windowSize.Width, _windowSize.Height, DesktopTips.IsWindows, fold));
		if (!grownUp && !chrome.Narrow && FoldLayout.ShelfRailWidth(_windowSize.Width, fold, SideInsets.Of(this).Left) is { } shelfRail)
		{
			chrome = chrome with { RailWidth = shelfRail }; // the kids' cream rail is 220, the corner's ink rail 230
		}

		bool rail = chrome.IsRail;
		int columns = ShelfColumns(chrome, grownUp, fold);
		_fullWidth = FoldLayout.ShelfIsFullWidth(fold, rail, FoldState.FillsDisplay);
		_textScale = SystemTextScale();
		string key = $"{chrome}|{columns}|{fold}|{_fullWidth}|{TourShapeKey(chrome)}|{TourPages() is null}|{ShelfTitleRules.ExtraTitleLines(_textScale)}"; // Slice 714: the closed Duo and a half of its inner screen differ only in whether the window fills the display
		_reorder.SetReach(FoldLayout.ShelfHeaderReach(fold, rail, FoldState.FillsDisplay, CornerTab.Books));
		_shelfGeometry = ShelfTitleRules.Geometry(chrome, columns, fold, FoldState.FillsDisplay);
		if (rail)
		{
			_shelfGeometry = DuoShelf(chrome, TourShelf(chrome, _shelfGeometry)) with { Top = 0 }; // beside a rail the title row (ContentHeader) carries the space above the grid
		}

		WindowShapeSeam.ShelfGeometry shelfOnPage = rail ? DuoReorder(chrome, TourReorder(chrome, _shelfGeometry)).BesideRail(chrome.RailWidth) : _shelfGeometry; // the layer spans the whole page, so beside a rail it starts where the shelf list starts on the page
		bool tablet = chrome.IsTabletPortrait; // the corner's and the shelf's classification are one now
		bool useShelf = WindowShapeSeam.ReorderUsesShelfGeometry(tablet, _windowSize.Width, _windowSize.Height); // no mock frame for a tablet or a phone held sideways
		_reorderGeometry = ReorderShape(tablet, useShelf, shelfOnPage);
		_reorder.Reshape(_reorderGeometry); // a rotation or resize while the mode is open re-fits it
		PadTourTiles(); // before the key: a book that came or went moves the others to another column
		if (grownUp != _shapeGrownUp)
		{
			_anchorBookId = null; // the other state lists other tiles (a lapsed book is hidden while locked): its first book is not this one's
			_shapeGrownUp = grownUp;
		}

		if (key == _shapeKey)
		{
			if (ShelfTitleRules.TextScaleMoved(_titlesScale, _textScale))
			{
				ApplyTileSizes(chrome, columns, fold); // Slice 830 F2: a text size change inside one line band keeps the key but not the titles' line height and box
			}

			ApplyTabShape(); // the same chrome at another width: the Store tab's columns follow the content width
			return;
		}

		_shapeKey = key;
		_chrome = chrome;
		_chromeBuilt = true;
#if WINDOWS
		WindowTrace.Write($"Dino shelf: columns={columns} sideways=False rail={rail} grownUp={grownUp} content={_windowSize.Width:0}x{_windowSize.Height:0}"); // the VM check reads the shelf's shape from this
#endif
		ApplyChrome(chrome, grownUp);
		ApplyTileSizes(chrome, columns, fold);
		ApplyShelfList(columns);
		LogShape(chrome, columns, grownUp);
		ApplyBarColours();
	}

	// Slice 698 C5 (boards D1 to D8): the two screens of an unfolded Duo, or null on every other window (the Folds, the closed Duo, a split, phones, tablets, Windows), which keeps its menu and shelf.
	private BookPages? DuoPages() =>
		DesktopTips.IsWindows ? null : FoldLayout.DuoPagesOf(FoldState.Screen, _windowSize.Width, _windowSize.Height, FoldState.Gutter);

	// The 84 rail on every tab, locked and unlocked: every Duo board draws it.
	private ChromeShape? DuoChrome() => DuoPages() is null ? null : CornerLayout.NarrowRailOf(_windowSize.Width, SideInsets.Of(this).Left);

	// The Duo's own shelf shows (board D8): the tour has boards of its own (duo_T1 to duo_T5) and keeps them while it runs.
	private bool IsDuoShelf(ChromeShape chrome) => chrome.Narrow && TourPages() is null;

	private WindowShapeSeam.ShelfGeometry DuoShelf(ChromeShape chrome, WindowShapeSeam.ShelfGeometry own) =>
		IsDuoShelf(chrome) && DuoPages() is { } pages ? DuoShopRules.ShelfOf(pages, _windowSize.Width, chrome.RailWidth, SideInsets.Of(this).Right) : own;

	// The Reorder layer keeps the even grid (its middle gap lies on the fold), outside the tour too; ShelfOrderGrid.Fit takes a fold gap now (Slice 750 part Q), but this call passes none.
	private WindowShapeSeam.ShelfGeometry DuoReorder(ChromeShape chrome, WindowShapeSeam.ShelfGeometry own) =>
		IsDuoShelf(chrome) && DuoPages() is { } pages ? TourWideLayout.Shelf(pages, _windowSize.Width, chrome.RailWidth, SideInsets.Of(this).Right) : own;

#if DEBUG
	private string? _shelfPanesLine;

	// Slice 698 C5: where the Duo shelf's covers and its language button really stand in the window, once per change, so a flow proves two covers on each screen and nothing on the hinge.
	private void LogShelfPanes()
	{
		if (!_chromeBuilt || !IsDuoShelf(_chrome) || ShownTab != CornerTab.Books || DuoPages() is not { } pages)
		{
			_shelfPanesLine = null; // the next visit writes its line again
			return;
		}

		List<(double X, double Width)> covers = [.. ((IVisualTreeElement)StoryList).GetVisualChildren().OfType<Layout>()
			.Where(tile => tile.BindingContext is StoryTile && tile.Width > 0)
			.Select(tile => (Place: ViewPlace.Of(tile, GalleryRoot), Tile: tile))
			.Where(shown => shown.Place is not null)
			.Select(shown => (shown.Place!.Value.X + shown.Tile.Padding.Left, shown.Tile.Width - shown.Tile.Padding.HorizontalThickness))
			.Distinct()
			.OrderBy(cover => cover.Item1)];
		if (covers.Count == 0)
		{
			return; // no book is laid out yet: a later pass writes the line
		}

		bool flag = _languageButton.IsVisible;
		(double X, double Width) button = (flag ? ViewPlace.Of(_languageButton, GalleryRoot)?.X ?? 0 : 0, _languageButton.Width);
		double hinge = pages.Left.X + pages.Left.Width;
		bool Crosses((double X, double Width) box) => box.X < pages.Right.X && box.X + box.Width > hinge + 0.5; // half a dp: the platforms round to whole pixels
		List<(double X, double Width)> banners = ShownBanners();
		bool crossed = covers.Concat(banners).Any(Crosses) || (flag && Crosses(button));
		string xs = string.Join(',', covers.Select(cover => $"{cover.X:0}").Distinct());
		string language = !flag ? "none" : button.X >= pages.Right.X ? "right" : "left";
		string line = $"[ShelfPanes] left={covers.Where(cover => cover.X < hinge).Select(cover => Math.Round(cover.X)).Distinct().Count()} right={covers.Where(cover => cover.X >= hinge).Select(cover => Math.Round(cover.X)).Distinct().Count()} language={language} hinge={(crossed ? "crossed" : "clear")} cover={covers[0].Width:0} x={xs} banners={banners.Count}";
		if (line != _shelfPanesLine)
		{
			_shelfPanesLine = line;
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(line);
		}
	}

	// The banners standing above the covers, where they are really drawn, for the hinge check.
	private List<(double X, double Width)> ShownBanners() => !ShelfBanners.IsVisible ? [] :
		[.. ShelfBanners.Children.OfType<View>()
			.Where(banner => banner.IsVisible && banner.Width > 0)
			.Select(banner => (Place: ViewPlace.Of(banner, GalleryRoot), banner.Width))
			.Where(shown => shown.Place is not null)
			.Select(shown => (shown.Place!.Value.X, shown.Width))];
#endif

	// Foldable columns (DO1, DI4), the same locked and unlocked; off a foldable the old rules answer.
	private int ShelfColumns(ChromeShape chrome, bool grownUp, FoldScreen fold)
	{
		FoldScreen screen = FoldLayout.EffectiveScreen(fold, _windowSize.Width);
		if (!screen.IsFoldable)
		{
			return ShelfTitleRules.Columns(chrome, _windowSize.Width);
		}

		return (chrome.Narrow ? TourWideLayout.ShelfColumns : FoldLayout.GalleryColumns(screen, grownUp)) ?? ShelfTitleRules.Columns(chrome, _windowSize.Width); // one grid locked and unlocked (Slice 418; review 2 #1): unlocking never reflows the covers
	}

	private void OnFoldChanged() => Dispatcher.Dispatch(() =>
	{
		if (_appeared)
		{
			ApplyShape(); // a fold or unfold: the chrome and columns are asked again; the shelf's books, tab and scroll are kept (the one UiPass queue)
		}
	});

	// Slice 325: the debug markers the redesign flows read, through TestHookLog (RTST-TEST tag). Compiled out of store builds.
	private void LogShape(ChromeShape chrome, int columns, bool grownUp)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Landscape] shelf layout={(chrome.IsRail ? "rail" : "grid")} columns={columns} grownUp={grownUp} railWidth={chrome.RailWidth} tabletUpright={chrome.IsTabletPortrait && !grownUp} tabletCorner={chrome.IsTabletPortrait && grownUp}");
		if (grownUp)
		{
			LogCorner();
		}
#endif
	}

	// [Redesign] shelf title=full|short|hidden chrome=bar|rail columns=<n> (Slice 325 C4), written when the header has fitted its title, so the marker tells what is on screen.
	private void LogShelf(ShelfTitle title)
	{
#if DEBUG
		if (!_mode.IsGrownUp)
		{
			int columns = ShelfTitleRules.Columns(_chrome, _windowSize.Width);
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Redesign] shelf title={title.ToString().ToLowerInvariant()} chrome={(_chrome.IsRail ? "rail" : "bar")} columns={columns}");
		}
#endif
	}

	// [Redesign] corner tab=<tab> chrome=bar|rail railWidth=<n> columns=<n> (Slice 325 A6).
	private void LogCorner()
	{
#if DEBUG
		ChromeShape chrome = _chrome;
		int columns = ShelfColumns(chrome, true, FoldState.Screen);
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Redesign] corner tab={_mode.Tab.ToString().ToLowerInvariant()} chrome={(chrome.IsRail ? "rail" : "bar")} railWidth={chrome.RailWidth} columns={columns}");
#endif
	}

	// The Reorder layer's grid and hint (Slice 321): the Windows head takes the mock's frame 176 over the whole page (the layer covers the rail, so no rail offset), a tablet or a phone held sideways the shelf's geometry, a phone upright frames 173/174.
	private WindowShapeSeam.ReorderLayerShape ReorderShape(bool tablet, bool useShelf, WindowShapeSeam.ShelfGeometry shelfOnPage)
	{
		return ShelfReorderRules.ShapeOf(WindowShapeSeam.ReorderUsesDesktopGeometry(DesktopTips.IsWindows, tablet, _windowSize.Width, _windowSize.Height), useShelf) switch
		{
			ReorderShapeKind.Desktop => WindowShapeSeam.ReorderLayerDesktop(_windowSize.Width),
			ReorderShapeKind.Shelf => WindowShapeSeam.ReorderLayerShelf(shelfOnPage),
			_ => WindowShapeSeam.ReorderLayerPhone(),
		};
	}

	// Slice 325: the corner's ink header (or rail, with the tab strip inside it and the tab bar gone) or the shelf's cream header (or rail). The rail column is 0 wide under a bar.
	private void ApplyChrome(ChromeShape chrome, bool grownUp)
	{
		_chromeApplying = true; // the detach and attach of the tabs below fire their HandlerChanged: Replay ignores it until this returns
		try
		{
			ApplyChromeCore(chrome, grownUp);
		}
		finally
		{
			_chromeApplying = false;
		}
	}

	private void ApplyChromeCore(ChromeShape chrome, bool grownUp)
	{
		bool rail = chrome.IsRail;
		GalleryRoot.ColumnDefinitions[0].Width = new GridLength(chrome.RailWidth);
		Grid.SetRow(_shelfHeader, 0);
		Grid.SetColumn(_shelfHeader, 0);
		Grid.SetRowSpan(_shelfHeader, rail ? GalleryRoot.RowDefinitions.Count : 1);
		Grid.SetColumnSpan(_shelfHeader, rail ? 1 : GalleryRoot.ColumnDefinitions.Count);
		Grid.SetRow(ContentHost, rail ? 0 : 1);
		Grid.SetRowSpan(ContentHost, rail ? GalleryRoot.RowDefinitions.Count : 1);
		Grid.SetColumn(ContentHost, rail ? 1 : 0);
		Grid.SetColumnSpan(ContentHost, rail ? 1 : GalleryRoot.ColumnDefinitions.Count);
		ApplyBarHeaderRow(rail);
		PlaceLockOverlay(rail);
		MoveFlagAndChip(rail);
		ShowChip(); // every chrome, both ways across a fold: a bar after the Duo's shelf shows the chip again, and the header's Apply fits the title to it
		_shelfHeader.Apply(chrome, ShelfTitleRules.HeaderSizesOf(chrome, FoldState.Screen, FoldState.FillsDisplay, ShownTab), _languageButton.IsVisible);
		ApplyMenu(chrome);
		if (rail)
		{
			ApplyContentHeader(chrome);
		}
		else
		{
			ContentHeader.IsVisible = false;
		}

		ApplyTab(); // Slice 325 part B: after the chrome, so the hosted view takes this pass's sizes
	}

	// The Store tab shows All books, a book page or the Dino Plus page (the two bottom sheets are not sub pages).
	private bool StoreSubPageOpen => ShownTab == CornerTab.Store && _store is { HeaderStepsAside: true }; // Slice 648 F3: also in two panes, where the home draws its own title

	private bool _storeSubPageShown; // what the header row and the bar colours were last set for

	// Slice 648 D item 1 (the boards' sub pages start at the top with their own Back): under a bar the header row steps aside while a Store sub page is open, and the content then keeps clear of the status bar and notch itself
	// (the header row carried that inset). Settings and Playlists keep their header under a bar. Values are written only when they differ, so a repeat pass lays nothing out again.
	private void ApplyBarHeaderRow(bool rail)
	{
		bool shown = !_chrome.Narrow && ShelfPageRules.BarHeaderShown(rail, ShownTab, StoreSubPageOpen); // the tour's rail stands in the header's place
		if (_shelfHeader.IsVisible != shown)
		{
			_shelfHeader.IsVisible = shown;
		}

		if (!rail)
		{
			_shelfHeader.SetSizes(ShelfTitleRules.HeaderSizesOf(_chrome, FoldState.Screen, FoldState.FillsDisplay, ShownTab)); // Slice 714: the closed Duo's Books header is mock F's, its other tabs' the phone's
		}

		_shelfHeader.SetReach(FoldLayout.ShelfHeaderReach(FoldState.Screen, rail, FoldState.FillsDisplay, ShownTab)); // Slice 714: over the outer Duo's covers the header area reaches below the clock and the camera ring
		SafeAreaEdges edges = ContentSafeArea(ShelfPageRules.ContentKeepsTopInset(rail, shown), _fullWidth);
		if (!ContentHost.SafeAreaEdges.Equals(edges))
		{
			ContentHost.SafeAreaEdges = edges;
		}

		ApplyFullWidthEdges();

		ApplyLanguageButton(); // Slice 698 B1: the tab or the Store's sub page changed, so the header's button may change role

		if (_storeSubPageShown != StoreSubPageOpen)
		{
			_storeSubPageShown = StoreSubPageOpen;
			ApplyBarColours(); // the page behind the status bar is cream while the cream sub page fills the top
		}
	}

	// The content keeps clear of the notch on its sides; beside a rail it keeps clear of the top too. A bar's covers run under the menu's own safe area.
	private static SafeAreaEdges ContentSafeArea(bool rail, bool fullWidth)
	{
		SafeAreaRegions sides = fullWidth ? SafeAreaRegions.None : SafeAreaRegions.Container;
		SafeAreaRegions ends = rail ? SafeAreaRegions.Container : SafeAreaRegions.None;
		return new(sides, ends, sides, ends);
	}

	private bool _fullWidth; // Slice 714: the outer iPhone Duo's covers and menu bar run under the system's right column (FoldLayout.ShelfIsFullWidth)

	// The content no longer keeps the sides clear for its parts then: the covers' banners and the lock's hint (it points at the bar's lock) go edge to edge with them, the Store, Playlists and Settings keep clear themselves
	// (the host's own sides are then padding inside that, ApplyTabShape), so switching tabs never lays the covers out at another width.
	private void ApplyFullWidthEdges()
	{
		ShelfEdges.Apply(ShelfBanners, _fullWidth);
		ShelfEdges.Apply(_lockOverlay, _fullWidth);
		SafeAreaEdges host = _fullWidth ? new SafeAreaEdges(SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.None) : SafeAreaEdges.None;
		if (!TabHost.SafeAreaEdges.Equals(host))
		{
			TabHost.SafeAreaEdges = host;
		}
	}

	// The hint and the message sit over the content (a bar: the row between the header and the menu; a rail: the column right of it).
	private void PlaceLockOverlay(bool rail)
	{
		Grid.SetRow(_lockOverlay, rail ? 0 : 1);
		Grid.SetRowSpan(_lockOverlay, rail ? GalleryRoot.RowDefinitions.Count : 1);
		Grid.SetColumn(_lockOverlay, rail ? 1 : 0);
		Grid.SetColumnSpan(_lockOverlay, rail ? 1 : GalleryRoot.ColumnDefinitions.Count);
		_lockOverlay.Place(rail);
	}

	// A view has one parent: the flag and the chip leave the title row before the header takes them back (a bar), and are put in the title row after the header gave them up (a rail).
	private void MoveFlagAndChip(bool rail)
	{
		ContentHeader.Remove(_languageButton);
		ContentHeader.Remove(_chip);
		if (rail)
		{
			_shelfHeader.ReleaseFlagAndChip();
			ContentHeader.Add(_chip, 1, 0);
			ContentHeader.Add(_languageButton, 3, 0);
		}
	}

	// The menu is the bottom bar under 600 dp wide and the rail's rows from 600 (the lock a plain row at the rail's foot).
	private void ApplyMenu(ChromeShape chrome)
	{
		CornerSizes sizes = CornerLayout.SizesOf(chrome, _windowSize.Width, FoldState.Screen);
		_tabs.Apply(chrome.IsRail, sizes, _fullWidth);
		_tabs.Selected = ShownTab;
		_tabs.Locked = !_mode.IsGrownUp;
		if (PlaceTourRail(chrome))
		{
			_tabs.IsVisible = true;
		}
		else if (chrome.IsRail)
		{
			_tabs.IsVisible = true;
			_shelfHeader.AttachTabs(_tabs);
		}
		else
		{
			ShelfHeader.DetachTabs(_tabs);
			Grid.SetRow(_tabs, 2);
			Grid.SetColumn(_tabs, 0);
			Grid.SetColumnSpan(_tabs, GalleryRoot.ColumnDefinitions.Count);
			if (_tabs.Parent != GalleryRoot)
			{
				GalleryRoot.Children.Insert(0, _tabs);
			}

			_tabs.IsVisible = true;
		}
	}

	// Mock WL1, WL2: beside a rail the title row holds the tab's name (26 bold), the chip and the flag; the shelf's own sides and top frame it.
	private void ApplyContentHeader(ChromeShape chrome)
	{
		ShelfSizes s = ShelfTitleRules.SizesOf(chrome);
		CornerSizes c = CornerLayout.SizesOf(chrome);
		bool windowsStore = chrome.IsWindowsCorner && ShownTab == CornerTab.Store; // Slice 648 F1 (WinMain): "Store" 28 px on the store's own 36 side padding
		ContentHeader.IsVisible = true;
		ContentTitle.IsVisible = true;
		ContentTitle.FontSize = windowsStore ? WindowsStoreTitleSize : c.ContentTitle;
		ContentHeader.Padding = windowsStore ? WindowsStoreHeader : new Thickness(s.Content.Left, s.Content.Top, s.Content.Right, c.ContentGap + 4);
		ApplyTourTitleRow(chrome);
		ApplyDuoTitle(chrome);
		ShowChip();
	}

	// Slice 698 C5 (board D8): the Duo shelf's title is 22; its other tabs and the tour keep the rail's 24.
	private void ApplyDuoTitle(ChromeShape chrome)
	{
		if (chrome.Narrow)
		{
			ContentTitle.FontSize = IsDuoShelf(chrome) && ShownTab == CornerTab.Books ? StoreLayout.DuoShelfHeading : CornerLayout.SizesOf(chrome).ContentTitle;
		}
	}

	private const double WindowsStoreTitleSize = 28;
	private static readonly Thickness WindowsStoreHeader = new(StoreLayout.WindowsSide, 22, StoreLayout.WindowsSide, 10);

	// Slice 648 F1 (WinMain): the Windows Store's title row holds the word "Store" alone; its rail's lock row says "Unlocked" and the seconds.
	// Slice 698 C5 (board D8): the Duo shelf's row holds its title and the language button only; the rail's lock says "Unlocked".
	private void ShowChip() => _chip.IsVisible = _mode.IsGrownUp && !(_chromeBuilt && ((_chrome.IsWindowsCorner && ShownTab == CornerTab.Store) || (IsDuoShelf(_chrome) && ShownTab == CornerTab.Books)));

	// The open tab's name is the header's title (under a bar, ShelfHeader.SetTab) and the content's title (beside a rail).
	private void ApplyContentHeaderTexts()
	{
		CornerTab tab = ShownTab;
		string title = ShelfPageRules.HeaderTitleOf(tab) switch
		{
			ContentHeaderTitle.Playlists => AppResources.Playlists_Title,
			ContentHeaderTitle.Store => AppResources.Store_Title,
			ContentHeaderTitle.Settings => AppResources.Settings_Title,
			_ => _chromeBuilt && IsDuoShelf(_chrome) ? AppResources.Gallery_Title : AppResources.Corner_TabBooks, // Slice 698 C5 (board D8): "My stories" on the Duo's shelf
		};
		// Slice 698 C5: the SemiBold face, as the home's headings take it; Android draws bold on the variable Fredoka in the regular weight.
		ContentTitle.Text = title;
		DinoFonts.ApplyBold(ContentTitle);
		if (_chromeBuilt && _chrome.IsWindowsCorner)
		{
			ApplyContentHeader(_chrome); // the Windows Store tab's title takes the boards' 28 px and 36 sides, the other tabs the shelf's
		}
		else if (_chromeBuilt && _chrome.Narrow)
		{
			ApplyDuoTitle(_chrome); // the size and the chip follow the tab on the Duo
			ShowChip();
		}

		_shelfHeader.SetTab(tab);
	}

	// The cover, its title and the grown-ups' "⋯" dot follow the window's family; they are page resources the tiles bind to, written only when the value really changes.
	// Slice 418: the covers are the shelf's (mock L1 and L4 draw the same cover locked and unlocked); the title and the menu button come from one Core rule, ShelfTitleRules.TileSizesOf (Slice 714).
	private void ApplyTileSizes(ChromeShape chrome, int columns, FoldScreen fold)
	{
		using var span = MainThreadSpans.Measure(nameof(ApplyTileSizes));
		ShelfSizes s = TourTiles(chrome, ShelfTitleRules.SizesOf(chrome, fold, FoldState.FillsDisplay));
		_tileSizes = ShelfTitleRules.TileSizesOf(chrome, columns, fold, FoldState.FillsDisplay, _textScale);
		_tileSizes = chrome.Narrow ? _tileSizes with { TitleSize = s.TileTitle } : _tileSizes;
		SetResourceIfChanged(TileCoverRadiusKey, new CornerRadius(s.CoverRadius));
		SetResourceIfChanged(TileTitleSizeKey, _tileSizes.TitleSize);
		SetResourceIfChanged(TileTitleLinesKey, _tileSizes.TitleLines);
		SetResourceIfChanged(TileMenuCircleKey, _tileSizes.MenuCircle);
		SetResourceIfChanged(TileMenuRadiusKey, new CornerRadius(_tileSizes.MenuCircle / 2));
		SetResourceIfChanged(TileMenuMarginKey, new Thickness(0, _tileSizes.MenuInset, _tileSizes.MenuInset, 0));
		SetResourceIfChanged(TileMenuGlyphKey, _tileSizes.MenuGlyph);
		ConfigureTitles();
		TitleProbe.Text = string.Join('\n', Enumerable.Repeat(ProbeLine, _tileSizes.TitleLines)); // another line count (a fold or unfold) measures again: OnTitleProbeSizeChanged
		SetResourceIfChanged(TileSpacingKey, s.TileGap);
		SetResourceIfChanged(TileShadowOpacityKey, ShelfCoverShadowOpacity);
		SetResourceIfChanged(TileShadowOffsetKey, s.ShadowOffset); // 4 dp, and 5 on a tablet held upright (mock KT1); StoryCover.ShadowDepth carries it to Shadow.Offset
	}

	// A grid of this many columns (the sideways row retired with the 2026-11-08 design). The first book on screen stays on screen.
	private void ApplyShelfList(int columns)
	{
		using var span = MainThreadSpans.Measure(nameof(ApplyShelfList));
		double horizontalGap = _shelfGeometry.GapX; // the same record the Reorder layer copies, so the two gaps cannot drift
		double verticalGap = _shelfGeometry.GapY;
		_swapPhase = ScrollSwapPhase.SwapStarted;
		_swapGeneration++;
		if (StoryList.ItemsLayout is not GridItemsLayout)
		{
			StoryList.ItemsLayout = new GridItemsLayout(columns, ItemsLayoutOrientation.Vertical) { HorizontalItemSpacing = horizontalGap, VerticalItemSpacing = verticalGap };
		}
		else
		{
			var grid = (GridItemsLayout)StoryList.ItemsLayout;
			if (grid.Span != columns)
			{
				grid.Span = columns;
			}

			if (grid.HorizontalItemSpacing != horizontalGap)
			{
				grid.HorizontalItemSpacing = horizontalGap;
			}

			if (grid.VerticalItemSpacing != verticalGap)
			{
				grid.VerticalItemSpacing = verticalGap;
			}
		}

#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Subscription] shelf columns={columns} grownUp={_mode.IsGrownUp}"); // the subscription flow pins the 2 columns of a phone held upright (Slice 465; Slice 418 made it 2); written once per layout key (ApplyShapeOnce), so the flow relies on the first layout of its clearState launch being inside the captured log window
#endif
		SetResourceIfChanged(TileWidthKey, -1.0);
		ApplyShelfMargin(_shelfGeometry);
		KeepFirstBookOnScreen();
	}

	// The list's own sides and top: a pure function of the chrome (CornerLayout.BooksGeometry, ShelfTitleRules.Geometry), never of the list's measured size (a layout cycle on the VM, Slice 235 part C).
	private void ApplyShelfMargin(WindowShapeSeam.ShelfGeometry geometry)
	{
		var margin = new Thickness(geometry.ListSides.Left, ShelfBanners.IsVisible ? ListTopUnderBanner : geometry.Top, geometry.ListSides.Right, 0);
		if (StoryList.Margin != margin)
		{
			StoryList.Margin = margin;
		}

		ShelfEdges.Apply(ShelfBanners, _fullWidth); // a banner built after the last layout pass
		ShelfBanners.Margin = new Thickness(geometry.Left, BannerTop, BannerRight(geometry), BannerBottom); // Slice 398 (mock SB6: 12 above, 8 below): the banners sit on the list's own sides
	}

	// Slice 698 C5: on the Duo shelf the banners end before the hinge; every other window keeps the list's own right side.
	private double BannerRight(WindowShapeSeam.ShelfGeometry geometry) =>
		_chromeBuilt && IsDuoShelf(_chrome) && DuoPages() is { } pages ? DuoShopRules.ShelfBannerRight(pages, _windowSize.Width, SideInsets.Of(this).Right) : geometry.Right;

	private const double BannerTop = 12;
	private const double BannerBottom = 8;
	private const double ListTopUnderBanner = 4; // the mock's list starts 4 dp under the banner's 8: the banner carries the gap above the grid, the list's own top is not added to it

	// A resource write re-measures every tile bound to it, so it is made only when the value really changes.
	private void SetResourceIfChanged(string key, object value)
	{
		if (!Resources.TryGetValue(key, out object? current) || !Equals(current, value))
		{
			Resources[key] = value;
		}
	}

	private string BookIdAt(int index) => index >= 0 && index < _items.Count && _items[index] is StoryTile tile ? tile.Story.Id : string.Empty;

	// A Scrolled event moves the anchor only when no swap is pending; the first one after the post-swap ScrollTo ends the swap (ScrollAnchorRules).
	private void RememberFirstBook(int index)
	{
		if (ScrollAnchorRules.ShouldUpdateAnchor(_swapPhase) && BookIdAt(index) is { Length: > 0 } id)
		{
			_anchorBookId = id;
		}

		_swapPhase = ScrollAnchorRules.AfterScrolled(_swapPhase);
	}

	// After a layout swap: scroll to the anchor book (found by id), then wait for that ScrollTo's own Scrolled event; a short timeout ends the swap if none comes (the list was already there).
	private void KeepFirstBookOnScreen()
	{
		if (_items.Count == 0)
		{
			_swapPhase = ScrollSwapPhase.Idle;
			return;
		}

		int generation = _swapGeneration;
		Dispatcher.Dispatch(() =>
		{
			if (generation != _swapGeneration)
			{
				return; // a newer swap took over
			}

			List<string> ids = Enumerable.Range(0, _items.Count).Select(BookIdAt).ToList();
			StoryList.ScrollTo(ScrollAnchorRules.IndexOfAnchor(ids, _anchorBookId), position: ScrollToPosition.Start, animate: false);
			_swapPhase = ScrollAnchorRules.AfterScrollToIssued(_swapPhase);
			Dispatcher.DispatchDelayed(SwapTimeout, () => EndSwapAfterTimeout(generation));
		});
	}

	private void EndSwapAfterTimeout(int generation)
	{
		if (generation == _swapGeneration)
		{
			_swapPhase = ScrollSwapPhase.Idle;
		}
	}

	private static StoryTile? TileOf(object? sender) => (sender as BindableObject)?.BindingContext as StoryTile;

	/// <summary>True while the shelf shows the grown-ups' corner; the Windows title bar goes ink then (Slice 235 part B).</summary>
	internal bool InCorner => _mode.IsGrownUp;

	// Slice 235 part B: the shelf answers the Windows window's keyboard. Esc closes the book's options sheet while it is open; on the corner it goes back to the child's shelf (Slice 325 part A); on the shelf it asks
	// "Close Dino: Kids Books & Stories?" (part C4).
	// Slice 418: the one shelf reports the corner's screen locked or unlocked, so Ctrl+1/2/3 always resolve (a locked Store or Settings key acts like a tap); Esc on it asks to close the app, as on the old kids' shelf.
	DinoScreen IDinoKeyTarget.Screen => _reorder.IsVisible ? DinoScreen.Reorder : BookInfo.IsVisible || _slowInternet.IsVisible ? DinoScreen.Sheet : DinoScreen.Corner;

	bool IDinoKeyTarget.Handle(DinoKeyAction action, DinoKey key)
	{
		if (_reorder.IsVisible)
		{
			return HandleReorderKey(action); // Slice 264: Esc cancels the reorder mode, Enter is Done (Space lifts and drops a book)
		}

		if (action is DinoKeyAction.AskToClose or DinoKeyAction.LeaveCorner or DinoKeyAction.CornerBooks or DinoKeyAction.CornerPlaylists or DinoKeyAction.CornerStore or DinoKeyAction.CornerSettings or DinoKeyAction.OpenRow)
		{
			return HandleCornerKey(action);
		}

		if (action == DinoKeyAction.OpenBookMenu)
		{
			return OpenFocusedBookMenu(); // Slice 420: the Menu key or Shift+F10 on a focused book (Windows only: no other head sends the action)
		}

		if (action is DinoKeyAction.FocusRowUp or DinoKeyAction.FocusRowDown)
		{
			return _mode.IsGrownUp && _mode.Tab == CornerTab.Settings && MoveSettingsFocus(down: action == DinoKeyAction.FocusRowDown); // Slice 420: the Settings arrows; Books keeps the native grid navigation
		}

		if (action == DinoKeyAction.SheetActivate)
		{
			return BookInfo.IsVisible && BookInfo.ActivateFocused();
		}

		if (action == DinoKeyAction.CloseSheet && _slowInternet.IsVisible)
		{
			_slowInternet.Dismiss(); // Slice 596: Esc is OK
			return true;
		}

		if (action != DinoKeyAction.CloseSheet || !BookInfo.IsVisible)
		{
			return false;
		}

		BookInfo.Dismiss();
		return true;
	}

	private static CornerTab? KeyTabOf(DinoKeyAction action) => action switch
	{
		DinoKeyAction.CornerBooks => CornerTab.Books,
		DinoKeyAction.CornerPlaylists => CornerTab.Playlists,
		DinoKeyAction.CornerStore => CornerTab.Store,
		DinoKeyAction.CornerSettings => CornerTab.Settings,
		_ => null,
	};

	// Esc and Ctrl+1/2/3 (Slice 325): an open language list closes first; then the corner's way back is the coral pill's path, a tab key picks a tab, and on the shelf Esc asks to close the app.
	private bool HandleCornerKey(DinoKeyAction action)
	{
		if (StoryLanguageMenu.DismissOpen(GalleryRoot))
		{
			return true;
		}

		if (KeyTabOf(action) is { } keyTab && !TourSteps.TabKeyAllowed(TourSession.Current, TourSession.IsOverlayUp, keyTab))
		{
			return true; // Slice 750 Q1: under the tour's layer a tab key switches nothing but the step's own tab
		}

		switch (action)
		{
			case DinoKeyAction.LeaveCorner or DinoKeyAction.AskToClose: // Slice 418: Esc is Android's Back: a Settings sub-page goes up, Store or Settings goes to Books, and only on Books does it ask to close the app
				return OnBackButtonPressed();
			case DinoKeyAction.CornerBooks:
				OnTabRequested(CornerTab.Books);
				return true;
			case DinoKeyAction.CornerPlaylists:
				OnTabRequested(CornerTab.Playlists); // locked: a tap's hint and pulse
				return true;
			case DinoKeyAction.CornerStore:
				OnTabRequested(CornerTab.Store); // locked: a tap's hint and pulse
				return true;
			case DinoKeyAction.CornerSettings:
				OnTabRequested(CornerTab.Settings);
				return true;
			case DinoKeyAction.OpenRow when _mode.IsGrownUp && _mode.Tab == CornerTab.Settings: // the Right arrow opens the focused Settings row (frame 157), or moves the focus when none is
				return _settingsTab?.OpenFocusedRow() == true;
			default:
				return false;
		}
	}

	// Slice 264: the reorder mode ("Reorder" in a book's sheet, or a 1 second press on a cover). It works on a copy of the shelf's order held by the layer; only Done saves it, through the library,
	// so Cancel, Back, leaving grown-up mode, the app going to the background and the app being killed all keep the stored order as it was.
	private bool HandleReorderKey(DinoKeyAction action)
	{
		switch (ShelfReorderRules.RouteOf(action))
		{
			case ReorderKeyRoute.Cancel:
				CancelReorder();
				return true;
			case ReorderKeyRoute.Done:
				BackgroundWork.Run(FallbackArea.Ui, () => DoneReorderAsync(_reorder.Order), FallbackReason.TapFailed);
				return true;
			default:
				return _reorder.HandleKey(action);
		}
	}

	private void OpenReorder()
	{ // Slice 628: every entry route (the sheet's row, a long press, the menu) opens the same mode: no book starts lifted
		List<StoryTile> tiles = [.. _items.OfType<StoryTile>().Where(tile => tile.IsReady)]; // Slice 596: a book on its way has no place to move yet
		if (!_mode.IsGrownUp || _reorder.IsVisible || tiles.Count == 0)
		{
			return;
		}

		ReorderTrace.Step($"page open begin books={tiles.Count}");
		CancelSheetCount();
		BookInfo.Hide();
		ReorderTrace.Step("page sheet hidden");
		_suppressTapUntil = Environment.TickCount64 + TapSuppressMilliseconds;
		_reorder.Open(tiles, _reorderGeometry, (double)Resources[TileTitleHeightKey], _tileSizes.TitleLines);
		ReorderTrace.Step("page open end");
		ReorderLog($"opened with {tiles.Count} books, lifted=none");
	}

	// The sheet closed with Hide, not Dismiss, so a switch saved in it is refreshed here before the layer takes its snapshot of the shelf.
	private Task OpenSheetReorderAsync() => RunSheetActionAsync(() => RunGrownUpAsync(async () =>
	{
		ReorderTrace.Step("sheet reorder row chosen");
		await SettledSheetStoryAsync();
		ReorderTrace.Step("sheet settled");
		if (_sheetChanged)
		{
			_sheetChanged = false;
			await RefreshShelfAsync();
		}

		OpenReorder();
	}), hideSheet: true);

	private void OnHoldRequested(object? sender, HoldRequestedEventArgs e)
	{
		if (TileOf(sender) is not null && _mode.IsGrownUp && !BookInfo.IsVisible)
		{
			OpenReorder();
			e.Opened = _reorder.IsVisible;
		}
	}

	private async Task DoneReorderAsync(IReadOnlyList<string> ids)
	{
		if (!_reorder.IsVisible || _savingOrder)
		{
			return;
		}

		_savingOrder = true; // Enter then a tap on Done during the save must not save twice
		try
		{
			if (!await TrySaveOrderAsync(ids))
			{
				await DisplayAlertAsync(AppResources.Reorder_SaveFailedTitle, AppResources.Reorder_SaveFailedBody, AppResources.Common_Ok);
				return; // the mode stays open with the edited order; Done tries again, Cancel leaves
			}

			CloseReorder("done");
			await RefreshShelfAsync();
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// no-fallback: logged only; the reorder mode stays as it was
			Debug.WriteLine($"Dino Reader could not finish the reorder: {ex}"); // never unobserved out of the keyboard path
		}
		finally
		{
			_savingOrder = false;
		}
	}

	private async Task<bool> TrySaveOrderAsync(IReadOnlyList<string> ids)
	{
		try
		{
			if (_library is not FileStoryLibrary file)
			{
				Debug.WriteLine("Dino Reader cannot save the shelf order: the library is not the file library");
				return false;
			}

			await file.SaveOrderAsync(ids);
			ReorderLog($"done saved {ids.Count} books: {string.Join(",", ids)}");
			return true;
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) // ArgumentException: an id that is not a story id (Slice 298)
		{
			// no-fallback: the save fails and the person is told (false); no default is used
			Debug.WriteLine($"Dino Reader could not save the shelf order: {ex}"); // the stored order stays as it was
			return false;
		}
	}

	// Cancel while Done's save runs would claim "nothing saved" after the order was written, so the save wins.
	private void CancelReorder()
	{
		if (!_savingOrder)
		{
			CloseReorder("cancel");
		}
	}

	private void CloseReorder(string why)
	{
		if (_reorder.IsVisible)
		{
			_reorder.Close(saved: why == "done");
			ReorderLog($"closed: {why}");
			RunOwedRebuild();
		}
	}

	[Conditional("DEBUG"), Conditional("DINO_TEST_BOOKS")] // compiled out of store builds
	private static void SheetLog(string line)
	{
		ReorderTrace.Step("sheet: " + line); // Release-visible on Windows (window-trace.log)
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[BookSheet] {line}"); // tells a sheet that never opened from one that opened and was hidden
#endif
	}

	private static void ReorderLog(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reorder] {line}"); // the shelf-reorder flow's expect-log markers (RTST-TEST tag)
#endif
	}

#if DEBUG
	/// <summary>Debug-only hook (<c>enter-grown-up tab=</c>, Slice 325 A6): picks a tab of the corner the way a tap on it does.</summary>
	internal Task DebugSelectTabAsync(CornerTab tab) => SelectTabAsync(tab);

	/// <summary>Slice 433 item 6, the scroll-shelf hook: scrolls the books list down by <paramref name="fraction"/> of its visible height (up when negative) over <paramref name="milliseconds"/>, animated. Empty when it did, else why not.</summary>
	internal async Task<string> DebugScrollShelfAsync(double fraction, int milliseconds)
	{
		if (_listHidden || _reorder.IsVisible || StoryList.Height <= 0 || Navigation.NavigationStack.Count > 1)
		{
			return "shelf not showing";
		}

		int pixels = (int)Math.Round(fraction * StoryList.Height);
		if (pixels == 0)
		{
			return "scroll distance rounds to 0 pixels";
		}

		bool moved = await Testing.ShelfScroller.ScrollAsync(StoryList, pixels, milliseconds);
		return moved ? string.Empty : "no native list";
	}

	/// <summary>Slice 753 (Debug hooks <c>shelf-columns</c>, <c>shelf-remove</c>): the shelf's list, its columns and gap in dp, and the source id of every tile in shelf order (null for a tile with none). Main thread; null when the shelf is not a grid.</summary>
	internal (CollectionView List, int Span, double Gap, IReadOnlyList<string?> SourceIds)? DebugShelfLayout() =>
		StoryList.ItemsLayout is GridItemsLayout grid ? (StoryList, grid.Span, grid.HorizontalItemSpacing, _items.OfType<StoryTile>().Select(tile => tile.Story.SourceId).ToList()) : null;

	/// <summary>Debug-only hook for the shelf-reorder flow: opens the mode if it is closed, then moves the book at 1-based position <paramref name="from"/> before the one at <paramref name="to"/>, as a drop does.</summary>
	internal string DebugReorderMove(int from, int to)
	{
		OpenReorder();
		return _reorder.IsVisible ? _reorder.DebugMove(from, to) : string.Empty;
	}
#endif

	private void OnStoryTapped(object? sender, TappedEventArgs e) => BackgroundWork.Run(FallbackArea.Ui, () => ReadTappedTileAsync(sender), FallbackReason.TapFailed); // no-tap-count: OpenTileAsync counts the press (UiUsage.Tap)

	// Slice 420: on the unlocked shelf the overlay's backdrop sits over the cover; a tap on it reads the book exactly like a tap on a bare cover (decision 6), and only the ••• opens the sheet.
	private void OnReadRequested(object? sender, EventArgs e) => BackgroundWork.Run(FallbackArea.Ui, () => ReadTappedTileAsync(sender), FallbackReason.TapFailed); // no-tap-count: OpenTileAsync counts the press (UiUsage.Tap)

	// The one tap-to-read path of a bare cover and of the overlay's backdrop, so the hold-suppression guard cannot drift between the two.
	private async Task ReadTappedTileAsync(object? sender)
	{
		if (_reorder.IsVisible || Environment.TickCount64 < _suppressTapUntil)
		{
			SheetLog(_reorder.IsVisible ? "open dropped: reorder mode is open" : "open dropped: tap suppressed after a press");

			return;
		}

		if (TileOf(sender) is { } tile)
		{
			await OpenTileAsync(tile); // no-tap-count: OpenTileAsync counts the press (UiUsage.Tap)
		}
	}

	// A tap on a cover: it reads the book, locked or unlocked (Slice 418 decision 6). The Windows keyboard (Enter or Space on a focused book) takes the same path.
	private Task OpenTileAsync(StoryTile tile)
	{
		if (!tile.IsReady || tile.IsClosed)
		{
			return NotReadyAsync(tile); // Slice 596: still on its way, it opens nothing; Slice 801: nor does a closed book
		}

		UiUsage.Tap(UiControls.Book); // Slice 352: it starts the read; the screen in the count says whether the shelf was locked
		if (tile.IsLapsed)
		{
			return Task.CompletedTask; // Slice 384: a greyed book opens nothing; its tile carries its two actions (Subscribe again, Buy this book)
		}

		return _busy.RunAsync(() => ReadFromShelfAsync(tile.Story)); // Slice 418 decision 6: a tap on a cover reads, unlocked too; the ••• opens the options
	}

	// Slice 235 part C: Windows-only wiring on the native list (Enter, Space, right-click, focus return after a sheet), in Platforms/Windows/GalleryPage.Desktop.cs. No-ops elsewhere.
	partial void WireDesktopShelf();

	partial void ApplyShelfRing();

	partial void RememberTileFocus(Story opened);

	partial void RestoreTileFocus();

	// Slice 420: opens the sheet of the book that has the keyboard (Windows); true when it did. Other heads have no such key, so false.
	private bool OpenFocusedBookMenu()
	{
		bool opened = false;
		OpenFocusedBookMenu(ref opened);
		return opened;
	}

	partial void OpenFocusedBookMenu(ref bool opened);

	// Slice 420: the Up and Down arrows on the Settings tab move the keyboard focus one row (Windows); true when the focus moved. Other heads have no arrow keys here, so false.
	private bool MoveSettingsFocus(bool down)
	{
		bool moved = false;
		MoveSettingsFocus(down, ref moved);
		return moved;
	}

	partial void MoveSettingsFocus(bool down, ref bool moved);

	// Grown-up mode: a book's "⋯" (never its bare cover, which reads) opens its options sheet (Slice 189, mock 85b; it grew out of the "This book" sheet of Slices 110 and 111):
	// Read with my voice, Record, Cast, Edit pages (own books), Export (developer switch) and Remove from the shelf.
	private async Task OpenBookSheetAsync(Story tapped)
	{
		RememberTileFocus(tapped);
		Story current = await CurrentCopyAsync(tapped);
		Story story = await _library.GetAsync(current.Id) ?? current;
		_sheetStory = story;
		_sheetChanged = false;
		BookSheet.Content content = SheetContentOf(story);
		BookInfo.Show(content);
		SheetLog($"opened, visible={BookInfo.IsVisible}");
		CancelSheetCount();
		var counting = new CancellationTokenSource();
		_sheetCountCts = counting;
		_ = BackgroundWork.Run(FallbackArea.Ui, () => ShowVoiceWhenReadyAsync(story, content.Plan, counting.Token), FallbackReason.TapFailed);
	}

	private void CancelSheetCount()
	{
		_sheetCountCts?.Cancel();
		_sheetCountCts = null;
	}

	private BookSheet.Content SheetContentOf(Story story)
	{
		BookOrigin origin = BookOrigins.Of(story);
		StoryTile tile = StoryTile.From(story, _library, _mode);
		string title = ShelfTitleOf(story);
		var plan = BookSheetPlan.For(origin, StoryRecordings.Count(story) > 0, DeveloperMode.Enabled);
		return new BookSheet.Content(title, BookOrigins.Label(origin), tile.CoverImagePath, tile.CoverFill, plan, Voice: null);
	}

	// The count needs the whole book split into sentences and speakers, which can take a while on a long book: the sheet opens at once and the voice row and the count show when that is ready (Slice 279).
	private async Task ShowVoiceWhenReadyAsync(Story story, BookSheetPlan plan, CancellationToken cancellation)
	{
		BookSheet.VoiceOffer? offer;
		try
		{
			offer = await VoiceOfferOfAsync(story, cancellation);
		}
		catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
		{
			// no-fallback: the sheet closed or another book opened; the count is dropped
			return;
		}
		catch (Exception ex)
		{
			// no-fallback: the sheet stays without the voice row and the count; nothing is lost
			Debug.WriteLine($"Dino Reader could not count the recordings of a book: {ex.Message}");
			return;
		}

		if (offer is not null && !cancellation.IsCancellationRequested && BookInfo.IsVisible && _sheetStory?.Id == story.Id)
		{
			BookInfo.ShowVoice(plan, offer with { On = _sheetStory.UseRecordings });
		}
	}

	// "Read with my voice" and the Record row's count show only once something is recorded (Slice 279): lines recorded of all lines, or pages for a book recorded as whole pages.
	private async Task<BookSheet.VoiceOffer?> VoiceOfferOfAsync(Story story, CancellationToken cancellation)
	{
		if (StoryRecordings.Count(story) == 0)
		{
			return null;
		}

		RecordBook source = await Task.Run(() => RecordSplitBook.Of(story), cancellation);
		// every story language that has recordings, in story-language order, each counted in its own mode's unit and from its own lines (Slice 286, frames 193 and 195)
		var languages = new List<BookSheet.LanguageProgress>();
		foreach (string language in StoryLanguages.Current().All.Where(l => StoryRecordings.Count(story, l) > 0))
		{
			languages.Add(await LanguageProgressOfAsync(story, source, language, cancellation));
		}

		return languages.Count == 0 ? null : new BookSheet.VoiceOffer(languages, story.UseRecordings);
	}

	// One language's count from its own words (the translation's, when it reads translated). When the translation cannot be made (offline) the language still shows, with the pages recorded of all pages
	// (the same in every language), so the voice row never vanishes while recordings exist; the next time the sheet opens the words are tried again.
	private async Task<BookSheet.LanguageProgress> LanguageProgressOfAsync(Story story, RecordBook source, string language, CancellationToken cancellation)
	{
		try
		{
			RecordBook? book = await RecordBooks.InAsync(_services, story, source, language, cancellation);
			if (book is null)
			{
				return PagesOnly(story, source, language);
			}

			RecordMode mode = RecordChoices.ModeOf(story, language);
			IReadOnlyList<RecordPiece> lines = mode == RecordMode.PerCharacter ? await Task.Run(() => RecordBooks.AllLines(story, book, language), cancellation) : [];
			return new BookSheet.LanguageProgress(language, RecordBooks.Progress(story, book, lines, mode, language));
		}
		catch (Exception ex) when (ex is not OperationCanceledException || !cancellation.IsCancellationRequested)
		{
			// no-fallback: the language shows the pages recorded; nothing is lost
			Debug.WriteLine($"Dino Reader could not count the recordings in {language} for the sheet: {ex.Message}");
			return PagesOnly(story, source, language);
		}
	}

	// A language recorded per line cannot be counted in pages (a page needs every sentence), so it shows the clips recorded alone, never a wrong "0 of N"; whole pages are the same in every language.
	private static BookSheet.LanguageProgress PagesOnly(Story story, RecordBook source, string language) =>
		RecordChoices.ModeOf(story, language) == RecordMode.WholePage
			? new(language, RecordSplitWalk.Progress(story, source, RecordMode.WholePage, language))
			: new(language, new RecordProgress(StoryRecordings.CountOfPages(story, language), 0, RecordUnit.Lines), TotalKnown: false);

	private Task SaveUseVoiceAsync(bool useVoice) => SaveSheetStoryAsync(story => story with { UseRecordings = useVoice });

	// Each switch is remembered per story in story.json, on top of the latest stored copy (cast edits saved meanwhile stay); one save at a time. A failed save only loses the preference.
	private async Task SaveSheetStoryAsync(Func<Story, Story> change)
	{
		await _sheetSaveLock.WaitAsync();
		try
		{
			if (_sheetStory is { } shown)
			{
				Story updated = change(await _library.GetAsync(shown.Id) ?? shown);
				await _library.UpdateAsync(updated);
				_sheetStory = updated;
				_sheetChanged = true;
			}
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// no-fallback: logged only; the book switch keeps its old value
			Debug.WriteLine($"Dino Reader could not save the book switch: {ex}");
		}
		finally
		{
			_sheetSaveLock.Release();
		}
	}

	// A switch tapped just before an action (the quiet rows close the sheet first) is saved before the action reads the story, so the editor never saves the pre-switch copy.
	private async Task<Story?> SettledSheetStoryAsync()
	{
		await _sheetSaveLock.WaitAsync();
		_sheetSaveLock.Release();
		return _sheetStory;
	}

	// Read now (Slice 228): the sheet is already closed; the page leaves grown-up mode (ending a pending hand-over, as "Ready for my child" would) and opens the book, so Back from the reader lands on the kids' shelf.
	private Task ReadSheetBookAsync() => RunSheetActionAsync(async () =>
	{
		if (await SettledSheetStoryAsync() is { } story)
		{
			if (_services.GetRequiredService<ShelfAudioPacks>().IsClosed(story))
			{
				await AnswerDarkCoverAsync(story.SourceId ?? string.Empty); // Slice 801: Read now follows the door: a closed book is not read and grown-up mode stays
				return;
			}

			await RunGrownUpAsync(() => LeaveAndReadAsync(story));
		}
	}, hideSheet: true);

	private async Task LeaveAndReadAsync(Story story)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[GrownUps] read-now opens {story.Id} and locks"); // the corner-read-now flow's expect-log marker (RTST-TEST tag)
#endif
		if (_services.GetRequiredService<BookSales>().IsLocked(story))
		{
			return; // Slice 384: a book the ended subscription locked is not opened; it offers Subscribe again and Buy this book
		}

		// Slice 774: a story opened to read locks the shelf (StoryActions.ReadAsync); a cover tap on the locked shelf changes nothing.
		await ReadFromShelfAsync(story, ReadOrigins.Corner);
	}

	// Slice 384: the greyed book's two actions on the parents' shelf. Subscribe again opens the Store tab where the plans are; Buy this book opens the store's own sheet for the book (the wait overlay shows past 500 ms).
	private void OnLapsedSubscribeClicked(object? sender, EventArgs e)
	{
		// no-tap-count: the closed UiControls list (shared with the Worker's CONTROLS) has no subscription control yet and the tab switch is counted as the Store screen
		StorePage.RequestPlans(); // Slice 621: before the tab switch, so the Store's Appearing finds it
		_mode.SelectTab(CornerTab.Store);
	}

	// The one way the shelf opens a book (cover tap, corner Read now).
	private async Task ReadFromShelfAsync(Story story, string origin = ReadOrigins.Shelf) => await _actions.ReadAsync(Navigation, await CurrentCopyAsync(story), origin);

	// Slice 398 (mock SB6, SB7): the Books tab's two banners. The "why" banner shows while any book is locked (it says it once for all of them); the calm sand notice shows only while offline, past the last end date the store
	// gave and inside the 3 days (SubscriptionAccess.OfflineNotice). Both are the parents' Books tab only; the child's shelf never sees either. The Slice 461 next-book highlight is the exception: it also shows in child mode.
	private void ApplyShelfBanners()
	{
		using var span = MainThreadSpans.Measure(nameof(ApplyShelfBanners));
		BookSales sales = _services.GetRequiredService<BookSales>();
		bool books = _mode.IsGrownUp && _mode.Tab == CornerTab.Books;
		int locked = books ? BookAccess.LockedCount(_items.OfType<StoryTile>().Select(tile => tile.IsLapsed ? ShelfAccess.LockedByLapse : ShelfAccess.Readable)) : 0;
		DateTimeOffset? locksOn = books && sales.SwitchKnownOn ? SubscriptionAccess.OfflineNotice(DateTimeOffset.UtcNow, sales.Purchases.Subscription.Record, NetworkProbe.IsOffline()) : null;
		LockedBanner.IsVisible = locked > 0;
		OfflineBanner.IsVisible = locksOn is not null;
		ApplyQueueBanner(books);
		ShelfBanners.IsVisible = LockedBanner.IsVisible || OfflineBanner.IsVisible || _queueBanner.IsVisible;
		ApplyShelfMargin(_shelfGeometry); // the list's own top follows whether a banner stands above it
		if (locked > 0)
		{
			bool anyUnbought = _items.OfType<StoryTile>().Any(tile => tile.IsLapsed && tile.IsUnbought); // Slice 666: "your subscription ended" only when every locked book was opened by one
			bool noneToBuy = _items.OfType<StoryTile>().Where(tile => tile.IsLapsed).All(tile => tile.IsOnlyInPlus); // Slice 793: every locked book is only in Dino Plus: never "need buying"
			LockedBannerTitle.Text = !anyUnbought ? AppResources.Sub_BannerTitle : noneToBuy ? AppResources.BookPage_PlusName : AppResources.PaidShelf_BannerTitle;
			LockedBannerBody.Text = anyUnbought
				? (locked > 1 ? AppResources.Format(AppResources.PaidShelf_BannerBody_Other, locked) : noneToBuy ? AppResources.BookPage_PlusOnlyNote : AppResources.PaidShelf_BannerBody_One)
				: (locked == 1 ? AppResources.Sub_BannerBody_One : AppResources.Format(AppResources.Sub_BannerBody_Other, locked));
			LockedBannerPlans.Text = AppResources.Sub_BannerPlans;
			LockedBannerRestore.Text = AppResources.Store_RestorePurchases;
			SemanticProperties.SetDescription(LockedBannerPlans, AppResources.Sub_BannerPlans);
			SemanticProperties.SetDescription(LockedBannerRestore, AppResources.Store_RestorePurchases);
		}

		if (locksOn is { } lockDate)
		{
			OfflineBannerTitle.Text = AppResources.Sub_OfflineTitle;
			OfflineBannerBody.Text = SubscriptionAccess.OfflineBody(AppResources.Sub_OfflineBody, lockDate, AppResources.Culture);
		}

		CheckFirstLook(); // Slice 596: the slow-internet pop-up and the one shelf_arrived count
#if DEBUG
		LogBannerState($"[Subscription] banners locked={locked} offline={(locksOn is null ? "none" : "shown")}"); // the subscription flow's expect-log markers
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(InsetsLogDelayMilliseconds), LogShelfPanes); // a banner that came later is measured too; an unchanged line is not written again
#endif
	}

#if DEBUG
	private string _lastBannerLog = string.Empty;

	// Written only when the state differs from the last line, so an expect-log can never match a stale earlier line of the same text.
	private void LogBannerState(string line)
	{
		if (line != _lastBannerLog)
		{
			_lastBannerLog = line;
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(line);
		}
	}
#endif

#if DEBUG
	// Slice 601: the page's own measure and arrange passes (the whole tree below it is inside them), only wrapped for the stall lines' spans.
	protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
	{
		using var span = MainThreadSpans.Measure("PageMeasure");
		return base.MeasureOverride(widthConstraint, heightConstraint);
	}

	protected override Size ArrangeOverride(Rect bounds)
	{
		using var span = MainThreadSpans.Measure("PageArrange");
		return base.ArrangeOverride(bounds);
	}
#endif

	// The grid this is raised on holds the cover alone (the title and pills are outside it), so its height is the cover's; the badge's offset follows it and the badge sits where the mock puts it at every tile size (LockBadgePlacement).
	private void OnTileCoverSizeChanged(object? sender, EventArgs e)
	{
		using var span = MainThreadSpans.Measure(nameof(OnTileCoverSizeChanged)); // also the tile's BindingContextChanged handler (GalleryPage.xaml)
		PadTourTile((sender as Element)?.Parent as Layout);
		if (sender is Grid tile && tile.Children.OfType<Border>().FirstOrDefault(child => child.AutomationId == "LapsedLockBadge") is { } badge && tile.Width > 0)
		{
			// Slice 690: a translation, not a margin: a margin follows the cover's height into the tile's measure, and beside the rail the tile's size then changed on every pass for ever.
			badge.TranslationY = LockBadgePlacement.TopOffset(tile.Height);
		}
	}

	// Slice 398: the banners and the locked tiles depend on the clock (the end date, the 3 days after it) and on the store's catalog, which can land after the shelf was built, so while the page shows a
	// minute timer (and every tab change and appearing) works them out again; only a real difference in what is locked, or in a locked book's price, rebuilds the shelf.
	private static readonly TimeSpan BannerCheckGap = TimeSpan.FromMinutes(1);
	private IDispatcherTimer? _bannerTimer;
	private string _lockedShelfKey = string.Empty;
	private IReadOnlyList<Story> _lastShelfStories = [];

	private void StartBannerTimer()
	{
		if (_bannerTimer is null)
		{
			_bannerTimer = Dispatcher.CreateTimer();
			_bannerTimer.Interval = BannerCheckGap;
		}

		_bannerTimer.Tick -= OnBannerTick;
		_bannerTimer.Tick += OnBannerTick;
		_bannerTimer.Start();
	}

	private void StopBannerTimer()
	{
		if (_bannerTimer is not null)
		{
			_bannerTimer.Stop();
			_bannerTimer.Tick -= OnBannerTick; // detached, so a stopped timer does not hold the page
		}
	}

	private void OnBannerTick(object? sender, EventArgs e) => CheckLockedShelf();

	private readonly LockedRebuildGate _lockedRebuild = new(); // Slice 556: one rebuild at a time (Core)

	private void CheckLockedShelf()
	{
		using var span = MainThreadSpans.Measure(nameof(CheckLockedShelf));
		ApplyShelfBanners();
		if (LockedShelfKey(_services.GetRequiredService<BookSales>()) != _lockedShelfKey)
		{
			// Not while a reorder, a book sheet or another page is open over the shelf: the key still differs, so the next minute tick or the next appearing is the wanted rebuild.
			// Slice 601: the same latest-wins queue as the Changed handler: free now runs once; busy owes it to the next place that frees the shelf (RunOwedRebuild) or the next check.
			if (_owedRebuild.Request(ShelfFreeForSwap()))
			{
				BackgroundWork.Run(FallbackArea.Library, RebuildLockedShelfAsync, FallbackReason.ShelfRebuildOther);
			}
		}
	}

	// One rebuild at a time: a check that finds one running marks one more as wanted and returns; the running one repeats once when it ends if the key still differs.
	private async Task RebuildLockedShelfAsync()
	{
		if (!_lockedRebuild.TryBegin())
		{
			return;
		}

		try
		{
			do
			{
				_lockedRebuild.StartRound();
				await RefreshShelfAsync();
			}
			while (_lockedRebuild.ShouldRepeat(LockedShelfKey(_services.GetRequiredService<BookSales>()) != _lockedShelfKey));
		}
		finally
		{
			_lockedRebuild.End();
		}
	}

	// Which books are locked and what each one's Buy pill says (or that its purchase is being finished, or that only Dino Plus has it), as one string: equal while nothing about them changed.
	private string LockedShelfKey(BookSales sales) =>
		ShelfLockRules.LockedKey(_lastShelfStories.Where(story => sales.IsLocked(story)).Select(story => (story.Id, LockedPillState(sales, story))));

	// The banner's "See plans in the Store" is the same Store tab as Subscribe again.
	private void OnBannerPlansClicked(object? sender, EventArgs e) => OnLapsedSubscribeClicked(sender, e); // no-tap-count: as OnLapsedSubscribeClicked

	// The banner's "Restore purchases" leaves one request for the Store tab and shows that tab, as Settings' Restore row does: the Store owns the wait text and the result message.
	private void OnBannerRestoreClicked(object? sender, EventArgs e)
	{
		// no-tap-count: the Store tab's own restore counts the Restore tap (UiControls.Restore)
		StorePage.RequestRestore(); // before the tab switch, so the Store's Appearing finds the request however fast it runs
		_mode.SelectTab(CornerTab.Store);
	}

	// The network came or went: the offline notice follows it (the store answer decides at once online).
	private void OnNetworkChanged(object? sender, ConnectivityChangedEventArgs e) => MainThread.BeginInvokeOnMainThread(ApplyShelfBanners);

#if DEBUG
	private void OnNetworkOverrideChanged(object? sender, EventArgs e) => MainThread.BeginInvokeOnMainThread(ApplyShelfBanners);
#endif

	private void OnLapsedBuyClicked(object? sender, EventArgs e) => BackgroundWork.Run(FallbackArea.Store, () => LapsedBuyClickedAsync(sender), FallbackReason.TapFailed);

	private async Task LapsedBuyClickedAsync(object? sender)
	{
		// no-tap-count: as above, the store sheet's outcome is the fact that matters and the store holds it
		if (TileOf(sender) is { } tile && _mode.IsGrownUp)
		{
			await _busy.RunAsync(() => BuyLapsedBookAsync(tile.Story));
		}
	}

	private async Task BuyLapsedBookAsync(Story story)
	{
		StoreClient store = _services.GetRequiredService<StoreClient>();
		StoreListing listing = await _wait.RunAsync(WaitStage.GettingFile, AppResources.Wait_BuyingBook, canCancel: false, _ => store.ListAsync(CancellationToken.None));
		IReadOnlyList<StoreItem> saved = listing.Items.Count > 0 ? [] : (await store.SavedListAsync())?.Items ?? []; // Slice 754 part D: a failed list still sells a book the phone knows
		ShelfBuy buy = ShelfBuy.Of(story, listing.Items, saved, store.ListedItem);
		PurchaseTrace.Line($"shelf buy: {buy.End}"); // the Debug-visible branch marker (Slice 793: OnlyInPlus counts nothing)
		BuyOutcome outcome = await BuyFromShelfAsync(store.Sales.Purchases, story, buy);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[ShelfBuy] outcome={outcome} book={story.SourceId}"); // the store-locked-shelf-buy flows' marker
#endif

		if (outcome == BuyOutcome.Failed && _mode.IsGrownUp)
		{
			await DisplayAlertAsync(AppResources.Store_Title, AppResources.Store_BuyFailed, AppResources.Common_Ok); // as the store page does: a purchase that did not go through says so
		}
		else if (outcome == BuyOutcome.NotForSale && _mode.IsGrownUp)
		{
			await DisplayAlertAsync(AppResources.Store_Title, AppResources.BookPage_PlusOnlyNote, AppResources.Common_Ok); // Slice 775 D2: no product for it: only Dino Plus has this book
		}
		else if (outcome == BuyOutcome.StoreUnreachable && _mode.IsGrownUp
			&& await DisplayAlertAsync(AppResources.Store_Title, AppResources.Store_Unreachable, AppResources.Store_TryAgain, AppResources.Common_Cancel))
		{
			await BuyLapsedBookAsync(story); // Slice 647a: the store could not be asked: Try again
		}
		else if (_mode.IsGrownUp && PurchaseText.Of(outcome) is { } text && await SayPaymentAnswerAsync(outcome, text))
		{
			await BuyLapsedBookAsync(story);
		}
	}

	// The press itself, with this page's lock and waits: ShelfPress decides what it does (Slice 754 part D).
	private Task<BuyOutcome> BuyFromShelfAsync(BookPurchases purchases, Story story, ShelfBuy buy) => new ShelfPress(
		Unlocked: () => _mode.IsGrownUp,
		NoProduct: end => purchases.CountNoProduct(story.SourceId, story.Language, end),
		Shown: (product, listed) => purchases.RecordShown(product, listed),
		Check: (product, listed) => OwnedFirstCheck.RunAsync(_wait, purchases, product, [.. listed], () => _mode.IsGrownUp, CancellationToken.None), // Slice 754: as the shop, with Cancel
		Buy: (product, listed) => _wait.RunAsync(WaitStage.GettingFile, AppResources.Wait_BuyingBook, canCancel: false, _ => purchases.BuyAsync(product, listed, CancellationToken.None, ownedChecked: true)),
		LeftBeforeSheet: (product, listed) => purchases.CountLeftBeforeSheet(product, listed, withTrial: true)).RunAsync(buy);

	// Slice 754 part D: as the shop says it (StorePage.SayPaymentAnswerAsync). True: the person asked to try again.
	private async Task<bool> SayPaymentAnswerAsync(BuyOutcome outcome, string text)
	{
		if (outcome is BuyOutcome.PaymentsBlocked or BuyOutcome.PaymentsNotAllowed)
		{
			_services.GetRequiredService<UsageCounter>().RecordPaymentsBlocked(); // Slice 754 E3: once per run, wherever it is said
		}

		if (PurchaseText.OffersTryAgain(outcome))
		{
			return await DisplayAlertAsync(AppResources.Store_Title, text, AppResources.Store_TryAgain, AppResources.Common_Cancel) && _mode.IsGrownUp;
		}

		await DisplayAlertAsync(AppResources.Store_Title, text, AppResources.Common_Ok);
		return false;
	}

	private Task OpenSheetRecordAsync() => RunSheetActionAsync(async () =>
	{
		if (await SettledSheetStoryAsync() is { } story)
		{
			await RunGrownUpAsync(async () =>
			{
				if (await _actions.RecordAsync(Navigation, story))
				{
					_reopenSheetFor = story.Id; // set only once the intro is pushed: Back from the record flow returns to this book's sheet (mock frame 178)
				}
			});
		}
	}, hideSheet: true);

	// The export row leaves the sheet open (the share sheet comes over it), so it only counts as an action (hideSheet false).
	private Task ExportSheetBookAsync() => RunSheetActionAsync(async () =>
	{
		if (await SettledSheetStoryAsync() is { } story)
		{
			await RunGrownUpAsync(() => _actions.ExportAsync(story));
		}
	}, hideSheet: false);

	// Remove from the shelf (Slice 189): asks first, with the sheet still open behind the question; a Store book says it can come back for free. Declined leaves the sheet as it was.
	private Task RemoveSheetBookAsync() => RunSheetActionAsync(async () =>
	{
		if (_sheetStory is { } story)
		{
			await RunGrownUpAsync(() => RemoveBookAsync(story)); // RemoveBookAsync hides the sheet itself, only after the question is answered: a declined question leaves it open (hideSheet false)
		}
	}, hideSheet: false);

	// Holds the sheet's save lock from the question to the delete, so a pending switch save cannot write the folder back; a save queued behind it finds no sheet story and skips.
	private async Task RemoveBookAsync(Story story)
	{
		await _sheetSaveLock.WaitAsync();
		try
		{
			DeleteOutcome outcome = await _actions.ConfirmDeleteAsync(this, story, RemovePrompt(story, ShelfTitleOf(story)));
			if (outcome == DeleteOutcome.Declined)
			{
				return;
			}

			CancelSheetCount();
			BookInfo.Hide();
			_sheetStory = null;
			_sheetChanged = false;
		}
		finally
		{
			_sheetSaveLock.Release();
		}

		await RefreshShelfAsync(); // also after a failed delete: a half-deleted story no longer lists
	}

	// The question names the book as the shelf and the sheet do (its translated title).
	private static DeletePrompt RemovePrompt(Story story, string shelfTitle)
	{
		bool fromStore = BookOrigins.Of(story) == BookOrigin.Store;
		string body = fromStore ? AppResources.Book_RemoveBodyStore : AppResources.Delete_Body;
		if (StoryRecordings.Count(story) > 0)
		{
			body = string.Concat(body, "\n\n", AppResources.Record_RemoveWarn); // Slice 279: a book with recordings says they go too
		}

		return new DeletePrompt(AppResources.Format(AppResources.Book_RemoveTitle, shelfTitle), body, AppResources.Book_RemoveConfirm);
	}

	// Waits for a save still in flight (a quick Back after a switch) so the tiles never keep the old flags; never throws out of async void.
	private void OnBookSheetDismissed()
	{
		BackgroundWork.Run(FallbackArea.Ui, BookSheetDismissedAsync, FallbackReason.TapFailed);
	}

	private async Task BookSheetDismissedAsync()
	{
		CancelSheetCount();
		RestoreTileFocus(); // Slice 235 part C: Esc or a click outside returns the keyboard to the book that opened the sheet (Windows only)
		try
		{
			await _sheetSaveLock.WaitAsync();
			_sheetSaveLock.Release();
			if (_sheetChanged)
			{
				_sheetChanged = false;
				await RefreshShelfAsync();
			}

			RunOwedRebuild(); // Slice 601: a store change that arrived while the sheet was open
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// no-fallback: logged only; the shelf stays as it was
			Debug.WriteLine($"Dino Reader could not refresh the shelf after the book sheet: {ex}");
		}
	}

	// Slice 830 F1-F3: every tile title fits its words to its lines (FitTitleLabel) from these sizes.
	private double _titlesScale = 1; // the text size the titles were last set up with (Slice 830 F2)

	private void ConfigureTitles()
	{
		_titlesScale = _textScale;
		// The word probe is declared in the XAML (a child before any layout pass); this only sets values, never the page's children, as ApplyTileSizes and OnTitleProbeSizeChanged can run inside an arrange pass.
		FitTitleLabel.Configure(new FitTitleLabel.Setup(_tileSizes.TitleSize, _tileSizes.TitleLines, _textScale, (double)Resources[TileTitleHeightKey]));
	}

	private void OnTitleProbeSizeChanged(object? sender, EventArgs e)
	{
		if (TitleProbe.Height > 0 && Math.Abs(TitleProbe.Height - (double)Resources[TileTitleHeightKey]) > 0.5)
		{
			double height = Math.Ceiling(TitleProbe.Height);
			Resources[TileTitleHeightKey] = height;
			ConfigureTitles();
			_reorder.ResizeTitles(height, _tileSizes.TitleLines); // folded or unfolded while the mode is open
		}
	}

	// Every grown-up action re-checks the mode right before it runs: a queued tap must not outlive the mode.
	private Task RunGrownUpAsync(Func<Task> work) => _busy.RunAsync(() =>
	{
		if (!_mode.IsGrownUp)
		{
			SheetLog("grown-up action dropped: not in grown-up mode");
			return Task.CompletedTask;
		}

		return work();
	});

	// A tab of the corner (Slice 325 parts A and B): Books is the grid on this page; the Store and Settings tabs are views shown in TabHost inside the corner's chrome (ApplyTab), so the bar or rail never goes
	// away and nothing is pushed. Ctrl+1/2/3 and the debug hook come here too.
	private void OnTabRequested(CornerTab tab) => BackgroundWork.Run(FallbackArea.Ui, () => TabRequestedAsync(tab), FallbackReason.TapFailed);

	private async Task TabRequestedAsync(CornerTab tab)
	{
		if (!_mode.IsGrownUp && tab != CornerTab.Books)
		{
			ShowLockedHint(); // Slice 418 decision 9: Store and Settings are faded while locked; a tap says why and pulses the lock
			return;
		}

		await SelectTabAsync(tab);
	}

	private Task SelectTabAsync(CornerTab tab) => RunGrownUpAsync(async () =>
	{
		if (tab != CornerTab.Settings && !await CloseSettingsSubPageAsync())
		{
			return; // the open sub-page is busy (a backup under way) or rebuilt the app: the tab stays
		}

		_mode.SelectTab(tab);
	});

	// Leaving the Settings tab, or the corner, goes through the open sub-page's own Back (it saves, counts a language change, asks the mobile data question and rebuilds, or refuses while it is busy), never around it.
	// True when no sub-page is open any more and the caller may go on.
	private async Task<bool> CloseSettingsSubPageAsync()
	{
		if (_settingsTab is not { SubPageOpen: true } settings)
		{
			return true;
		}

		await settings.GoBackAsync();
		if (settings.SubPageOpen)
		{
			RefuseWhileBusy();
		}

		return !settings.SubPageOpen;
	}

	// The sub-page is busy and refused Back: its own wait overlay stays on screen, and the tap answers with a click so it is not taken for a dead button.
	private void RefuseWhileBusy()
	{
		SheetLog("settings sub-page busy: back refused");
		try
		{
			HapticFeedback.Default.Perform(HapticFeedbackType.Click);
		}
		catch (FeatureNotSupportedException)
		{
			// no-fallback: a device without haptics just gets the overlay
		}
	}

	// What the content area shows now: the books grid, or the Store or Settings view in place of it (grown-up mock frames T2 and W1). Safe to call at any time; it only reads the mode and the last layout pass.
	private void ApplyTab()
	{
		using var span = MainThreadSpans.Measure(nameof(ApplyTab));
		bool corner = _mode.IsGrownUp;
		CornerTab tab = corner ? _mode.Tab : CornerTab.Books;
		bool hosted = corner && tab != CornerTab.Books;
		using (MainThreadSpans.Measure("ApplyTab.ListVisible"))
		{
			if (_listHidden != hosted) // ApplyTab runs on every flip and minute tick: a set of the value already there still reaches the platform view
			{
				_listHidden = hosted;
				PlatformHidden.Apply(StoryList, hosted); // Slice 601: the native view only; MAUI's IsVisible relisted every cell of the CollectionView on iOS (557 to 671 ms, then a 1.2 to 1.7 s relayout)
			}
		}

		using (MainThreadSpans.Measure("ApplyTab.HostVisible"))
		{
			if (TabHost.IsVisible != hosted)
			{
				TabHost.IsVisible = hosted;
			}
		}

		using (MainThreadSpans.Measure("ApplyTab.HostContent"))
		{
			if (hosted && TabViewOf(tab) is View tabView && !ReferenceEquals(TabHost.Content, tabView))
			{
				TabHost.Content = tabView;
			}
		}

		using (MainThreadSpans.Measure("ApplyTab.HeaderTexts"))
		{
			ApplyContentHeaderTexts();
		}

		ApplyTabShape();
		CheckLockedShelf();
		SyncTabViews();
		CountShelfArrived(); // Slice 596: the tour switches to Books with the dark cover already built, and this is when the shelf first shows with it
	}

	private PlaylistsTab NewPlaylistsTab()
	{
		var tab = _services.GetRequiredService<PlaylistsTab>();
		tab.Attach(() => _lastShelfStories);
		tab.Attach(this);
		tab.SubPageChanged += RequestTab;
		tab.MusicListRequested += () => BackgroundWork.Run(FallbackArea.Ui, OpenMusicListAsync, FallbackReason.TapFailed);
		tab.PlayRequested += playlist => BackgroundWork.Run(FallbackArea.Ui, () => PlayPlaylistAsync(playlist), FallbackReason.TapFailed);
		return tab;
	}

	// Slice 598 item 4: Play on a card builds the queue (skipped books left out) and opens its first book on the reading page in playlist mode. A lapsed book never opens (ReadAsync's rule); nothing playable starts nothing.
	private Task PlayPlaylistAsync(Playlist tapped) => RunGrownUpAsync(async () =>
	{
		// Slice 596: a book being swapped for its new copy is waited for, and the shelf and the playlist are read again: the new copy has a new id.
		await SwapsEndedAsync();
		IReadOnlyList<Story> stories = await _library.ListAsync();
		BookSales sales = _services.GetRequiredService<BookSales>();
		ShelfAudioPacks packs = _services.GetRequiredService<ShelfAudioPacks>();
		List<ShelfEntry> shelf = [.. stories.Select(story => new ShelfEntry(story.Id, sales.IsLocked(story), packs.IsClosed(story)))]; // Slice 801: a closed book is passed over; asking fetches nothing and lifts no Cancel
		PlaylistState state = await _services.GetRequiredService<PlaylistStore>().LoadAsync();
		Playlist playlist = state.WithBuiltIn(AppResources.Playlists_AllBooksName, shelf).FirstOrDefault(now => now.Id == tapped.Id) ?? tapped;
		var reading = new PlaylistReading(playlist, PlaylistRules.PlayableIds(playlist, shelf));
		string? first = reading.Queue.Start();
		Story? story = first is null ? null : stories.FirstOrDefault(s => s.Id == first);
		PlaylistLog.Write($"play '{playlist.Id}' playable={reading.Count} first={first ?? "none"}");
		if (story is null)
		{
			_playlists?.Refresh(); // nothing playable: the card is drawn again, with its skipped count and its Play button off (Slice 801: a tap never ends with nothing)
			return;
		}

		await _actions.ReadAsync(Navigation, story, ReadOrigins.Corner, page => page.PlaylistMode = reading);
	});

	// Slice 598 item 8: the music list opens on the Playlists tab itself (the "Background music list" button is there), never on Settings.
	private Task OpenMusicListAsync()
	{
		return RunGrownUpAsync(() =>
		{
			_playlists?.ShowMusic(_services.GetRequiredService<MusicSettingsPage>());
			return Task.CompletedTask;
		});
	}

	// The tab views are made the first time their tab shows and kept for the gallery's life: a download that runs on the Store tab and the filters survive a switch.
	private ICornerTabView TabViewOf(CornerTab tab)
	{
		if (tab == CornerTab.Store)
		{
			if (_store is null)
			{
				_store = _services.GetRequiredService<StorePage>();
				_store.HomeListLaidOut += OnTabsSizeChanged; // Slice 648 F3: the list's own layout (and the bar's place) decides its clearance
				_store.SubPageChanged += RequestTab; // Slice 648 D item 1: All books, a book page or the Plus page opened or closed: the bar's header row steps aside or comes back
			}

			return _store;
		}

		if (tab == CornerTab.Playlists)
		{
			return _playlists ??= NewPlaylistsTab();
		}

		if (_settingsTab is null)
		{
			_settingsTab = _services.GetRequiredService<SettingsTab>();
			_settingsTab.Attach(this);
			_settingsTab.SubPageChanged += RequestTab;
		}

		return _settingsTab;
	}

	// The shown tab view is told it appeared or disappeared, once per change: only while this page is on screen, in the corner, on that tab.
	private void SyncTabViews()
	{
		using var span = MainThreadSpans.Measure(nameof(SyncTabViews));
		if (!_appeared && _store is { PreviewOnTop: true } && ReferenceEquals(_shownTab, _store))
		{
			return; // Slice 648 E4 rule 6: a free preview's page is over the Store tab. The tab keeps its book page, All books, filters, place and lifetime; the appearing after the page left decides whether it is still wanted (the grown-up mode ended, another tab) and closes it as before.
		}

		ICornerTabView? wanted = _appeared && _mode.IsGrownUp && _mode.Tab != CornerTab.Books ? TabViewOf(_mode.Tab) : null;
		if (ReferenceEquals(wanted, _shownTab))
		{
			return;
		}

		_shownTab?.Disappearing();
		_shownTab = wanted;
		_shownTab?.Appearing();
	}

	// The hosted views take the window's size, and the host takes the corner's side margins (the lists inside have none of their own). With a Settings sub-page open the tab's own title row steps aside for the page's header.
	private void ApplyTabShape()
	{
		using var span = MainThreadSpans.Measure(nameof(ApplyTabShape));
		if (_windowSize.Width <= 0)
		{
			return;
		}

		CornerSizes sizes = CornerLayout.SizesOf(_chrome, _windowSize.Width, FoldState.Screen);
		bool settingsSub = _mode.Tab == CornerTab.Settings && _settingsTab is { SubPageOpen: true };
		bool playlistsSub = _mode.Tab == CornerTab.Playlists && _playlists is { SubPageOpen: true };
		bool storeSub = StoreSubPageOpen; // Slice 648 D item 1: under a bar its header row steps aside (ApplyBarHeaderRow), beside a rail only the content title row does, as for Settings
		bool subPage = settingsSub || playlistsSub || storeSub;
		ApplyBarHeaderRow(_chrome.IsRail);
		double top = CornerLayout.TabHostTop(_chrome, _mode.Tab, subPage, sizes.Content.Top);
		Thickness margin = new(CornerLayout.TabHostSide(_chrome, _mode.Tab, sizes.Content.Left), top, CornerLayout.TabHostSide(_chrome, _mode.Tab, sizes.Content.Right), 0); // Slice 648 D: the Store keeps its own 18 under a bar, not the host's margin on top of it
		Thickness inside = _fullWidth ? new Thickness(margin.Left, 0, margin.Right, 0) : new Thickness(0); // Slice 714: the host keeps the system's right column clear itself then, and its sides come after it
		margin = _fullWidth ? new Thickness(0, top, 0, 0) : margin;
		if (TabHost.Margin != margin)
		{
			TabHost.Margin = margin; // a set of the same value still lays the host out again
		}

		if (TabHost.Padding != inside)
		{
			TabHost.Padding = inside;
		}

		_store?.ApplyShape(SettingsLayout.ContentWidth(_windowSize.Width, _chrome.RailWidth), _windowSize.Width, _windowSize.Height); // Slice 648 F2: the store follows the window's shape (phone, tablet)
		_playlists?.ApplyShape(SettingsLayout.ContentWidth(_windowSize.Width, _chrome.RailWidth));
		_playlists?.ApplyWindow(_windowSize.Width, _windowSize.Height);
		_settingsTab?.ApplyShape(_windowSize.Width, _windowSize.Height);
		ApplyTwoPaneBar();
		bool headerVisible = ShelfPageRules.RailTitleRowShown(_chrome.IsRail, settingsSub, playlistsSub, storeSub);
		if (ContentHeader.IsVisible != headerVisible)
		{
			ContentHeader.IsVisible = headerVisible; // Slice 418: beside a rail the title row (tab name, chip, flag) shows on every tab; under a bar the header above it does
		}

		MainThreadSpans.AfterLayout(nameof(ApplyTabShape), this); // Slice 606 part 2, Debug: the platform layout that follows (b: 771 ms after this returned)
#if DEBUG
		NoteTabSettled();
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(InsetsLogDelayMilliseconds), LogInsets);
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(InsetsLogDelayMilliseconds), LogShelfPanes);
#endif
	}

#if DEBUG
	private const int InsetsLogDelayMilliseconds = 500; // the platform's layout pass that follows a shape has run by then
	private string? _insetsLine;

	// Slice 714: the window's real safe area, the fold screen and where the covers lie, once per change, so a simulator run's log proves the measured right column (84 pt) and that the covers start below the ring.
	private void LogInsets()
	{
		string insets = "n/a";
#if IOS
		if ((Handler?.PlatformView as UIKit.UIView)?.Window?.SafeAreaInsets is { } safe)
		{
			insets = $"{safe.Left:0.#},{safe.Top:0.#},{safe.Right:0.#},{safe.Bottom:0.#}";
		}
#endif
		FoldScreen fold = FoldState.Screen;
		Microsoft.Maui.Devices.DisplayInfo display = Microsoft.Maui.Devices.DeviceDisplay.Current.MainDisplayInfo;
		string line = $"[Fold] insets l,t,r,b={insets} device={fold.Device} inner={fold.IsInner} window={_windowSize.Width:0.#}x{_windowSize.Height:0.#} screen={display.Width / display.Density:0.#}x{display.Height / display.Density:0.#} fillsDisplay={FoldState.FillsDisplay} fullWidth={_fullWidth} header={_shelfHeader.Height:0.#} list={StoryList.Width:0.#}x{StoryList.Height:0.#} bar={_tabs.Width:0.#}";
		if (line != _insetsLine)
		{
			_insetsLine = line;
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(line);
		}
	}

	private string? _settledWatch; // the tab and chrome whose "[Layout] tab settled" line is already waited for
	private int _settledToken; // one per watch: a watch that was replaced (A, B, A within a check) ends, so the line is written once

	// Slice 690 item 3: once per tab and chrome, "[Layout] tab settled tab=<tab> chrome=<bar|rail>" is written when the page laid out after the tab was drawn and then had no layout event for a whole check. A page that
	// keeps laying out never writes it (until the tab or the chrome changes; after 20 s it writes "[Layout] settled gave up"), so a flow that expects the line fails on both platforms. Slice 704 A6: leaving the page
	// ends the watch and forgets it, so the next visit to the same tab writes the line again.
	private void NoteTabSettled()
	{
		string watch = $"{ShownTab.ToString().ToLowerInvariant()} chrome={(_chrome.IsRail ? "rail" : "bar")}";
		if (_settledWatch == watch)
		{
			return;
		}

		_settledWatch = watch;
		int token = ++_settledToken;
		Testing.LayoutPassTrace.NoteWhenSettled(Dispatcher, this, $"[Layout] tab settled tab={watch}", () => _settledToken == token);
	}

	private void ForgetTabSettled()
	{
		_settledWatch = null;
		_settledToken++; // a watch still waiting ends silently
	}
#endif

	// Slice 648 F3 (D4, board DuoMain): the menu is the bottom bar on every tab of an unfolded fold-out phone. In the Store it stands under the left pane only, and only on the home (the boards draw none on All books, a book page, the preview or Dino Plus);
	// on Books, Playlists and Settings it spans the width. Written only when it changed, so a repeat pass lays nothing out again.
	private void ApplyTwoPaneBar()
	{
		// The rail holds the tabs itself, so it never takes the left-pane look: a chrome that turned into the rail (the corner locked on an unfolded fold-out phone) undoes the bar's two-pane width, alignment and hidden state here.
		bool panes = !_chrome.IsRail && ShownTab == CornerTab.Store && _store is { TwoPanes: true };
		LayoutOptions horizontal = panes ? LayoutOptions.Start : LayoutOptions.Fill;
		double width = panes ? _store!.LeftPaneWidth : -1;
		bool visible = !panes || _store!.BarShown;
		ApplyTwoPaneStack(panes, visible);
		if (_tabs.HorizontalOptions != horizontal)
		{
			_tabs.HorizontalOptions = horizontal;
		}

		if (Math.Abs(_tabs.WidthRequest - width) > 0.5)
		{
			_tabs.WidthRequest = width;
		}

		if (_tabs.IsVisible != visible)
		{
			_tabs.IsVisible = visible;
		}
	}

	// Slice 648 F3 (board DuoMain): in two panes the store fills the window's full height (the right pane and the pane line run to the bottom) and only the left column leaves the bar's height free. The content host spans the bar's row and sits
	// under the bar (ZIndex), the bar stays on top and tappable; the home's list gets the bar's measured height as its bottom margin while the bar shows. The bar's height depends on the bar alone, so the margin written from its SizeChanged
	// never changes the size it came from. Elsewhere (phone, tablet, Windows, Books, Playlists, Settings) the content keeps its own row above the bar, as before.
	private void ApplyTwoPaneStack(bool panes, bool barVisible)
	{
		int barSpan = panes ? 2 : 1;
		int span = _chrome.IsRail ? GalleryRoot.RowDefinitions.Count : barSpan; // beside a rail the host fills every row, as ApplyChromeCore set it
		if (Grid.GetRowSpan(ContentHost) != span)
		{
			Grid.SetRowSpan(ContentHost, span);
		}

		int hostZ = panes ? -1 : 0;
		if (ContentHost.ZIndex != hostZ)
		{
			ContentHost.ZIndex = hostZ;
		}

		_store?.ApplyBarClearance(GalleryRoot, panes && barVisible ? _tabs.Y : null); // the bar is a child of GalleryRoot (row 2), so its Y is its top edge there
	}

	private void OnTabsSizeChanged(object? sender, EventArgs e) => ApplyTwoPaneBar();

	private void OnOpenRequested(object? sender, EventArgs e) => BackgroundWork.Run(FallbackArea.Ui, () => OpenRequestedAsync(sender), FallbackReason.TapFailed);

	private async Task OpenRequestedAsync(object? sender)
	{
		if (_reorder.IsVisible || Environment.TickCount64 < _suppressTapUntil)
		{
			return;
		}

		if (TileOf(sender) is { } tile)
		{
			UiUsage.Tap(UiControls.BookMore); // Slice 352: the tile's "more" button
			if (TourSession.MenuPressed(_busy.IsBusy))
			{
				await _busy.RunAsync(ToggleLockAsync); // Slice 778 (T2): done is stored, then the shelf locks and the child's shelf shows; the options sheet does not open
				return;
			}

			await RunGrownUpAsync(() => OpenBookSheetAsync(tile.Story));
		}
	}

	// Seven taps on the title in grown-up mode flip the developer switch (Slice 91); the tiles are rebuilt, and the book sheet shows or hides Export.
	private void OnTitleTapped(object? sender, TappedEventArgs e) => OnTitleTapped();

	private void OnTitleTapped() => BackgroundWork.Run(FallbackArea.Ui, TitleTappedAsync, FallbackReason.TapFailed);

	private async Task TitleTappedAsync()
	{
		if (!_mode.IsGrownUp)
		{
			DeveloperMode.ResetTaps();
			return;
		}

		try
		{
			if (DeveloperMode.RegisterTap())
			{
				await RequestShelfRefresh(true);
			}
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: logged only; the shelf stays as it was until the next refresh
			Debug.WriteLine($"Dino Reader gallery refresh failed: {ex}");
		}
	}

	// Slice 418: Back closes the language list, the reorder layer, the sheet; on Settings a sub-page goes up to the list first; on Store or Settings it goes to Books; on Books it asks to close the app (Slice 174).
	protected override bool OnBackButtonPressed()
	{
		if (TourSession.IsOverlayUp)
		{
			return true; // Slice 701 part D: Back and Esc do nothing while the tour's layer is up; the ringed control is the way on
		}

		if (StoryLanguageMenu.DismissOpen(GalleryRoot))
		{
			return true; // the open language list closes first
		}

		if (_reorder.IsVisible)
		{
			CancelReorder(); // Back is Cancel (Slice 264)
			return true;
		}

		if (_slowInternet.IsVisible)
		{
			_slowInternet.Dismiss(); // Slice 596: Back is OK
			return true;
		}

		if (BookInfo.IsVisible)
		{
			BookInfo.Dismiss();
			return true;
		}

		if (_mode.IsGrownUp && _mode.Tab == CornerTab.Settings && _settingsTab is { SubPageOpen: true } settings)
		{
			BackgroundWork.Run(FallbackArea.Ui, () => settings.GoBackAsync(), FallbackReason.TapFailed);
			return true;
		}

		if (_mode.IsGrownUp && _mode.Tab == CornerTab.Playlists && _playlists is { } playlists && (playlists.SubPageOpen || playlists.EditorOpen))
		{
			BackgroundWork.Run(FallbackArea.Ui, () => playlists.GoBackAsync(), FallbackReason.TapFailed);
			return true;
		}

		if (_mode.IsGrownUp && _mode.Tab == CornerTab.Store && (_store?.HandleSearchBack() == true || _store?.HandleBack() == true)) // Slice 776 A3: Back and Esc leave the search before the store
		{
			return true; // Slice 648 part B: Back closes the Dino Plus page or the member sheet first and stays in the Store
		}

		if (_mode.IsGrownUp && _mode.Tab != CornerTab.Books)
		{
			BackgroundWork.Run(FallbackArea.Ui, () => SelectTabAsync(CornerTab.Books), FallbackReason.TapFailed);
			return true;
		}

		return AskToClose();
	}

	// The kids' shelf is home (Slice 174, Decision 169, mock 94): Android back asks "Close Dino: Kids Books & Stories?" instead of leaving, and so does Esc at the Windows window (Slice 325 part C4). iOS has no back
	// button and no Esc, so nothing changes there.
	private bool AskToClose()
	{
		if (!OperatingSystem.IsAndroid() && !OperatingSystem.IsWindows())
		{
			return base.OnBackButtonPressed();
		}

		if (Navigation.ModalStack.Count > 0)
		{
			return true; // a modal is open or still closing: this back press is swallowed, never closes the app
		}

		BackgroundWork.Run(FallbackArea.Ui, () => _busy.RunAsync(CloseIfConfirmedAsync), FallbackReason.TapFailed);
		return true;
	}

	private async Task CloseIfConfirmedAsync()
	{
		if (await CloseQuestionPage.AskAsync(Navigation))
		{
			CrashReporter.MarkCleanExit(); // Slice 571: closing on purpose is not an unclean exit
			Application.Current?.Quit();
		}
	}

}

/// <summary>
/// Slice 830 F1/F2/F3: a shelf tile's title, wrapped at word boundaries within its lines and never ended in dots. It is measured on the attached label (<see cref="ShelfTitleRules.TitleSizeFor"/>): the full size with the
/// system's text size when it fits, else the largest size, drawn without the system's scale, at which every word is whole. On Windows the line height and the box are scaled by the text size by hand, because MAUI
/// makes <c>LineHeight</c> a fixed multiple of the unscaled font size (<see cref="DesktopTips.LineHeight"/>), so lines at 225% drew over each other.
/// </summary>
internal sealed class FitTitleLabel : Label
{
	/// <summary>What the shelf tells every title: the full size and lines of a tile, the system's text size and the height of the unscaled title box (from the probe).</summary>
	internal readonly record struct Setup(double FullSize, int Lines, double TextScale, double BoxHeight);

	private const double LineHeightMultiplier = 1.25; // the TileTitleFont style's
	private static Setup _setup = new(14, 2, 1, 0);
	private string? _key;
	private bool _measuring;

	public FitTitleLabel() => SizeChanged += (_, _) => Fit();

	private static event Action? SetupChanged;

	/// <summary>Called by the shelf page whenever its tile sizes, the system's text size or the probe's height change; every title fits again.</summary>
	public static void Configure(Setup setup)
	{
		if (setup != _setup)
		{
			_setup = setup;
			SetupChanged?.Invoke();
		}
	}

	/// <summary>Every title fits again (the word probe got its native side).</summary>
	public static void RefitAll() => SetupChanged?.Invoke();

	protected override void OnHandlerChanged()
	{
		base.OnHandlerChanged();
		SetupChanged -= OnSetupChanged;
		if (Handler is not null)
		{
			SetupChanged += OnSetupChanged;
			Fit();
		}
	}

	protected override void OnPropertyChanged(string? propertyName = null)
	{
		base.OnPropertyChanged(propertyName);
		if (!_measuring && (propertyName == nameof(Text) || propertyName == nameof(FontFamily)))
		{
			Fit(); // a recycled tile gets another title; its width may not change
		}
	}

	private void OnSetupChanged()
	{
		_key = null;
		Fit();
	}

	private void Fit()
	{
		if (_measuring || Handler is null || Width <= 0 || string.IsNullOrWhiteSpace(Text) || WordProbe?.Handler is null)
		{
			return; // nothing is remembered: the probe's own HandlerChanged (RefitAll) fits every title once it can measure
		}

		Setup s = _setup;
		string text = Text;
		string key = $"{text}|{FontFamily}|{Width:0.#}|{s}";
		if (key == _key)
		{
			return;
		}

		_key = key;
		_measuring = true;
		try
		{
			string word = ShelfTitleRules.WordToKeepWhole(text); // Slice 830 F3: kana and Han wrap anywhere: only the line count limits them
			ShelfTitleRules.TitleSize pick = ShelfTitleRules.TitleSizeFor(s.FullSize, s.TextScale, (size, follow) => Fits(size, follow, word, s));
			Draw(pick.Size, pick.FollowSystem, s);
			MaxLines = s.Lines;
			LineBreakMode = LineBreakMode.WordWrap;
			HeightRequest = s.BoxHeight > 0 ? Math.Ceiling(s.BoxHeight * (DesktopTips.IsWindows ? s.TextScale : 1)) : -1;
		}
		finally
		{
			_measuring = false;
		}
	}

	private void Draw(double size, bool follow, Setup s)
	{
		FontSize = size;
		FontAutoScalingEnabled = follow;
		LineHeight = follow && DesktopTips.IsWindows ? LineHeightMultiplier * s.TextScale : LineHeightMultiplier;
		Handler?.UpdateValue(nameof(Label.LineHeight)); // a FontSize set after the line height needs it again (Windows)
	}

	// The title drawn at this size: on one line, or wrapped to the page's lines with its longest word whole. Always measured on this attached label, with the box and the line limit lifted.
	private bool Fits(double size, bool follow, string word, Setup s)
	{
		HeightRequest = -1;
		MaxLines = -1;
		LineBreakMode = LineBreakMode.WordWrap;
		Draw(size, follow, s);
		Size one = Measure(double.PositiveInfinity, double.PositiveInfinity);
		if (one.Width <= Width)
		{
			return true;
		}

		double wrapped = Measure(Width, double.PositiveInfinity).Height;
		return WordWidth(word, size, follow) <= Width && wrapped <= one.Height * (s.Lines + 0.5);
	}

	// Review 1 #1: the bound label's Text is never written. The word is measured on the page's own unbound, attached probe, in this label's font (a view never attached measures 0 on a device).
	private double WordWidth(string word, double size, bool follow)
	{
		Label? probe = WordProbe;
		if (probe is null)
		{
			return 0;
		}

		(probe.Text, probe.FontFamily, probe.FontAttributes, probe.FontSize, probe.FontAutoScalingEnabled) = (word, FontFamily, FontAttributes, size, follow);
		return probe.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
	}

	/// <summary>An invisible, unbound label attached to the shelf page, for measuring a title's longest word; the page sets it.</summary>
	internal static Label? WordProbe { get; set; }
}
