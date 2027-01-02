using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

// Slice 596: books that are on their way show on the shelf at once as dark covers, a book that is fetched again shows a thin bar, a failed one says so above the shelf, and a new copy is swapped in without a full-screen wait.
public partial class GalleryPage
{
	private const string BannerFill = "#FFF0EA";
	private const string BannerInk = "#A4462A";
	private const double PillHeight = 36;

	private readonly Dictionary<string, Task<string?>> _arrivingCovers = new(StringComparer.OrdinalIgnoreCase); // each dark cover's picture, asked for once
	private readonly SlowInternetCard _slowInternet = new();
	private int _soundRedrawPosted; // Slice 801: one redraw of the dark covers waits on the main thread at most, whatever the sound's progress fires meanwhile
	private Border _queueBanner = null!;
	private Label _queueLine = null!;
	private Label _queueRetryText = null!;
	private Border _queueRetry = null!;

	private BackgroundBooks Background => _services.GetRequiredService<StoreClient>().Background;

	private void AddSlowInternetCard()
	{
		Grid.SetRowSpan(_slowInternet, GalleryRoot.RowDefinitions.Count);
		Grid.SetColumnSpan(_slowInternet, GalleryRoot.ColumnDefinitions.Count);
		_slowInternet.Answered += OnSlowInternetAnswered;
		GalleryRoot.Children.Add(_slowInternet);
	}

	private void WatchArrivals()
	{
		UnwatchArrivals();
		_closedWatch.Reset(); // Slice 801: a closed book is counted as shown once per shelf visit
		Background.Changed += OnBackgroundBooksChanged;
		Background.Progressed += OnBookProgressed;
		BookUpdating.Changed += OnBookUpdating;
		StagedBookUpdates staged = _services.GetRequiredService<StagedBookUpdates>();
		staged.MayStartSwap = () => _appeared && ShelfFreeForSwap();
		staged.Staged += OnBookUpdateStaged;
		staged.Swapped += OnBooksSwapped;
		ArrivingCover.RefreshAll(); // what failed, moved or ended while the shelf was away; its unchanged tiles are not built again
		UpdatingBar.RefreshAll();
		if (_services.GetRequiredService<ShelfAudioPacks>().ListStillToRead)
		{
			BackgroundWork.Run(FallbackArea.Library, LookAgainWhenListIsReadAsync, FallbackReason.ShelfRebuildOther);
		}
	}

	// Slice 801: the shelf was drawn before the saved list was in memory, so no cover could be drawn closed; the look is taken again once the list was read (an offline launch hears of nothing else).
	private async Task LookAgainWhenListIsReadAsync()
	{
		await _services.GetRequiredService<StoreClient>().SavedListReadAsync();
		await MainThread.InvokeOnMainThreadAsync(() =>
		{
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[ShelfArriving] list read: closed covers looked at again");
#endif
			RefreshClosedCovers();
		});
	}

	private void UnwatchArrivals()
	{
		Background.Changed -= OnBackgroundBooksChanged;
		Background.Progressed -= OnBookProgressed;
		BookUpdating.Changed -= OnBookUpdating;
		StagedBookUpdates staged = _services.GetRequiredService<StagedBookUpdates>();
		staged.Staged -= OnBookUpdateStaged;
		staged.Swapped -= OnBooksSwapped;
	}

	private IReadOnlySet<string> _shelfClosed = new HashSet<string>(); // Slice 801: the closed shelf books the tiles on show were built with

	// The dark covers in front of the shelf, and the shelf books the door keeps closed (each drawn dark in its own tile).
	private (IReadOnlyList<ArrivingBook> Front, IReadOnlySet<string> Closed) DarkCovers(IReadOnlyList<Story> stories)
	{
		HashSet<string> closed = ClosedCovers(stories).Select(book => book.Item.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
		HashSet<string> onShelf = stories.Select(story => story.SourceId).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
		return (ShelfArrivals.Dark(Background.Arrivals(), onShelf, closed), closed);
	}

	// The dark covers on show redraw themselves. Answers the ids of those that stand in front of the shelf.
	private List<string> RedrawDarkCovers()
	{
		List<StoryTile> dark = [.. _items.OfType<StoryTile>().Where(tile => tile.IsDarkCover)];
		foreach (string id in dark.Select(tile => tile.Story.SourceId).OfType<string>())
		{
			ArrivingCover.RefreshBook(id);
		}

		return [.. dark.Where(tile => tile.IsArriving).Select(tile => tile.Story.SourceId).OfType<string>()];
	}

	// Whether a front cover came or went, or a shelf book closed or opened: only then are the tiles built again.
	private bool DarkCoversMoved(IReadOnlyList<Story> stories, IReadOnlyList<string> shownFront)
	{
		(IReadOnlyList<ArrivingBook> front, IReadOnlySet<string> closed) = DarkCovers(stories);
		return ShelfArrivals.Differ(front, shownFront) || !_shelfClosed.SetEquals(closed);
	}

	private readonly ClosedWatch _closedWatch = new(); // Slice 801: which closed books this shelf visit has seen, so shown, arrived and failed are counted once each (thread-safe: the covers are asked for from several places)

	// Slice 801: the shelf books the one door rule keeps closed, from what the shelf already knows (no file, no network, no wait for the saved list); a locked book is left to its greyed tile.
	private IReadOnlyList<ArrivingBook> ClosedCovers(IReadOnlyList<Story> stories)
	{
		var packs = _services.GetRequiredService<ShelfAudioPacks>();
		if (!packs.ListReadyNow)
		{
			return []; // nothing is known yet: no book is drawn closed, and none is counted as arrived
		}

		BookSales sales = _services.GetRequiredService<BookSales>();
		List<ArrivingBook> closed = [];
		Dictionary<string, BookDoorReason> closedNow = new(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, Story> byKey = new(StringComparer.OrdinalIgnoreCase);
		foreach (Story story in stories.Where(story => story.SourceId is not null && !sales.IsLocked(story)))
		{
			string key = $"{story.SourceId}|{packs.OpeningLanguage(story)}";
			byKey[key] = story;
			if (packs.ClosedCoverOf(story) is { } found)
			{
				closed.Add(found.Cover);
				closedNow[key] = found.Reason;
			}
		}

		CountClosedLook(packs, closedNow, byKey);
		return closed;
	}

	private void CountClosedLook(ShelfAudioPacks packs, Dictionary<string, BookDoorReason> closedNow, Dictionary<string, Story> byKey)
	{
		UsageCounter usage = _services.GetRequiredService<UsageCounter>();
		foreach ((string key, string detail) in _closedWatch.Look(closedNow, new HashSet<string>(byKey.Keys, StringComparer.OrdinalIgnoreCase)))
		{
			if (byKey.TryGetValue(key, out Story? story))
			{
				usage.Record(UsageEventName.BookClosed, story, detail, packs.OpeningLanguage(story), count: packs.PackLanguagesOnPhone(story));
				if (detail == BookDoorUsage.Detail(BookDoorReason.NewerApp, BookDoorUsage.Shown) && story.SourceId is { } id)
				{
					usage.RecordShelfBook(UsageEventName.NeedsAppUpdateShown, id, packs.OpeningLanguage(story), NeedsAppUpdateUsage.Shelf); // Slice 806 D5: beside book_closed, so the shop and the shelf are counted under one name
				}
			}
		}
	}

	// Slice 801: the sound of a book arrived, failed or the network moved: the dark covers on show redraw, and the tiles are built again only when a cover came or went.
	private void RefreshClosedCovers()
	{
		List<string> shown = RedrawDarkCovers();
		if (_lastShelfStories.Count > 0 && DarkCoversMoved(_lastShelfStories, shown))
		{
			BackgroundWork.Run(FallbackArea.Library, () => RequestShelfRefresh(true), FallbackReason.ShelfRebuildOther);
		}
	}

	// Slice 801: the sound's own progress (raised on any thread, up to 100 times a pack) only redraws the dark covers on show: no tile is built and no server is asked, but each cover runs the door rule again on this thread (preferences, the network state).
	// A door that opened is drawn bright here; its tile turns readable when the run publishes (OnShelfAudioChanged).
	private void OnShelfSoundProgress()
	{
		if (Interlocked.Exchange(ref _soundRedrawPosted, 1) != 0)
		{
			return; // the redraw that waits reads the newest state when it runs
		}

		MainThread.BeginInvokeOnMainThread(() =>
		{
			Interlocked.Exchange(ref _soundRedrawPosted, 0);
			RedrawDarkCovers();
		});
	}

	// A book whose pictures landed but whose sound still downloads stays dark: its own tile waits.
	private static IReadOnlyList<Story> WithoutArriving(IReadOnlyList<Story> stories, IReadOnlyList<ArrivingBook> dark) =>
		[.. stories.Where(story => !dark.Any(book => string.Equals(book.Item.Id, story.SourceId, StringComparison.OrdinalIgnoreCase)))];

	private IEnumerable<StoryTile> ArrivingTiles(IReadOnlyList<ArrivingBook> dark, string titleLanguage) =>
		dark.Select(book => ShelfBookOf(book.Item.Id) is { } story
			? StoryTile.Arriving(book.Item, _library.TryResolveFile(story.Id, story.CoverImageFile) ?? ArrivingCoverPath(book.Item), _mode, _services.GetRequiredService<StoryTranslator>().ShelfTitle(story, titleLanguage))
			: StoryTile.Arriving(book.Item, ArrivingCoverPath(book.Item), _mode, ShippedTitles.ShownInStore(book.Item, titleLanguage)));

	// Slice 801: a closed book keeps its own tile in its own place, drawn dark.
	private StoryTile MarkClosed(StoryTile tile) =>
		tile.Story.SourceId is { } id && _shelfClosed.Contains(id) ? tile with { IsClosed = true } : tile;

	// Slice 801: the copy on the phone of a closed shelf book: its own picture and title are there with no network and no store list.
	private Story? ShelfBookOf(string id) => _lastShelfStories.FirstOrDefault(story => string.Equals(story.SourceId, id, StringComparison.OrdinalIgnoreCase));

	// The store's cover picture is almost always on this device already (the book was picked from it). One that is not is fetched, and the shelf is built again when it came.
	private string? ArrivingCoverPath(StoreItem item)
	{
		if (string.IsNullOrEmpty(item.CoverUrl))
		{
			return null; // no store list names the book: there is no picture to ask for
		}

		if (!_arrivingCovers.TryGetValue(item.Id, out Task<string?>? cover) || (cover.IsCompleted && !(cover.IsCompletedSuccessfully && cover.Result is not null)))
		{
			cover = _services.GetRequiredService<StoreClient>().CoverPathAsync(item, CancellationToken.None);
			_arrivingCovers[item.Id] = cover;
			if (!cover.IsCompleted)
			{
				BackgroundWork.Run(FallbackArea.Store, () => ShowCoverWhenInAsync(cover), FallbackReason.StoreFailed);
			}
		}

		return cover.IsCompletedSuccessfully ? cover.Result : null;
	}

	private async Task ShowCoverWhenInAsync(Task<string?> cover)
	{
		if (await cover is not null)
		{
			await RequestShelfRefresh(true);
		}
	}

	private void OnBookProgressed(string bookId, int percent) => MainThread.BeginInvokeOnMainThread(() => ArrivingCover.RefreshBook(bookId));

	private void OnBookUpdating(string bookId) => MainThread.BeginInvokeOnMainThread(() => UpdatingBar.RefreshBook(bookId));

	// The queue changed: the dark covers on show redraw themselves; the tiles are built again only when a book joined or left them.
	private void OnBackgroundBooksChanged() => MainThread.BeginInvokeOnMainThread(() =>
	{
		ApplyShelfBanners();
		List<string> shown = RedrawDarkCovers();
		if (DarkCoversMoved(_lastShelfStories, shown))
		{
			BackgroundWork.Run(FallbackArea.Library, () => RequestShelfRefresh(true), FallbackReason.ShelfRebuildOther);
		}
	});

	// A tap on a dark cover opens nothing: the cover shakes. The tap that retried a failed book is not a second tap.
	private Task NotReadyAsync(StoryTile tile)
	{
		if (ArrivingCover.JustRetried)
		{
			return Task.CompletedTask;
		}

		UiUsage.Tap(UiControls.NotReady);
		string id = tile.Story.SourceId ?? string.Empty;
		if (tile.IsClosed)
		{
			Background.Retry(id); // Slice 801: the parents' "⋯" layer covers a closed book's own retry badge, so the tap retries too
		}

		return AnswerDarkCoverAsync(id);
	}

	// What a tap or a Read now on a book with a dark cover does: the cover shakes.
	private Task AnswerDarkCoverAsync(string id)
	{
		if (CountClosedTap(id) is BookDoorReason.NewerApp)
		{
			return UpdateFromClosedBookAsync(id); // Slice 801: the sound exists only for a newer app: the grown-up gate, then the update
		}

		ArrivingCover.Shake(id);
		return Task.CompletedTask;
	}

	// Slice 801: a tap on a dark cover of a shelf book the door keeps closed; it asks for the sound again (a tap is a reason to try) and counts with its reason. Null for a book on its way in the queue.
	private BookDoorReason? CountClosedTap(string id)
	{
		var packs = _services.GetRequiredService<ShelfAudioPacks>();
		if (packs.ClosedCoverOf(id) is not { } closed || ShelfBookOf(id) is not { } story)
		{
			return null;
		}

		if (BookDoorAnswer.Closed(closed.Reason).CanArrive)
		{
			packs.AskForSound(id, packs.OpeningLanguage(id));
		}

		_services.GetRequiredService<UsageCounter>().Record(UsageEventName.BookClosed, story, BookDoorUsage.Detail(closed.Reason, BookDoorUsage.Tap), packs.OpeningLanguage(story), count: packs.PackLanguagesOnPhone(story));
		return closed.Reason;
	}

	private async Task UpdateFromClosedBookAsync(string id)
	{
		if (ShelfBookOf(id) is { } story)
		{
			var packs = _services.GetRequiredService<ShelfAudioPacks>();
			_services.GetRequiredService<UsageCounter>().Record(UsageEventName.BookClosed, story, BookDoorUsage.Detail(BookDoorReason.NewerApp, BookDoorUsage.Update), packs.OpeningLanguage(story), count: packs.PackLanguagesOnPhone(story));
			_services.GetRequiredService<UsageCounter>().RecordShelfBook(UsageEventName.NeedsAppUpdateTapped, id, packs.OpeningLanguage(story), NeedsAppUpdateUsage.Shelf); // Slice 806 D5
		}

		await UpdatePage.GatedUpdateAsync(_gate, Navigation); // the grown-up gate first, then the update: the forced-update page's own path, never skipped
	}

	// Swaps what is staged, book by book, in the background and only while the shelf is free; what is left waits for the next time it is.
	private void ApplyStagedInBackground() => BackgroundWork.Run(FallbackArea.Store, ApplyStagedAsync, FallbackReason.UpdateCheckFailed);

	private async Task ApplyStagedAsync()
	{
		StagedBookUpdates staged = _services.GetRequiredService<StagedBookUpdates>();
		bool pending = await Task.Run(() => staged.HasPending); // reads the staging folder
		if (ShelfPageRules.ShouldApplyPendingStaged(pending, ShelfFreeForSwap()))
		{
			await staged.ApplyPendingAsync();
		}
	}

	// A swap that runs is waited for behind the usual loading state.
	private async Task WaitForSwapAsync(Task swap)
	{
		if (!swap.IsCompleted)
		{
			await _wait.RunAsync(WaitStage.GettingFile, AppResources.Wait_GettingBook, canCancel: false, async _ =>
			{
				await swap;
				return true;
			});
		}
	}

	private Task SwapsEndedAsync() => WaitForSwapAsync(_services.GetRequiredService<StagedBookUpdates>().SwapEnded);

	// A new copy of a book replaced the old one under a new id: a tap that came with the old tile waits for a swap that runs and goes on with the copy on the shelf now.
	private async Task<Story> CurrentCopyAsync(Story story)
	{
		await WaitForSwapAsync(_services.GetRequiredService<StagedBookUpdates>().SwapOf(story.SourceId));
		if (story.SourceId is null || await _library.GetAsync(story.Id) is not null)
		{
			return story;
		}

		IReadOnlyList<Story> stories = await _library.ListAsync();
		return stories.FirstOrDefault(now => string.Equals(now.SourceId, story.SourceId, StringComparison.OrdinalIgnoreCase)) ?? story;
	}

	// The mock's SD4 banner: only when a book failed. The other books' progress is on their own covers, so nothing else is said here.
	private void BuildQueueBanner()
	{
		_queueLine = new Label { AutomationId = "QueueBannerLine", FontSize = 14, TextColor = Color.FromArgb(BannerInk), VerticalOptions = LayoutOptions.Center };
		_queueRetry = RetryPill();
		var icon = new IconView { Kind = IconKind.Alert, Color = Color.FromArgb(BannerInk), Size = 18, StrokeWidth = 2.2, VerticalOptions = LayoutOptions.Center };
		var row = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 10 };
		row.Add(icon, 0);
		row.Add(_queueLine, 1);
		row.Add(_queueRetry, 2);
		_queueBanner = new Border { AutomationId = "QueueBanner", IsVisible = false, Padding = new Thickness(14, 10, 12, 10), BackgroundColor = Color.FromArgb(BannerFill), StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Content = row };
		ShelfBanners.Children.Add(_queueBanner);
	}

	private Border RetryPill()
	{
		Color ink = DinoTokens.Get(DinoTokens.Ink);
		_queueRetryText = new Label { FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = ink, VerticalOptions = LayoutOptions.Center };
		var pill = new Border
		{
			AutomationId = "QueueBannerRetry",
			HeightRequest = PillHeight,
			Padding = new Thickness(14, 0),
			BackgroundColor = Colors.White,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = PillHeight / 2 },
			Content = new HorizontalStackLayout { Spacing = 6, Children = { new IconView { Kind = IconKind.Retry, Color = ink, Size = 16, StrokeWidth = 2.4, VerticalOptions = LayoutOptions.Center }, _queueRetryText } },
		};
		Taps.AddTap(pill, RetryFailedAsync, UiControls.Retry);
		return pill;
	}

	private Task RetryFailedAsync()
	{
		Background.Retry();
		return Task.CompletedTask;
	}

	private void ApplyQueueBanner(bool books)
	{
		int failed = Background.BooksFailed;
		QueueLine line = books ? FirstBooks.LineFor(failed) : QueueLine.Hidden;
		_queueBanner.IsVisible = line != QueueLine.Hidden;
		_queueLine.Text = line == QueueLine.OneFailed ? AppResources.Shelf_DownloadFailed_One : AppResources.Format(AppResources.Shelf_DownloadFailed_Other, failed);
		_queueLine.FontFamily = DinoFonts.UiMediumForText(_queueLine.Text);
		_queueRetryText.Text = AppResources.Store_TryAgain;
		SemanticProperties.SetDescription(_queueRetry, AppResources.Store_TryAgain);
#if DEBUG
		if (line != _lastQueueLine)
		{
			_lastQueueLine = line;
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[FirstBackground] banner {line}");
		}
#endif
	}

#if DEBUG
	private QueueLine _lastQueueLine = QueueLine.Hidden;
#endif

	// Called whenever the shelf, its lock, its tab or the download queue changed: what is told once per install about the first downloads.
	private void CheckFirstLook()
	{
		CountShelfArrived();
		ShowSlowInternetIfDue();
	}

	// shelf_arrived: taken once, ShelfArrivalTimer.TakenAfter after the shelf first shows with a book added after setup (during the tour or after it). An install that finished its tour before this version never saw
	// the tour here, so it is never counted.
	private void CountShelfArrived()
	{
		if (DownloadQuality.ArrivalCounted)
		{
			return;
		}

		if (TourSession.Current is not null)
		{
			DownloadQuality.ArrivalDue = true;
		}

		if (DownloadQuality.ArrivalDue && _appeared && !_listHidden && _items.Count > 0)
		{
			BackgroundWork.Run(FallbackArea.Library, () => DownloadQuality.ArrivalTimer.StartAsync(TakeShelfArrivedAsync));
		}
	}

	// Reads the shelf and the queue as they are now: the shelf may be behind another page by this time. A book still downloading or failed is not ready.
	private async Task TakeShelfArrivedAsync()
	{
		await ReadyToListAsync();
		IReadOnlyList<Story> stories = await _library.ListAsync();
		if (DownloadQuality.ArrivalCounted || ArrivedDetail(stories) is not { } detail)
		{
			return; // no book is added any more: the next look at the shelf with one starts the wait again
		}

		DownloadQuality.ArrivalCounted = true;
		UiUsage.Downloads(UsageEventName.ShelfArrived, detail);
	}

	private string? ArrivedDetail(IReadOnlyList<Story> stories)
	{
		(IReadOnlyList<ArrivingBook> front, IReadOnlySet<string> closed) = DarkCovers(stories);
		List<Story> ready = [.. WithoutArriving(stories, front).Where(story => story.SourceId is not { } id || !closed.Contains(id))];
		return DownloadUsage.ShelfArrived(ready.Count, ready.Count + front.Count + closed.Count, FirstQuality(ready));
	}

	private BookVariant FirstQuality(IReadOnlyList<Story> ready) =>
		ready.Where(story => story.SourceId is not null).MinBy(story => story.Created)?.SourceId is { } first
			? _services.GetRequiredService<HighResUpgrades>().InstalledVariant(first, StarterStories.RecordedVersion(first) ?? 0)
			: Background.FirstQuality;

	private void ShowSlowInternetIfDue()
	{
		bool inFront = _appeared && _mode.IsGrownUp && _mode.Tab == CornerTab.Books;
		bool free = ShelfFreeForSwap() && !TourSession.IsOverlayUp && !_wait.IsActive && !_notifyAskOpen && !StoryLanguageMenu.IsOpenIn(GalleryRoot);
		if (_slowInternet.IsVisible || !SlowInternetRule.ShouldShow(DownloadQuality.PopupShown, DownloadQuality.SlowSeen, DownloadQuality.OnlyHigh, inFront, free))
		{
			return;
		}

		DownloadQuality.PopupShown = true;
		_slowInternet.Show();
		UiScreen.Show(UiScreens.SlowPopup);
		TourSession.Changed(); // the tour waits while the pop-up is up
	}

	private void OnSlowInternetAnswered(bool onlyHigh)
	{
		if (onlyHigh)
		{
			DownloadQuality.OnlyHigh = true;
			BackgroundWork.Run(FallbackArea.Store, () => _services.GetRequiredService<HighResUpgradeRunner>().RunAsync(CancellationToken.None), FallbackReason.StoreFailed);
		}

		ShowScreen();
		TourSession.Changed();
	}
}
