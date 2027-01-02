using System.ComponentModel;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Net;
using Sirous.Reading.Application.Usage;
using UsageEventName = DinoReader.Core.UsageEventName;

namespace DinoReader;

// Slice 648 part C (mock boards 2 and 6b, phone layout): the book page. The rules are in DinoReader.Core (BookPagePlan, StorePills, BookPageRows); this file only draws them and wires the buttons.
// A card opens the page; its main button carries every state the card's pill had (Get, Buy, Try again, the ring and its Cancel, On the shelf, the waiting note, the strips) and runs the same Get and Buy code.
public partial class StorePage
{
	private static readonly TimeSpan PictureLoadingDelay = TimeSpan.FromMilliseconds(500); // a picture that arrives within 500 ms shows no spinner (the shared loading rule)
	private const int InsideCount = 3; // owner decision 9: the book's own first 3 page pictures
	private const double BlurbLineHeight = 1.5; // the XAML's own value
	private const double RightToLeftBlurbLineHeight = 1.8; // board 5: Vazirmatn needs the taller line
	private double RowCardWidth => _sizes.BookRowCard; // Slice 648 F2: 118 on the phone, 140 on the iPad boards (StoreLayout)
	private double InsideTileWidth => _sizes.InsideTileWidth;
	private double InsideTileHeight => _sizes.InsideTileHeight;
	private static readonly Color InsideTileFill = Color.FromArgb("#F0E8D8");

	private StoreRow? _bookRow;
	private bool _bookCancelShown; // Slice 739 D4: this download's first Cancel showing has been counted
	private bool _bookOpen;
	private int _bookVisit; // bumped per open: a picture or timer from an earlier open is ignored
	private bool _bookRefreshQueued;
	private bool _bookProgressQueued;
	private CancellationTokenSource? _bookCancel;
	private Label _bookLikeSeeAll = null!; // Slice 698 C3: made once by the constructor
	private const string BookLikeSeeAllId = "StoreBookLikeSeeAll";

	// Slice 698 C3 (board D5): the home rows' "See all" beside "If you like this one", shown on two panes only (ApplyBookLikeHeader).
	private void AddBookLikeSeeAll()
	{
		_bookLikeSeeAll = NewSeeAll(AppResources.BookPage_IfYouLike, BookLikeSeeAllId, OnBookLikeSeeAll);
		_bookLikeSeeAll.IsVisible = false;
		BookLikeHeader.Add(_bookLikeSeeAll, 1);
		AddBookAuthorSeeAll();
	}

	private Label _bookAuthorSeeAll = null!; // Slice 776 B: "See all" beside "More by <name>", made with the like row's
	private string? _bookAuthorWriter; // the writer "More by" and its "See all" open, for the book on the page
	private const string BookAuthorSeeAllId = "StoreBookAuthorSeeAll";

	private void AddBookAuthorSeeAll()
	{
		_bookAuthorSeeAll = NewSeeAll(string.Empty, BookAuthorSeeAllId, OnBookAuthorSeeAll);
		BookAuthorHeader.Add(_bookAuthorSeeAll, 1);
	}

	// "See all" of "More by <name>": the writer's page (counted as author_opened, more_by).
	private void OnBookAuthorSeeAll()
	{
		if (_bookAuthorWriter is { } writer && _bookRow is { } row)
		{
			OpenAuthor(writer, StoreUsage.AuthorFromMoreBy, row);
		}
	}

	// The writer's name link on the book page (counted as author_opened, book_page).
	private void OnBookAuthorLinkTapped(string writer)
	{
		if (_bookRow is { } row)
		{
			OpenAuthor(writer, StoreUsage.AuthorFromBookPage, row);
		}
	}

	// A link to each original writer's page under the credits line (a retelling credit and "Traditional" are plain text, Decision 179): the name in the story language, read as "Books by <name>".
	private void FillBookAuthorLinks(StoreRow row, string credits)
	{
		BookAuthorLinks.Children.Clear();
		string language = StoryLanguages.ShopContentLanguage();
		foreach (string writer in BookPageRows.Writers(row.Item))
		{
			string name = StoreSearch.NameIn(WordsOf(row), writer, language);
			string own = writer;
			var link = new Label { Text = name, AutomationId = "StoreBookAuthorLink", FontSize = 13.5, FontAttributes = FontAttributes.Bold, TextColor = Link, TextDecorations = TextDecorations.Underline, HeightRequest = TouchTarget, VerticalTextAlignment = TextAlignment.Center, Padding = new Thickness(0, 0, 14, 0), FlowDirection = UiFlow.ForText(name) };
			link.FontFamily = DinoFonts.ForText(name, DinoFonts.Ui);
			SemanticProperties.SetDescription(link, AppResources.Format(AppResources.BookPage_AuthorOpen, name));
			AutomationProperties.SetIsInAccessibleTree(link, true);
			var tap = new TapGestureRecognizer();
			tap.Tapped += (_, _) => OnBookAuthorLinkTapped(own); // no-tap-count: opening an author page is counted as author_opened (book_page)
			link.GestureRecognizers.Add(tap);
			KeyboardTap.Make(link, () => OnBookAuthorLinkTapped(own)); // Slice 831 item 4: Tab reaches it, Enter opens it
			BookAuthorLinks.Children.Add(link);
		}

		BookAuthorLinks.IsVisible = BookAuthorLinks.Children.Count > 0;
		string names = string.Join(", ", BookAuthorLinks.Children.OfType<Label>().Select(link => link.Text));
		if (BookAuthorLinks.IsVisible && string.Equals(names, credits, StringComparison.Ordinal))
		{
			BookAuthor.IsVisible = false; // the links already say the credits
		}
	}

	// All books with no filter; the book page closes, so Back there behaves as after any See all. The author and search pages lie above All books, so both close first.
	private void OnBookLikeSeeAll()
	{
		if (_bookOpen)
		{
			UiUsage.Tap(UiControls.LikeSeeAll);
		}

		CloseAuthors();
		CloseSearch();
		OpenAllBooks(null);
	}

	// no-tap-count (the book page's navigation): opening a card and going back are not counted controls; the actions on the page (Get, Buy) count as the card's pill did
	private void OnBookBackClicked(object? sender, EventArgs e) // no-tap-count: see above
	{
		GoBackFromBook(); // Slice 648 F3: in two panes Back returns to the book before this one
	}

	// event-handler: a button click; the work runs through BackgroundWork.Run
	private async void OnBookMainClicked(object? sender, EventArgs e)
	{
		StoreRow? row = _bookRow;
		// Slice 352: the main button is the old Get pill, counted the same way, then the tap runs as background work
		await BackgroundWork.Run(FallbackArea.Store, () => { UiUsage.Tap(UiControls.Download); return BookMainTappedAsync(row); }, FallbackReason.StoreFailed);
	}

	// Slice 739 D1/D4: Cancel on a downloading book (purchase wait, network wait, book, audio). Counted here by where it was pressed (download_cancel_tapped); the run is stopped even when the page only joined it (D2).
	private void OnBookCancelClicked(object? sender, EventArgs e)
	{
		if (_bookRow is not { } row || !DownloadCancelRules.IsCancelVisible(row.IsDownloading, row.IsCancelling))
		{
			return;
		}

		_usage.RecordDownloadCancelTapped(row.Item.Id, row.Item.Language, _client.CancelStageOf(row.Item.Id, row.IsWaitingForStore));
		_client.CancelRun(row.Item.Id); // first: the run's end must find the "cancelled by the user" note
		row.CancelDownload();
	}

	private async Task BookMainTappedAsync(StoreRow? row)
	{
		if (row is null || !_mode.IsGrownUp)
		{
			return;
		}

		PromotePeek(row); // Slice 648 F3 review 3: Get or Buy on the right pane's first book makes it an opened one, so a fold during the download or the purchase keeps it
		// Slice 648c review #2: the plan at the tap (after the grown-up check) is the one that draws the button now, so the press does what the label said; BuyAsync and GetAsync work from any row state (the replan after them corrects it).
		switch (BookPagePlan.Choose(BookInputOf(row)).Tap)
		{
			case BookTap.Buy:
				await _busy.RunAsync(() => BuyAsync(row));
				break;
			case BookTap.Get:
				await GetAsync(row);
				break;
		}
	}

	/// <summary>Opens the book page for <paramref name="row"/> (a card, or a card of the page's own rows).</summary>
	private void OpenBookPage(StoreRow row, BookOpen kind = BookOpen.Tap)
	{
		_bookCancel?.Cancel();
		_bookCancel = new CancellationTokenSource();
		if (_bookRow is not null)
		{
			_bookRow.PropertyChanged -= OnBookRowChanged;
			if (kind == BookOpen.Tap && _bookOpen && !_peek && !ReferenceEquals(_bookRow, row))
			{
				_bookTrail.Add(_bookRow); // Slice 648 F3 (D3): a book opened from this page's rows or from the home keeps the one on screen to go back to
			}
		}

		bool otherBook = _bookRow?.Item.Id != row.Item.Id;
		_bookRow = row;
		_bookOpen = true;
		_peek = kind == BookOpen.Peek;
		int visit = ++_bookVisit;
		row.PropertyChanged += OnBookRowChanged;
		WatchNetworkForPreview(); // Slice 648 E3 rule 7: the preview button follows the network while this page is open
		SetPreviewFailed(false); // a failure of an earlier book's preview says nothing here
		if (kind == BookOpen.Tap)
		{
			RecordBookPageOpened(row.Item); // Slice 648 E5b: only a tap is an opening, never the right pane's first book or a Back
		}

		BookBackHost.IsVisible = !_peek;
		ShowPage(BookPage);
		SyncCoveredPages();
		ScrollBookPageToTop(otherBook);
		FillBookHeader(row);
		BindableLayout.SetItemsSource(BookStrips, new[] { row });
		FillBookRows(row);
		StartBookPictures(row, visit);
		RefreshBookPage();
		LoadBookDetails(row); // Slice 789 C2: what only this page shows; the card's own columns are drawn already
	}

	// Two panes: the right screen scrolls on its own. The same book opened again (the right pane's first book rebuilt, or back after a fold) keeps its place there.
	private void ScrollBookPageToTop(bool otherBook)
	{
		BackgroundWork.Run(FallbackArea.Store, () => BookScroll.ScrollToAsync(0, 0, false), FallbackReason.StoreFailed);
		if (otherBook)
		{
			BackgroundWork.Run(FallbackArea.Store, () => BookRightScroll.ScrollToAsync(0, 0, false), FallbackReason.StoreFailed);
		}
	}

	private void CloseBookPage()
	{
		if (!_bookOpen)
		{
			return;
		}

		_bookOpen = false;
		_peek = false;
		HideThankYou(); // Slice 775 D4: a page that closes (a lock, the end of a visit) leaves no "Thank you!" behind
		_bookTrail.Clear(); // a page that closes (Back on a phone, the end of a visit, "Back to the store") forgets the books before it
		UnwatchNetworkForPreview();
		_bookCancel?.Cancel();
		if (_bookRow is not null)
		{
			_bookRow.PropertyChanged -= OnBookRowChanged;
		}

		BookPage.IsVisible = false;
		SyncCoveredPages();
		ReleaseRowCards(BookAuthorRow);
		ReleaseRowCards(BookLikeRow);
		BookCoverSpinner.IsVisible = false; // a late picture finds a new visit number and no longer touches it
		_bookVisit++; // a picture still loading finds a new visit number and does nothing
		BindableLayout.SetItemsSource(BookStrips, null);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[BookPage] closed");
#endif
		SyncRightPane(); // Slice 648 F3: in two panes the right pane shows the home's first book again (never from a left visit)
	}

	// A row's state changed (a download step, a replan): redraw once on the main thread, however many names the row raised.
	private void OnBookRowChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (StoreRowChange.IsProgressOnly(e.PropertyName))
		{
			QueueBookProgress(); // Slice 739 A3: a download step moves only the ring, the percentage and its spoken description
			return;
		}

		if (_bookRefreshQueued)
		{
			return;
		}

		_bookRefreshQueued = true;
		Dispatcher.Dispatch(() =>
		{
			_bookRefreshQueued = false;
			RefreshBookPage();
		});
	}

	// Slice 739 A3: one small update per main-thread turn, however many steps arrived; a full redraw queued after it covers the same fields.
	private void QueueBookProgress()
	{
		if (_bookProgressQueued || _bookRefreshQueued)
		{
			return;
		}

		_bookProgressQueued = true;
		Dispatcher.Dispatch(() =>
		{
			_bookProgressQueued = false;
			if (_bookOpen && _bookRow is { } row)
			{
				DrawBookProgress(row);
			}
		});
	}

	private void DrawBookProgress(StoreRow row)
	{
		BookRing.Progress = row.Progress;
		BookProgressText.Text = row.ProgressText;
		SemanticProperties.SetDescription(BookDownloading, row.ProgressHint);
	}

	// Slice 739 D1/D4: Cancel shows for the whole download (never once pressed, until the cancelled run has ended); its first showing in a download is counted once.
	private void DrawBookCancel(StoreRow row, bool downloadShown)
	{
		bool visible = downloadShown && DownloadCancelRules.IsCancelVisible(row.IsDownloading, row.IsCancelling);
		BookCancelWait.IsVisible = visible;
		if (!row.IsDownloading)
		{
			_bookCancelShown = false;
		}
		else if (visible && !_bookCancelShown)
		{
			_bookCancelShown = true;
			_usage.RecordDownloadCancelShown(row.Item.Id, row.Item.Language);
		}
	}

	private void FillBookHeader(StoreRow row)
	{
		StoreItem item = row.Item;
		BookTitle.Text = row.Title;
		BookTitle.FontFamily = row.TitleFont;
		BookTitle.FlowDirection = UiFlow.ForText(row.Title); // Slice 698 A3: a right-to-left title sits at the right edge (its own Start)
		DinoFonts.ApplyBold(BookTitle); // the family write above drops the SemiBold face an earlier walk gave, so the bold rule runs again here (board: 600)
		FillBookAuthor(row);
		BookBadges.Tags = row.Badges;
		BookInfo.Text = BookPageText.Info(item);
		BookInfo.IsVisible = BookInfo.Text.Length > 0;
		FillBookFlags(item);
		FillBookBlurb(row);
		FillBookPaperback(item);
	}

	// Slice 775 part E (mock Paper): "Buy the paperback, On Amazon", under the book's buttons. The choice is DinoReader.Core's (PaperbackLink.Choose: the story language's link, else the English one, "in English"; none, no row);
	// this only draws it, so a story-language change (which draws the header again) moves the row with it. It opens in the system browser on every platform; the address is checked again here, and a link the app does not accept shows no row.
	private const double PaperbackRowMinHeight = 60;
	private const double PaperbackIconStroke = 2.2;
	private const double PaperbackRowRadius = 18;
	private const double PaperbackTitleSize = 15;
	private const double PaperbackShopSize = 12.5;
	private Border? _bookPaperback;
	private Label _bookPaperbackTitle = null!;
	private Label _bookPaperbackShop = null!;
	private PaperbackLink.Choice? _bookPaperbackChoice;
	private readonly PaperbackShownCounter _paperbackCounter = new();

	private void FillBookPaperback(StoreItem item)
	{
		PaperbackLink.Choice? choice = item.PaperbackFor(StoryLanguages.ShopContentLanguage());
		_bookPaperbackChoice = choice;
		if (choice is null)
		{
			if (_bookPaperback is not null)
			{
				_bookPaperback.IsVisible = false;
			}

			return;
		}

		Border row = _bookPaperback ??= BuildBookPaperbackRow();
		_bookPaperbackTitle.Text = AppResources.BookPage_Paperback;
		_bookPaperbackShop.Text = choice.InEnglish ? AppResources.BookPage_PaperbackShopEnglish : AppResources.BookPage_PaperbackShop;
		_bookPaperbackTitle.FlowDirection = UiFlow.ForText(_bookPaperbackTitle.Text); // only the words, never the row (Slice 96): the icons keep their sides
		_bookPaperbackShop.FlowDirection = UiFlow.ForText(_bookPaperbackShop.Text);
		SemanticProperties.SetDescription(row, choice.InEnglish ? AppResources.BookPage_PaperbackSpokenEnglish : AppResources.BookPage_PaperbackSpoken);
		row.IsVisible = true;
		if (!ReferenceEquals(row.Parent, BookButtons))
		{
			BookButtons.Children.Add(row);
		}

		CountPaperbackShown(item, choice);
	}

	// Slice 775 E5: once per page opening and link language, never on a redraw (the rule is PaperbackShownCounter's).
	private void CountPaperbackShown(StoreItem item, PaperbackLink.Choice choice)
	{
		if (_paperbackCounter.Take(_bookVisit, choice) is { } language)
		{
			_usage.RecordShelfBook(UsageEventName.PaperbackShown, item.Id, item.Language, language);
		}
	}

	private Border BuildBookPaperbackRow()
	{
		_bookPaperbackTitle = new Label { FontSize = PaperbackTitleSize, FontAttributes = FontAttributes.Bold, TextColor = BookPriceInk };
		_bookPaperbackShop = new Label { FontSize = PaperbackShopSize, TextColor = Color.FromArgb("#5a5470") };
		var words = new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { _bookPaperbackTitle, _bookPaperbackShop } };
		var book = new IconView { Kind = IconKind.Paperback, Color = BookPriceInk, Size = 24, StrokeWidth = PaperbackIconStroke, VerticalOptions = LayoutOptions.Center };
		var outside = new IconView { Kind = IconKind.OpensOutside, Color = Color.FromArgb("#5a5470"), Size = 18, StrokeWidth = PaperbackIconStroke, VerticalOptions = LayoutOptions.Center };
		var grid = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }, ColumnSpacing = 12 };
		grid.Add(book, 0);
		grid.Add(words, 1);
		grid.Add(outside, 2);
		var row = new Border
		{
			// At least the mock's height, never a fixed one: larger system text or a long translation makes the two lines taller.
			AutomationId = "StoreBookPaperback", MinimumHeightRequest = PaperbackRowMinHeight, Padding = new Thickness(14, 8), BackgroundColor = Colors.White, Stroke = Color.FromArgb("#e6dcc8"), StrokeThickness = 1.5,
			StrokeShape = new RoundRectangle { CornerRadius = PaperbackRowRadius }, Content = grid,
		};
		SemanticProperties.SetHint(row, string.Empty);
		var tap = new TapGestureRecognizer();
		tap.Tapped += OnBookPaperbackTapped; // no-tap-count: counted as paperback_opened inside OpenPaperbackAsync, not as a control
		row.GestureRecognizers.Add(tap);
		KeyboardTap.Make(row, () => OnBookPaperbackTapped(row, null!)); // Slice 831 item 4: Tab reaches it, Enter opens it
		return row;
	}

	// event-handler: a tap; the address is the one drawn, checked again, and opens in the system browser (outside the guard, like the terms link: leaving for a website locks).
	private async void OnBookPaperbackTapped(object? sender, TappedEventArgs e)
	{
		if (_bookPaperbackChoice is not { } choice || _bookRow is not { } row || !PaperbackLink.IsAcceptable(choice.Url) || _external.IsActive)
		{
			return;
		}

		await BackgroundWork.Run(FallbackArea.Store, () => OpenPaperbackAsync(row.Item, choice), FallbackReason.StoreFailed);
	}

	// Slice 775 E5: a tap counts only when the system took the link; the book and the language are the tapped row's, whatever the page shows by then.
	private async Task OpenPaperbackAsync(StoreItem item, PaperbackLink.Choice choice)
	{
		if (await Launcher.Default.OpenAsync(new Uri(choice.Url)))
		{
			_usage.RecordShelfBook(UsageEventName.PaperbackOpened, item.Id, item.Language, choice.Language);
		}
	}

	// Slice 775d batch 3 (mock Book): on one pane the page reads cover, title, author, facts, the languages line (under the facts, no heading), Preview, the blurb (no heading), "Keep the story going", the cards. The two headings
	// show on a tablet and on two panes only (StoreSizes.BookHeadings), each with what it heads.
	private void ShowBookHeadings()
	{
		BookAboutTitle.IsVisible = _sizes.BookHeadings && BookBlurb.IsVisible;
		BookLanguagesTitle.IsVisible = _sizes.BookHeadings && BookLanguages.IsVisible;
	}

	private const double FlagLineSize = 24;
	private const double FlagLineRing = 1.5;
	private const double FlagLineMoreSize = 13.5;
	private static readonly Color FlagLineRingColour = Color.FromRgba(43 / 255.0, 37 / 255.0, 64 / 255.0, 0.12);

	// Slice 698 B3 (board 5): the Languages line is flags only, 24 dp in a 1.5 dp ring, 8 apart, then "+N more" for the rest; the shop's story language leads. Nothing here is text of the book, so it is not read as names.
	private void FillBookFlags(StoreItem item)
	{
		ShopStoryLanguage.FlagsLine line = BookPageText.LanguageFlags(item, StoryLanguages.ShopContentLanguage());
		BookLanguages.Children.Clear();
		foreach (string language in line.Shown)
		{
			BookLanguages.Children.Add(new FlagRing(language, FlagLineSize, FlagLineRing, FlagLineRingColour));
		}

		if (line.More > 0)
		{
			BookLanguages.Children.Add(new Label { Text = BookPageText.MoreFlags(line.More), FontSize = FlagLineMoreSize, TextColor = Color.FromArgb("#5a5470"), VerticalOptions = LayoutOptions.Center });
		}

		BookLanguages.IsVisible = line.Shown.Count > 0;
		ShowBookHeadings();
		SemanticProperties.SetDescription(BookLanguages, StoryLanguages.Names(line.Shown));
	}

	// Slice 698 A2 (board 5): the author line under the title, in the story language, muted; hidden when empty. Direction and font follow its own text, Start alignment as the title.
	private void FillBookAuthor(StoreRow row)
	{
		string credits = ShopStoryLanguage.AuthorLine(row.ShopText); // the credits in the story language; empty hides the line (never the card's language-name fallback)
		BookAuthor.Text = credits;
		BookAuthor.IsVisible = credits.Length > 0;
		BookAuthor.FlowDirection = UiFlow.ForText(credits);
		BookAuthor.FontFamily = DinoFonts.ForText(credits, DinoFonts.Ui);
		FillBookAuthorLinks(row, credits);
		FillBookAuthorHeading(row);
	}

	// The story language (Slice 698 A2), English when the book has none in it; a book with no blurb shows none. Its direction, font and line height follow its own text (A3).
	private void FillBookBlurb(StoreRow row)
	{
		string? blurb = row.ShopText.Blurb;
		BookBlurb.Text = blurb ?? string.Empty;
		BookBlurb.IsVisible = blurb is not null;
		ShowBookHeadings();
		BookBlurb.FlowDirection = UiFlow.ForText(BookBlurb.Text);
		BookBlurb.FontFamily = DinoFonts.ForText(BookBlurb.Text, DinoFonts.Ui);
		BookBlurb.LineHeight = BookBlurb.FlowDirection == FlowDirection.RightToLeft ? RightToLeftBlurbLineHeight : BlurbLineHeight;
	}

	/// <summary>The input of the pure plan: the card plan for the book now, the row's live state, the member and price facts. The price state is the one seam for Slice 647's page-wide price notice.</summary>
	private BookPageInput BookInputOf(StoreRow row)
	{
		PurchaseSnapshot snapshot = _client.Sales.Purchases.Snapshot;
		StoreCardPlan card = PlanHere(row.Item, row.State == StoreRowState.Downloaded); // Slice 754 B3: the card's own rule, also while the settings are unknown
		string? monthly = snapshot.Prices.GetValueOrDefault(SubscriptionProducts.Monthly);
		bool bought = BookAccess.BoughtProduct(row.Item, _client.Sales.Purchases.OwnedShown) is not null; // Slice 754: as the card, also before the store has answered
		bool gone = row.Error?.Kind == HttpErrorKind.NotFound;
		PriceNotice notice = PriceNoticeNow();
		return new BookPageInput(card, row.IsFree, IsIncludedHere(row.Item), bought, row.IsDownloading, row.State == StoreRowState.Failed, gone, monthly, BookPagePriceState.Of(notice, monthly), notice,
			PreviewListed: row.Item.HasPreview, PreviewReachable: PreviewReachable(row.Item), TrialAvailable: snapshot.TrialAvailable, NeedsNewerApp: _client.NeedsNewerApp(row.Item)); // Slice 648 E3 (rule 7); Slice 775 D3: the trial words follow the store's own answer
	}

	// Slice 647's page-wide price notice, read the same way for the list's message and the book page (None while books are not sold).
	private PriceNotice PriceNoticeNow()
	{
		if (!SoldHere)
		{
			return PriceNotice.None;
		}

		return BookAccess.NoticeOf([.. _allRows.Select(r => PlanHere(r.Item, r.State == StoreRowState.Downloaded))], _client.Sales.Purchases.Answer);
	}

	/// <summary>Draws the buttons from the plan; called on open, whenever the row changes and whenever the card is drawn (a price arrived, a purchase finished).</summary>
	private void RefreshBookPage()
	{
		if (!_bookOpen || _bookRow is not { } row)
		{
			return;
		}

		BookPagePlan plan = BookPagePlan.Choose(BookInputOf(row));
		DrawBookMain(row, plan);
		PlacePreviewButtons(plan.IncludedLine);
		PlaceBlurbInButtons(plan.Main is BookMain.Buy or BookMain.None);
		BookPreviewButton.IsVisible = plan.PreviewButton;
		DrawBookPlusCard(plan);
		BookKeepGoingTitle.IsVisible = plan.Main == BookMain.Buy || plan.DinoPlusButton;
		DrawNeedsUpdate(plan); // Slice 806 D2: after every button's own visibility is set
		CountPageNeedsUpdate(row, plan);
		CountBookOfferState(row, plan);
		DinoFonts.ApplyBoldTree(BookPage); // Slice 648 D item 3: title, buttons, headings and pills take the SemiBold face after their words are set
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[BookPage] draw id={row.Item.Id} main={plan.Main} price={plan.BuyPrice ?? "none"} plus={plan.DinoPlusButton} preview={plan.PreviewButton} plusPrice={plan.PlusMonthlyPrice ?? "none"} included={plan.IncludedLine} newerApp={plan.NeedsNewerApp}");
#endif
	}

	// Slice 775 part D (mock Book): the Dino Plus card. Its trial words show only when the store said this person can have a trial (BookPagePlan.PlusTrialWords); no answer shows none.
	private void DrawBookPlusCard(BookPagePlan plan)
	{
		BookPlusCard.IsVisible = plan.DinoPlusButton;
		BookPlusButton.IsVisible = plan.DinoPlusButton;
		BookPlusLabel.Text = AppResources.BookPage_SeePlus;
		BookPlusPriceLine.Text = plan.PlusMonthlyPrice is { } monthly ? AppResources.Format(AppResources.BookPage_FromMonth, monthly) : string.Empty;
		BookPlusPriceLine.IsVisible = BookPlusPriceLine.Text.Length > 0;
		BookPlusCardLine.Text = BookPageText.PlusCardLine(plan.PlusTrialWords);
		SemanticProperties.SetDescription(BookPlusPress, string.Join(PlusSpokenSeparator, new[] { BookPlusLabel.Text, BookPlusPriceLine.Text, BookPlusCardLine.Text }.Where(words => words.Length > 0))); // the focusable element is the inner button (the wrapper and the drawn border are hidden from the tree)
	}

	private const string PlusSpokenSeparator = ", ";
	private const double BookPriceSize = 22;
	private static readonly Color BookPriceInk = Color.FromArgb("#2b2540");
	private readonly BookOfferCounter _offerCounter = new();
	private bool _blurbAtTheCards = true; // what the last draw asked PlaceBlurbInButtons for; the xaml's own place

	// Slice 775d batch 3: a plain price stands at the card's right in an Auto column, at its full natural width; the offer look takes a full width row under the title, where it wraps and cuts nothing.
	private void PlaceBookPriceHost(bool offer)
	{
		Grid.SetRow(BookPriceHost, offer ? 1 : 0);
		Grid.SetColumn(BookPriceHost, offer ? 0 : 1);
		Grid.SetColumnSpan(BookPriceHost, offer ? 2 : 1);
		BookPriceHost.HorizontalOptions = offer ? LayoutOptions.Fill : LayoutOptions.End;
	}

	// Slice 775 part D5: what a paid book's page shows about buying it, counted once for each state a visit shows (book_offer_state: buy, offer, plus_only, connect).
	private void CountBookOfferState(StoreRow row, BookPagePlan plan)
	{
		if (_offerCounter.Take(_bookVisit, plan.OfferState) is { } state)
		{
			_usage.RecordShelfBook(UsageEventName.BookOfferState, row.Item.Id, row.Item.Language, state);
		}
	}

	// Slice 693 B1: "Listen to 2 pages free" comes first for a buyer (board 2) and below "Get for free" and its included line for a member. The buttons are one stack in the phone and the tablet layouts, so one move serves both.
	// Slice 775d batch 3 (review #1): a buyer's page reads Preview, the blurb, then the cards (the mock); a page whose main button is Get, Get for free, Try again, the ring or a strip keeps its buttons above the blurb, which then ends the stack.
	private void PlaceBlurbInButtons(bool atTheCards)
	{
		_blurbAtTheCards = atTheCards;
		if (!ReferenceEquals(BookBlurb.Parent, BookButtons))
		{
			return; // a tablet, Windows and two panes place it themselves (PlaceBookBlurb)
		}

		int at = BookButtons.Children.IndexOf(BookBlurb);
		int wanted = atTheCards ? BookButtons.Children.IndexOf(BookKeepGoingTitle) - 1 : BookButtons.Children.Count - 1;
		if (at == wanted)
		{
			return; // already there: every redraw comes here, and taking the label out and putting it back lays the page out again
		}

		BookButtons.Children.Remove(BookBlurb);
		BookButtons.Children.Insert(atTheCards ? BookButtons.Children.IndexOf(BookKeepGoingTitle) : BookButtons.Children.Count, BookBlurb);
	}

	private void PlacePreviewButtons(bool belowMain)
	{
		int included = BookButtons.Children.IndexOf(BookIncludedLine);
		int at = BookButtons.Children.IndexOf(BookPreviewButton);
		if (included < 0 || at < 0 || (belowMain ? at == included + 1 : at == 0))
		{
			return; // already in place (or the stack is not built)
		}

		BookButtons.Children.Remove(BookPreviewButton);
		BookButtons.Children.Remove(BookPreviewFailed);
		int index = belowMain ? BookButtons.Children.IndexOf(BookIncludedLine) + 1 : 0;
		BookButtons.Children.Insert(index, BookPreviewButton);
		BookButtons.Children.Insert(index + 1, BookPreviewFailed);
	}

	private void DrawBookMain(StoreRow row, BookPagePlan plan)
	{
		BookGetButton.IsVisible = plan.Main is BookMain.Get or BookMain.GetForFree;
		BookGetLabel.Text = plan.Main == BookMain.GetForFree ? AppResources.BookPage_GetForFree : AppResources.Store_Get;
		SemanticProperties.SetDescription(BookGetPress, StoreText.GetHint(row.Title));
		BookBuyCard.IsVisible = plan.Main == BookMain.Buy; // the "This book" card: price (or offer), "Pay once. It stays yours." and the button
		BookBuyButton.IsVisible = plan.Main == BookMain.Buy;
		BookPriceHost.Content = plan.BuyLook is { } look ? new BookPriceView(look, BookPriceSize, BookPriceInk) : null; // Slice 775 D1: the one shared price view
		PlaceBookPriceHost(plan.BuyLook is { IsOffer: true });
		SemanticProperties.SetDescription(BookBuyPress, row.GetHint);
		BookIncludedLine.IsVisible = plan.IncludedLine;
		BookTryAgainButton.IsVisible = plan.Main == BookMain.TryAgain;
		SemanticProperties.SetDescription(BookTryAgainPress, StoreText.GetHint(row.Title)); // the card's old Try again pill said "Get <title>" to VoiceOver too (Slice 630)
		BookDownloadRow.IsVisible = plan.Main == BookMain.Downloading;
		DrawBookProgress(row);
		DrawBookCancel(row, plan.Main == BookMain.Downloading);
		BookOnShelf.IsVisible = plan.Main == BookMain.OnShelf;
		BookWaiting.IsVisible = plan.Main is BookMain.Waiting or BookMain.Finishing;
		BookWaiting.Text = plan.Main == BookMain.Finishing ? AppResources.DinoPlus_PurchaseFinishing : AppResources.Store_Waiting;
		BookPricesFailed.IsVisible = plan.Main == BookMain.PricesFailed; // PricesLoading and ConnectToBuy show the row's own strips (BookStrips); PlusOnly has no strip (the Dino Plus card says it)
	}

	// The cover, the three "Inside the book" pictures and the two rows' covers: each loads on its own; a spinner shows only past 500 ms; a 404 hides the tile and an offline picture leaves a plain block, never a broken or endless spinner.
	private void StartBookPictures(StoreRow row, int visit)
	{
		BookCover.Source = row.Cover;
		BookCoverSpinner.IsVisible = false;
		if (row.Cover is null)
		{
			LoadBookPicture(visit, BookCover, BookCoverSpinner, null, async cancel => new InsidePicture(await _client.CoverPathAsync(row.Item, cancel), false));
		}

		BookInsideSection.IsVisible = true;
		BookInsideTiles.Children.Clear();
		int hidden = 0;
		for (int number = 1; number <= InsideCount; number++)
		{
			int n = number;
			(Border tile, Image image, ActivityIndicator spinner) = NewInsideTile();
			BookInsideTiles.Children.Add(tile);
			LoadBookPicture(visit, image, spinner, tile, cancel => _client.InsidePathAsync(row.Item, n, cancel), () =>
			{
				if (++hidden == InsideCount) // both run on the main thread
				{
					BookInsideSection.IsVisible = false; // every picture is a 404: no peek
				}
			});
		}
	}

	private (Border Tile, Image Image, ActivityIndicator Spinner) NewInsideTile()
	{
		var image = new Image { Aspect = Aspect.AspectFill };
		var spinner = new ActivityIndicator { IsRunning = true, IsVisible = false, Color = Color.FromArgb("#5B57E8"), WidthRequest = 24, HeightRequest = 24, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		SemanticProperties.SetDescription(spinner, AppResources.BookPage_LoadingPicture);
		var tile = new Border
		{
			WidthRequest = InsideTileWidth,
			HeightRequest = InsideTileHeight,
			BackgroundColor = InsideTileFill,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 10 },
			Content = new Grid { Children = { image, spinner } },
		};
		return (tile, image, spinner);
	}

	private void LoadBookPicture(int visit, Image image, ActivityIndicator spinner, View? tile, Func<CancellationToken, Task<InsidePicture>> fetch, Action? onMissing = null)
	{
		bool done = false; // read and written on the main thread only
		CancellationToken cancel = _bookCancel?.Token ?? CancellationToken.None;
		BackgroundWork.Run(FallbackArea.Store, async () =>
		{
			await Task.Delay(PictureLoadingDelay, cancel).ConfigureAwait(false);
			Dispatcher.Dispatch(() =>
			{
				if (visit == _bookVisit) // the cover's spinner is one shared control: an earlier visit never touches the current one
				{
					spinner.IsVisible = !done; // still loading after 500 ms: say so
				}
			});
		}, FallbackReason.StoreFailed);
		BackgroundWork.Run(FallbackArea.Store, async () =>
		{
			try
			{
				InsidePicture picture = await fetch(cancel);
				Dispatcher.Dispatch(() => ShowBookPicture(visit, image, spinner, tile, picture, onMissing, () => done = true));
			}
			finally
			{
				Dispatcher.Dispatch(() =>
				{
					done = true;
					if (visit == _bookVisit)
					{
						spinner.IsVisible = false; // a fetch of this visit that ended any way (also a throw or a cancel) leaves no spinner behind
					}
				});
			}
		}, FallbackReason.StoreFailed);
	}

	private void ShowBookPicture(int visit, Image image, ActivityIndicator spinner, View? tile, InsidePicture picture, Action? onMissing, Action markDone)
	{
		markDone();
		if (visit != _bookVisit)
		{
			return; // an earlier visit's picture: nothing of the current page is touched
		}

		spinner.IsVisible = false;

		if (picture.Path is { } path)
		{
			image.Source = ImageSource.FromFile(path);
		}

		if (picture.Missing && tile is not null)
		{
			tile.IsVisible = false;
			onMissing?.Invoke();
		}
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[BookPage] picture path={(picture.Path is null ? "none" : "file")} missing={picture.Missing}");
#endif
	}

	private void FillBookRows(StoreRow row)
	{
		IReadOnlyList<StoreItem> listed = [.. _allRows.Select(r => r.Item)];
		IReadOnlyList<StoreItem> sameAuthor = BookPageRows.SameAuthor(row.Item, listed);
		IReadOnlyList<StoreItem> like = BookPageRows.IfYouLike(row.Item, listed, sameAuthor);
		FillBookRow(BookAuthorSection, BookAuthorRow, sameAuthor);
		FillBookRow(BookLikeSection, BookLikeRow, like);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[BookPage] opened id={row.Item.Id} author={sameAuthor.Count} like={like.Count}");
#endif
		ScheduleDuoLog();
	}

	// "More by <name>" with "See all". The row names the first original writer who has other books, lists only that writer's other books, and "See all" opens that writer's page; every writer's page is also reached by the name link under the title.
	private void FillBookAuthorHeading(StoreRow row)
	{
		_bookAuthorWriter = BookPageRows.MoreByWriter(row.Item, _allRows.Select(r => r.Item));
		if (_bookAuthorWriter is not { } writer)
		{
			return; // no writer with other books: the row is hidden by FillBookRow
		}

		string name = StoreSearch.NameIn(WordsOf(row), writer, StoryLanguages.ShopContentLanguage());
		BookAuthorTitle.Text = AppResources.Format(AppResources.BookPage_MoreBy, name);
		BookAuthorTitle.FlowDirection = UiFlow.ForText(BookAuthorTitle.Text);
		BookAuthorTitle.FontFamily = DinoFonts.ForText(name, DinoFonts.Ui);
		DinoFonts.ApplyBold(BookAuthorTitle); // as BookTitle: the family write drops the SemiBold face an earlier walk gave
		SemanticProperties.SetDescription(_bookAuthorSeeAll, AppResources.Format(AppResources.StoreHome_SeeAllOf, BookAuthorTitle.Text));
	}

	private void FillBookRow(View section, HorizontalStackLayout host, IReadOnlyList<StoreItem> items)
	{
		ReleaseRowCards(host);
		Dictionary<string, StoreRow> rows = _allRows.ToDictionary(r => r.Item.Id);
		foreach (StoreItem item in items)
		{
			if (rows.TryGetValue(item.Id, out StoreRow? other))
			{
				host.Children.Add(NewRowCard(other, RowCardWidth));
			}
		}

		section.IsVisible = host.Children.Count > 0; // a row with no books is hidden
	}

	// A card of a sideways row (this page's two rows and the home's rows): the one StoreCardView, following the one StoreRow, so the pill and the ring change here as everywhere. A tap opens that book's page.
	private StoreCardView NewRowCard(StoreRow row, double width)
	{
		var card = new StoreCardView { CardWidth = width, Row = row };
		card.Opened += OnCardOpened;
		return card;
	}

	private void OnCardOpened(object? sender, EventArgs e) // no-tap-count: opening a book is navigation, see above
	{
		if ((sender as StoreCardView)?.Row is { } row)
		{
			OpenBookPage(row);
		}
	}

	// The cards of a row are let go of (their watch on the row ends), so none outlives the page that drew it.
	private static void ReleaseRowCards(HorizontalStackLayout host)
	{
		foreach (StoreCardView card in host.Children.OfType<StoreCardView>())
		{
			card.Row = null;
		}

		host.Children.Clear();
	}
}
