using System.Collections.Concurrent;
using DinoReader.Core;
using Microsoft.Maui.Networking;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>
/// The one owner of "get a side language's pre-made audio for every store book on the shelf" (Slice 262, Decisions in its slice file). A singleton, so a run started in Settings or at the end of the
/// intro goes on when the page is left. It keeps no queue: each run asks <see cref="ShelfAudioPlan"/> what the shelf still lacks (store listing, shelf ids, installed packs), then installs the
/// packs one at a time through <see cref="AudioPackStore"/> (the only writer of the pack folders; an atomic install, so a kill leaves nothing half-written and the next launch asks again).
/// Offline it waits for the connection; on any other network, mobile data included, it downloads (Slice 360, Decision 3: no Wi-Fi wait, no question). Each pack's tries are owned by <see cref="Repair"/>:
/// a failed or missing pack is tried again at most once an hour, and at once when its book is opened.
/// Cancel stops the rest, keeps the language and the packs already in, and is remembered so launch does not start it again; removing the language clears that.
/// </summary>
public sealed class ShelfAudioPacks
{
	private const string CancelledKey = "dino.shelfaudio.cancelled";
	private const int MaxListTriesOnline = 3;
	private static readonly TimeSpan OfflineRetry = TimeSpan.FromSeconds(15);
	private static readonly TimeSpan ResumeEvery = TimeSpan.FromMinutes(5);

	private readonly StoreClient _store;
	private readonly OpenedBookAudio _opened = new(); // the books opened in this launch and their own language: each asks for that language's pack too, for itself only (Slice 720 D2)
	private static readonly object _gate = new(); // static so WithoutCancelled can read under it (the class is a singleton); guards _book, _states, every Run's mutable fields, and the cancelled-language preference
	private readonly ShelfRunBook<Run> _book = new(); // Slice 556: at most one live run per language, and the Completion of the language's last retired run (a new run waits for it); every call under _gate
	private readonly Dictionary<string, ShelfAudioState> _states = [];
	private DateTimeOffset _lastResume = DateTimeOffset.MinValue;
	private string? _openedBook; // under _gate: the store book opened last, whose pack each run takes first (Slice 720)

	private const string InstalledKey = "dino.shelfaudio.installed";
	private const string InstalledFileName = InstalledKey + ".txt";

#if DEBUG || DINO_TEST_BOOKS
	/// <summary>Slice 434: languages <see cref="OffersBook"/> accepts with no audio pack installed; set only by the story-language test hook.</summary>
	internal static volatile string[] ForcedOfferedLanguages = [];
#endif
	private readonly InstalledShelfAudioKeeper _installed; // reads under _gate: the last scan of which (book, language) packs are on the phone; the one source both pages read (Slice 278 part B, reviews/s278b-design.md)
	private readonly ScanRequests _scanRequests = new();
	private readonly object _scanLock = new();
	private TaskCompletionSource _scanDone = new();

	private readonly IServiceProvider _services;
	private readonly FamilyRecordedBooks _recorded; // Slice 801: the store books the family recorded from the first to the last line; their door needs no store sound
	private readonly ConcurrentDictionary<string, Story> _shelfBooks = new(StringComparer.OrdinalIgnoreCase); // Slice 801: the shelf's own copy of each store book, as the shelf last asked for its cover
	private readonly StagedBookUpdates _staged;
	private readonly IBookTextSync _textSync; // Slice 313: brings a behind book's text up to date before its pack is planned (injected, so no start-up path can forget it)

	public ShelfAudioPacks(StoreClient store, IBookTextSync textSync, StagedBookUpdates staged, IServiceProvider services)
	{
		_services = services;
		_recorded = new FamilyRecordedBooks(IsWhollyRecordedAsync, work => _ = BackgroundWork.Run(FallbackArea.Library, () => Task.Run(work), FallbackReason.ShelfRebuildOther), RaiseChanged);
		_store = store;
		_textSync = textSync;
		_staged = staged;
		Repair = new PackRepair(RequestRepair, StillNeedsPack, _store.Fallbacks);
		staged.Swapped += (_, _) => TextChanged(); // a book's text was just swapped in: its pack is planned again, whichever path swapped it
		store.Packs.PacksChanged += () => BackgroundWork.Run(FallbackArea.Pack, RescanAsync, FallbackReason.PackSyncFailed); // a book download, a book update, a removal or the sweep changed the pack folders: the snapshot follows
		_installed = OpenInstalled(); // the last-known list, read at once, so a cold start shows it before the scan corrects it
		StoryLanguages.SidesSaved += StopRemoved; // a language that left the set stops its run and forgets its cancel
	}

	/// <summary>Slice 360: the owner of the pack repair state (tries, outcomes, the hourly tick); pages read it, never the disk.</summary>
	public PackRepair Repair { get; }

	// The tick, the network coming back and a book opening ask for the same pass the app return makes, past the throttle, with the scope that says what is due.
	private void RequestRepair(RepairScope scope) => ResumeWith(force: true, scope);

	/// <summary>
	/// Slice 313: a shelf book's newer text was just swapped in, so the pack made for it must be fetched now. A language with a live run is marked and planned again when that run ends (joining
	/// it would keep the old plan, which left this book out); any other language starts a quiet run at once, past the <see cref="ResumeEvery"/> throttle. A cancelled language stays cancelled.
	/// </summary>
	public void TextChanged()
	{
		StoryLanguageSet set = StoryLanguages.Current();
		// Every family language: one with no pack installed may be waiting for exactly this text (a behind book's pack that did not fit it, Slice 750 G). The plan itself finds nothing to fetch for a
		// language that needs nothing, and a cancelled language stays cancelled (Begin's start rule).
		IReadOnlyList<string> languages = _opened.RunLanguages(set.All, (id, own) => !set.All.Contains(own) && StillNeedsPack(id, own)); // an opened book's own language is planned again too

		foreach (string language in languages)
		{
			PlanAgain(language);
		}
	}

	private void PlanAgain(string code)
	{
		lock (_gate)
		{
			if (_book.MarkPlanAgain(code)) // read by End, under this same lock
			{
				return;
			}
		}

		Begin(code, visible: false, cancelled: false);
	}

	/// <summary>The languages the child's list offers on the shelf: the main one, and each with audio installed for at least one shelf book. Reads the snapshot only, never the disk.</summary>
	public IReadOnlyList<string> ShelfLanguages(StoryLanguageSet set)
	{
		lock (_gate)
		{
			return _installed.Current.ForShelf(set.All, set.Main);
		}
	}

	/// <summary>Slice 360, the expectation rule (<see cref="PackExpectation"/>): whether a pack is coming for this book in <paramref name="language"/>, from the known listing (this launch's, else the saved one) or, with none, from the book being a store book in a language other than its own. The page asks for the book it shows, so this is where a book counts as opened.</summary>
	public PackExpectationKind ExpectationFor(Story book, string language)
	{
		if (book.SourceId is not { } id)
		{
			return PackExpectationKind.NotExpected;
		}

		_opened.Opened(id, book.Language); // the book on the phone names its own language for the by-id check below
		return ExpectationFor(id, language);
	}

	// The one expectation, by book id: used by the page, the open-book trigger and the repair log's prune. Own language: the book on the phone, else its listing entry, else unknown (the main language then stands in).
	private PackExpectationKind ExpectationFor(string bookId, string language)
	{
		StoreItem? listed = _store.ListedItem(bookId);
		string? own = _opened.OwnLanguageOf(bookId) ?? listed?.Language;
		bool rejected = listed?.AudioIn(language) is { } pack && PackFitCheck.IsRejected(bookId, language, pack.Version);
		return PackExpectation.For(listed, _store.LiveListingRead, true, language, own, StoryLanguages.Current().Main, rejected);
	}

	/// <summary>
	/// Slice 801: a person's ask for a closed book's sound (a tap on its cover, the retry badge, a language change): the repair tries at once, and a remembered Cancel of that language is lifted, because the quiet runs
	/// skip a cancelled language and the book would otherwise stay closed for good.
	/// </summary>
	public void AskForSound(string id, string language)
	{
		Repair.OnBookOpened(id, [language], byPerson: true); // a retry tap right after an ask is not swallowed by the 30 s hold
		string key = BundledTranslations.Key(language);
		if (Marked().Any(cancelled => BundledTranslations.Key(cancelled) == key))
		{
			Start(language);
		}
	}

	/// <summary>Slice 801: a store list is in memory, so the door rule may be asked for the whole shelf without waiting for the saved list.</summary>
	public bool ListReadyNow => _store.ListReadyNow;

	/// <summary>Slice 801: the saved list is not in memory yet, or its load failed; the shelf reads it in the background and looks again.</summary>
	public bool ListStillToRead => _store.ListStillToRead;

	/// <summary>Slice 801: the language a book opens in: the child's pick when the phone holds the book's sound in it, else the main language. Reads the snapshot only.</summary>
	public string OpeningLanguage(Story book) => book.SourceId is { } id ? OpeningLanguage(id) : StoryLanguages.Current().Main;

	/// <summary>Slice 801: the same by the book's store id.</summary>
	public string OpeningLanguage(string id)
	{
		string main = StoryLanguages.Current().Main;
		string pick = StoryLanguages.Pick();
		return OffersBook(pick, main, id) ? pick : main;
	}

	/// <summary>Slice 801 (analytics): how many of the family's languages have this book's sound on the phone. Reads the snapshot only.</summary>
	public int PackLanguagesOnPhone(Story book) =>
		book.SourceId is { } id ? StoryLanguages.Current().All.Select(BundledTranslations.Key).Distinct().Count(language => HasPack(language, id)) : 0;

	/// <summary>Slice 360: the family languages and the book's own (Slice 720 D2; cancelled ones left out) in which this store book's pack is expected and not on the phone, read from the pack folders (a few small folder listings). Opening the book tries these at once.</summary>
	public IReadOnlyList<string> MissingExpectedLanguages(Story book)
	{
		if (book.SourceId is not { } id)
		{
			return [];
		}

		IReadOnlyList<string> cancelled = Marked();
		return [.. OpenedBookAudio.LanguagesOf(StoryLanguages.Current().All, book.Language).Where(language => !cancelled.Contains(language) && ExpectationFor(book, language) == PackExpectationKind.Expected && PackIsMissing(id, language))];
	}

	// Missing: nothing installed, or (with a known listing naming the pack) an older version than the listed one.
	private bool PackIsMissing(string bookId, string language)
	{
		string key = BundledTranslations.Key(language);
		int? have = _store.Packs.InstalledVersion(bookId, key);
		AudioPackInfo? listedPack = _store.ListedItem(bookId)?.AudioIn(key);
		return ShelfPackMissing.IsMissing(have, listedPack?.Version);
	}

	// The repair log keeps an entry only while the one expectation rule still wants the pack: the language is in the family set or the opened book's own, and not cancelled, a pack is expected and the phone does not hold it.
	private bool StillNeedsPack(string bookId, string language)
	{
		string key = BundledTranslations.Key(language);
		bool asked = _opened.AsksFor(bookId, key) || StoryLanguages.Current().All.Any(candidate => BundledTranslations.Key(candidate) == key);
		return asked && !Marked().Any(cancelled => BundledTranslations.Key(cancelled) == key)
			&& ExpectationFor(bookId, language) == PackExpectationKind.Expected
			&& PackIsMissing(bookId, language);
	}

	/// <summary>Whether this book's audio is on the phone in <paramref name="language"/> (the main language only when it is installed too). Reads the snapshot only, never the disk.</summary>
	public bool HasPack(string language, string bookId)
	{
		lock (_gate)
		{
			return _installed.Current.HasPack(language, bookId);
		}
	}

	/// <summary>Whether a book can be read in a language: the main one always, otherwise when that book's audio is installed. Reads the snapshot only, never the disk.</summary>
	public bool OffersBook(string language, string main, string? bookId)
	{
#if DEBUG || DINO_TEST_BOOKS
		if (ForcedOfferedLanguages.Contains(language))
		{
			return true; // Slice 434: the offline VM holds no audio packs, so the store-shot hook makes these languages readable (the translated text only)
		}
#endif
		lock (_gate)
		{
			return _installed.Current.OffersBook(language, main, bookId);
		}
	}

	/// <summary>
	/// Scans the pack folders for the shelf books off the UI thread and replaces the snapshot (saving it); <see cref="Changed"/> fires on the main thread when it differs. Called at start, after
	/// every pack installed here, when the language set changes and when the shelf list changes. The newest scan wins.
	/// </summary>
	public Task RescanAsync()
	{
		TaskCompletionSource done;
		bool startLoop;
		lock (_scanLock)
		{
			startLoop = _scanRequests.Request();
			if (startLoop)
			{
				_scanDone = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
			}

			done = _scanDone;
		}

		if (startLoop)
		{
			BackgroundWork.Run(FallbackArea.Pack, () => Task.Run(() => ScanLoopAsync(done)), FallbackReason.PackSyncFailed);
		}

		return done.Task; // completes when the scan that includes this request has finished
	}

	// Single-flight: one scan at a time; a request during a scan reruns once after it (ScanRequests).
	private async Task ScanLoopAsync(TaskCompletionSource done)
	{
		try
		{
			while (_scanRequests.TakeNext())
			{
				await ScanGuardedAsync();
			}
		}
		finally
		{
			done.TrySetResult();
		}
	}

	// Any throw in one scan (disk, Preferences, Serialize, a listener) must not leave the loop, or ScanRequests stays running and no scan ever starts again.
	private async Task ScanGuardedAsync()
	{
		try
		{
			await ScanOnceAsync();
		}
		catch (Exception ex)
		{
			// the last good snapshot stays; the next request scans again
			AudioPackLog.Write($"installed audio scan failed ({ex.GetType().Name})");
			_store.Fallbacks.Report(FallbackArea.Pack, FallbackReason.PackSyncFailed);
		}
	}

	private async Task ScanOnceAsync()
	{
		ISet<string> ids = await _store.InstalledIdsAsync();
		if (_opened.Forget(ids.Contains) > 0)
		{
			AudioPackLog.Write("shelf audio: opened book(s) no longer on the shelf forgotten, they ask for no pack"); // a removed book keeps no run asking for its own language (Slice 750 G)
		}

		IReadOnlyList<string> languages = StoryLanguages.Current().All;
		AudioPackStore packs = _store.Packs;
		InstalledShelfAudio found = await Task.Run(() => ScanInstalled(packs, ids, languages));

		_installed.Apply(found); // takes the list, saves it, tells the pages; a failed save still tells them and throws to ScanGuardedAsync, which reports it once
	}

	// Slice 797: Windows keeps the list in a file (one preference value there holds at most 8 KB); Android and iOS keep the preference. A list that cannot be read is unknown, not empty: the first scan saves it.
	private InstalledShelfAudioKeeper OpenInstalled()
	{
		InstalledShelfAudioFile? file = OperatingSystem.IsWindows()
			? new InstalledShelfAudioFile(Path.Combine(FileSystem.AppDataDirectory, InstalledFileName), ReadOldInstalled, () => Preferences.Default.Remove(InstalledKey))
			: null;
		Func<InstalledShelfAudio> read = file is null ? () => InstalledShelfAudio.Parse(ReadOldInstalled()) : file.Read;
		Action<InstalledShelfAudio> save = file is null ? list => Preferences.Default.Set(InstalledKey, list.Serialize()) : file.Write;
		InstalledShelfAudio? loaded = InstalledShelfAudioKeeper.TryRead(read, ex =>
		{
			AudioPackLog.Write($"installed audio list not readable ({ex.GetType().Name}), taken as unknown until the first scan");
			_store.Fallbacks.Report(FallbackArea.Pack, FallbackReason.PackSyncFailed);
		});
		return new InstalledShelfAudioKeeper(loaded, save, RaiseChanged, _gate);
	}

	private static string? ReadOldInstalled() => Preferences.Default.Get(InstalledKey, (string?)null);

	// The family's languages, then any other installed one (an opened book's own, Slice 720 D2): without it the page would wait for ever for a pack that is in.
	private static InstalledShelfAudio ScanInstalled(AudioPackStore packs, IEnumerable<string> bookIds, IReadOnlyList<string> languages) =>
		new(bookIds.SelectMany(id => languages.Where(language => packs.InstalledVersion(id, BundledTranslations.Key(language)) is not null).Union(packs.InstalledLanguages(id)).Select(language => (language, id))));

	/// <summary>Raised on the main thread whenever a state changes (a run starts, a book is done, a wait begins or ends).</summary>
	public event EventHandler? Changed;

	/// <summary>Slice 720 C1: what a read of <paramref name="book"/> (a store book with the id <paramref name="id"/>) should know about its pack before it starts. The order matters, see <see cref="PackWaitLook"/>.</summary>
	public PackWaitLook WaitLook(Story book, string id, string language)
	{
		string key = BundledTranslations.Key(language);
		bool expected = ExpectationFor(book, language) == PackExpectationKind.Expected;
		int? percent = _store.Packs.PercentOnItsWay(id, key);
		bool onItsWay = percent is not null || RunBrings(language, id, expected);
		bool installed = _store.Packs.InstalledVersion(id, key) is not null;
		bool online = Repair.ViewOf(id, language, null, PackExpectationKind.Expected, installed: false).Kind != PackSoundKind.NoInternet;
		return new PackWaitLook($"{id}/{key}", onItsWay, installed, expected, online, percent ?? 0, DoorOf(book, language, installed).Reason);
	}

	/// <summary>
	/// Slice 801: the one door rule (<see cref="BookDoor"/>) for a shelf book in a reading language, from what the shelf already knows: the list in memory, the installed-packs snapshot, the repair log and the network flag. It reads no file
	/// and asks no server, so the shelf may ask it for every tile. <paramref name="soundOnPhone"/> is given by a caller that has just looked at the disk.
	/// </summary>
	public BookDoorAnswer DoorOf(Story book, string language, bool? soundOnPhone = null) =>
		book.SourceId is { } id ? DoorOfBook(id, book, language, soundOnPhone) : BookDoorAnswer.Open; // an own or imported book has no store sound

	/// <summary>Slice 801: whether the door keeps the book closed in the language it opens in. It only asks: nothing is fetched and no Cancel is lifted.</summary>
	public bool IsClosed(Story book) => DoorOf(book, OpeningLanguage(book)).Reason is not null;

	/// <summary>Slice 801: the closed cover of a shelf book; the book is remembered, so its cover and a tap on it, which know the store id only, get the same answer.</summary>
	public (BookDoorReason Reason, ArrivingBook Cover)? ClosedCoverOf(Story book)
	{
		if (book.SourceId is not { } id)
		{
			return null;
		}

		_shelfBooks[id] = book;
		return ClosedCoverOf(id);
	}

	/// <summary>Slice 801: the dark cover a closed shelf book wears (its reason and how far its sound is), or null when its door is open. With no list entry known it is drawn from the book on the phone.</summary>
	public (BookDoorReason Reason, ArrivingBook Cover)? ClosedCoverOf(string id)
	{
		if (!_store.ListReadyNow)
		{
			return null; // the shelf never waits for the saved list: a cover is drawn closed once the list is in memory (the shelf is checked again then)
		}

		string language = OpeningLanguage(id);
		Story? book = _shelfBooks.GetValueOrDefault(id);
		if (DoorOfBook(id, book, language, null).Reason is not { } reason || (_store.ListedItem(id) ?? (book is null ? null : ShelfArrivals.StandIn(book))) is not { } item)
		{
			return null;
		}

		int percent = _store.Packs.PercentOnItsWay(id, BundledTranslations.Key(language)) ?? Repair.PercentOf(id, language) ?? 0; // the try's own percent covers the moment between the install and the rescan
		return (reason, ShelfArrivals.ClosedCover(item, DrawnReason(id, language, reason), percent));
	}

	// Slice 801: a failed book tried now, or asked for and waiting its turn, is drawn as coming: no retry badge, and it brightens (BookDoor.Drawn).
	private BookDoorReason DrawnReason(string id, string language, BookDoorReason reason) =>
		reason != BookDoorReason.Failed
			? reason
			: BookDoor.Drawn(reason, Repair.PercentOf(id, language) is not null, RunBrings(language, id, ExpectationFor(id, language) == PackExpectationKind.Expected), HasNetwork(id, language));

	private bool HasNetwork(string id, string language) => Repair.ViewOf(id, language, null, PackExpectationKind.Expected, installed: false).Kind != PackSoundKind.NoInternet;

	private BookDoorAnswer DoorOfBook(string id, Story? book, string language, bool? soundOnPhone)
	{
		string key = BundledTranslations.Key(language);
		StoreItem? listed = _store.ListedItem(id);
		bool listKnown = listed is not null || _store.LiveListingRead || _store.HasKnownListing;
		bool listRead = _store.ListReadFor(key);
		bool ownLanguage = BookDoor.OwnLanguageReads(_opened.OwnLanguageOf(id) ?? book?.Language ?? listed?.Language, language, listed, listKnown, listRead);
		bool recorded = book is not null && _recorded.IsWhole(book, language);
		bool onPhone = soundOnPhone ?? HasPack(language, id);
		bool rejected = listed?.AudioIn(language) is { } pack && PackFitCheck.IsRejected(id, key, pack.Version);
		bool failed = Repair.EntryOf(id, language)?.LastOutcome is PackOutcome.Failed or PackOutcome.Missing404;
		return BookDoor.Of(new BookDoorLook(true, recorded, onPhone || ownLanguage, listKnown, listed, key, rejected, failed, HasNetwork(id, language), listRead));
	}

	// Slice 801: whether every line of a store book is a family recording in this language, counted as the Record screen counts them, in the background.
	private async Task<bool> IsWhollyRecordedAsync(Story story, string language)
	{
		RecordBook source = RecordSplitBook.Of(story);
		if (await RecordBooks.InAsync(_services, story, source, language, CancellationToken.None) is not { } book)
		{
			return false; // the words of that language could not be made, so nobody can say that all are recorded
		}

		RecordProgress pages = RecordBooks.Progress(story, book, [], RecordMode.WholePage, language);
		RecordProgress lines = RecordBooks.LinesProgress(story, RecordBooks.AllLines(story, book, language));
		bool whole = IsAll(pages) || IsAll(lines);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[BookDoor] recorded id={story.SourceId} language={language} whole={whole}");
#endif
		return whole;
	}

	private static bool IsAll(RecordProgress progress) => progress.Total > 0 && progress.Done == progress.Total;

	// A run still has to fetch the book, is working out its list, or was asked for it and owes a follow-up (the Core's one answer).
	private bool RunBrings(string language, string bookId, bool expected)
	{
		lock (_gate)
		{
			return _book.IsOnItsWay(language, bookId, expected);
		}
	}

	/// <summary>Slice 720: the book just opened: every run takes its pack before the others it has not started. A download already running goes on.</summary>
	public void Prefer(string bookId)
	{
		lock (_gate)
		{
			_openedBook = bookId;
		}
	}

	/// <summary>Where <paramref name="language"/>'s shelf audio stands. Cancelled when the grown-up stopped it and it has not been started again.</summary>
	public ShelfAudioState StateOf(string language)
	{
		string code = UiLanguage.Resolve(language);
		lock (_gate)
		{
			if (_states.TryGetValue(code, out ShelfAudioState? state))
			{
				return state;
			}
		}

		return IsMarkedCancelled(code) ? new ShelfAudioState(ShelfAudioPhase.Cancelled) : ShelfAudioState.Idle;
	}

	/// <summary>
	/// Starts the fetch for a language the grown-up just added (or re-added): clears its cancel mark and shows the card at once. Does nothing when the language is not in the set (the main
	/// language counts, Slice 267 rule). A run already going for the language is never replaced: it becomes visible.
	/// </summary>
	public void Start(string language) =>
		Begin(UiLanguage.Resolve(language), visible: true, cancelled: false);

	/// <summary>
	/// At launch and when the app returns: carries on the languages that still lack packs the store has, without showing a card until there is something to fetch.
	/// A cancelled language is left alone. Checked at most every few minutes unless <paramref name="force"/>.
	/// </summary>
	public void Resume(bool force = false) => ResumeWith(force, RepairScope.Ordinary);

	// Launch, app return, the hourly tick, the network coming back and a book opening all come through here; the scope says which tries are due beyond the ordinary ones (PackRepair).
	private void ResumeWith(bool force, RepairScope scope)
	{
		BackgroundWork.Run(FallbackArea.Pack, RescanAsync, FallbackReason.PackSyncFailed); // start and every return to the app: a pack changed meanwhile shows in the child's list
		lock (_gate)
		{
			if (!force && DateTimeOffset.UtcNow - _lastResume < ResumeEvery)
			{
				return;
			}

			_lastResume = DateTimeOffset.UtcNow;
		}

		IReadOnlyList<string> cancelled = Marked(); // read once for the whole pass
		foreach (string language in _opened.RunLanguages(StoryLanguages.Current().All, StillNeedsPack)) // the main language counts like the story languages (Slice 267 rule); an opened book's own language too, until its pack is in (Slice 720 D2)
		{
			Begin(language, visible: false, cancelled.Contains(language), scope);
		}
	}

	/// <summary>Cancel on the card: the rest is not fetched, the language and the packs already in stay, and launch does not start it again.</summary>
	public void Cancel(string language)
	{
		string code = UiLanguage.Resolve(language);
		SetMarked(code, true);
		Stop(code, new ShelfAudioState(ShelfAudioPhase.Cancelled));
		AudioPackLog.Write($"shelf audio {code}: cancelled by the grown-up");
	}

	// The one entry for every start. One run per language: a language with a live run joins it (Join), it never starts a second or drops the first.
	private void Begin(string code, bool visible, bool cancelled, RepairScope? scope = null)
	{
		if (visible)
		{
			SetMarked(code, false); // an added (or re-added) language starts again, even after a Cancel
			scope = RepairScope.Everything.Merge(scope); // a grown-up's own action: every missing pack is due at once, ignoring the hour (Slice 360 Design)
		}

		if (visible && TryReplaceOpenedOnly(code, scope))
		{
			return;
		}

		ShelfRunBegin<Run> begun;
		lock (_gate)
		{
			// The start decision and the registering of the run are one step: a Cancel or a removal landing meanwhile either comes before it (and is seen here) or retires the run made here.
			begun = _book.Begin(code, visible, MayRun(code, visible, cancelled), previous => NewRun(code, visible, previous, null));
			if (begun.Kind == ShelfRunBeginKind.Joined)
			{
				Join(begun.Run!, scope);
			}
			else if (begun.Kind == ShelfRunBeginKind.Started)
			{
				begun.Run!.Scope = begun.Run.Scope.Merge(scope);
			}
		}

		if (begun.Kind == ShelfRunBeginKind.Skipped)
		{
			return;
		}

		if (begun.Kind == ShelfRunBeginKind.Joined)
		{
			PublishVisible(code);
			return;
		}

		Launch(begun.Run!);
	}

	// Call under _gate. A run for a language outside the family set serves the opened books only (Slice 750 G): a save of the story languages never restarts it.
	private Run NewRun(string code, bool visible, Task previous, RepairScope? scope) =>
		new(code, visible, previous) { Scope = scope ?? RepairScope.Ordinary, OpenedOnly = !StoryLanguages.Current().All.Contains(code) };

	// The grown-up ticked a language again while its quiet run still fetches for the opened books only: joining that run would show a card for those books, a gap, then a second card for the rest. The run is
	// replaced in one step by a visible one that plans the whole shelf (Slice 750 G; one step under the lock, so a waiting read never finds the language without a run).
	private bool TryReplaceOpenedOnly(string code, RepairScope? scope)
	{
		Run? stopped;
		Run? next;
		lock (_gate)
		{
			if (!_book.TryGet(code, out Run? live) || !live!.OpenedOnly || !StoryLanguages.Current().All.Contains(code))
			{
				return false;
			}

			(stopped, next) = _book.Restart(code, MayRun(code, visible: true, cancelled: false), (old, previous) => NewRun(code, true, previous, (old?.Scope ?? RepairScope.Ordinary).Merge(scope)));
			_states.Remove(code);
		}

		AudioPackLog.Write($"shelf audio {code}: ticked again while it fetched for the opened books only, run replaced by one for the whole shelf");
		stopped?.Cts.Cancel(); // outside the lock, as in Stop
		RaiseChanged();
		if (next is not null)
		{
			Launch(next);
		}

		return true;
	}

	// Call under _gate: whether a run in this language may live, for every start and for the follow-up of a run. A language of the family set, or (quietly) one an opened book is written in
	// (Slice 720 D2), gets one, unless the start rule skips it (a remembered Cancel).
	private bool MayRun(string code, bool visible, bool cancelled)
	{
		bool markedCancelled = !visible && (cancelled || Marked().Contains(code));
		bool wanted = StoryLanguages.Current().All.Contains(code) || (!visible && _opened.AnyAsksFor(code));
		return wanted && ShelfAudioStart.Decide(markedCancelled, visible) != ShelfAudioStartDecision.Skip;
	}

	// Starts a run the book has registered.
	private void Launch(Run run)
	{
		AudioPackLog.Write($"shelf audio {run.Code}: run starts ({(run.Visible ? "added" : "launch")})");
		BackgroundWork.Run(FallbackArea.Pack, () => Task.Run(() => RunAsync(run)), FallbackReason.PackSyncFailed);
		PublishVisible(run.Code);
	}

	// Call under _gate. (The quiet run's turn to visible is the book's.) A scope that asks for more than the ordinary pass (a book just opened, the network back) is planned again when this run ends:
	// the live run may already have left that pack out as not due. Until then the book keeps what was asked for, so a read waits for it (Slice 720).
	private void Join(Run run, RepairScope? scope)
	{
		if (scope is { NetworkBack: true } or { ForceBooks.Count: > 0 } or { ForceAll: true })
		{
			run.Scope = run.Scope.Merge(scope);
			run.Again = run.Again.Merge(scope);
			_book.Ask(run.Code, scope.NetworkBack || scope.ForceAll ? null : scope.ForceBooks);
			run.Wake(); // Slice 720: a run waiting to try the store again tries now
		}
	}

	// A visible run shows its current state at once (Preparing before anything else), so the card with Cancel is there before the voice and the listing are done.
	private void PublishVisible(string code)
	{
		lock (_gate)
		{
			if (!_book.TryGet(code, out Run? run) || !run!.Visible || run.Ended)
			{
				return;
			}

			run.Published = true;
			_states[code] = run.State; // read and written in one step: a state the run published meanwhile is never overwritten by a stale one
		}

		RaiseChanged();
	}

	private void StopRemoved(StoryLanguageSet set)
	{
		BackgroundWork.Run(FallbackArea.Pack, RescanAsync, FallbackReason.PackSyncFailed); // the language set changed: the child's list follows it
		IReadOnlyList<string> left;
		lock (_gate)
		{
			string[] known = [.. _states.Keys.Concat(_book.LiveCodes).Concat(Marked()).Distinct()]; // a persisted Cancel mark counts too: it can outlive any run or state (a restart)
			left = OpenedBookAudio.LeftFamily(set.All, known);
		}

		foreach (string code in left)
		{
			SetMarked(code, false);
			DropRun(code);
		}
	}

	// What a save does with the run of a language that left the family set (Slice 750 G). The decision (the Core's <see cref="OpenedBookAudio.ActionFor"/>) and the act are one step under the lock, so a run that began
	// meanwhile is judged as it is, never from an earlier snapshot. A language an opened book is written in is never left without a run (the restart is one step, a waiting read finds a run at every look).
	private void DropRun(string code)
	{
		Run? stopped = null;
		Run? next = null;
		ShelfDropAction action;
		lock (_gate)
		{
			bool live = _book.TryGet(code, out Run? run);
			action = _opened.ActionFor(code, live, live && run!.OpenedOnly);
			if (action == ShelfDropAction.Restart)
			{
				(stopped, next) = _book.Restart(code, MayRun(code, visible: false, cancelled: false), (old, previous) => NewRun(code, false, previous, old?.Scope)); // the stopped run's scope, so a book just opened stays due
				_states.Remove(code);
			}
			else if (action == ShelfDropAction.Stop)
			{
				stopped = live && _book.Retire(run!) ? run : null;
				_states.Remove(code);
			}
		}

		string log = action switch
		{
			ShelfDropAction.Keep => "not a family language, its run for the opened books goes on",
			ShelfDropAction.Restart => "not a family language, run restarted for the opened books only",
			_ => "language removed, run stopped, packs kept",
		};
		AudioPackLog.Write($"shelf audio {code}: {log}");
		if (action == ShelfDropAction.Keep)
		{
			return;
		}

		stopped?.Cts.Cancel(); // outside the lock: continuations of the awaited wait may run inline on this thread and take _gate
		RaiseChanged();
		if (next is not null)
		{
			Launch(next);
		}
	}

	// A null state forgets the language's entry altogether. The run (if any) is retired and the state replaced in one step, so no later update of that run can overwrite it.
	private void Stop(string code, ShelfAudioState? state)
	{
		Run? retired = null;
		lock (_gate)
		{
			if (_book.TryGet(code, out Run? run))
			{
				retired = _book.Retire(run!) ? run : null;
			}

			if (state is null)
			{
				_states.Remove(code);
			}
			else
			{
				_states[code] = state;
			}
		}

		retired?.Cts.Cancel(); // outside the lock: continuations of the awaited wait may run inline on this thread and take _gate
		RaiseChanged();
	}

	private async Task RunAsync(Run run)
	{
		string code = run.Code;
		try
		{
			CancellationToken cancel = run.Token;
			await run.Previous.WaitAsync(cancel); // a re-add waits for the run it replaced to finish unwinding
			ShelfAudioWork? work = await PlanAsync(run, cancel);
			MarkPlanned(run, work);
			if (work is not null)
			{
				using (BookDownloadSignal.Shared.Begin()) // Slice 656c: books go first, the music queue pauses while a shelf book's audio downloads
				{
					await FetchAllAsync(run, work, cancel);
				}
			}
		}
		catch (OperationCanceledException)
		{
			// no-fallback: cancelled by the app or the language change; the next launch or return to the app plans the run again
			AudioPackLog.Write($"shelf audio {code}: run ended by cancel");
		}
		catch (Exception ex)
		{
			AudioPackLog.Write($"shelf audio {code}: run failed, will try at the next launch or return to the app ({ex.GetType().Name})");
			_store.Fallbacks.Report(FallbackArea.Pack, FallbackReason.PackSyncFailed);
		}
		finally
		{
			// The run's Cts is never disposed: it has no timer or wait handle to release, so the GC frees it, and a Cancel that
			// arrives after the run ended then stays harmless (no ObjectDisposedException).
			run.Completion.TrySetResult(); // first: the packs are no longer touched, and a follow-up waits for this
			if (End(run) is { } next)
			{
				Launch(next); // in the finally: a follow-up the book holds is always started
			}
		}
	}

	// Slice 360: from here the run's Pending list says which books it fetches (both in one step, so a book is never in neither), so the page no longer treats every book as maybe-covered.
	private void MarkPlanned(Run run, ShelfAudioWork? work)
	{
		lock (_gate)
		{
			run.Pending.UnionWith(work?.Needed.Select(pick => pick.Item.Id) ?? []);
			run.Planned = true;
		}
	}

	// Only if the run was not already retired by a Cancel or a removal (they replaced the state themselves). Returns the follow-up that a joining request or a text swapped in (Slice 313) asked for,
	// registered in the same step (Slice 720) so a waiting read never finds no run between the two; one request, one extra run.
	private Run? End(Run run)
	{
		Run? next;
		lock (_gate)
		{
			// The run leaves the book first and the start rule is asked after it (Slice 750 G): a rule that throws can then never leave an ended run registered, with asks that no run answers.
			// The follow-up's scope is only what the joining requests asked for, never the first run's own scope (that would try its packs twice).
			(ShelfRunEnd ended, next) = _book.EndAndFollow(run, MayFollow(run.Code), previous => NewRun(run.Code, false, previous, run.Again));
			if (!ended.Retired)
			{
				return null;
			}

			if (ended.Published) // a quiet run that never showed anything leaves the earlier visible state (its "no audio" and "failed" lines) alone
			{
				_states[run.Code] = ShelfRunBook<Run>.StateAfterEnd(run.State);
			}
		}

		run.Cts.Cancel(); // outside the lock; safe on a finished run (the source is never disposed)
		RaiseChanged(); // Slice 801: also after a quiet run that showed nothing: a book it was asked for and never tried is drawn as failed again, never left as coming
		return next;
	}

	// Call under _gate. A follow-up that cannot be decided (the preferences could not be read) is not made: it is reported, and the next launch or return to the app plans again.
	private Func<bool> MayFollow(string code) => () =>
	{
		try
		{
			return MayRun(code, visible: false, cancelled: false);
		}
		catch (Exception ex)
		{
			AudioPackLog.Write($"shelf audio {code}: could not decide on the follow-up run, will plan at the next launch or return to the app ({ex.GetType().Name})");
			_store.Fallbacks.Report(FallbackArea.Pack, FallbackReason.PackSyncFailed);
			return false;
		}
	};

	// Publishes a state of the run: dropped once the run was cancelled or ended, so a late update never brings back a card the grown-up cancelled.
	private bool Publish(Run run, ShelfAudioState state)
	{
		lock (_gate)
		{
			if (!ShelfRunBook<Run>.TryPublish(run, state))
			{
				return false;
			}

			_states[run.Code] = state;
		}

		RaiseChanged();
		return true;
	}

	// A failed listing while offline waits for the connection (a visible run says so, a launch check stays quiet); while online it is tried a few times, then given up until the next launch or return to the app.
	private async Task<ShelfAudioWork?> PlanAsync(Run run, CancellationToken cancel)
	{
		string code = run.Code;
		int onlineFailures = 0;
		for (int attempt = 0; ; attempt++)
		{
			StoreListing listing = await _store.ListAsync(cancel);
			if (listing.Status == StoreLoadStatus.Ok)
			{
				ISet<string> shelf = _opened.ShelfFor(code, StoryLanguages.Current().All, await _store.InstalledIdsAsync());
				IReadOnlyList<StoreItem> fetchable = await _store.FetchableAsync(listing.Items, cancel); // Slice 346: a sold book the store account does not own gets no audio request (it would be refused); the shelf copy is never touched
				ISet<string>? textBehind = await TextBehindAsync(fetchable, cancel);
				ShelfAudioWork planned = ShelfAudioPlan.For(fetchable, shelf, code, _store.Packs.InstalledVersion, LanguageChoice.Current(), textBehind, (id, version) => PackFitCheck.IsRejected(id, code, version));
				return OnlyDue(run, planned);
			}

			bool online = IsOnline();
			if (online && ++onlineFailures >= MaxListTriesOnline)
			{
				AudioPackLog.Write($"shelf audio {code}: the store listing failed {onlineFailures} times while online, gives up until the next launch or return to the app");
				NoteListingFailed(run);
				return null;
			}

			if (!online && IsVisible(run))
			{
				Publish(run, new ShelfAudioState(ShelfAudioPhase.WaitingForInternet));
			}

			AudioPackLog.Write($"shelf audio {code}: the store cannot be reached ({(online ? "online" : "offline")}), tries again");
			await run.NapAsync(ShelfAudioBackoff.Delay(attempt), cancel); // a book just opened wakes it (Join)
			await WaitForOnlineAsync(cancel);
		}
	}

	// Slice 360: a pack that was tried less than an hour ago and failed is not tried again by this pass (PackRepairDue). A book just opened, and a pack whose listed version is new, are due at once.
	private ShelfAudioWork OnlyDue(Run run, ShelfAudioWork planned)
	{
		RepairScope scope;
		lock (_gate)
		{
			scope = run.Scope;
		}

		List<ShelfAudioPick> due = [.. planned.Needed.Where(pick => Repair.IsDue(pick.Item.Id, run.Code, pick.Pack.Version, scope.IsForced(pick.Item.Id), scope.NetworkBack))];
		return planned with { Needed = due };
	}

	// A run that gave up reading the listing while online never reached the books just opened: each such book's pack in this language is recorded Failed, so the page says "will try again soon" and the tick retries.
	private void NoteListingFailed(Run run)
	{
		IReadOnlyCollection<string> forced;
		lock (_gate)
		{
			forced = run.Scope.ForceBooks ?? [];
		}

		foreach (string bookId in forced.Where(book => StillNeedsPack(book, run.Code)))
		{
			Repair.NoteListingFailed(bookId, run.Code);
		}
	}

	// Slice 313: the text comes first. A text sync that fails for any reason other than the cancel leaves the plan as it was before (no book held back): audio is optional and never blocks the run.
	// The text's downloads go on any network, like the packs' (Slice 360, Decision 3).
	// Null (not an empty set) when the check failed: an empty set says the text is current, and the plan treats the two differently for a pack already found not to fit.
	private async Task<ISet<string>?> TextBehindAsync(IReadOnlyList<StoreItem> items, CancellationToken cancel)
	{
		try
		{
			ISet<string> behind = await _textSync.SyncTextAsync(items, _ => Task.CompletedTask, cancel);
			if (behind.Count > 0)
			{
				AudioPackLog.Write($"shelf audio: {behind.Count} book(s) have older text than the store, their text is brought up to date and a pack is fetched only when none is installed, and kept only if it fits: {BookTextCurrency.NameBehind(behind, items.Select(i => new StoreBookVersion(i.Id, i.Version)), StarterStories.RecordedVersion)}");
			}

			return behind;
		}
		catch (Exception ex) when (ex is not OperationCanceledException || !cancel.IsCancellationRequested)
		{
			AudioPackLog.Write($"shelf audio: the book text check failed, packs planned without it: {ex.Message}");
			_store.Fallbacks.Report(Sirous.Reading.Application.Usage.FallbackArea.Store, Sirous.Reading.Application.Usage.FallbackReason.UpdateCheckFailed);
			return null;
		}
	}

	private async Task FetchAllAsync(Run run, ShelfAudioWork work, CancellationToken cancel)
	{
		string code = run.Code;
		int total = work.Needed.Count;
		var noAudio = work.NoAudioTitles.ToList();
		if (total == 0)
		{
			AudioPackLog.Write($"shelf audio {code}: nothing to fetch ({noAudio.Count} book(s) without a pack)");
			Publish(run, ShelfAudioState.Idle with { NoAudioTitles = [.. noAudio] }); // this run's own result, quiet or not: nothing of an earlier run's lines stays
			return;
		}

		AudioPackLog.Write($"shelf audio {code}: {total} book(s) need a pack, {noAudio.Count} without one");
		var state = new ShelfAudioState(ShelfAudioPhase.Running, 0, total, NoAudioTitles: [.. noAudio]);
		var left = work.Needed.ToList();
		while (left.Count > 0)
		{
			ShelfAudioPick pick;
			lock (_gate)
			{
				if (run.AskedBeyondPlan && MayFollow(code)())
				{
					// A book was opened that this plan holds no pack for: the rest waits, so the follow-up run (made when this one ends) plans again with that book first (Slice 750 G).
					AudioPackLog.Write($"shelf audio {code}: stops after {state.Done} of {total}, an opened book was not in the plan, the next run plans again");
					break;
				}

				pick = ShelfFetchOrder.TakeNext(left, waiting => waiting.Item.Id, _openedBook); // Slice 720: the book just opened goes first
			}

			cancel.ThrowIfCancellationRequested();
			state = state with { Phase = ShelfAudioPhase.Running, CurrentTitle = pick.Item.TitleIn(LanguageChoice.Current()) ?? pick.Item.Title };
			Publish(run, state);
			ShelfAudioInstall result = await InstallOneAsync(run, pick, noAudio, cancel);
			lock (_gate)
			{
				run.Handled(pick.Item.Id); // in, no pack, or given up: the book no longer waits on this run, nor on what was asked for it until now
			}

			state = result == ShelfAudioInstall.Failed ? state.WithBookFailed() : state.WithBookDone();
			state = state with { NoAudioTitles = [.. noAudio] };
			AudioPackLog.Write($"shelf audio {code}: {state.Done} of {state.Total} done, {state.Failed} failed");
			Publish(run, state);
		}

		Publish(run, ShelfAudioState.Idle with { NoAudioTitles = state.NoAudioTitles, Failed = state.Failed });
		AudioPackLog.Write($"shelf audio {code}: finished, {total} book(s) handled");
	}

	// Whatever happens to one pack's try, its percent never stays on the page: a cancel forgets it, any other failure (the listing refresh included) is recorded as a failed try, then the run's own catch reports it.
	private async Task<ShelfAudioInstall> InstallOneAsync(Run run, ShelfAudioPick pick, List<string> noAudio, CancellationToken cancel)
	{
		try
		{
			return await InstallAndConcludeAsync(run, pick, noAudio, cancel);
		}
		catch (OperationCanceledException)
		{
			// no-fallback: the run was cancelled; the page stops showing this pack's percent and the next trigger tries again
			Repair.Abandon(pick.Item.Id, run.Code);
			throw;
		}
		catch (Exception)
		{
			// no-fallback: rethrown, RunAsync reports it; here the try is only recorded as failed so the page stops showing its percent
			Repair.End(pick.Item.Id, run.Code, PackOutcome.Failed, pick.Pack.Version);
			throw;
		}
	}

	// A pack the store turned out not to have (404, after one listing refresh) goes to the quiet line. A pack that fails while online is Failed (not done) for this run; PackRepair tries it again within the hour only when its book opens.
	private async Task<ShelfAudioInstall> InstallAndConcludeAsync(Run run, ShelfAudioPick pick, List<string> noAudio, CancellationToken cancel)
	{
		PackInstall result = await AttemptAsync(run, pick, cancel);
		if (result == PackInstall.NotFound && await RefreshedPickAsync(pick, run.Code, cancel) is { } listed)
		{
			AudioPackLog.Write($"shelf audio {run.Code}: {pick.Item.Id} v{pick.Pack.Version} is not in the store, the listing now offers v{listed.Pack.Version}, tries that");
			pick = listed;
			result = await AttemptAsync(run, pick, cancel);
		}
		else if (result == PackInstall.NotFound && !IsOnline())
		{
			// The listing refresh could not run because the connection dropped after the 404: the pack is not known to be missing, so it is Offline (the network coming back retries), never Missing404.
			Repair.End(pick.Item.Id, run.Code, PackOutcome.Offline, pick.Pack.Version);
			AudioPackLog.Write($"shelf audio {run.Code}: {pick.Item.Id} got a 404 and the phone went offline before the listing refresh, Offline");
			return ShelfAudioInstall.Failed;
		}

		return await ConcludeAsync(run, pick, result, noAudio);
	}

	// Slice 360, Decision 1: one try per pack per trigger (no loop inside the hour); the outcome goes to PackRepair. Being offline is not a try: the same pack goes on when the connection is back.
	private async Task<PackInstall> AttemptAsync(Run run, ShelfAudioPick pick, CancellationToken cancel)
	{
		string id = pick.Item.Id;
		int version = pick.Pack.Version;
		PackRepairEntry? earlier = Repair.EntryOf(id, run.Code);
		bool wentOffline = false;
		string textState = PackFitCheck.TextStateOf(id); // before the texts are read: a text swapped in meanwhile makes the note below stale, and the pack is tried again
		try
		{
			IReadOnlyList<string>? phoneTexts = pick.MustFit ? await _store.SpokenTextsAsync(id, run.Code, cancel) : null;
			if (pick.MustFit && phoneTexts is null)
			{
				// The phone's texts are not known (the book left the shelf meanwhile, or holds no whole table for the language): no pack can be judged to fit, so none is downloaded only to be thrown away (Slice 750 G).
				PackFitCheck.Reject(id, run.Code, version, textState);
				AudioPackLog.Write($"shelf audio {run.Code}: {id} v{version} not downloaded, the texts on the phone cannot be read to check it");
				return PackInstall.NotFitting;
			}

			Func<PremadeAudio, bool>? fits = pick.MustFit ? audio => PackFit.Fits(audio, phoneTexts) : null;
			while (true)
			{
				Repair.Begin(id, run.Code, version);
				PackInstall result = await _store.InstallPackAsync(pick.Item, run.Code, pick.Pack, cancel, Repair.ProgressOf(id, run.Code, pick.Pack.Bytes), fits);
				if (result == PackInstall.NotFitting)
				{
					PackFitCheck.Reject(id, run.Code, version, textState);
				}

				cancel.ThrowIfCancellationRequested();
				if (result != PackInstall.Failed || IsOnline())
				{
					return result;
				}

				wentOffline = true;
				Repair.End(id, run.Code, PackOutcome.Offline, version);
				await WaitOfflineAsync(run, pick, cancel);
			}
		}
		catch (OperationCanceledException)
		{
			// no-fallback: the run was cancelled; the page stops showing this pack's percent and the next trigger tries again
			if (wentOffline)
			{
				Repair.AbandonOffline(id, run.Code, earlier); // a cancelled wait is no Offline outcome: the earlier one stays
			}
			else
			{
				Repair.Abandon(id, run.Code);
			}

			throw;
		}
	}

	// A 404 means the listing this phone holds offers a version the store no longer has: the listing is read again once and the pack asked for as listed now (null when nothing newer is listed).
	private async Task<ShelfAudioPick?> RefreshedPickAsync(ShelfAudioPick pick, string code, CancellationToken cancel)
	{
		StoreListing fresh;
		IReadOnlyList<StoreItem> fetchable;
		try
		{
			fresh = await _store.ListAsync(cancel);
			if (fresh.Status != StoreLoadStatus.Ok)
			{
				return null;
			}

			fetchable = await _store.FetchableAsync(fresh.Items, cancel);
		}
		catch (Exception) when (!cancel.IsCancellationRequested)
		{
			// no-fallback: a flaky listing refresh after a 404 only means no newer pick; the caller records Missing404 for this pack and the run goes on
			return null;
		}

		StoreItem? item = fetchable.FirstOrDefault(i => string.Equals(i.Id, pick.Item.Id, StringComparison.OrdinalIgnoreCase));
		AudioPackInfo? pack = item?.AudioIn(BundledTranslations.Key(code));
		return item is null || pack is null || (pack.Version == pick.Pack.Version && pack.Url == pick.Pack.Url) ? null : pick with { Item = item, Pack = pack };
	}

	private async Task<ShelfAudioInstall> ConcludeAsync(Run run, ShelfAudioPick pick, PackInstall result, List<string> noAudio)
	{
		string code = run.Code;
		string id = pick.Item.Id;
		if (result is PackInstall.Installed or PackInstall.AlreadyInstalled)
		{
			AudioPackLog.Write($"shelf audio {code}: {id} pack in");
			await RescanAsync(); // the pages read the snapshot, so it is refreshed before the run publishes this book as done
			Repair.End(id, code, PackOutcome.Ok, pick.Pack.Version); // after the snapshot, so a cover that redraws on this finds the door open, not a closed book back at 0% (Slice 801)
			return ShelfAudioInstall.Installed;
		}

		if (result == PackInstall.NotFound)
		{
			Repair.End(id, code, PackOutcome.Missing404, pick.Pack.Version);
			noAudio.Add(pick.Item.TitleIn(LanguageChoice.Current()) ?? pick.Item.Title);
			AudioPackLog.Write($"shelf audio {code}: {id} has no pack in the store yet");
			return ShelfAudioInstall.NoPack;
		}

		if (result == PackInstall.NotFitting)
		{
			Repair.AbandonOffline(id, code, null); // no outcome to show and nothing to retry: the pack is for the newer text, which the next text change brings (Slice 720 D3)
			AudioPackLog.Write($"shelf audio {code}: {id} v{pick.Pack.Version} does not fit the text on the phone, waits for the newer text");
			return ShelfAudioInstall.NoPack;
		}

		Repair.End(id, code, PackOutcome.Failed, pick.Pack.Version);
		AudioPackLog.Write($"shelf audio {code}: {id} failed while online, tried again within the hour only when its book opens");
		return ShelfAudioInstall.Failed;
	}

	private async Task WaitOfflineAsync(Run run, ShelfAudioPick pick, CancellationToken cancel)
	{
		ShelfAudioState now = run.State;
		Publish(run, now with { Phase = ShelfAudioPhase.WaitingForInternet, CurrentTitle = now.CurrentTitle ?? pick.Item.Title });
		AudioPackLog.Write($"shelf audio {run.Code}: offline at {pick.Item.Id}, waits for the internet");
		await WaitForOnlineAsync(cancel);
		Publish(run, run.State with { Phase = ShelfAudioPhase.Running });
		AudioPackLog.Write($"shelf audio {run.Code}: back online, carries on");
	}

	private bool IsVisible(Run run)
	{
		lock (_gate)
		{
			return run.Visible;
		}
	}

	private static bool IsOnline()
	{
		try
		{
			return Connectivity.Current.NetworkAccess != NetworkAccess.None;
		}
		catch (Exception)
		{
			// no-fallback: a platform that cannot say is treated as connected; a failed fetch reports itself
			return true; // a platform that cannot say is treated as connected; a failed fetch is then counted as a try
		}
	}

	private static async Task WaitForOnlineAsync(CancellationToken cancel)
	{
		var waiter = new OnlineWaiter(IsOnline, OfflineRetry); // Slice 556: a fresh signal for every wait (Core)
		void OnChanged(object? sender, ConnectivityChangedEventArgs e)
		{
			if (e.NetworkAccess != NetworkAccess.None)
			{
				waiter.NotifyOnline();
			}
		}

		Connectivity.Current.ConnectivityChanged += OnChanged;
		try
		{
			await waiter.WaitAsync(cancel);
		}
		finally
		{
			Connectivity.Current.ConnectivityChanged -= OnChanged;
		}
	}

	private void RaiseChanged() => MainThread.BeginInvokeOnMainThread(() => Changed?.Invoke(this, EventArgs.Empty));

	/// <summary>
	/// <paramref name="languages"/> with the cancelled ones left out (Slice 269: the weekly book check must not fetch packs for them). Read under the same lock the Cancel writes under, so a Cancel
	/// pressed during the pass is seen by the next read.
	/// </summary>
	public static IReadOnlyList<string> WithoutCancelled(IEnumerable<string> languages)
	{
		lock (_gate)
		{
			return CancelledAudioLanguages.Without(languages, Preferences.Default.Get(CancelledKey, (string?)null));
		}
	}

	private static bool IsMarkedCancelled(string code) => Marked().Contains(code);

	private static IReadOnlyList<string> Marked() => StoryLanguageSet.Split(Preferences.Default.Get(CancelledKey, (string?)null));

	// A read-modify-write of one preference: under the lock, so a Cancel and a removal at the same time cannot lose each other's mark.
	private void SetMarked(string code, bool cancelled)
	{
		lock (_gate)
		{
			List<string> marked = [.. Marked().Where(c => c != code)];
			if (cancelled)
			{
				marked.Add(code);
			}

			Preferences.Default.Set(CancelledKey, StoryLanguageSet.Join(marked));
		}
	}

	private enum ShelfAudioInstall
	{
		Installed,
		NoPack,
		Failed,
	}

	// One language run (Slice 556: its token, state and flags are the Core's ShelfRun, its bookkeeping the ShelfRunBook): this adds the repair scopes, which are App types.
	private sealed class Run(string code, bool visible, Task previous) : ShelfRun(code, visible, previous)
	{
		public RepairScope Scope { get; set; } = RepairScope.Ordinary; // under _gate: which tries beyond the ordinary ones are due in this run (a book just opened, the network back); widened by a joining request

		public RepairScope Again { get; set; } = RepairScope.Ordinary; // under _gate: only what the joining requests asked for, used when the run is planned again
	}
}
