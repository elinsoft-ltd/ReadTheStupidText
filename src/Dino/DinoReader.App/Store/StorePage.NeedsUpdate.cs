using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Application.Usage;
using Sirous.Reading.Mobile.Shared.Waiting;
using UsageEventName = DinoReader.Core.UsageEventName;

namespace DinoReader;

// Slice 806 part D: a book whose sound, in the language it would open in, only a newer app can read. Its card says so on the cover, its page keeps Get, Buy and the preview still with the owner's words beside them, and the words open
// the app's store page behind the grown-ups' gate. The rules are Core's (StoreItem.SoundNeedsNewerApp, BookPagePlan.NeedsNewerApp) and the counts' too (CardUpdateWatch, PageUpdateCounter).
public partial class StorePage
{
	private const string NeedsUpdateId = "StoreBookNeedsUpdate";
	private const double StillOpacity = 0.45; // a button that cannot be pressed now
	private const double WordsBesideGap = 12;
	private const double NeedsUpdateSize = 15;
	private static readonly Color NeedsUpdateInk = Color.FromArgb("#3f3bc4");

	private readonly CardUpdateWatch _cardUpdates = new();
	private readonly PageUpdateCounter _pageUpdates = new();
	private Label? _needsUpdate;

	// Called wherever a row is planned: what its card says follows the list, the story language and the shelf.
	private void MarkReader(StoreRow row)
	{
		row.UpdateWordsOnCard ??= OnCardUpdateWords;
		row.SetNeedsNewerApp(_client.NeedsNewerApp(row.Item));
	}

	private void MarkReaders()
	{
		foreach (StoreRow row in _allRows.ToList())
		{
			MarkReader(row);
		}
	}

	// ---- the counts (needs_app_update_shown, needs_app_update_tapped) ----

	private void OnCardUpdateWords(StoreRow row, bool up)
	{
		if (!up)
		{
			_cardUpdates.WentAway(row.Item.Id);
		}
		else if (_cardUpdates.CameUp(row.Item.Id))
		{
			CountNeedsUpdate(UsageEventName.NeedsAppUpdateShown, row.Item, NeedsAppUpdateUsage.StoreCard);
		}
	}

	private void BeginCardUpdateCounts()
	{
		IReadOnlyList<string> up = _cardUpdates.Begin();
		foreach (StoreRow row in _allRows.Where(r => up.Contains(r.Item.Id, StringComparer.OrdinalIgnoreCase)).ToList())
		{
			CountNeedsUpdate(UsageEventName.NeedsAppUpdateShown, row.Item, NeedsAppUpdateUsage.StoreCard);
		}
	}

	private void CountPageNeedsUpdate(StoreRow row, BookPagePlan plan)
	{
		if (plan.NeedsNewerApp && _pageUpdates.Take(_bookVisit, _client.OpeningLanguageOf(row.Item)))
		{
			CountNeedsUpdate(UsageEventName.NeedsAppUpdateShown, row.Item, NeedsAppUpdateUsage.BookPage);
		}
	}

	private void CountNeedsUpdate(string name, StoreItem item, string place) => _usage.RecordShelfBook(name, item.Id, _client.OpeningLanguageOf(item), place);

	// ---- the book page ----

	// Get, Buy, Try again and the preview stand still, and the words stand beside the button that shows; with no main button, beside the preview; with neither, in their own place above the strips.
	private void DrawNeedsUpdate(BookPagePlan plan)
	{
		Grid[] hosts = [BookGetButton, BookBuyButton, BookTryAgainButton, BookPreviewButton];
		foreach (Grid host in hosts)
		{
			SetStill(host, plan.NeedsNewerApp);
		}

		Element? place = plan.NeedsNewerApp ? hosts.FirstOrDefault(host => host.IsVisible) ?? (Element)BookNeedsUpdateSlot : null; // BookBuyButton's own visibility follows its card's
		if (ReferenceEquals(_needsUpdate?.Parent, place))
		{
			return; // already there, or not wanted and not there: every redraw comes here
		}

		TakeNeedsUpdateOut(hosts);
		if (place is not null)
		{
			PutNeedsUpdate(_needsUpdate ??= NewNeedsUpdate(), place as Grid);
		}
	}

	private static void SetStill(Grid host, bool still)
	{
		foreach (View part in host.Children.OfType<View>().Where(part => part.AutomationId != NeedsUpdateId))
		{
			part.Opacity = still ? StillOpacity : 1;
			if (part is Button press)
			{
				press.IsEnabled = !still;
			}
		}
	}

	private void PutNeedsUpdate(Label words, Grid? beside)
	{
		if (beside is null)
		{
			BookNeedsUpdateSlot.Content = words;
			BookNeedsUpdateSlot.IsVisible = true;
			return;
		}

		beside.ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)];
		beside.ColumnSpacing = WordsBesideGap;
		beside.Add(words, 1);
	}

	private void TakeNeedsUpdateOut(IReadOnlyList<Grid> hosts)
	{
		BookNeedsUpdateSlot.Content = null;
		BookNeedsUpdateSlot.IsVisible = false;
		foreach (Grid host in hosts.Where(host => host.Children.Any(part => ReferenceEquals(part, _needsUpdate))))
		{
			host.Remove(_needsUpdate);
			host.ColumnDefinitions = [];
			host.ColumnSpacing = 0;
		}
	}

	private Label NewNeedsUpdate()
	{
		string words = AppResources.BookPage_NeedsUpdate;
		var label = new Label
		{
			AutomationId = NeedsUpdateId,
			Text = words,
			FontSize = NeedsUpdateSize,
			FontAttributes = FontAttributes.Bold,
			LineHeight = 1.3,
			TextColor = NeedsUpdateInk,
			TextDecorations = TextDecorations.Underline,
			MinimumHeightRequest = TouchTarget,
			VerticalOptions = LayoutOptions.Center,
			VerticalTextAlignment = TextAlignment.Center,
			FlowDirection = UiFlow.ForText(words),
			FontFamily = DinoFonts.ForText(words, DinoFonts.Ui),
		};
		SemanticProperties.SetDescription(label, words);
		AutomationProperties.SetIsInAccessibleTree(label, true);
		var tap = new TapGestureRecognizer();
		tap.Tapped += OnNeedsUpdateTapped;
		label.GestureRecognizers.Add(tap);
		return label;
	}

	// event-handler: the words beside the buttons; the work runs through BackgroundWork.Run
	private async void OnNeedsUpdateTapped(object? sender, TappedEventArgs e) // no-tap-count: counted as needs_app_update_tapped (book_page)
	{
		if (_bookRow is not { } row || HostNavigation() is not { } navigation)
		{
			return;
		}

		CountNeedsUpdate(UsageEventName.NeedsAppUpdateTapped, row.Item, NeedsAppUpdateUsage.BookPage);
		await BackgroundWork.Run(FallbackArea.Store, () => UpdatePage.GatedUpdateAsync(_services.GetRequiredService<GrownUpGate>(), navigation), FallbackReason.StoreFailed); // the shelf cover's own path (Slice 801): the gate is never skipped
	}

	// ---- the check at every press and every automatic download ----

	/// <summary>True when only a newer app reads this book: nothing of it is fetched or bought, and its card and page say so. Asked again at the press, since the list may have changed after the button was drawn.</summary>
	private bool KeptForNewerApp(StoreRow row)
	{
		if (!_client.NeedsNewerApp(row.Item))
		{
			return false;
		}

		MarkReader(row);
		RefreshBookPage();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[NeedsUpdate] kept id={row.Item.Id}");
#endif
		return true;
	}

	// Slice 806 D1: after an update the saved list may be an older app's: it is read again, behind the usual wait, before a preview is fetched from it or a book is sold from it. Done at once in every other case.
	private async Task<DownloadOutcome> ReadOwnListBehindWaitAsync(StoreRow row, string waiting)
	{
		if (_client.ListIsOwn)
		{
			return DownloadOutcome.Done;
		}

		DownloadOutcome read = await _wait.RunAsync(WaitStage.GettingFile, waiting, canCancel: true, async cancel =>
		{
			using CancellationTokenSource link = CancellationTokenSource.CreateLinkedTokenSource(cancel, _lifetime.Token); // Cancel on the wait, or leaving the page, stops it
			return await _client.ReadOwnListAsync(link.Token);
		});
		if (read == DownloadOutcome.Done)
		{
			await LoadBookDetailsAsync(row);
		}

		return read;
	}
}
