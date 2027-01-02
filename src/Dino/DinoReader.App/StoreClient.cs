using System.Diagnostics;
using System.Text.Json;
using DinoReader.BookStorage;
using DinoReader.Core;
using Sirous.Reading.Application.Net;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Application.Usage;
using BackgroundWork = Sirous.Reading.Application.BackgroundWork;

namespace DinoReader;

/// <summary>Why the list is what it is: <see cref="StoreLoadStatus.Offline"/> covers no network and a server that cannot be reached.</summary>
public enum StoreLoadStatus
{
	Ok,
	Offline,
}

/// <summary>The listing; <see cref="Error"/> (Slice 357) says what the server answered when the list could not be had (offline is <see cref="HttpErrorKind.Offline"/>), null when it was not an HTTP failure. <see cref="Failure"/> (Slice 754 E1) is what its count says about it.</summary>
public sealed record StoreListing(StoreLoadStatus Status, IReadOnlyList<StoreItem> Items, HttpError? Error = null, StoreListFailure? Failure = null);

/// <summary>Slice 754 E1: why a list could not be had, for its one <c>store:*</c> count.</summary>
public sealed record StoreListFailure(string Reason, StoreCallFacts Facts);

/// <summary>Slice 596: one first download of the background queue: how <see cref="DownloadPlan"/> says it is fetched, who hears the run's judgement, and who hears which size reached the shelf.</summary>
public sealed record FirstFetch(FirstDownload Plan, Action<LinkSpeed> Judged, Action<PictureSize> Landed);

/// <summary>
/// The free story store's client (Slice 92, Decisions 94-99): the list, the cover pictures and the <c>.dino</c> download, all from
/// <see cref="BaseAddress"/>. It sends no account, identifier or body, only plain GETs, and keeps no cookies. A download is written to a
/// temp file first and imported into the library only when whole, so a dropped one leaves nothing on the shelf (the importer writes
/// <c>story.json</c> last).
/// </summary>
public sealed partial class StoreClient(IStoryLibrary library, AudioPackStore packs, BookSales sales, IFallbackSink? fallbacks = null, PictureSizeSource? pictureSize = null, HighResUpgrades? upgrades = null, UsageCounter? usage = null)
{
	// Slice 739 A5: every finished stage is logged ([StoreTime]); it is counted for analytics only when the run was started by the store page (StoreDownloadStages.SinkFor).
	private static void LogStage(StoreDownloadStage stage, TimeSpan elapsed) => StoreTimeLog.Stage(stage, elapsed);

	private void CountOnly(StoreDownloadStage stage, TimeSpan elapsed) => usage?.RecordStoreDownloadTime(stage, elapsed);

	/// <summary>Slice 375: which pack this device takes for a book now (a phone, or a build with no source: standard).</summary>
	public PictureSize PictureSizeFor(StoreItem item) => pictureSize?.ChoiceFor(item) ?? PictureSize.Standard;

	/// <summary>Slice 375 D: a copy of <paramref name="version"/> was installed by <paramref name="size"/> (called only after the import succeeded): the installed-size record follows. Nothing else is recorded: a standard copy that a high-res pack can replace is found by the next upgrade pass.</summary>
	public void RecordPictureSize(string id, int version, PictureSize size)
	{
		if (size == PictureSize.Quick)
		{
			upgrades?.RecordInstalledQuick(id, version); // Slice 463: the one record of the installed variant
			return;
		}

		upgrades?.RecordInstalledSize(id, version, size == PictureSize.High);
	}

	// Slice 463: the first-book downloads in this run that gave up the standard package for the quick one; the first-books page counts its wait under the quick stage when its book is in here.
	private readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _switchedToQuick = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Slice 463: whether the first-book download of this book switched to the quick package in this run (so its wait is counted under the quick stage).</summary>
	public bool SwitchedToQuick(string itemId) => _switchedToQuick.ContainsKey(itemId);

	/// <summary>Slice 596: what <see cref="DownloadPlan"/> decides from right now: this device, its connection, the run's one judgement and the grown-up's "Only download high quality".</summary>
	public DownloadConditions Conditions =>
		new(pictureSize?.Device ?? PictureDeviceClass.Phone, pictureSize?.Network() ?? PictureNetwork.Limited, Background.Link.Speed, DownloadQuality.OnlyHigh);

	/// <summary>Slice 375 D: an update of <paramref name="version"/> was only staged; the installed-size record changes when the update is swapped in (<see cref="HighResUpgrades.SettleInstalledAtSwap"/>).</summary>
	public void RecordStagedPictureSize(string id, int version, PictureSize size) => upgrades?.RecordStagedSize(id, version, size == PictureSize.High);

	// Slice 789 C2: the store's list lives in the book database and BookList is its one owner on the phone. The synchronous asks below are served from the few columns it keeps in memory (read back off the UI
	// thread, replaced only by a read back after a write); a page that can wait asks the database for the columns it shows (ShopAsync, DetailsAsync).
	private readonly (BookDatabase Database, BookList List) _store = CreateStore(fallbacks ?? NoFallbackSink.Instance);
	private BookListSync? _sync; // Slice 789 part D1: the one read of the list, from the books API, shared by every caller

	private BookList _books => _store.List;

	private BookListSync Sync => LazyInitializer.EnsureInitialized(ref _sync, () => CreateListSync(_store.Database))!;
	private readonly FirstLayoutGate _firstLayout = new(); // Slice 775 C1d: the start's background readers wait (at most FirstLayoutGate.DefaultWait) for the first page's first layout
	private volatile bool _liveListingRead; // this launch has read the store's list (or the Debug test store's)

	/// <summary>
	/// Slice 360 (the known listing), Slice 789 C2: the book's entry in the list the phone knows: the database's, which a read of the server this launch has just replaced. A book the server's list leaves out is not
	/// in it. Never waits and never touches the database (it answers from the rows already read): null until the first load ends (<see cref="ListReadyNow"/>), or when no list names it.
	/// The entry holds only what its callers use (<see cref="BookDatabase.ReadKnown"/>): price and product fields, titles, the files and the sound; no description, credits, ages, tags or preview.
	/// </summary>
	public StoreItem? ListedItem(string bookId)
	{
#if DEBUG
		if (HideListing)
		{
			return null;
		}
#endif
		return _books.Find(bookId);
	}

	/// <summary>Slice 832 B2: the list in memory was read for this language (it holds that language's sound when the store has any); false after a language change until the list is read again. Never waits.</summary>
	public bool ListReadFor(string languageKey) => _books.ReadFor(languageKey);

	/// <summary>Slice 801: asking for a book's entry does not wait for the list's load (it is in memory, or its load failed); the shelf draws closed covers only then (Slice 775 C1d keeps that load out of the first draw).</summary>
	public bool ListReadyNow => _liveListingRead || _books.IsSettled;

	/// <summary>Slice 789 C2: what a download, its queue and its dark cover need of a book a page shows: a page's own row holds only the columns the page draws. A book the list dropped meanwhile keeps the row it has.</summary>
	public StoreItem EntryToFetch(StoreItem shown) => _books.Find(shown.Id) ?? shown;

	/// <summary>Slice 789 C2: raised on a background thread after an answer of the server changed the list, with the books it changed; an answer that says the same raises nothing.</summary>
	public event Action<ListChange>? ListChanged
	{
		add => _books.Changed += value;
		remove => _books.Changed -= value;
	}

	/// <summary>Slice 789 C2: the shop's rows and the texts its search looks in, read from the database with only the columns they show. <paramref name="answered"/> is the list the shop was told to show: none stays none, and it stands in when the database gave no rows.</summary>
	public async Task<ShopList> ShopAsync(IReadOnlyList<StoreItem> answered)
	{
		if (answered.Count == 0)
		{
			return ShopList.None;
		}

		ShopList read = await _books.ShopAsync();
		DateTimeOffset now = DateTimeOffset.UtcNow; // only for the "New" rule (the three newest, or added within 30 days); never for a read of the list
		return read.Items.Count > 0 ? new ShopList(BookListPlan.WithNew(read.Items, now), BookListPlan.WithNew(read.Texts, now)) : new ShopList(answered, answered);
	}

	/// <summary>Slice 789 C2: what a book's page shows beyond its card, or null when the list has no such book.</summary>
	public Task<StoreItem?> DetailsAsync(string bookId) => _books.DetailsAsync(bookId);

	/// <summary>Slice 801: no list is in memory yet (still loading), so a background look is worth taking.</summary>
	public bool ListStillToRead => !_liveListingRead && !_books.IsSettled;

	/// <summary>Slice 801: done once the list was read at its own moment (<see cref="WaitForListMomentAsync"/>), an empty or missing one included; the shelf looks at its closed covers again then.</summary>
	public async Task SavedListReadAsync()
	{
		await WaitForListMomentAsync();
		await FullListAsync();
	}

	/// <summary>Slice 801: some store list is known (this launch's or the saved one), so a book it leaves out is really not listed; with none known the door of a store book stays closed as offline.</summary>
	public bool HasKnownListing => LiveListingRead || (!HideListingNow && _books.Items.Count > 0);

	private static bool HideListingNow =>
#if DEBUG
		HideListing;
#else
		false;
#endif

	/// <summary>Slice 360: this launch read a live listing (the store's list, or the Debug test store's); a book it leaves out is then not in the store, so no pack is expected for it.</summary>
	public bool LiveListingRead
	{
		get
		{
#if DEBUG
			return _liveListingRead && !HideListing; // a hidden listing is as on a first offline launch: no listing known at all
#else
			return _liveListingRead;
#endif
		}
	}

#if DEBUG
	/// <summary>Debug only (the <c>pack-repair</c> test hook, mode no-listing / listing): the known listing is hidden, as on a first launch that is offline, so a flow can check the page with no listing.</summary>
	public static bool HideListing { get; set; }

	// Reset on every launch (this field initializer runs when the singleton is built) and by the hook's listing mode, so an aborted flow cannot leave the listing hidden for the next one.
	private readonly bool _hideListingReset = ResetHideListing();

	private static bool ResetHideListing()
	{
		HideListing = false;
		return false;
	}
#endif

	/// <summary>Slice 775 C1d: the first page has its first layout; the list's background read starts now and the readers waiting for the layout go on. Safe to call again (a second window).</summary>
	public void FirstLayoutDone()
	{
		_firstLayout.Open();
		StartListAfterFirstLayout(); // Slice 789 C4: the database is opened and read now, and the old list and shelf index files are moved and deleted once
	}

	/// <summary>Slice 775 C1d: the old download parts are swept once the first layout is there (or after the wait, for a start with no window), so the sweep's list read does not run beside the start. Slice 775 C1e (e): and, with a valid shelf index, once the shelf is whole.</summary>
	public async Task SweepDownloadPartsAfterFirstLayoutAsync()
	{
		await WaitForListMomentAsync();
		SweepDownloadParts();
	}

	// Slice 789 C1 to C4: the book list's one owner. The database file is in the app's data folder; the two old files beside it are moved into it once and deleted (BookList). A database that fails is counted as a
	// store fallback (the list of the server is then held in memory only, so the shop still works) and never stops the app from opening or the family's own books from being read.
	private static (BookDatabase Database, BookList List) CreateStore(IFallbackSink sink)
	{
		var database = new BookDatabase(Path.Combine(FileSystem.AppDataDirectory, BookDatabaseFile));
		return (database, CreateBookList(database, sink));
	}

	private static BookList CreateBookList(BookDatabase database, IFallbackSink sink) =>
		new(database,
			Path.Combine(FileSystem.AppDataDirectory, LegacyListingFile), Path.Combine(FileSystem.AppDataDirectory, LegacyShelfIndexFile),
			new BookListHooks(ex => ReportBookDatabaseFailed(sink, ex), () => sink.ReportStore(FallbackArea.Store, FallbackReason.StoreFailed, SavedListFailed), LogBookList));

	private const string BookDatabaseFile = "books.db";
	private const string LegacyListingFile = "store-listing.json"; // Slice 360: the saved list of the apps before Slice 789; read once into the database, then deleted

	private static void ReportBookDatabaseFailed(IFallbackSink sink, Exception ex)
	{
		Debug.WriteLine($"Dino Reader could not use the book database: {ex.Message}");
		sink.ReportStore(FallbackArea.Store, FallbackReason.StoreFailed, SavedListFailed);
	}

	private static void LogBookList(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(line);
		if (line.Contains("first open", StringComparison.Ordinal))
		{
			Testing.StartupMarks.Mark("SavedList.LoadEnd"); // the mark Slice 775's timing reads: the list's first read ended
		}
#endif
	}

	/// <summary>
	/// Slice 754 B1: the last good list the phone holds (the database's rows), in the list's own order, for the shop to show while the server does not answer; null when none is saved.
	/// For showing only: Buy still asks the store. Slice 789 C2: the few columns held in memory (<see cref="ListedItem"/>), enough to buy a book by; the shop reads its own rows with <see cref="ShopAsync"/>.
	/// </summary>
	public async Task<StoreListing?> SavedListAsync()
	{
#if DEBUG
		if (HideListing)
		{
			return null; // the pack-repair hook's no-listing mode: as on a first launch
		}
#endif
#if DINO_TEST_BOOKS
		if (Testing.TestStore.IsListing)
		{
			return _testListing; // the test store saves nothing on the phone: its saved list is the last one it answered with in this run
		}
#endif
		IReadOnlyList<StoreItem> saved = await FullListAsync();
		return saved.Count == 0 ? null : new StoreListing(StoreLoadStatus.Ok, saved);
	}

#if DINO_TEST_BOOKS
	private StoreListing? _testListing;
#endif

	/// <summary>Slice 459: the first run's background queue (the other books, then the other languages' packs); the store client owns it so it outlives the page that started it.</summary>
	public BackgroundBooks Background => LazyInitializer.EnsureInitialized(ref _background, () => new BackgroundBooks(this));

	private BackgroundBooks? _background;

	/// <summary>What the app sells and what the store account owns (Slice 346).</summary>
	public BookSales Sales => sales;

	public const string BaseAddress = "https://dinoreader.sirous.uk";

	// Declared above Label on purpose: static fields start in textual order and Label's initializer refers to this one.
	private static readonly Lazy<string> LabelValue = new(ReadLabel);

	/// <summary>Slice 786 F: the label (platform, version, release or test) every request to <see cref="BaseAddress"/> carries; read at the first request, never for another host.</summary>
	public static readonly Sirous.Reading.Mobile.Shared.Usage.ClientLabelSource Label = new(ClientLabel.HeaderName, BaseAddress, () => LabelValue.Value);

	private static string ReadLabel()
	{
		string? version = null;
		try
		{
			version = Sirous.Reading.Mobile.Shared.Usage.UsageEnvironment.InstalledVersion;
		}
		catch (Exception ex)
		{
			// no-fallback: a label must never stop a request; an unreadable version is sent as the fixed word
			Debug.WriteLine($"Client label version unreadable: {ex.Message}");
		}

		return ClientLabel.Build(Sirous.Reading.Mobile.Shared.Usage.UsageEnvironment.Platform, version, Sirous.Reading.Mobile.Shared.Usage.UsageGate.Reason);
	}

	private const string ListPath = "/api/stories";
	private const string StoryPathPrefix = "/api/stories/";
	private const string CoverFolder = "store-covers";
	private const string InsideFolder = "store-inside";
	private const string DownloadFolder = "store-downloads";
	private const string PartExtension = ".part";
	private const string CoverExtension = ".jpg";
	private const int BufferBytes = 81920;
	private const long MaxCoverBytes = 5 * 1024 * 1024;
	private const long MaxPackBytes = 400L * 1024 * 1024;
	private const long MaxPreviewBytes = 50L * 1024 * 1024; // Slice 648 E3: a preview is about 1 MB; a larger answer is not one
	private static readonly TimeSpan ListTimeout = TimeSpan.FromSeconds(45); // Slice 474 item 2: a slow link (emulator umts) needs more than 20 s for the first try
	private static readonly TimeSpan PurchaseReadBudget = TimeSpan.FromMilliseconds(400);
	private static readonly TimeSpan PurchaseSettleBudget = TimeSpan.FromSeconds(25);
	private static readonly TimeSpan StallTimeout = StoreDownloadRun.StallTimeout; // Slice 577: the rule lives in Core

	// One client for the process; a redirect is never followed (a 3xx fails the call), so the app only ever talks to BaseAddress. Infinite timeout because every call sets its own (a download can legitimately take minutes).
	private readonly DownloadRuns _runs = new(); // Slice 739 D2: the runs in flight, each with its own cancel source
	private readonly System.Collections.Concurrent.ConcurrentDictionary<string, DownloadRunState> _runStates = new(StringComparer.OrdinalIgnoreCase); // Slice 739 D4: where each run is, for its Cancel count

	private static readonly HttpClient Http = new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };

	// Slice 789 part E: ONLY the list call asks for gzip and Brotli (settings and reasons in StoreListClient.cs); downloads always use Http: plain bytes and a length.
	private static readonly HttpClient ListHttp = StoreListClient.For(OperatingSystem.IsWindows(), Http);

	/// <summary>Where the store and the book update check report that they fell back (Slice 273 part C); counts nothing when the app gave no sink.</summary>
	public IFallbackSink Fallbacks { get; } = fallbacks ?? NoFallbackSink.Instance;

	// Ids compare case-insensitively, as the import check below does.
	public event EventHandler? LibraryChanged;

	/// <summary>The source ids of the stories on the shelf: a store entry with one of these shows "Downloaded".</summary>
	public async Task<HashSet<string>> InstalledIdsAsync()
	{
		HashSet<string> ids = (await library.ListAsync()).Select(s => s.SourceId).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
		_shelfIds = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase); // Slice 773 A2: the shelf as last read, held for the kept decision of a request (never read once per file request)
		return ids;
	}

	private volatile HashSet<string>? _shelfIds;

	// Slice 773 A2: the kept answer decided when a download or update STARTS (a download's own import puts the copy on the shelf before RecordUnlock runs), held until it ends.
	private readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _keptHold = new(StringComparer.OrdinalIgnoreCase);

	private bool KeptNow(string bookId) =>
		_keptHold.TryGetValue(bookId, out bool held) ? held : KeptFreeBooks.IsKeptOnShelf(bookId, sales.Purchases.Subscription.UnlockOf(bookId), _shelfIds);

	private bool HeldKept(string bookId) => _keptHold.TryGetValue(bookId, out bool held) && held;

	private async Task HoldKeptAtStartAsync(string bookId) =>
		_keptHold[bookId] = KeptFreeBooks.IsKeptOnShelf(bookId, sales.Purchases.Subscription.UnlockOf(bookId), await InstalledIdsAsync());

	// An update is of a copy that is on the shelf by definition.
	private string? HoldKeptForUpdate(string downloadUrl)
	{
		if (!Uri.TryCreate(new Uri("https://store.invalid"), downloadUrl, out Uri? uri) || (StoreFileProof.BookIdOf(uri) ?? StoreFileProof.BooksApiBookIdOf(uri)) is not { } id)
		{
			return null;
		}

		_keptHold[id] = KeptFreeBooks.IsKept(id, sales.Purchases.Subscription.UnlockOf(id), onShelf: true);
		return id;
	}

	/// <summary>The source ids found by reading every story folder on disk, or null when any folder could not be read (or the library is not folder-backed): the audio pack sweep deletes nothing then.</summary>
	public async Task<ISet<string>?> CompleteInstalledIdsAsync() =>
		library is FileStoryLibrary files ? await files.TryListSourceIdsAsync() : null;

	// Slice 346: the platform store is the one owner of what is bought, so a listing asks it (in memory only), but it never holds the list up: a read the snapshot is still fresh for is skipped, and a slow one
	// (Play setup up to 15 s, StoreKit products up to 20 s, a Windows Store ID key) is waited for only PurchaseReadBudget; it finishes in the background and raises the purchases' Changed event, which the
	// store page listens to. The store page itself does its own full read behind its loading view.
	private async Task ReadPurchasesAsync(IReadOnlyList<StoreItem> items, CancellationToken cancel)
	{
		if (!SwitchKnownOn)
		{
			AskSwitchAgain(); // Slice 647a: a list arrived, so an unknown switch can be fetched now
			return;
		}

		if (sales.Purchases.IsFreshFor(items))
		{
			return;
		}

		Task read = sales.Purchases.RefreshAsync(items, cancel);
		_purchaseRead = read;
		await Task.WhenAny(read, Task.Delay(PurchaseReadBudget, cancel));
	}

	private volatile Task? _purchaseRead;

	/// <summary>Slice 647a: at app start the store is asked for prices with the ids of the saved listing, without waiting for the server's list. Nothing saved (the first launch) reads nothing: the list's arrival does.</summary>
	public Task StartPriceReadAsync()
	{
		ListenForSwitch();
		return SwitchWait.StartAsync();
	}

	private PriceStartWait? _switchWait;

	private PriceStartWait SwitchWait => LazyInitializer.EnsureInitialized(ref _switchWait, () => new PriceStartWait(() => sales.ConfigKnown, sales.RefreshUnknownConfigAsync, ReadStartPricesAsync));

	private int _listeningForSwitch;

	// The client lives as long as the app, so it never unsubscribes.
	private void ListenForSwitch()
	{
		if (Interlocked.Exchange(ref _listeningForSwitch, 1) == 1)
		{
			return;
		}

		Connectivity.Current.ConnectivityChanged += (_, e) =>
		{
			if (e.NetworkAccess == NetworkAccess.Internet)
			{
				AskSwitchAgain();
			}
		};
		sales.ConfigChanged += (_, _) => _ = BackgroundWork.Run(FallbackArea.Store, SwitchWait.SwitchArrivedAsync, FallbackReason.StoreFailed);
		sales.Purchases.BoughtBookListed += OnBoughtBookListed;
	}

	// Slice 754 part D: a book the store sold and listed only later. The shop, while it shows, fetches it on its own row (with the ring); else it is fetched here, quietly, with every chosen story language like any Get.
	private volatile Func<StoreItem, bool>? _arrivals;

	/// <summary>The shop on screen takes the bought books the store lists late (it answers true for one it fetches itself).</summary>
	public void TakeArrivals(Func<StoreItem, bool> taker) => _arrivals = taker;

	/// <summary>The page goes away; a newer page's taker is left alone.</summary>
	public void ReleaseArrivals(Func<StoreItem, bool> taker)
	{
		if (_arrivals == taker)
		{
			_arrivals = null;
		}
	}

	private void OnBoughtBookListed(object? sender, StoreItem item)
	{
		if (_arrivals?.Invoke(item) != true)
		{
			_ = BackgroundWork.Run(FallbackArea.Store, () => GetArrivedBookAsync(item), FallbackReason.StoreFailed);
		}
	}

	/// <summary>Fetches a bought book the store listed late, with no page, through the one queue (Slice 596): the shelf shows its dark cover, and a failure keeps the cover's Try again there and the Get in the shop.</summary>
	public async Task GetArrivedBookAsync(StoreItem item)
	{
		if ((await InstalledIdsAsync()).Contains(item.Id) || Background.ArrivalOf(item.Id) is { State: not QueuedBookState.Failed })
		{
			return; // on the shelf, or already on its way
		}

		DownloadOutcome outcome = await Background.AddFromStoreAsync(item, new Progress<double>(), waiting: null, CancellationToken.None, userStarted: false);
		PurchaseTrace.Line($"bought book fetched after the store listed it: book={item.Id} outcome={outcome}"); // the Debug-visible branch marker
		if (outcome == DownloadOutcome.Done)
		{
			usage?.RecordStoreDownload(item, ageFilterSet: false, authorFilterSet: false);
		}
	}

	private void AskSwitchAgain() => _ = BackgroundWork.Run(FallbackArea.Store, SwitchWait.AskAgainAsync, FallbackReason.StoreFailed);

	private async Task ReadStartPricesAsync()
	{
		await WaitForListMomentAsync(); // Slice 775 C1d: once the moment has passed this returns at once, so a later read (a switch change, the network back) never waits; a start with no window waits at most the limit
		StoreItem[] saved = [.. await FullListAsync()]; // the list the database holds, or the one the server just gave: a first launch has nothing saved at start
		Task? read = PriceStart.Read(saved, SwitchKnownOn, items => sales.Purchases.RefreshAsync(items, CancellationToken.None));
		PurchaseTrace.Line(read is null ? "price read at start: nothing saved or switched off" : $"price read at start: {saved.Length} saved books");
		if (read is not null)
		{
			_purchaseRead = read;
			await read;
		}
	}

	/// <summary>Slice 647a: the app came to the front; a price read that failed in a way worth asking again runs now.</summary>
	public void RetryPrices() => sales.Purchases.RetryPrices();

	// Check8 #5/#6, check2 #8: the settle wait and the purchase read use the one gate (BookSales.SwitchKnownOn); off or unknown behaves exactly as before the switch work.
	private bool SwitchKnownOn => sales.SwitchKnownOn;

	// Slice 754 B3: a file request carries its proof while the settings are unknown, so its 402/403 are read as a refusal too (a purchase just made is then retried). Known and off reads them as before.
	private bool RefusalCodes => sales.EnabledForOffer;

	/// <summary>
	/// Slice 346 (check7 #4): waits, only while the switch is on, for the purchase read a listing left running in the background, so a download, update or audio pack that follows the listing already holds its proof
	/// instead of being refused. Returns at once with the switch off, with no read running, or after <see cref="PurchaseSettleBudget"/> (spent once per listing, shared by every caller); never throws. It shows no UI: only the
	/// store page's Get path puts its wait overlay around it; the background update and audio pack paths wait silently and report the one fallback on a timeout.
	/// </summary>
	public async Task SettlePurchasesAsync(CancellationToken cancel)
	{
		Task? read = _purchaseRead;
		if (!SwitchKnownOn || read is null || read.IsCompleted)
		{
			return;
		}

		Debug.WriteLine("Dino Reader: waiting for the store's purchase read before asking for a book's files");
		// One wait for every caller of this listing's read (review #10): the background update, the audio packs and a foreground download share the one budget, and the timeout is reported once.
		await _settle.WaitAsync(read, PurchaseSettleBudget, ReportSettleTimeout, cancel);
	}

	private readonly SettleGate _settle = new();

	private void ReportSettleTimeout() =>
		Fallbacks.Report(FallbackArea.Store, FallbackReason.StoreSettleTimeout); // Slice 460: the store's purchase read did not finish in time (a slow store, not an unreachable one): the files are asked for without waiting longer

	/// <summary>The readable stories the server lists, or <see cref="StoreLoadStatus.Offline"/> when it cannot be reached (counted as one store failure).</summary>
	public async Task<StoreListing> ListAsync(CancellationToken cancel)
	{
		StoreListing listing = await AskListAsync(cancel);
		ReportListFailure(listing, null);
		return listing;
	}

	/// <summary>Slice 754 E: counts why <paramref name="listing"/> could not be had; nothing when it could. <paramref name="tryNo"/> is which try of one load it was.</summary>
	public void ReportListFailure(StoreListing listing, int? tryNo)
	{
		if (listing.Failure is { } failure)
		{
			Fallbacks.ReportStore(FallbackArea.Store, failure.Reason, failure.Facts with { Try = tryNo });
		}
	}

	/// <summary>One ask for the list that counts no failure itself: <see cref="StoreListing.Failure"/> holds it, for a caller that asks several times and counts one (<see cref="StoreListRun{TList}"/>).</summary>
	public async Task<StoreListing> AskListAsync(CancellationToken cancel)
	{
		long asked = Stopwatch.GetTimestamp();
		sales.RefreshConfigInBackground(); // never awaited: the listing uses the last known switch (default off) and this only fills it in for the next read
#if DINO_TEST_BOOKS
		if (Testing.TestStore.IsListing)
		{
			StoreListing fixture = await Testing.TestStore.ListAsync(cancel); // Slice 261: the Debug test store (a scripted flow's fixture list), switched on by the test-store hook
			if (fixture.Status == StoreLoadStatus.Offline)
			{
				return fixture with { Failure = FailureOf(new HttpRequestException(System.Net.Http.HttpRequestError.ConnectionError, "test-store offline"), StoreCallSite.BookList, asked) }; // Slice 460: the fixture's "offline" fails like a dropped connection, so its row is reported as on a real offline device
			}
			if (fixture.Items.Count > 0)
			{
				_books.Hold(fixture.Items); // Slice 789 C4: a fixture list is shown and never reaches the family's database rows
			}

			if (fixture.Status == StoreLoadStatus.Ok)
			{
				_liveListingRead = true;
				_testListing = fixture; // Slice 754 B4: what SavedListAsync gives while the test store is offline
				await ReadPurchasesAsync(fixture.Items, cancel); // Slice 346: the fake store of the fake-purchases hook answers here
			}

			return fixture;
		}
#endif
		try
		{
			// Slice 789 part D1: one read at a time, shared by every caller (BookListSync): the first time every page, later only the changes; one transaction, so an empty, unreadable or half answer leaves the
			// list the phone holds. The caller's token only ends its own wait.
			await Sync.ReadAsync(cancel);
			if (FamilyLanguages().Any(language => !_books.ReadFor(language)))
			{
				await Sync.ReadAsync(cancel); // Slice 832 B2: the read this call joined began before a language change and asked for fewer languages: one more read asks for the family's present ones
			}

			IReadOnlyList<StoreItem> readable = StoreCatalog.Readable(BookListPlan.WithNew(await _books.GetAsync(), DateTimeOffset.UtcNow)); // "New" is worked out here by the server's rule, never stored
			_liveListingRead = true; // after the read, so the list that was taken is in view before the flag says so

			await ReadPurchasesAsync(readable, cancel);
			return new StoreListing(StoreLoadStatus.Ok, readable);
		}
		catch (Exception ex) when (IsNetworkFailure(ex) && !cancel.IsCancellationRequested)
		{
			// no-fallback: the listing carries the failure and ReportListFailure counts it, once per load
			Debug.WriteLine($"Dino Reader could not load the free stories ({StoreCauses.Of(ex)}): {ex.Message}");
			HttpErrorKind? kind = StoreListError.KindOf(ex); // Slice 453: a listing body that does not parse is a server answer, not "no connection"; a JsonException from a local purchase or saved-listing read is not
			Debug.WriteLine($"Dino Reader store list error kind: {kind?.ToString() ?? "none"}"); // Slice 357: which text the page shows
			return new StoreListing(StoreLoadStatus.Offline, [], kind is { } k ? new HttpError(k, null) : null, FailureOf(ex, StoreCallSite.BookList, asked));
		}
	}

	private static string CoverFolderPath => Path.Combine(FileSystem.CacheDirectory, CoverFolder);

	// Slice 789 part D2: a cover is kept under its date (the list's address carries it), so a cover whose date differs is fetched and one whose date does not is never fetched again.
	private static string CoverPathOf(StoreItem item) => Path.Combine(CoverFolderPath, $"{item.Id}-{BookListPlan.CoverKey(item.CoverUrl, item.Version)}{CoverExtension}");

	/// <summary>The local file of the story's cover, downloaded once per version; null when it has none or cannot be fetched.</summary>
	public async Task<string?> CoverPathAsync(StoreItem item, CancellationToken cancel)
	{
		if (item.CoverUrl is null)
		{
			return null;
		}

#if DINO_TEST_BOOKS
		if (Testing.TestStore.Serves(item.CoverUrl))
		{
			return Testing.TestStore.CoverFileOf(item.CoverUrl); // Slice 434: a test book's cover, already on disk
		}
#endif
		string path = CoverPathOf(item);
		if (File.Exists(path))
		{
			return path;
		}

		long asked = Stopwatch.GetTimestamp();
		try
		{
			string fetched = await FetchCoverAsync(item.CoverUrl, path, cancel);
			PruneOldCovers(item.Id, path);
			return fetched;
		}
		catch (Exception ex) when ((IsNetworkFailure(ex) || ex is StoreStorageException) && !cancel.IsCancellationRequested)
		{
			Debug.WriteLine($"Dino Reader could not fetch a store cover: {ex.Message}");
			ReportFallback(ex, StoreCallSite.Cover, asked);
			return null;
		}
	}

	/// <summary>
	/// Slice 648c: the local file of the book's <paramref name="number"/>th small page picture (1-based, "Inside the book"), downloaded once per version. A 404 is <see cref="InsidePicture.Missing"/> (the book
	/// has no such picture: no peek, never an error); a picture that cannot be fetched now has no path and is not missing (the tile stays a plain block).
	/// </summary>
	public async Task<InsidePicture> InsidePathAsync(StoreItem item, int number, CancellationToken cancel)
	{
		if (number < 1 || number > item.InsideUrls.Count)
		{
			return InsidePicture.Gone;
		}

		string path = Path.Combine(FileSystem.CacheDirectory, InsideFolder, $"{item.Id}-v{item.Version}-{number}{CoverExtension}");
		if (File.Exists(path))
		{
			return new InsidePicture(path, false);
		}

		long asked = Stopwatch.GetTimestamp();
		try
		{
			return new InsidePicture(await FetchCoverAsync(item.InsideUrls[number - 1], path, cancel), false);
		}
		catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
		{
			// no-fallback: a book published before its inside pictures has none (Slice 648a); the page hides the tile
			return InsidePicture.Gone;
		}
		catch (Exception ex) when ((IsNetworkFailure(ex) || ex is StoreStorageException) && !cancel.IsCancellationRequested)
		{
			Debug.WriteLine($"Dino Reader could not fetch an inside picture: {ex.Message}");
			ReportFallback(ex, StoreCallSite.InsidePicture, asked);
			return new InsidePicture(null, false);
		}
	}

	/// <summary>
	/// Downloads the story's package, reporting 0..1 progress, and imports it. A story already on the shelf is not fetched again, and a
	/// second call for a story still downloading joins the first. On any failure nothing is left on the shelf.
	/// Slice 459: an entry whose task already ended (finished, failed or cancelled) is removed before the lookup, so it is never joined. A caller that joins a run does not install packs: after a book lands, the caller installs
	/// the packs it needs itself (<see cref="EnsurePackAsync"/>). <paramref name="packLanguages"/> narrows the packs a fresh run fetches (the first book asks for its main language only).
	/// Slice 739 A5: <paramref name="userStarted"/> (the store page's tap only) makes the run's stage times count for analytics; it is read only by the caller that STARTS the run, so a joiner's flag never changes it.
	/// Slice 596: <paramref name="first"/> (the background queue's first downloads) carries the size <see cref="DownloadPlan"/> asks for and, for the book whose speed is judged, whether a slow download is dropped for the
	/// listed quick package (<see cref="FirstBookSwitch"/>). Without it the size is <see cref="PictureSizeFor"/>'s and nothing is judged.
	/// </summary>
	public async Task<DownloadOutcome> DownloadAsync(StoreItem item, IProgress<double> progress, CancellationToken cancel, IProgress<bool>? waitingForStore = null, IReadOnlyList<string>? packLanguages = null, FirstFetch? first = null, bool userStarted = false)
	{
		if (userStarted)
		{
			_runs.ForgetUserCancel(item.Id); // a person starting the book again ends the "cancelled" note the background queue reads
		}

		// Slice 739 A4: reading, writing, importing and unpacking run on the thread pool; only the posted progress and the result return to the caller's thread.
		// Slice 739 D2: the run has its own cancel source (linked to this caller's token when this call starts it); a joiner's token never stops a run another caller started, only CancelRun does.
		Task<DownloadOutcome> task = await _runs.JoinOrStartAsync(item.Id, cancel, token => RunDownloadHeldAsync(item, progress, token, waitingForStore, packLanguages, first, userStarted));
		DownloadOutcome outcome = await task;
		if (outcome == DownloadOutcome.Done)
		{
			LibraryChanged?.Invoke(this, EventArgs.Empty);
		}

		return outcome;
	}

	/// <summary>Slice 739 D2: the grown-up's Cancel on the book page: stops the run in flight for <paramref name="bookId"/> even when the page only joined it (the first-books queue started it). A no-op when none runs.</summary>
	public bool CancelRun(string bookId) => _runs.Cancel(bookId);

	/// <summary>Slice 739 D2: a person asking for the book again ends the note that they cancelled it.</summary>
	public void ForgetUserCancel(string bookId) => _runs.ForgetUserCancel(bookId);

	/// <summary>Slice 739 D2: true when the user cancelled this book's download this launch and has not asked for it again, so the background queue does not fetch it by itself.</summary>
	public bool WasCancelledByUser(string bookId) => _runs.WasCancelledByUser(bookId);

	/// <summary>Slice 739 D4: the stage a Cancel pressed now on <paramref name="bookId"/> belongs to; the book while no run is known.</summary>
	public DownloadCancelStage CancelStageOf(string bookId, bool waitingForPurchase) =>
		_runStates.TryGetValue(bookId, out DownloadRunState? state) ? state.StageNow(waitingForPurchase) : waitingForPurchase ? DownloadCancelStage.PurchaseWait : DownloadCancelStage.Book;

	// Slice 357: what the server answered the last time a user-started download of this book failed (cleared when the next one starts); the store page reads it to say why.
	private readonly System.Collections.Concurrent.ConcurrentDictionary<string, HttpError> _downloadErrors = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Why the last download of this book failed, or null when it did not fail, or failed for a reason that is not the server's answer (a disk error, a bad package).</summary>
	public HttpError? DownloadErrorFor(string itemId) => _downloadErrors.TryGetValue(itemId, out HttpError? error) ? error : null;

	private void RecordDownloadError(string itemId, Exception ex)
	{
		HttpErrorKind? kind = HttpErrorClassifier.Classify(ex);
		if (kind is not { } known)
		{
			return;
		}

		string? message = ex is StoreRefusedException refused ? refused.ServerMessage : null;
		_downloadErrors[itemId] = new HttpError(known, message);
		Debug.WriteLine($"Dino Reader store download error kind for {itemId}: {known}");
	}

	// Slice 656c: books go first, so the music queue pauses while any book (first-book prefetch, a store or shelf book) downloads.
	private async Task<DownloadOutcome> RunDownloadHeldAsync(StoreItem item, IProgress<double> progress, CancellationToken cancel, IProgress<bool>? waitingForStore, IReadOnlyList<string>? packLanguages, FirstFetch? first, bool userStarted)
	{
		using (BookDownloadSignal.Shared.Begin())
		{
			if (await KeepFromFetchingAsync(item, cancel) is { } ended)
			{
				return ended; // Slice 806 D4: only a newer app reads this book (or its list could not be read again after an update): nothing is asked for
			}

			return await RunDownloadAsync(ItemToDownload(item), progress, cancel, waitingForStore, packLanguages, first, userStarted);
		}
	}

	private async Task<DownloadOutcome> RunDownloadAsync(StoreItem item, IProgress<double> progress, CancellationToken cancel, IProgress<bool>? waitingForStore, IReadOnlyList<string>? packLanguages, FirstFetch? first, bool userStarted)
	{
		Action<StoreDownloadStage, TimeSpan> stageSink = StoreDownloadStages.SinkFor(userStarted, LogStage, CountOnly);
		var runState = new DownloadRunState(); // Slice 739 D4: where this run is, for the page's Cancel count
		_runStates[item.Id] = runState;
		_resumeContexts[item.Id] = new ResumeContext(new ResumeTally(userStarted ? resumeOutcome => usage?.RecordStoreDownloadResume(ResumeFile.Book, resumeOutcome) : null, runState));
		bool keepParts = false; // Slice 739 B4: only a drop, a stall or a killed app keeps the part; the grown-up's Cancel, a bad package and a finished download delete it
		_downloadErrors.TryRemove(item.Id, out _);
		_switchedToQuick.TryRemove(item.Id, out _); // review #6: a retry on a faster link is its own download, counted as what it is
		IReadOnlyList<(string Language, AudioPackInfo Pack)> wanted = [];
		SummedProgress? summed = null;
		long asked = Stopwatch.GetTimestamp();
		var gated = new PercentGate(progress); // Slice 739 A2: one gate per download, before the post to the main thread
		var side = new SideBySideAudio(needsJudgement: first is { Plan.Judge: true } || FirstBookQuickRun.MayGoQuick(first?.Plan.MayGoQuick == true, item)); // Slice 739 C2: the audio pack downloads beside the book
		var steps = new StoreDownloadSteps
		{
			Side = side,
			InstallSide = (beside, stop) => InstallPacksBesideAsync(item, wanted, summed!, beside, stop, cancel, userStarted),
			IsInstalled = async () => (await InstalledIdsAsync()).Contains(item.Id),
			Prepare = () => StoreDownloadStages.TimeAsync(StoreDownloadStage.PurchaseCheck, async () =>
			{
				await HoldKeptAtStartAsync(item.Id); // Slice 773 A2: decided BEFORE the fetch, while the shelf has no copy this run adds
				await SettlePurchasesAsync(cancel);
				wanted = WantedPacks(item, packLanguages ?? StoryLanguages.Current().All); // Slice 459: the first book asks for its main-language pack only; the rest follow in the background queue
				summed = new SummedProgress(gated, wanted.Sum(w => w.Pack.Bytes ?? 0));
				side.Wants(wanted.Count);
				summed.WhenBookStarts(side.BookAccepted); // the server accepted the book's own request: only now may the audio start, so a fresh purchase's 403 lag never reaches it
			}, stageSink),
			// The summed progress is the only reporter: the book fetch's own 0..1 would jump the bar between the book-only and the combined fraction.
			Fetch = () => StoreDownloadStages.TimeAsync(StoreDownloadStage.BookFetch, () => FetchBookPackageRetryingLagAsync(item, summed!, waitingForStore, first, side, cancel), stageSink),
			Import = size => StoreDownloadStages.TimeAsync(StoreDownloadStage.BookImport, () => ImportQuickRecordedFirstAsync(item, PartFor(item, size), size), stageSink),
			RecordImported = size =>
			{
				RecordUnlock(item); // Slice 384: what opened the book (free, bought, the subscription), so only a subscription-only book can lock when it ends

				// A quick copy is recorded BEFORE its import, so a kill never leaves a quick copy recorded as standard; this line confirms it, and for a standard or high-res copy it is the record (a kill between the import and here leaves a high-res copy recorded as standard, which the next upgrade pass swaps once more: harmless).
				RecordPictureSize(item.Id, item.Version, size);
				first?.Landed(size);
				runState.BeginAudio(); // Slice 739 C2: the stage turns from the book to the audio only now, the book is on the shelf (the audio may have been running beside it)
			},
			InstallPacks = () => InstallPacksCountingCancelAsync(item, wanted, summed!, cancel, runState, userStarted), // audio is optional: it never fails or rolls back the book
			OnAudioCancelled = runState.MarkAudioCancelled,
			IsExpectedFailure = ex => IsNetworkFailure(ex) || ex is StoreStorageException or StoryPackageException or InvalidDataException or InvalidOperationException or UnauthorizedAccessException,
			LogFailure = ex => Debug.WriteLine($"Dino Reader could not get the story {item.Id}: {ex}"),
			ReportFailure = ex => ReportFallback(ex, StoreCallSite.BookFile, asked),
			RecordFailure = ex =>
			{
				keepParts = !cancel.IsCancellationRequested && ResumeRetry.IsDrop(ex, false);
				RecordDownloadError(item.Id, ex);
			},
		};

		long started = StoreDownloadStages.Start();
		DownloadOutcome ended = DownloadOutcome.Failed; // an exception nobody expected counts as failed
		try
		{
			ended = await StoreDownloadRun.RunAsync(steps, cancel);
			if (ended == DownloadOutcome.Done)
			{
				StoreTimeLog.Total(started); // Slice 739 A1: log-only, tap to finished book including its packs
			}

			return ended;
		}
		finally
		{
			if (userStarted)
			{
				usage?.RecordStoreDownloadEnded(item.Id, item.Language, runState.EndedAs(ended)); // Slice 739 D4: once per run the store page started, never one it only joined
			}

			_runStates.TryRemove(item.Id, out _);
			_resumeContexts.TryRemove(item.Id, out _);
			_keptHold.TryRemove(item.Id, out _);
			if (!keepParts)
			{
				DeleteBookParts(item.Id);
			}
			else
			{
				DeleteSidecarlessParts(item.Id); // Slice 739b review 2: a whole fetch whose import failed leaves a part nothing could continue
			}
		}
	}

	// Slice 739 D4: the audio step: marks the run as in its audio, and a cancel that stopped any pack (a pack's Cancelled result does not throw) marks the run's audio as cancelled.
	private async Task InstallPacksCountingCancelAsync(StoreItem item, IReadOnlyList<(string Language, AudioPackInfo Pack)> wanted, SummedProgress summed, CancellationToken cancel, DownloadRunState runState, bool userStarted)
	{
		runState.BeginAudio();
		await InstallPacksAsync(item, wanted, summed, cancel, userStarted ? CountOnly : null, userStarted ? resumeOutcome => usage?.RecordStoreDownloadResume(ResumeFile.Audio, resumeOutcome) : null);
		if (wanted.Count > 0 && cancel.IsCancellationRequested)
		{
			runState.MarkAudioCancelled();
		}
	}

	// Slice 739 C2: the audio beside the book, one pack after another on the stop token (the grown-up's Cancel or the book's end). A pack publishes only once the book is on the shelf (side.OnShelf); a failed pack is only its own
	// result: the book is never failed or delayed by it. Each pack that ends on its own is settled, so the side run knows whether the Cancel (the run's own token) stopped or prevented any.
	private async Task InstallPacksBesideAsync(StoreItem item, IReadOnlyList<(string Language, AudioPackInfo Pack)> wanted, SummedProgress summed, SideBySideAudio side, CancellationToken stop, CancellationToken runCancel, bool userStarted)
	{
		foreach ((string language, AudioPackInfo pack) in wanted)
		{
			PackInstall result = await InstallOnePackBesideAsync(item.Id, language, pack, summed, side, stop, runCancel, userStarted);
			summed.PackEnded();
			if (result == PackInstall.Cancelled)
			{
				break; // the same stop ends every pack
			}

			side.PackSettled();
		}
	}

	private async Task<PackInstall> InstallOnePackBesideAsync(string bookId, string language, AudioPackInfo pack, SummedProgress summed, SideBySideAudio side, CancellationToken stop, CancellationToken runCancel, bool userStarted)
	{
		try
		{
			await SettlePurchasesAsync(stop);
			return await packs.InstallBesideAsync(bookId, language, pack, new SyncProgress<long>(summed.Pack), stop, runCancel, side.OnShelf, () => side.KeepPartOnStop, counted: userStarted ? CountOnly : null, resumeCounted: userStarted ? resumeOutcome => usage?.RecordStoreDownloadResume(ResumeFile.Audio, resumeOutcome) : null);
		}
		catch (OperationCanceledException) when (stop.IsCancellationRequested)
		{
			// no-fallback: the grown-up cancelled or the book ended; the pack store counts its own cancels
			return PackInstall.Cancelled;
		}
		catch (Exception ex)
		{
			// no-fallback: AudioPackStore.InstallBesideAsync reports its own failures and never throws; this is only a last guard, and the book is not touched
			Debug.WriteLine($"Dino Reader could not install the audio pack {bookId}/{language}: {ex.Message}");
			return PackInstall.Failed;
		}
	}

	// Slice 739 B1: one run's resume bookkeeping (the file's tally and the row's wait), found by book id like _switchedToQuick.
	private readonly System.Collections.Concurrent.ConcurrentDictionary<string, ResumeContext> _resumeContexts = new(StringComparer.OrdinalIgnoreCase);

	// Slice 739 B1: the package's part: fixed per book, version and picture size, so an old version or another size is never continued.
	private static string PartFor(StoreItem item, PictureSize size) => Path.Combine(FileSystem.CacheDirectory, DownloadFolder, PartFiles.BookPart(item.Id, item.Version, size));

	private static void DeleteBookParts(string bookId)
	{
		string folder = Path.Combine(FileSystem.CacheDirectory, DownloadFolder);
		if (!Directory.Exists(folder))
		{
			return;
		}

		foreach (string path in Directory.EnumerateFiles(folder, $"{bookId}-*").Where(path => PartFiles.IsBookPart(Path.GetFileName(path), bookId)))
		{
			TryDelete(path);
		}
	}

	private static void DeleteSidecarlessParts(string bookId)
	{
		string folder = Path.Combine(FileSystem.CacheDirectory, DownloadFolder);
		if (!Directory.Exists(folder))
		{
			return;
		}

		foreach (string path in Directory.EnumerateFiles(folder, $"{bookId}-*").Where(path => PartFiles.IsBookPart(Path.GetFileName(path), bookId) && !path.EndsWith(ResumableDownload.MetaExtension, StringComparison.OrdinalIgnoreCase) && !File.Exists(ResumableDownload.MetaPathOf(path))).ToList())
		{
			TryDelete(path);
		}
	}

	/// <summary>Slice 739b review 2: at app start, sweeps the book download folder (parts over 7 days, of old versions, with no usable sidecar, of the old naming); never a book whose download runs.</summary>
	public void SweepDownloadParts()
	{
		PartFiles.SweepBookFolder(Path.Combine(FileSystem.CacheDirectory, DownloadFolder), id => ListedItem(id)?.Version, _runs.IsRunning, DateTime.UtcNow);
	}

	/// <summary>
	/// Review #1: imports the package; a QUICK one is recorded as quick first (the intent), so the app killed between the import and the confirming record still leaves a quick copy that the upgrade pass sees. The intent is dropped when
	/// the import does not succeed (a record with no book on the shelf is never acted on). A standard or high-res copy is recorded only after its import, by the caller.
	/// </summary>
	private async Task<bool> ImportQuickRecordedFirstAsync(StoreItem item, string part, PictureSize size)
	{
		if (size == PictureSize.Quick)
		{
			RecordPictureSize(item.Id, item.Version, size);
		}

		bool ok = false;
		try
		{
			ok = await ImportPackageAsync(part, item.Id, item.Version);
			return ok;
		}
		finally
		{
			if (!ok && size == PictureSize.Quick && QuickUpgradePlan.ShouldForgetQuickRecord(ok, await IsOnShelfAsync(item.Id)))
			{
				upgrades?.ForgetInstalledQuick(item.Id); // check pass 1, rule 3: decided from the shelf, never from the cancel; a quick book on the shelf keeps its record
			}
		}
	}

	// A shelf that cannot be read counts as "on the shelf": a record is kept when in doubt (a record with no book is dropped later, a book with no record is never upgraded).
	private async Task<bool> IsOnShelfAsync(string id)
	{
		try
		{
			return (await InstalledIdsAsync()).Contains(id);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: the record stays; the orphan drop of a later launch removes it if the book is not there
			return true;
		}
	}

	/// <summary>
	/// Slice 346 E3 (design changed after review pass 5): a 403 "purchase not valid" on a paid download is the store lagging behind the purchase (the app only offers a download for a book the store already says is owned),
	/// so the fetch is tried again on the fixed schedule of <see cref="PurchaseLagRetry"/> (3, 6, 10, 15, 20, 30 s) while the row shows its wait; only the last 403 reaches the caller. Nothing is reported for a retried 403.
	/// </summary>
	private Task<PictureSize> FetchBookPackageRetryingLagAsync(StoreItem item, SummedProgress summed, IProgress<bool>? waitingForStore, FirstFetch? first, SideBySideAudio side, CancellationToken cancel) =>
		PurchaseLagRetry.RunAsync(
			() => FetchBookPackageWithSwitchAsync(item, first?.Plan.Size ?? PictureSizeFor(item), summed, first, side, cancel),
			ex => waitingForStore is not null && IsPurchaseNotValid(ex), // opt-in: only a caller that shows the wait (with Cancel) retries; restore, updates and tests fail at once as on main. Every other refusal or failure goes to the caller at once; only a refusal that reaches the caller is reported (purchase_not_valid)
			Task.Delay,
			waiting => waitingForStore?.Report(waiting),
			cancel);

	/// <summary>
	/// Slice 463: the first book's download with the slow-link switch. The package <paramref name="size"/> names is fetched under a <see cref="SlowLinkWatch"/>; when <see cref="FirstBookSwitch"/> judges it too slow
	/// after <see cref="FirstBookSwitch.CheckAfter"/>, it is cancelled and the quick package is fetched instead (returns <see cref="PictureSize.Quick"/>). The grown-up's own cancel, a purchase refusal or any
	/// other failure is never a switch. A quick package the store cannot serve (404) falls back to the standard fetch, without the watch.
	/// </summary>
	private async Task<PictureSize> FetchBookPackageWithSwitchAsync(StoreItem item, PictureSize size, SummedProgress summed, FirstFetch? first, SideBySideAudio side, CancellationToken cancel)
	{
		// Slice 626: the decisions live in FirstBookQuickRun (tested by StoreClientQuickSwitchWiringTests). review #5: a slow fetch switches to quick. Slice 474 item 1: judged against the size of the package fetched (BytesFor), not item.Bytes: a caller that passes the listed item (FirstBookPrefetch) holds the STANDARD size there, which a high-res fetch passes at once; a fall back to standard restarts the watch on the standard size
		return await FirstBookQuickRun.RunAsync(item, size, FirstBookQuickRun.MayGoQuick(first?.Plan.MayGoQuick == true, item), cancel,
			(watch, token) => FetchBookPackageAsync(item, size, summed, watch, token),
			async watch =>
			{
				HighResLog.Write($"{item.Id}: first-book download too slow ({watch.Judgement}), switching to the quick package"); // the switch is counted by the first-books page
				PictureSize quick = await FetchQuickInsteadAsync(item, summed, cancel);
				side.Judged(); // Slice 739 C2: the quick package is whole: the audio may start now, not beside it on the slow link
				return quick;
			},
			watch => HighResLog.Write($"{item.Id}: first-book download kept (judged {watch.Judgement})"),
			judged: first is { Plan.Judge: true } ? first.Judged : null, // Slice 596: the run's one judgement, made on its first book, whether or not that book has a quick package
			decided: side.Judged); // Slice 739 C2: the audio beside the book starts only after the watch has judged (or its watched fetch ended)
	}

	private async Task<PictureSize> FetchQuickInsteadAsync(StoreItem item, SummedProgress summed, CancellationToken cancel)
	{
		ResumableDownload.DeletePart(PartFor(item, PictureSize.Standard)); // Slice 739 B5
		ResumableDownload.DeletePart(PartFor(item, PictureSize.High)); // Slice 739 B5: the dropped standard (or high-res) part goes; the quick package has its own part name, so its bytes are never read as the standard one's
		summed.ResetBook();
		string part = PartFor(item, PictureSize.Quick);
		try
		{
			await FetchPackageAsync(item.QuickDownloadUrl!, part, new Progress<double>(), cancel, (done, total) => summed.Book(done, total), refusalCodes: RefusalCodes, resume: ResumeOf(item));
			_switchedToQuick[item.Id] = true; // check pass 1, rule 3 (#7): only a quick fetch that succeeded counts the wait as getting_quick_file
			return PictureSize.Quick;
		}
		catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound && !cancel.IsCancellationRequested)
		{
			// no-fallback: the store lists a quick package it cannot serve; the standard package is fetched instead (no more switching) and the book is a normal standard one
			HighResLog.Write($"{item.Id}: the quick package is gone (404), standard instead");
			_switchedToQuick.TryRemove(item.Id, out _);
			ResumableDownload.DeletePart(part);
			summed.ResetBook();
			return await FetchBookPackageAsync(item, PictureSize.Standard, summed, null, cancel);
		}
	}

	/// <summary>
	/// Slice 375: fetches the book's package as <paramref name="size"/> says (the high-res address for High, the standard one otherwise) and returns the size actually fetched: a high-res file the store
	/// answers 404 for (listed but gone) falls back to the standard pack, which then carries no later upgrade.
	/// </summary>
	private async Task<PictureSize> FetchBookPackageAsync(StoreItem item, PictureSize size, SummedProgress summed, SlowLinkWatch? watch, CancellationToken cancel)
	{
		Action<long, long?> book = (done, total) =>
		{
			watch?.Observe(done); // Slice 463: the first book's slow-link judge reads the same byte count the bar does
			summed.Book(done, total);
		};
		if (size == PictureSize.High)
		{
			try
			{
				if (await FetchHighResWhileUnmeteredAsync(item, summed, book, cancel))
				{
					return size;
				}

				size = PictureSize.Standard;
				watch?.Restart(item.BytesFor(PictureSize.Standard)); // the metered stop dropped the high-res bytes: the standard fetch starts at zero
			}
			catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound && !cancel.IsCancellationRequested)
			{
				// no-fallback: the store lists a high-res pack it cannot serve; the standard pack is fetched instead and the book is not marked for an upgrade
				HighResLog.Write($"high-res pack of {item.Id} v{item.Version} is gone (404), standard instead");
				size = PictureSize.Standard;
				watch?.Restart(item.BytesFor(PictureSize.Standard));
			}
		}

		await FetchPackageAsync(item.DownloadUrl, PartFor(item, size), new Progress<double>(), cancel, book, refusalCodes: RefusalCodes, resume: ResumeOf(item));
		return size;
	}

	/// <summary>
	/// Slice 377 item 16: fetches the high-res pack, but stops it when the link turns metered mid-download (a first install chose high-res on an unmetered link). Returns true when the pack arrived whole,
	/// false when the metered link stopped it and the caller fetches the standard pack instead; a grown-up's cancel still throws.
	/// </summary>
	private async Task<bool> FetchHighResWhileUnmeteredAsync(StoreItem item, SummedProgress summed, Action<long, long?> book, CancellationToken cancel)
	{
		string part = PartFor(item, PictureSize.High);
		if (pictureSize is null)
		{
			await FetchPackageAsync(item.HdDownloadUrl!, part, new Progress<double>(), cancel, book, refusalCodes: RefusalCodes, resume: ResumeOf(item));
			return true;
		}

		using var meteredStop = pictureSize.WatchConnection(PictureSizeChoice.ShouldStopHighRes, cancel); // only a limited link stops it: a roam or a blip with no connection is left to the stall timeout
		try
		{
			await FetchPackageAsync(item.HdDownloadUrl!, part, new Progress<double>(), meteredStop.Token, book, refusalCodes: RefusalCodes, resume: ResumeOf(item));
			return true;
		}
		catch (OperationCanceledException) when (meteredStop.StoppedByConnection && !cancel.IsCancellationRequested)
		{
			// no-fallback: the link turned metered while the high-res pack downloaded; the standard pack is fetched instead (the upgrade pass brings the high-res one on an unmetered link)
			HighResLog.Write($"{item.Id} v{item.Version}: link turned metered during the high-res download, standard instead");
			ResumableDownload.DeletePart(part); // review round 2 #7: the partial high-res file must not linger, nor be read as the standard pack's bytes
			summed.ResetBook(); // the standard pack has its own size: the bar starts over from it
			return false;
		}
	}

	/// <summary>
	/// Downloads one package (an address from the list, Slice 181) into the cache for the background book update and returns the file; the caller deletes it.
	/// File is null when the server cannot be reached or the package is not whole; NotFound is true for a 404 (the version is not in the store, so retrying will not help) and for the store's definitive "purchase not valid" for a sold book (same: skip the book, go on); any other refusal is not permanent.
	/// Imports nothing and tells nobody but <paramref name="fraction"/> (Slice 596: 0..1, for the thin bar under a book that is fetched again).
	/// </summary>
	public async Task<PackageFetch> FetchPackageFileAsync(string downloadUrl, CancellationToken cancel, Action<double>? fraction = null)
	{
		string part = Path.Combine(FileSystem.CacheDirectory, DownloadFolder, $"update-{Guid.NewGuid():N}{PartExtension}");
		long asked = Stopwatch.GetTimestamp();
		string? heldId = HoldKeptForUpdate(downloadUrl); // Slice 773 A2: decided before the request; released in the finally below
		try
		{
			if (await ReadAgainIfOlderAsync(cancel))
			{
				return new PackageFetch(null, false); // Slice 806 D1: this update was planned from an older app's list; the next check plans it from the one just read
			}

			await SettlePurchasesAsync(cancel);
			await FetchPackageAsync(downloadUrl, part, new Progress<double>(), cancel, (done, total) => fraction?.Invoke(total is > 0 ? (double)done / total.Value : 0), refusalCodes: RefusalCodes);
			return new PackageFetch(part, false);
		}
		catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound && !cancel.IsCancellationRequested)
		{
			// no-fallback: the store answered that this version is gone; the caller treats it as not found, not as a failure
			Debug.WriteLine($"Dino Reader found no such book version in the store: {downloadUrl}");
			TryDelete(part);
			return new PackageFetch(null, true, Gone: true); // Slice 375 review #4: a real 404, unlike the purchase refusal below
		}
		catch (StoreRefusedException ex) when (!cancel.IsCancellationRequested)
		{
			// Slice 346 (check7 #7): only the store's own "this purchase is not valid" skips this book for good (the copy on the shelf stays). Anything else (no proof yet, a purchase the store has not synced,
			// an unreadable code, "cannot verify" when the store or the Worker's keys are down) is not permanent: the run stops and the next scheduled check tries again.
			Debug.WriteLine($"Dino Reader: the store did not hand out an update ({(int?)ex.StatusCode}, definitive={ex.IsDefinitive}): {downloadUrl}");
			ReportFallback(ex, StoreCallSite.BookUpdate, asked); // a refusal (400/402/403) is the store answering (Slice 346 E2: its own reasons); a 5xx never reaches here: it is a plain HttpRequestException, caught by the generic network catch below, whose ReportFallback gives store_http_5xx (Slice 460)
			TryDelete(part);
			return new PackageFetch(null, ex.IsDefinitive, Refused: ex.StatusCode is System.Net.HttpStatusCode.PaymentRequired or System.Net.HttpStatusCode.Forbidden);
		}
		catch (HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.PaymentRequired or System.Net.HttpStatusCode.Forbidden && !cancel.IsCancellationRequested)
		{
			// The switch is off or unknown (check8 #5/#6): exactly what this did before Slice 346's switch work: skipped quietly, never marked permanent.
			Debug.WriteLine($"Dino Reader: the store did not hand out an update ({(int?)ex.StatusCode}): {downloadUrl}");
			Fallbacks.ReportStore(FallbackArea.Store, FallbackReason.StoreFailed, FactsOf(ex, StoreCallSite.BookUpdate, asked)); // not a refusal the store worded (Slice 346 E2 reasons are only for StoreRefusedException), so the same status is reported the same way on every path
			TryDelete(part);
			return new PackageFetch(null, false, Refused: true);
		}
		catch (Exception ex) when ((IsNetworkFailure(ex) || ex is StoreStorageException) && !cancel.IsCancellationRequested)
		{
			Debug.WriteLine($"Dino Reader could not fetch a book update: {ex.Message}");
			ReportFallback(ex, StoreCallSite.BookUpdate, asked);
			TryDelete(part);
			return new PackageFetch(null, false);
		}
		catch
		{
			TryDelete(part);
			throw;
		}
		finally
		{
			if (heldId is not null)
			{
				_keptHold.TryRemove(heldId, out _);
			}
		}
	}

	// A package whose own id is not the store item's would show Get again after a reload and pile up copies, so it is taken off the shelf.
	private async Task<bool> ImportPackageAsync(string path, string itemId, int listedVersion)
	{
		await using FileStream package = File.OpenRead(path);
		Story story = await StoryPackageReader.ImportAsync(package, library);
		if (string.Equals(story.SourceId, itemId, StringComparison.OrdinalIgnoreCase))
		{
			package.Position = 0;
			await StarterStories.RecordStoreInstallAsync(package, listedVersion);
			return true;
		}

		Debug.WriteLine($"Dino Reader: the package for {itemId} carries id {story.SourceId}; not keeping it.");
		await library.DeleteAsync(story.Id);
		return false;
	}

	private static async Task<string> FetchCoverAsync(string url, string path, CancellationToken cancel)
	{
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
		timeout.CancelAfter(StallTimeout);
		using GuardedResponse response = await GetGuardedAsync(url, timeout.Token);
		response.Message.EnsureSuccessStatusCode();
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		string temp = $"{path}.{Guid.NewGuid():N}{PartExtension}";
		try
		{
			await using (FileStream file = CreateLocalFile(temp))
			{
				await CopyCappedAsync(response, file, MaxCoverBytes, null, timeout, timeout.Token);
			}

			File.Move(temp, path, overwrite: true);
			return path;
		}
		finally
		{
			TryDelete(temp);
		}
	}

	/// <summary>The packs the listing offers for the family's languages only, never the book's own (Slice 267, <see cref="AudioPackDue"/>).</summary>
	public static IReadOnlyList<(string Language, AudioPackInfo Pack)> WantedPacks(StoreItem item, IEnumerable<string> languages) => AudioPackDue.For(item, languages);

	/// <summary>
	/// Installs <paramref name="wanted"/> packs of a book that is on the shelf, one after the other, and returns true when none of them failed in a way a retry could fix (offline or a bad
	/// download is false; a missing pack, a pack already installed and a cancel are not). A failed pack leaves the book and the other packs alone.
	/// </summary>
	public async Task<bool> InstallPacksAsync(StoreItem item, IReadOnlyList<(string Language, AudioPackInfo Pack)> wanted, SummedProgress? summed, CancellationToken cancel, Action<StoreDownloadStage, TimeSpan>? counted = null, Action<ResumeOutcome>? resumeCounted = null)
	{
		bool allOk = true;
		foreach ((string language, AudioPackInfo pack) in wanted)
		{
			PackInstall result = await InstallOnePackAsync(item.Id, language, pack, summed, cancel, counted: counted, resumeCounted: resumeCounted);
			summed?.PackEnded();
			allOk &= result != PackInstall.Failed;
			if (result == PackInstall.Cancelled)
			{
				break; // the same cancel ends every pack; the book stays
			}
		}

		return allOk;
	}

	/// <summary>Slice 459: installs the pack of <paramref name="language"/> for a book already on the shelf; <see cref="PackInstall.NotFound"/> when the listing offers none (the first book then opens without it).</summary>
	public Task<PackInstall> EnsurePackAsync(StoreItem item, string language, CancellationToken cancel) =>
		WantedPacks(item, [language]).FirstOrDefault() is { Pack: not null } wanted
			? InstallPackAsync(item, wanted.Language, wanted.Pack, cancel)
			: Task.FromResult(PackInstall.NotFound);

	/// <summary>Slice 459 (kill recovery): of <paramref name="bookIds"/>, those on the shelf whose <paramref name="language"/> pack is not installed although the listing offers one.</summary>
	public async Task<IReadOnlyList<string>> BooksMissingPackAsync(IEnumerable<string> bookIds, string language)
	{
		HashSet<string> onShelf = await InstalledIdsAsync();
		return bookIds.Where(id => onShelf.Contains(id) && packs.InstalledVersion(id, language) is null && ListedItem(id) is { } item && WantedPacks(item, [language]).Count > 0).ToList();
	}

	/// <summary>Slice 459, changed by Slice 739 B4: after a kill, a leftover <c>.part</c> of <paramref name="bookId"/> that can be continued is kept; parts of an old version or of the old naming, and parts older than 7 days, are deleted. Nothing is touched while that book's download is in flight.</summary>
	public void DeleteLeftoverParts(string bookId)
	{
		if (_runs.IsRunning(bookId))
		{
			return;
		}

		string folder = Path.Combine(FileSystem.CacheDirectory, DownloadFolder);
		if (!Directory.Exists(folder))
		{
			return;
		}

		int? current = ListedItem(bookId)?.Version;
		foreach (string leftover in Directory.EnumerateFiles(folder, $"{bookId}-*").Where(path => PartFiles.IsBookPart(Path.GetFileName(path), bookId) || LeftoverParts.IsPartOf(Path.GetFileName(path), bookId)))
		{
			if (PartFiles.JudgeBookPart(Path.GetFileName(leftover), bookId, current, DateTime.UtcNow - File.GetLastWriteTimeUtc(leftover)) == PartVerdict.Delete)
			{
				TryDelete(leftover);
			}
		}
	}

	/// <summary>Slice 459: removes a book from the shelf with its packs (today only the Debug full-shelf hook calls it; the first-run picker is gone, Slice 701).</summary>
	public async Task RemoveFromShelfAsync(string bookId)
	{
		IReadOnlyList<Story> shelf = await library.ListAsync();
		foreach (Story story in shelf.Where(s => string.Equals(s.SourceId, bookId, StringComparison.OrdinalIgnoreCase)))
		{
			await library.DeleteAsync(story.Id);
		}

		await packs.DeleteBookAsync(bookId);
		LibraryChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>Installs one pack of a shelf book and says exactly what happened (Slice 262: the shelf audio run maps NotFound and Failed differently).</summary>
	public Task<PackInstall> InstallPackAsync(StoreItem item, string language, AudioPackInfo pack, CancellationToken cancel, IProgress<long>? bytes = null, Func<PremadeAudio, bool>? fits = null) =>
		InstallOnePackAsync(item.Id, language, pack, null, cancel, bytes, fits);

	/// <summary>Slice 720 D3: what the phone's own copy of a shelf book says in <paramref name="language"/>, piece by piece (<see cref="PackFit.PhoneTextsAsync"/>); null when the book is not on the shelf or not read in it.</summary>
	public async Task<IReadOnlyList<string>?> SpokenTextsAsync(string bookId, string language, CancellationToken cancel)
	{
		Story? story = (await library.ListAsync()).FirstOrDefault(s => string.Equals(s.SourceId, bookId, StringComparison.OrdinalIgnoreCase));
		return story is null ? null : await Task.Run(() => PackFit.PhoneTextsAsync(story, language, cancel), cancel); // off the page's thread: it splits the whole book
	}

	// Audio never fails the book or the update check: whatever the install throws is a failed pack. The pack bytes reach the summed progress on the downloading thread, in order.
	private async Task<PackInstall> InstallOnePackAsync(string bookId, string language, AudioPackInfo pack, SummedProgress? summed, CancellationToken cancel, IProgress<long>? bytes = null, Func<PremadeAudio, bool>? fits = null, Action<StoreDownloadStage, TimeSpan>? counted = null, Action<ResumeOutcome>? resumeCounted = null)
	{
		try
		{
			if (await ReadAgainIfOlderAsync(cancel)) // Slice 806 D1: this pack was picked from an older app's list
			{
				if (_books.Find(bookId)?.AudioIn(language) is not { } listed)
				{
					return PackInstall.NotFound;
				}

				pack = listed;
			}

			await SettlePurchasesAsync(cancel);
			return await packs.InstallAsync(bookId, language, pack, bytes ?? (summed is null ? null : new SyncProgress<long>(summed.Pack)), cancel, fits: fits, counted: counted, resumeCounted: resumeCounted); // Slice 463 item 6: a quick book gets the standard audio pack, there is no quick copy
		}
		catch (OperationCanceledException) when (cancel.IsCancellationRequested)
		{
			// no-fallback: the grown-up cancelled; the pack store counts its own cancels
			return PackInstall.Cancelled;
		}
		catch (Exception ex)
		{
			// no-fallback: AudioPackStore.InstallAsync reports its own failures and never throws; this is only a last guard
			Debug.WriteLine($"Dino Reader could not install the audio pack {bookId}/{language}: {ex.Message}");
			return PackInstall.Failed;
		}
	}

	/// <summary>The pack store, for the reading screen's lookup and the update check.</summary>
	public AudioPackStore Packs => packs;

	/// <summary>One pack zip to a file, with the same stall guard and redirect rule as a book download (Slice 246 C2).</summary>
	internal static async Task FetchPackAsync(string url, string toPath, IProgress<long> bytesSoFar, CancellationToken cancel, ResumeTally? tally = null)
	{
		try
		{
			await FetchPackageAsync(url, toPath, new Progress<double>(), cancel, (done, _) => bytesSoFar.Report(done), MaxPackBytes, resume: tally is null ? null : new ResumeContext(tally));
		}
		catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
		{
			throw new AudioPackNotFoundException(url);
		}
		catch (StoreStorageException ex)
		{
			throw new IOException(ex.Message, ex); // the pack store treats a disk failure like any other failed install
		}
	}

	/// <summary>Slice 648 E3: the free preview's package to a file, with the same stall guard and redirect rule as a book download and a small size cap. A 404 stays an HttpRequestException with its status (the caller says the preview is gone).</summary>
	internal static async Task FetchPreviewAsync(string url, string toPath, IProgress<double> progress, CancellationToken cancel)
	{
		try
		{
			await FetchPackageAsync(url, toPath, progress, cancel, null, MaxPreviewBytes);
		}
		catch (StoreStorageException ex)
		{
			throw new IOException(ex.Message, ex); // the preview store treats a disk failure like any other failed download
		}
	}

#if DINO_TEST_BOOKS
	// Slice 739 D5 (Debug only): every attempt drops, so the run sits in ResumeRetry's own waits, and then fails like a connection that never came back.
	private static Task HoldInRetryWaitAsync(ResumeContext resume, CancellationToken cancel) =>
		ResumeRetry.RunAsync(() => Task.FromException(new HttpRequestException("The test store dropped the connection.")), ex => ResumeRetry.IsDrop(ex, cancel.IsCancellationRequested), Task.Delay, BackOnline.WaitAsync, resume.Tally, cancel);
#endif

	private static async Task FetchPackageAsync(
		string url, string part, IProgress<double> progress, CancellationToken cancel, Action<long, long?>? bytes = null, long cap = 0, bool refusalCodes = false, ResumeContext? resume = null)
	{
#if DINO_TEST_BOOKS
		if (Testing.TestStore.Serves(url))
		{
			if (Testing.TestStore.Mode == Testing.TestStoreMode.RetryWait && resume is not null)
			{
				await HoldInRetryWaitAsync(resume, cancel); // Slice 739 D5: the real retry wait, so a flow can cancel in it
				return;
			}

			await Testing.TestStore.CopyAsync(url, part, bytes, cancel); // Slice 261: a test book from the Debug assets, never a network call
			return;
		}
#endif
		if (resume is not null)
		{
			await FetchResumableAsync(url, part, cancel, bytes, cap, refusalCodes, resume);
			return;
		}

		using var stall = CancellationTokenSource.CreateLinkedTokenSource(cancel);
		stall.CancelAfter(StallTimeout);
		using GuardedResponse response = await GetGuardedAsync(url, stall.Token);
		await EnsureSuccessOrRefusalAsync(response, refusalCodes, stall.Token, cancel); // switch off or unknown: the plain status check of before Slice 346's switch, plus a 400's message

		Directory.CreateDirectory(Path.GetDirectoryName(part)!);
		await using FileStream file = CreateLocalFile(part);
		await CopyCappedAsync(response, file, cap > 0 ? cap : StoryPackageReader.MaxTotalBytes, progress, stall, stall.Token, bytes);
	}

	private ResumeContext? ResumeOf(StoreItem item) => _resumeContexts.TryGetValue(item.Id, out ResumeContext? context) ? context : null;

	/// <summary>
	/// Slice 739 B1-B3: the package into its fixed part file, carrying on from the bytes on disk (Range with If-Range). A drop or stall is tried again after growing waits, or at once when the phone is back online, with no
	/// state of its own (the row keeps its downloading look and Cancel ends the wait); a refusal (402, 403, 404) is never retried here.
	/// </summary>
	private static Task FetchResumableAsync(string url, string part, CancellationToken cancel, Action<long, long?>? bytes, long cap, bool refusalCodes, ResumeContext resume)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(part)!);
		var fetch = new ResumeFetch
		{
			Send = (decorate, token) => SendResendingAsync(withProof => DecoratedRequest(url, decorate, withProof), token),
			EnsureSuccess = (response, token) => EnsureSuccessOrRefusalAsync(response, refusalCodes, token, cancel),
			PartPath = part,
			Cap = cap > 0 ? cap : StoryPackageReader.MaxTotalBytes,
			BufferBytes = BufferBytes,
			OnBytes = bytes,
			OpenPart = OpenLocalFile,
			Write = WriteLocalAsync,
			Tally = resume.Tally,
		};
		return ResumeRetry.RunAsync(() => FetchPartAsync(url, part, fetch, cancel), ex => ResumeRetry.IsDrop(ex, cancel.IsCancellationRequested), Task.Delay, BackOnline.WaitAsync, resume.Tally, cancel);
	}

	// Slice 789 part D3: every try first makes sure the part on disk belongs to the file the address leads to now, so a file that changed while the download was paused is fetched whole, never joined.
	private static async Task FetchPartAsync(string url, string part, ResumeFetch fetch, CancellationToken cancel)
	{
		await AlignPartAsync(url, part, cancel);
		await ResumableDownload.FetchAsync(fetch, cancel);
		ForgetPartSource(part);
	}

	private static HttpRequestMessage DecoratedRequest(string url, Action<HttpRequestMessage> decorate, bool withProof = true)
	{
		HttpRequestMessage request = RequestFor(url, withProof);
		decorate(request);
		return request;
	}

	private static FileStream OpenLocalFile(string path, bool append)
	{
		try
		{
			return new FileStream(path, append ? FileMode.Append : FileMode.Create, FileAccess.Write);
		}
		catch (IOException ex)
		{
			throw new StoreStorageException(ex);
		}
	}

	private const int RefusalBodyBytes = 2048;
	private const string JsonMediaType = "application/json"; // the Worker's JSON_CONTENT_TYPE media type

	// Slice 357 (was Slice 346's error code body): the Worker's errors are the status alone, so 402/403 need no body, and only a 400 has one, its English message, read capped. With the switch on (refusals), 402/403 become a StoreRefusedException
	// (403 = the store says the purchase is not valid, permanent; everything else is retried later). Any other failing status is the plain status check, and the caller classifies it by its status.
	private static async Task EnsureSuccessOrRefusalAsync(GuardedResponse response, bool refusals, CancellationToken cancel, CancellationToken callerCancel)
	{
		System.Net.HttpStatusCode status = response.Message.StatusCode;
		if (KeptFreeBooks.IsRefusedStatus((int)status) // the answer that is final: a resent request's first answer never reaches here
			&& response.Message.RequestMessage is { RequestUri: { } sentTo } sent && sent.Headers.Contains(KeptFreeBooks.HeaderName))
		{
			_keptRefused(sentTo);
		}

		if (status == System.Net.HttpStatusCode.BadRequest)
		{
			string? message = await ReadMessageAsync(response, cancel, callerCancel);
			if (message is not null)
			{
				throw new StoreRefusedException(status, message); // the Worker's own 400; any other 400 (a proxy page) falls to the plain status check below
			}
		}

		if (refusals && status is System.Net.HttpStatusCode.PaymentRequired or System.Net.HttpStatusCode.Forbidden)
		{
			throw new StoreRefusedException(status, null);
		}

		response.Message.EnsureSuccessStatusCode();
	}

	private static async Task<string?> ReadMessageAsync(GuardedResponse response, CancellationToken cancel, CancellationToken callerCancel)
	{
		if (response.Message.Content.Headers.ContentType?.MediaType != JsonMediaType)
		{
			return null; // not the Worker's own JSON answer (a proxy or CDN page): the general text shows, never third-party words
		}

		try
		{
			await using Stream body = await response.OpenBodyAsync(StallTimeout, cancel); // through the guard, so an unread rest of the body closes off the UI thread with the response (Slice 400)
			return HttpErrorClassifier.MessageFrom(await ReadBodyToEndAsync(body, cancel));
		}
		catch (Exception ex) when (ex is IOException or HttpRequestException or TimeoutException || StoreDownloadRun.IsStall(ex, callerCancel.IsCancellationRequested))
		{
			// no-fallback: an unreadable or stalled 400 body only means there is no server sentence (the general text shows); the caller reports the failure. A cancel by the caller still escapes.
			Debug.WriteLine($"Dino Reader could not read the store's 400 message: {ex.Message}");
			return null;
		}
	}

	// One read can return part of a body, so it is read to its end or to the cap (a 400 body is tiny; a longer one is cut and its message is then unknown).
	private static async Task<ReadOnlyMemory<byte>> ReadBodyToEndAsync(Stream body, CancellationToken cancel)
	{
		byte[] buffer = new byte[RefusalBodyBytes];
		int total = 0;
		while (total < buffer.Length)
		{
			int read = await body.ReadAsync(buffer.AsMemory(total), cancel);
			if (read == 0)
			{
				break;
			}

			total += read;
		}

		return buffer.AsMemory(0, total);
	}

	private static Task<GuardedResponse> GetGuardedAsync(string path, CancellationToken cancel) =>
		SendResendingAsync(withProof => RequestFor(path, withProof), cancel);

	// Slice 773 A2: a kept book's request carries the proof AND the kept header; after a 503 or 429 to such a request it is sent ONCE more with the header alone (the Worker serves that). The first response is disposed.
	private static async Task<GuardedResponse> SendResendingAsync(Func<bool, HttpRequestMessage> create, CancellationToken cancel, HttpClient? client = null)
	{
		HttpClient http = client ?? Http; // Slice 789 part E: only the list call passes the compressed client
		TimeSpan headerWait = StallGuardedRead.HeaderTimeout(StallTimeout);
		GuardedResponse first = await SendFollowingAsync(http, () => create(true), true, headerWait, cancel); // Slice 789 part D: a books address is followed to its story route in our own code
		if (!ShouldResend(first, cancel))
		{
			return first;
		}

		first.Dispose();
		return await SendFollowingAsync(http, () => create(false), false, headerWait, cancel);
	}

	private static bool ShouldResend(GuardedResponse response, CancellationToken cancel) =>
		!cancel.IsCancellationRequested && response.Message.RequestMessage is { } sent
		&& KeptFreeBooks.ShouldResendHeaderAlone((int)response.Message.StatusCode, sent.Headers.Contains(PurchaseProofs.HeaderName), sent.Headers.Contains(KeptFreeBooks.HeaderName));

	// Slice 346: a request for a sold book's files (package, audio pack, listening track) carries the store's purchase proof; every other request is the plain GET it always was.
	private static HttpRequestMessage RequestFor(string path, bool withProof = true)
	{
		Uri uri = Resolve(path);
		if (IsBooksUri(uri))
		{
			return BooksRequestFor(uri); // Slice 789 part D: no proof to a books address; the story address it redirects to gets it (SendFollowingAsync)
		}

		var request = new HttpRequestMessage(HttpMethod.Get, uri);
		Label.Apply(request); // Resolve above accepted only our own host; Apply checks it again
		KeptFreeBooks.FileHeaders headers = KeptFreeBooks.RequestHeaders(KeptFreeFor(uri), ProofFor(uri), withProof);
		if (headers.Proof is { } proof)
		{
			request.Headers.TryAddWithoutValidation(PurchaseProofs.HeaderName, proof);
		}

		if (headers.KeptFree)
		{
			request.Headers.TryAddWithoutValidation(KeptFreeBooks.HeaderName, KeptFreeBooks.HeaderValue); // Slice 773 A2: a kept free book's own files, never a print file; the proof (when held) goes first, the header covers a missing or refused one
		}

		return request;
	}

	private static volatile Func<Uri, bool> _keptFreeFor = _ => false;

	private static bool KeptFreeFor(Uri uri) => _keptFreeFor(uri);

	private static volatile Func<Uri, string?> _proofFor = _ => null;

	private static string? ProofFor(Uri uri) => _proofFor(uri);

	/// <summary>Makes <paramref name="client"/> the source of purchase proofs for every store request (called once at start-up, so the static pack fetcher can send them too).</summary>
	public static void InstallProofSource(StoreClient client)
	{
		_proofFor = client.ProofHeaderFor;
		_keptFreeFor = client.IsKeptRequest; // Slice 773: only our own store host reaches here, like the proof (Resolve rejects any other)
		_keptRefused = client.CountKeptRefused;
	}

	private static volatile Action<Uri> _keptRefused = _ => { };

	private bool IsKeptRequest(Uri uri) => StoreFileProof.IsKeptRequest(uri, KeptNow);

	private void CountKeptRefused(Uri uri)
	{
		if (StoreFileProof.BookIdOf(uri) is { } id)
		{
			sales.CountKept(id, null, KeptFreeDetail.Refused); // Slice 773 A4: a family our server turned away
		}
	}

	// Only the files of a book that the known listing says is sold. Slice 754 B: the listing is also the saved one (a row the shop shows while the list cannot load), and unknown settings count as sold.
	private string? ProofHeaderFor(Uri uri) =>
		StoreFileProof.HeaderFor(uri, ListedItem, sales.ConfigKnown, sales.Enabled, sales.Purchases.Snapshot.Proofs, sales.Purchases.StoreName);

	// Slice 754 B3: a download no longer waits for the settings, so while they are unknown the record counts the book as sold; "free" would be kept for good on a book the subscription opened.
	private void RecordUnlock(StoreItem item)
	{
		if (sales.SwitchKnownOn && BookAccess.IsSold(true, item) && HeldKept(item.Id)) // the answer decided before the fetch: the import has put the copy on the shelf by now
		{
			sales.CountKept(item.Id, item.Language, KeptFreeDetail.Download); // Slice 773 A4; the record stays Free: Merge never replaces it
		}

		sales.Purchases.Subscription.RecordUnlock(item.Id, BookAccess.UnlockAtDownload(sales.EnabledForOffer, item, sales.Purchases.Snapshot.Owned));
	}

	/// <summary>
	/// The books a background job (update check, shelf audio) may ask the store for (Slice 346): not sold, or owned. A sold book that is not owned, such as a copy kept from before the sale, is left out, so no
	/// request that would be refused is made and nothing on the shelf is touched.
	/// </summary>
	public IReadOnlyList<StoreItem> Fetchable(IEnumerable<StoreItem> items) => [.. items.Where(item => sales.MayUpdate(item, _shelfIds?.Contains(item.Id) == true))];

	/// <summary><see cref="Fetchable"/> after the listing's purchase read has finished (check7 #4), so a slow store setup does not make owned books look unowned for this run.</summary>
	public async Task<IReadOnlyList<StoreItem>> FetchableAsync(IEnumerable<StoreItem> items, CancellationToken cancel)
	{
		await SettlePurchasesAsync(cancel);
		await InstalledIdsAsync(); // Slice 773 A2: the shelf as it is now, for the kept answer of each listed book
		return Fetchable(items);
	}

	// Copies the body, giving up when it passes the cap or stalls: the stall timer is restarted after every chunk.
	private static async Task CopyCappedAsync(
		GuardedResponse guarded, Stream target, long cap, IProgress<double>? progress, CancellationTokenSource stall, CancellationToken cancel, Action<long, long?>? bytes = null)
	{
		long? total = guarded.Message.Content.Headers.ContentLength;
		StoreDownloadRun.ThrowIfOverCap(total, cap);

		await using Stream body = await guarded.OpenBodyAsync(StallTimeout, cancel);
		await StoreBodyReader.CopyAsync(body, cap, BufferBytes, (chunk, token) => WriteLocalAsync(target, chunk, token), done =>
		{
			stall.CancelAfter(StallTimeout);
			progress?.Report(total is > 0 ? (double)done / total.Value : 0);
			bytes?.Invoke(done, total);
		}, cancel);
	}

	private static async Task<string> ReadCappedTextAsync(GuardedResponse guarded, CancellationToken cancel)
	{
		await using Stream body = await guarded.OpenBodyAsync(StallTimeout, cancel);
		return await StoreListClient.ReadCappedTextAsync(guarded.Message.Content.Headers.ContentLength, body, KnownListing.MaxListBytes, cancel); // Slice 789 part E: after unpacking the length is absent (passes); the read counts the unpacked bytes against the cap
	}

	/// <summary>The absolute address of a server path. Only paths under <c>/api/stories</c> on the store's own host are accepted, so a
	/// list that named another host could not make the app fetch from it. Slice 806 D1: this is the one place every store request gets its address from, so every one carries this app's reader schema.</summary>
	public static Uri Resolve(string path)
	{
		var uri = new Uri(new Uri(BaseAddress), path);
		bool ownHost = uri.Host == new Uri(BaseAddress).Host && uri.Scheme == Uri.UriSchemeHttps;
		bool ownPath = uri.AbsolutePath == ListPath || uri.AbsolutePath.StartsWith(StoryPathPrefix, StringComparison.Ordinal) || IsBooksUri(uri); // Slice 789 part D: the books API, of the same host
		return ownHost && ownPath ? StoreSchema.On(uri) : throw new HttpRequestException("The address is not one of the store's.");
	}

	// Local file trouble (a full disk, say) is told apart from a network one, so it is never shown as "offline".
	private static FileStream CreateLocalFile(string path)
	{
		try
		{
			return File.Create(path);
		}
		catch (IOException ex)
		{
			throw new StoreStorageException(ex);
		}
	}

	private static async Task WriteLocalAsync(Stream target, ReadOnlyMemory<byte> bytes, CancellationToken cancel)
	{
		try
		{
			await target.WriteAsync(bytes, cancel);
		}
		catch (IOException ex)
		{
			throw new StoreStorageException(ex);
		}
	}

	// Each story keeps only its newest cover: the files of older versions are removed once a newer one is on disk.
	private static void PruneOldCovers(string id, string keep)
	{
		try
		{
			foreach (string old in Directory.EnumerateFiles(Path.GetDirectoryName(keep)!, $"{id}-*{CoverExtension}")) // the old name (-v<version>) and the date's (-d<date>)
			{
				if (!string.Equals(old, keep, StringComparison.Ordinal))
				{
					TryDelete(old);
				}
			}
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: housekeeping delete of old covers; nothing depends on it
			Debug.WriteLine($"Dino Reader could not prune old store covers: {ex.Message}");
		}
	}

	// Slice 273 part C: the store could not be reached, so the shelf shows what it had (one row per session; the sink never throws). Slice 460: a network failure carries its cause (timeout, no network, DNS, TLS, HTTP 5xx or 4xx);
	// a full disk, a bad package or a malformed listing means the store answered, so it is store_failed ("other", Slice 275). store_unreachable is no longer sent by this path; old builds and rows still use it.
	private void ReportFallback(Exception ex, string site, long asked) =>
		Fallbacks.ReportStore(FallbackArea.Store, ReasonOf(ex), FactsOf(ex, site, asked));

	private static string ReasonOf(Exception ex) => StoreListingRules.ReportReason(IsWorkerRefusal(ex), IsPurchaseNotValid(ex), IsUnreachable(ex), StoreCauses.Of(ex));

	// Slice 754 E1: which side failed, for what, with the status the server gave and how long it took. A phone that could not write the file is the app's own failure, not the server's.
	// The network is read now, while the call is failing: the list is counted when its retry run ends, and the phone may be online again by then.
	private static StoreCallFacts FactsOf(Exception ex, string site, long asked) => new(
		ex is StoreStorageException or UnauthorizedAccessException ? StoreCallSource.App : StoreCallSource.OurServer,
		site, (int?)(ex as HttpRequestException)?.StatusCode, ElapsedMs: MillisecondsSince(asked), Network: UsageCounter.NetworkKind());

	private static StoreListFailure FailureOf(Exception ex, string site, long asked) => new(ReasonOf(ex), FactsOf(ex, site, asked));

	private static int MillisecondsSince(long asked) => StoreCallFacts.Milliseconds(Stopwatch.GetElapsedTime(asked));

	private static readonly StoreCallFacts SavedListFailed = new(StoreCallSource.App, StoreCallSite.SavedList);

	// Slice 346 review #6: only the statuses the Worker answers as a refusal (400, 402, 403) are refusals; any other status on a StoreRefusedException is classed like every other failure.
	private static bool IsWorkerRefusal(Exception ex) =>
		ex is StoreRefusedException { StatusCode: System.Net.HttpStatusCode.BadRequest or System.Net.HttpStatusCode.PaymentRequired or System.Net.HttpStatusCode.Forbidden };

	// The one rule for "the store says this purchase is not valid": the Worker's 403 (Slice 357: the status is the code), used by the retry and by the reason reported.
	private static bool IsPurchaseNotValid(Exception ex) =>
		ex is StoreRefusedException { StatusCode: System.Net.HttpStatusCode.Forbidden };

	private static bool IsUnreachable(Exception ex) =>
		ex is HttpRequestException or TimeoutException or OperationCanceledException or IOException { InnerException: System.Net.Sockets.SocketException };

	private static bool IsNetworkFailure(Exception ex) =>
		ex is HttpRequestException or IOException or OperationCanceledException or TimeoutException or JsonException or StoreListFormatException
			or FormatException or InvalidDataException or SQLite.SQLiteException; // Slice 789 part D: also a full, locked or read-only book database (review s789d #2): the list the phone holds stays in view and the failure is the one store count of the load: a books answer that is no list, a half or empty one, a read that could not be written: the list the phone holds stays

	// Slice 453: only the live listing's own parse failure is marked, so the page can tell it from a local read that threw JsonException.
	private static IReadOnlyList<StoreItem> ParseListing(string json, out int skipped, out int languagesCut)
	{
		try
		{
			return StoreCatalog.Parse(json, out skipped, out languagesCut);
		}
		catch (JsonException ex)
		{
			// no-fallback: rethrown as a typed exception; ListAsync's catch reports the fallback
			throw new StoreListFormatException(ex);
		}
	}

	private static void TryDelete(string path)
	{
		try
		{
			File.Delete(path);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: housekeeping delete of a temp file; nothing depends on it
			Debug.WriteLine($"Dino Reader could not remove a store temp file: {ex.Message}");
		}
	}
}

/// <summary>The audio pack store's download, through the store client's guarded fetch (Slice 246 C2). Separate from <see cref="StoreClient"/> so the store client can own the pack store.</summary>
public sealed class StoreAudioPackFetcher : IAudioPackFetcher
{
	public Task FetchAsync(string url, string toPath, IProgress<long> bytesSoFar, CancellationToken cancel) => StoreClient.FetchPackAsync(url, toPath, bytesSoFar, cancel);

	public Task FetchAsync(string url, string toPath, IProgress<long> bytesSoFar, ResumeTally tally, CancellationToken cancel) => StoreClient.FetchPackAsync(url, toPath, bytesSoFar, cancel, tally);
}

/// <summary>Slice 739 B1: one file's resume bookkeeping for a run: what its attempts did (reported once) and the row's wait state, which is null for audio (the bar and the pack's own state show it).</summary>
internal sealed record ResumeContext(ResumeTally Tally);

/// <summary>Slice 739 B3: completes when the phone is back online (a connectivity change that reaches the internet), so a download waiting out its pause tries at once.</summary>
internal static class BackOnline
{
	public static async Task WaitAsync(CancellationToken cancel)
	{
		var online = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		void Changed(object? sender, ConnectivityChangedEventArgs e)
		{
			if (e.NetworkAccess == NetworkAccess.Internet)
			{
				online.TrySetResult();
			}
		}

		Connectivity.Current.ConnectivityChanged += Changed;
		try
		{
			using CancellationTokenRegistration registration = cancel.Register(() => online.TrySetCanceled(cancel));
			await online.Task;
		}
		finally
		{
			Connectivity.Current.ConnectivityChanged -= Changed;
		}
	}
}

/// <summary>
/// The Worker refused a book's files (Slice 346, reworked in Slice 357): 402 no proof, 403 the purchase is not valid, or a 400 with its message. The Worker sends the status alone for all but the 400, so a store that
/// cannot be asked is a plain 503 and never reaches here. Still an <see cref="HttpRequestException"/> with its status, so older catches keep working.
/// </summary>
public sealed class StoreRefusedException(System.Net.HttpStatusCode status, string? serverMessage) : HttpRequestException($"The store refused the book's files ({(int)status}).", null, status)
{
	/// <summary>The server's English sentence, only for a 400 and only when it sent one.</summary>
	public string? ServerMessage { get; } = serverMessage;

	/// <summary>True only when the store says the purchase is not valid (403): permanent for this book. Every other refusal is tried again later.</summary>
	public bool IsDefinitive => StatusCode == System.Net.HttpStatusCode.Forbidden;
}

/// <summary>A failure writing the store's own temp files, not reaching the server.</summary>
public sealed class StoreStorageException(Exception inner) : Exception(inner.Message, inner);

/// <summary>Result of a background package download (Slice 181): the cached file, or null with <see cref="NotFound"/> telling a 404 from a network failure.</summary>
public sealed record PackageFetch(string? File, bool NotFound, bool Gone = false, bool Refused = false);
