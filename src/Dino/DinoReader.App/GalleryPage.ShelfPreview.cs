using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared.Waiting;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

// Slice 775 part C (boards Main, Preview, PreviewEnd): the child's shelf shows every book of the store after the family's own, a tap on a book not owned opens its free preview at once (never the grown-ups' lock),
// and "For grown-ups" at the end of the preview is the only way on to a book page. The list itself is Core's ShelfBooks; this file draws it and acts on its taps. Nothing here carries a price, a plan or a Buy.
public partial class GalleryPage
{
	private const string EverOnShelfKey = "dino.shelf.ever"; // the store ids of every book that was ever on this shelf (ShelfEver); "New" shows on none of them
	private const int CoverFetchesAtOnce = 4; // a shelf of 200 store books never starts 200 picture fetches together

	private const int CoverFetchesPerBuild = 24;
	private const int CoverRefreshDelayMs = 400;

	private readonly SemaphoreSlim _coverFetches = new(CoverFetchesAtOnce);
	private int _coverBudget; // the fetches the build in progress may still start (main thread)
	private int _coverRefreshQueued; // 1 while a debounced rebuild waits (any thread)
	private readonly HashSet<string> _opening = new(StringComparer.OrdinalIgnoreCase); // books a tap is downloading to open (main thread only)

	// The store's last list kept on the phone, so the shelf never waits for the network and offline still shows the last list. Only the child's locked shelf with paid books switched on uses it (off or unreadable: the shelf is as it was).
	private async Task<IReadOnlyList<StoreItem>> ChildShelfListAsync()
	{
		if (_mode.IsGrownUp || !_services.GetRequiredService<BookSales>().SwitchKnownOn)
		{
			return [];
		}

		return await _services.GetRequiredService<StoreClient>().ShelfListAsync(); // Slice 775 C1e (e): the full list when it is in memory, else the shelf index, else the full list
	}

	// Slice 775 C1c: what the tiles need per listed book, worked out off the main thread before ApplyBuiltShelf: the cover files already in the cache (one directory read, not one File.Exists a book) and the shown titles.
	private sealed record ChildShelfPrep(IReadOnlySet<string> CoversOnDisk, IReadOnlyDictionary<string, string> Titles)
	{
		public static readonly ChildShelfPrep None = new(new HashSet<string>(), new Dictionary<string, string>());
	}

	private static Task<ChildShelfPrep> ChildShelfPrepAsync(IReadOnlyList<StoreItem> listed, string titleLanguage) => listed.Count == 0
		? Task.FromResult(ChildShelfPrep.None)
		: Task.Run(() => new ChildShelfPrep(StoreClient.CoverFilesOnDisk(), ShownTitles(listed, titleLanguage)));

	private static Dictionary<string, string> ShownTitles(IReadOnlyList<StoreItem> listed, string titleLanguage)
	{
		Dictionary<string, string> titles = new(StringComparer.OrdinalIgnoreCase);
		foreach (StoreItem item in listed)
		{
			titles[item.Id] = ShippedTitles.ShownInStore(item, titleLanguage);
		}

		return titles;
	}

	// The child's tiles from ShelfBooks.Build: own books first (a normal tile), then the store's other books with "New" and the lock mark. A book on its way stands as its dark cover, so it is left out here.
	private List<StoryTile> ChildShelfTiles(IReadOnlyList<Story> stories, IReadOnlyList<StoreItem> listed, BookSales sales, string titleLanguage, IReadOnlyList<ArrivingBook> dark, ChildShelfPrep prep)
	{
		_coverBudget = CoverFetchesPerBuild;
		StoryTranslator translator = _services.GetRequiredService<StoryTranslator>();
		HashSet<string> arriving = dark.Select(book => book.Item.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
		IReadOnlyList<Story> onDevice = WithoutArriving(stories, dark);
		Dictionary<string, Story> byId = [];
		foreach (Story story in onDevice)
		{
			byId.TryAdd(story.Id, story);
		}

		IReadOnlySet<string> owned = sales.Purchases.OwnedKnown;
		bool plan = sales.SubscriptionActive;
		string stored = Preferences.Default.Get(EverOnShelfKey, string.Empty);
		IReadOnlyList<ShelfCover> covers = ShelfBooks.Build([.. onDevice.Select(story => new ShelfCopy(story.Id, story.SourceId, sales.IsLocked(story)))], listed, item => ShelfBooks.OpensInFull(true, item, owned, plan), ShelfEver.Parse(stored), JustBoughtBooks.Snapshot());
		StoryTile? MakeTile(ShelfCover cover) => ChildTile(cover, byId, arriving, prep, titleLanguage, translator) is { } tile ? MarkClosed(tile) : null;

		int end = FirstPartEnd(covers, dark.Count); // Slice 775 C1e (c): the first screenful now, the rest in later turns (GalleryPage.ShelfFirstPart.cs)
		List<StoryTile> tiles = [.. covers.Take(end).Select(MakeTile).OfType<StoryTile>()];
		if (end < covers.Count)
		{
			_pendingRest = new ShelfRest(covers, end, MakeTile);
		}

		RememberEverOnShelf(stored, onDevice);
		return tiles;
	}

	private StoryTile? ChildTile(ShelfCover cover, IReadOnlyDictionary<string, Story> byId, IReadOnlySet<string> arriving, ChildShelfPrep prep, string titleLanguage, StoryTranslator translator)
	{
		Story? copy = cover.StoryId is { } id ? byId.GetValueOrDefault(id) : null;
		if (cover.Tap == ShelfTap.Read && copy is not null)
		{
			return StoryTile.From(copy, _library, _mode, translator.ShelfTitle(copy, titleLanguage));
		}

		if (cover.Listed is not null && arriving.Contains(cover.Listed.Id))
		{
			return null; // a book on its way stands as its dark cover
		}

		string title = cover.Listed is { } item ? prep.Titles.GetValueOrDefault(item.Id) ?? ShippedTitles.ShownInStore(item, titleLanguage) : translator.ShelfTitle(copy!, titleLanguage);
		return StoryTile.Previewing(cover, copy, _library, cover.Listed is { } listedItem ? StoreCoverPath(listedItem, prep.CoversOnDisk) : null, _mode, title);
	}

	private static void RememberEverOnShelf(string stored, IReadOnlyList<Story> onDevice)
	{
		if (ShelfEver.WithAdded(stored, onDevice.Select(story => story.SourceId).OfType<string>()) is { } changed)
		{
			Preferences.Default.Set(EverOnShelfKey, changed);
		}
	}

	// The store's picture for a book not on the device: fetched a few at a time, kept, and the shelf is built again when one lands. A fetch that failed is tried again on the next build, but not while offline.
	private string? StoreCoverPath(StoreItem item, IReadOnlySet<string> onDisk)
	{
		bool known = _arrivingCovers.TryGetValue(item.Id, out Task<string?>? cover);
		bool failed = known && cover!.IsCompleted && !(cover.IsCompletedSuccessfully && cover.Result is not null);
		if ((!known || failed) && StoreClient.CoverOnDisk(item, onDisk) is { } onPhone)
		{
			_arrivingCovers[item.Id] = Task.FromResult<string?>(onPhone); // Slice 775 C1c: found in the one directory read, so no fetch, no budget and no File.Exists on the main thread
			return onPhone;
		}

		if ((!known || (failed && !NetworkProbe.IsOffline())) && _coverBudget > 0)
		{
			cover = FetchCoverAsync(item);
			_arrivingCovers[item.Id] = cover;
			if (!cover.IsCompleted)
			{
				_coverBudget--; // review 1: a build starts at most CoverFetchesPerBuild real fetches (the newest books first); when they land, the next build starts the next ones. A cover already on disk completes at once and costs none (review 2).
				BackgroundWork.Run(FallbackArea.Store, () => CoverLandedAsync(cover), FallbackReason.StoreFailed);
			}
		}

		return cover is { IsCompletedSuccessfully: true } done ? done.Result : null;
	}

	// Covers that land close together are one rebuild of the shelf (only the tiles whose picture changed are replaced), never one rebuild per cover.
	private async Task CoverLandedAsync(Task<string?> cover)
	{
		if (await cover is null || Interlocked.Exchange(ref _coverRefreshQueued, 1) == 1)
		{
			return;
		}

		await Task.Delay(CoverRefreshDelayMs);
		Interlocked.Exchange(ref _coverRefreshQueued, 0);
		if (await RefreshShownCoversAsync())
		{
			return; // Slice 775 C1e (c): the rest of the shelf is still to come, so only the tiles on screen take their picture; a rebuild would build the whole list now
		}

		await RequestShelfRefresh(true);
	}

	private async Task<string?> FetchCoverAsync(StoreItem item)
	{
		await _coverFetches.WaitAsync();
		try
		{
			return await _services.GetRequiredService<StoreClient>().CoverPathAsync(item, CancellationToken.None);
		}
		finally
		{
			_coverFetches.Release();
		}
	}

	// A tap on a book that is not a family book: its preview, its download (a Plus member), or one calm line when it has no preview. It never opens the lock.
	private async Task OpenShelfCoverAsync(ShelfCover cover)
	{
		(ShelfTapResult result, StoreItem? item) = await FullTapAsync(cover);
		await (result switch
		{
			ShelfTapResult.OpenPreview => _busy.RunAsync(() => OpenShelfPreviewAsync(item!)),
			ShelfTapResult.Download => DownloadAndOpenAsync(item!), // Slice 794: outside the busy guard, so the shelf, the lock and Back work while it comes; only the opening takes it
			_ => SayPreviewUnavailable(),
		});
	}

	// Slice 775 C1e (e): a cover drawn from the shelf index is never acted on as it is. The tap first takes the book's full entry from the full list (a wait over 500 ms shows the page's wait); a book the full list no longer names gets the calm "no preview" line.
	private async Task<(ShelfTapResult Result, StoreItem? Item)> FullTapAsync(ShelfCover cover)
	{
		ShelfTapResult result = cover.TapResult;
		if (cover.Listed is not { } listed || !ShelfListIndex.IsEntry(listed) || result is not (ShelfTapResult.OpenPreview or ShelfTapResult.Download))
		{
			return (result, cover.Listed);
		}

		StoreClient client = _services.GetRequiredService<StoreClient>();
		StoreItem? full = await _wait.RunAsync(WaitStage.GettingFile, AppResources.Preview_Waiting, canCancel: false, _ => client.FullEntryAsync(listed.Id));
		return full is null ? (ShelfTapResult.PreviewUnavailable, null) : (new ShelfCover(cover.StoryId, full, cover.Tap, cover.IsNew).TapResult, full);
	}

	private Task SayPreviewUnavailable()
	{
		_lockOverlay.ShowToast(AppResources.Preview_Unavailable);
		return Task.CompletedTask;
	}

	// The wait over 500 ms with Cancel is the shared overlay; a preview that cannot load says so in one calm line.
	private async Task OpenShelfPreviewAsync(StoreItem item)
	{
		PreviewStore store = _services.GetRequiredService<PreviewStore>();
		StoryLanguageSet languages = StoryLanguages.Current();
		string language = PreviewCache.ReadingLanguage(item, languages.Main, StoryLanguages.Pick(), languages.All);
		PreviewOpened opened = await _wait.RunAsync(WaitStage.GettingFile, AppResources.Preview_Waiting, canCancel: true, cancel => store.OpenAsync(item, language, cancel));
		if (opened.Outcome == PreviewOutcome.Cancelled || !_appeared)
		{
			return; // Cancel, or the shelf was left while it loaded: nothing opens
		}

		if (opened.Outcome != PreviewOutcome.Ready || opened.Story is null)
		{
			_lockOverlay.ShowToast(AppResources.Preview_Failed);
			return;
		}

		await Navigation.PushAsync(NewShelfPreviewPage(store, item, opened));
	}

	// The same reading screen as the book page's preview, started from the shelf (preview_started: shelf).
	private ReadingPage NewShelfPreviewPage(PreviewStore store, StoreItem item, PreviewOpened opened)
	{
		Story story = opened.Story!;
		var session = new ReadingSession(store.Voicing, _services.GetRequiredService<IRecordingPlayer>(), store.Library);
		var page = new ReadingPage(session, store.Library, new PreviewServices(_services, store.Voicing), _services.GetRequiredService<UsageCounter>());
		string? cover = story.CoverImageFile is { } file ? store.Library.TryResolveFile(story.Id, file) : null;
		var end = new PreviewEndInfo(ShippedTitles.ShownInStore(item, ShelfTitleLanguage()), cover);
		IReadOnlyList<string> switchable = PreviewCache.SwitchableLanguages(item, StoryLanguages.Current().All);
		page.MarkPreview(new PreviewReading(item, opened.ReadingLanguage, opened.PageCount, opened.HasSound, end, choice => ShelfPreviewChosenAsync(item, choice), UsageDetail.PreviewFromShelf, RailChosen: null, switchable, (language, cancel) => store.OpenAsync(item, language, cancel)));
		page.Load(story);
		return page;
	}

	// The preview has closed. "Back to my books" is the shelf, already there. "For grown-ups" opens the existing lock, then that book's page; leaving the lock returns to the shelf.
	private async Task ShelfPreviewChosenAsync(StoreItem item, PreviewEndChoice choice)
	{
		await Dispatcher.DispatchAsync(() => { }); // on Windows a pop ends inside the page's Loaded event: what follows waits for the next turn
		if (choice == PreviewEndChoice.ForGrownUps && !_mode.IsGrownUp)
		{
			await _busy.RunAsync(() => ForGrownUpsAsync(item));
		}
	}

	private async Task ForGrownUpsAsync(StoreItem item)
	{
		if (!await _gate.RequestAsync(Navigation, GateOrigin.PreviewEnd))
		{
			return; // the lock was left: the shelf stays as it is
		}

		BookPageHandOff.Set(item.Id); // before the tab changes, so the Store's first appearance finds it
		StoreOrigin.Hold.SetForBook(StoreOrigins.PreviewEnd, item.Id); // the book page it opens counts book_page_opened with the origin preview_end
		_mode.Enter();
		_mode.SelectTab(CornerTab.Store);
	}

	// A Plus member's book that is not on the phone: the download starts under today's dark cover with its ring, and the book opens when it has landed (if the shelf is still the page in front).
	private async Task DownloadAndOpenAsync(StoreItem item)
	{
		if (!_opening.Add(item.Id))
		{
			return; // a second tap while it comes
		}

		try
		{
			DownloadOutcome outcome = await Background.AddFromStoreAsync(item, new Progress<double>(), null, CancellationToken.None);
			if (outcome == DownloadOutcome.Failed && _appeared)
			{
				_lockOverlay.ShowToast(AppResources.Preview_Failed); // Slice 794: a failed download says so, in the calm line the preview uses
			}

			if (outcome != DownloadOutcome.Done)
			{
				return;
			}

			Story? landed = (await _library.ListAsync()).FirstOrDefault(story => string.Equals(story.SourceId, item.Id, StringComparison.OrdinalIgnoreCase));
			if (landed is not null)
			{
				await _busy.RunAsync(() => OpenLandedAsync(landed)); // dropped while another action runs (a preview, the lock): the book is on the shelf now
			}
		}
		finally
		{
			_opening.Remove(item.Id);
		}
	}

	// Runs inside the busy guard: "is the child's shelf still in front and free" is asked here, right before the opening, so a page, lock or preview opened while the book came is never covered.
	private async Task OpenLandedAsync(Story landed)
	{
		if (_appeared && !_mode.IsGrownUp && !_wait.IsActive && ShelfFreeForSwap(busy: false)) // this call holds the busy guard itself; an active wait is another cover's tap still loading
		{
			await ReadFromShelfAsync(landed);
		}
	}
}
