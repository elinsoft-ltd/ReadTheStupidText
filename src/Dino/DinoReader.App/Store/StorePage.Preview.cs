using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Application.Usage;
using Sirous.Reading.Mobile.Shared.Waiting;
using UsageEvent = DinoReader.Core.UsageEvent;
using UsageEventName = DinoReader.Core.UsageEventName;

namespace DinoReader;

// Slice 648 part E (E3, E4, E5b; mock boards 2, 3 and 4): "Listen to 2 pages free" on the book page, the preview's download under the wait overlay with Cancel, the reading screen of the preview and what its end sheet does.
// The rules are in DinoReader.Core (BookPagePlan.PreviewButton, PreviewCache, PreviewEnd); the cache and the download are PreviewStore; the reading screen is ReadingPage.Preview.cs.
public partial class StorePage
{
	private readonly PreviewStore _previewStore;
	private readonly IServiceProvider _services;
	private bool _previewBusy; // one open at a time: a second press while the first waits does nothing
	private ReadingPage? _previewPage; // the preview's reading page while it is on the navigation stack over the gallery
	private bool _previewNetworkWatched; // the book page listens to the network (rule 7) from its opening to its closing
	private bool _previewFailed; // the last open did not work: the strip with Try again shows on the book page
	private string _pickBeforePreview = string.Empty; // the story language when the preview opened: a different one when it closes means the preview switched it (Slice 698 B4)

	// event-handler: the preview button and the failure strip's Try again; the work runs through BackgroundWork.Run
	private async void OnPreviewClicked(object? sender, EventArgs e)
	{
		StoreRow? row = _bookRow;
		await BackgroundWork.Run(FallbackArea.Store, () => OpenPreviewAsync(row), FallbackReason.StoreFailed);
	}

	private async Task OpenPreviewAsync(StoreRow? row)
	{
		if (row is null || _previewBusy || !_mode.IsGrownUp || !row.Item.HasPreview)
		{
			return;
		}

		PromotePeek(row); // Slice 648 F3 review 3: a fold while the preview loads or plays must keep this book, so the right pane's first book becomes an opened one
		_previewBusy = true;
		_pickBeforePreview = StoryLanguages.Pick();
		SetPreviewFailed(false);
		try
		{
			DownloadOutcome list = await ReadOwnListBehindWaitAsync(row, AppResources.Preview_Waiting); // Slice 806 D1
			bool keptOnly = list == DownloadOutcome.Failed && _previewStore.Holds(row.Item); // the server could not be asked: a kept copy still opens (offline too), and nothing is fetched from the older list
			if ((list != DownloadOutcome.Done && !keptOnly) || KeptForNewerApp(row))
			{
				SetPreviewFailed(list == DownloadOutcome.Failed && !keptOnly);
				return;
			}

			if (!row.HasDetails)
			{
				await LoadBookDetailsAsync(row); // Slice 789 C2: a tap before the page's own read ended: the preview needs the languages it can be heard in
			}

			string language = PreviewCache.ReadingLanguage(row.Item, StoryLanguages.Current().Main, StoryLanguages.Pick(), StoryLanguages.Current().All); // Slice 693 B2: the child's remembered pick when the preview has its sound, else the app language; Slice 704 A2: always one the language button lists
			PreviewOpened opened = await _wait.RunAsync(WaitStage.GettingFile, AppResources.Preview_Waiting, canCancel: true, async cancel =>
			{
				using CancellationTokenSource link = CancellationTokenSource.CreateLinkedTokenSource(cancel, _lifetime.Token); // Cancel on the wait, or leaving the page, stops the download
				return await _previewStore.OpenAsync(row.Item, language, link.Token, keptOnly);
			});
			await ShowPreviewAsync(row, opened, keptOnly);
		}
		finally
		{
			_previewBusy = false;
		}
	}

	private async Task ShowPreviewAsync(StoreRow row, PreviewOpened opened, bool keptOnly)
	{
		if (opened.Outcome == PreviewOutcome.Cancelled || !_bookOpen || !ReferenceEquals(_bookRow, row))
		{
			return; // Cancel, or the book page was left while it loaded: nothing opens
		}

		if (opened.Outcome != PreviewOutcome.Ready || opened.Story is null || HostNavigation() is not { } navigation)
		{
			SetPreviewFailed(true);
			return;
		}

		ReadingPage page = NewPreviewPage(row, opened, keptOnly);
		_previewPage = page; // set before the push: the gallery disappears during it and must find the store keeping its book page
		page.PreviewLeft += OnPreviewPageLeft;
		bool pushed = false;
		try
		{
			await navigation.PushAsync(page);
			pushed = true;
		}
		finally
		{
			if (!pushed)
			{
				ForgetPreviewPage(page);
			}
		}
	}

	/// <summary>True while a free preview's reading page is on top of the gallery: the Store tab then keeps its book page, All books, filters, scroll place and lifetime, however the gallery is told it went off screen (Slice 648 E4, rule 6).</summary>
	internal bool PreviewOnTop => _previewPage is not null;

	private void OnPreviewPageLeft()
	{
		if (_previewPage is { } page)
		{
			ForgetPreviewPage(page);
		}

		if (!string.Equals(_pickBeforePreview, StoryLanguages.Pick(), StringComparison.Ordinal))
		{
			BackgroundWork.Run(FallbackArea.Store, RedrawAfterPreviewAsync, FallbackReason.StoreFailed); // Slice 698 B4: a switch made in the preview shows in the shop it returns to
		}
	}

	private async Task RedrawAfterPreviewAsync()
	{
		await PageReturnedAsync(); // never inline: a pop ends inside the page's own Loaded event on Windows
		_pickBeforePreview = StoryLanguages.Pick();
		RedrawForStoryLanguage();
	}

	// The preview page is gone for any reason (Back, an end choice, a failed push): the store is an ordinary tab again. The gallery's next appearing settles whether the tab is still wanted (a grown-up mode that ended, another tab) and closes it as before.
	private void ForgetPreviewPage(ReadingPage page)
	{
		page.PreviewLeft -= OnPreviewPageLeft;
		if (ReferenceEquals(_previewPage, page))
		{
			_previewPage = null;
		}
	}

	// The reading screen of a preview: the normal ReadingPage on the preview's own library and voices (never the shelf's), marked as a preview before it loads.
	private ReadingPage NewPreviewPage(StoreRow row, PreviewOpened opened, bool keptOnly)
	{
		Story story = opened.Story!;
		var session = new ReadingSession(_previewStore.Voicing, _services.GetRequiredService<IRecordingPlayer>(), _previewStore.Library);
		var page = new ReadingPage(session, _previewStore.Library, new PreviewServices(_services, _previewStore.Voicing), _usage);
		string? cover = story.CoverImageFile is { } file ? _previewStore.Library.TryResolveFile(story.Id, file) : null;
		var end = new PreviewEndInfo(row.Title, cover); // Slice 775 C3: the end of a preview sells nothing, so it carries no price or plan
		IReadOnlyList<string> languages = PreviewCache.SwitchableLanguages(row.Item, StoryLanguages.Current().All); // Slice 693 B3: the language button shows when two or more of the user's languages have preview sound
		page.MarkPreview(new PreviewReading(row.Item, opened.ReadingLanguage, opened.PageCount, opened.HasSound, end, choice => PreviewChosenAsync(row, choice), UsageDetail.PreviewFromBookPage, PreviewRailChosenAsync, languages, OpenPreviewInAsync(row.Item, keptOnly)));
		page.Load(story);
		return page;
	}

	// Slice 693 B3: the reading page's language switch asks the preview's own store for another language: the story is kept, so only that language's sound is fetched.
	private Func<string, CancellationToken, Task<PreviewOpened>> OpenPreviewInAsync(StoreItem item, bool keptOnly) =>
		(language, cancel) => _previewStore.OpenAsync(item, language, cancel, keptOnly);

	// Slice 648 F1 (W3): a tab or the lock pressed in the Windows preview's rail. The reading page has already closed the preview (voice stopped, the page left); the corner now does what the same press does from the store.
	private async Task PreviewRailChosenAsync(CornerTab? tab)
	{
		await PageReturnedAsync();
		if (!_mode.IsGrownUp)
		{
			return; // the corner locked while the preview was open: the gallery has closed the store already
		}

		if (tab is { } open)
		{
			_mode.SelectTab(open);
		}
		else
		{
			_mode.Lock(LockCloseDetail.Tap);
		}
	}

	// Slice 720 A2: on Windows a page pop ends inside WinUI's Loaded event of the page returned to, and taking views out during that event kills the app, so what follows a pop waits here for the UI thread's next turn (always queued, never inline).
	private Task PageReturnedAsync() => Dispatcher.DispatchAsync(() => { });

	// Slice 775 C3: a preview a grown-up opened here ends back on this book page, whichever way the end sheet was left; the corner stays unlocked and nothing is bought or offered from the sheet.
	private async Task PreviewChosenAsync(StoreRow row, PreviewEndChoice choice)
	{
		await PageReturnedAsync(); // a pop ends inside the page's own Loaded event on Windows: whatever follows waits for the next turn
		PreviewStore.Mark($"book page again after {StoreUsage.EndChoiceOf(choice)} id={row.Item.Id}"); // Debug-visible branch marker
	}

	private INavigation? HostNavigation()
	{
		Element? element = this;
		while (element is not null and not Page)
		{
			element = element.Parent;
		}

		return (element as Page)?.Navigation;
	}

	private void SetPreviewFailed(bool failed)
	{
		_previewFailed = failed;
		BookPreviewFailed.IsVisible = failed;
	}

	/// <summary>Rule 7: the button needs the network or a kept copy of the listed version. A test-store preview is a local asset and always reachable.</summary>
	private bool PreviewReachable(StoreItem item)
	{
#if DINO_TEST_BOOKS
		if (item.PreviewUrl is { } url && Testing.TestStore.Serves(url))
		{
			return true;
		}
#endif
		return !NetworkProbe.IsOffline() || _previewStore.Holds(item); // the app's own rule (None and Local are offline), so the Debug fake-offline hook reaches it
	}

	// Rule 7 follows the network while the book page is open: the button appears when it comes back and goes when it leaves. Watched from the page's opening to its closing, on the main thread.
	private void WatchNetworkForPreview()
	{
		if (_previewNetworkWatched)
		{
			return;
		}

		_previewNetworkWatched = true;
		Connectivity.Current.ConnectivityChanged += OnPreviewNetworkChanged;
#if DEBUG
		NetworkProbe.OverrideChanged += OnPreviewNetworkOverrideChanged;
#endif
	}

	private void UnwatchNetworkForPreview()
	{
		if (!_previewNetworkWatched)
		{
			return;
		}

		_previewNetworkWatched = false;
		Connectivity.Current.ConnectivityChanged -= OnPreviewNetworkChanged;
#if DEBUG
		NetworkProbe.OverrideChanged -= OnPreviewNetworkOverrideChanged;
#endif
	}

	private void OnPreviewNetworkChanged(object? sender, ConnectivityChangedEventArgs e) => MainThread.BeginInvokeOnMainThread(RefreshBookPageForNetwork);

#if DEBUG
	private void OnPreviewNetworkOverrideChanged(object? sender, EventArgs e) => MainThread.BeginInvokeOnMainThread(RefreshBookPageForNetwork);
#endif

	private void RefreshBookPageForNetwork()
	{
		if (_bookOpen)
		{
			RefreshBookPage();
		}
	}

	private void RecordBookPageOpened(StoreItem item) =>
		_usage.RecordShelfBook(UsageEventName.BookPageOpened, item.Id, item.Language, StoreOrigin.Hold.TakeForBook(item.Id, _justArrivedIds.Contains(item.Id))); // Slice 648 E5b; Slice 724 part A: the origin of a visit that began on the new-books pop-up; Slice 775 C4: or on "For grown-ups" at the end of a preview

	// Slice 648 E5b: where from is one of StoreUsage.PlusOpenedFrom; Slice 793: from a book's page the count names that book (a shelf count), else none.
	private void RecordPlusOpened(string from, string? bookId)
	{
		if (bookId is null)
		{
			_usage.RecordGeneral(UsageEventName.DinoPlusOpened, UsageEvent.NoLanguage, from);
			return;
		}

		_usage.RecordShelfBook(UsageEventName.DinoPlusOpened, bookId, UsageEvent.NoLanguage, from);
	}

	private void RecordFiltersApplied(IEnumerable<StoreChoice> choices)
	{
		foreach (StoreChoice choice in choices)
		{
			_usage.RecordGeneral(UsageEventName.FilterApplied, UsageEvent.NoLanguage, StoreFilter.UsageIdOf(choice)); // Slice 648 E5b; Slice 776 part C: an Author filter is the word "author", never the name: a filter switched on, never one switched off
		}
	}
}

/// <summary>A service provider for the reading screen of a free preview: it hands out the preview's own <see cref="StoryVoicing"/> (its sound packs) and the app's services for everything else.</summary>
internal sealed class PreviewServices(IServiceProvider inner, StoryVoicing voicing) : IServiceProvider
{
	public object? GetService(Type serviceType) => serviceType == typeof(StoryVoicing) ? voicing : inner.GetService(serviceType);
}
