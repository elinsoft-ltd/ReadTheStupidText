using System.ComponentModel;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Net;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

// Slice 648 part C (mock boards 2 and 6b, phone layout): the book page. The rules are in DinoReader.Core (BookPagePlan, StorePills, BookPageRows); this file only draws them and wires the buttons.
// A card opens the page; its main button carries every state the card's pill had (Get, Buy, Try again, the ring and its Cancel, On the shelf, the waiting note, the strips) and runs the same Get and Buy code.
public partial class StorePage
{
	private static readonly TimeSpan PictureLoadingDelay = TimeSpan.FromMilliseconds(500); // a picture that arrives within 500 ms shows no spinner (the shared loading rule)
	private const int InsideCount = 3; // owner decision 9: the book's own first 3 page pictures
	private const double RowCardWidth = 118;
	private const double RowCoverHeight = 157; // 3:4
	private const double InsideTileWidth = 96;
	private const double InsideTileHeight = 128;
	private static readonly Color InsideTileFill = Color.FromArgb("#F0E8D8");

	private StoreRow? _bookRow;
	private bool _bookOpen;
	private int _bookVisit; // bumped per open: a picture or timer from an earlier open is ignored
	private bool _bookRefreshQueued;
	private CancellationTokenSource? _bookCancel;
	private readonly List<(StoreRow Row, PropertyChangedEventHandler Handler)> _rowCardWatchers = [];

	// no-tap-count (the book page's navigation): opening a card and going back are not counted controls; the actions on the page (Get, Buy) count as the card's pill did
	private void OnCardTapped(object? sender, TappedEventArgs e) // no-tap-count: see above
	{
		if ((sender as BindableObject)?.BindingContext is StoreRow row)
		{
			OpenBookPage(row);
		}
	}

	private void OnBookBackClicked(object? sender, EventArgs e) // no-tap-count: see above
	{
		CloseBookPage();
	}

	// event-handler: a button click; the work runs through BackgroundWork.Run
	private async void OnBookMainClicked(object? sender, EventArgs e)
	{
		StoreRow? row = _bookRow;
		// Slice 352: the main button is the old Get pill, counted the same way, then the tap runs as background work
		await BackgroundWork.Run(FallbackArea.Store, () => { UiUsage.Tap(UiControls.Download); return BookMainTappedAsync(row); }, FallbackReason.StoreFailed);
	}

	private void OnBookCancelWaitTapped(object? sender, TappedEventArgs e) // no-tap-count: the card's old Cancel of the wait never counted
	{
		_bookRow?.CancelDownload();
	}

	private async Task BookMainTappedAsync(StoreRow? row)
	{
		if (row is null || !_mode.IsGrownUp)
		{
			return;
		}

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
	private void OpenBookPage(StoreRow row)
	{
		_bookCancel?.Cancel();
		_bookCancel = new CancellationTokenSource();
		if (_bookRow is not null)
		{
			_bookRow.PropertyChanged -= OnBookRowChanged;
		}

		_bookRow = row;
		_bookOpen = true;
		int visit = ++_bookVisit;
		row.PropertyChanged += OnBookRowChanged;
		BookPage.IsVisible = true;
		BackgroundWork.Run(FallbackArea.Store, () => BookScroll.ScrollToAsync(0, 0, false), FallbackReason.StoreFailed);
		FillBookHeader(row);
		BindableLayout.SetItemsSource(BookStrips, new[] { row });
		FillBookRows(row);
		StartBookPictures(row, visit);
		RefreshBookPage();
	}

	private void CloseBookPage()
	{
		if (!_bookOpen)
		{
			return;
		}

		_bookOpen = false;
		_bookCancel?.Cancel();
		if (_bookRow is not null)
		{
			_bookRow.PropertyChanged -= OnBookRowChanged;
		}

		BookPage.IsVisible = false;
		DetachRowCardWatchers();
		BookCoverSpinner.IsVisible = false; // a late picture finds a new visit number and no longer touches it
		_bookVisit++; // a picture still loading finds a new visit number and does nothing
		BindableLayout.SetItemsSource(BookStrips, null);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[BookPage] closed");
#endif
	}

	// A row's state changed (a download step, a replan): redraw once on the main thread, however many names the row raised.
	private void OnBookRowChanged(object? sender, PropertyChangedEventArgs e)
	{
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

	private void FillBookHeader(StoreRow row)
	{
		StoreItem item = row.Item;
		BookTitle.Text = row.Title;
		BookTitle.FontFamily = row.TitleFont;
		BookBadges.Tags = row.Badges;
		BookInfo.Text = BookPageText.Info(item);
		BookInfo.IsVisible = BookInfo.Text.Length > 0;
		BookLanguages.Text = BookPageText.Languages(item);
		BookLanguages.IsVisible = BookLanguages.Text.Length > 0;
		string? blurb = item.BlurbIn(LanguageChoice.Current()); // the app's language, English when the book has none in it; a book with no blurb shows none
		BookBlurb.Text = blurb ?? string.Empty;
		BookBlurb.IsVisible = blurb is not null;
	}

	/// <summary>The input of the pure plan: the card plan for the book now, the row's live state, the member and price facts. The price state is the one seam for Slice 647's page-wide price notice.</summary>
	private BookPageInput BookInputOf(StoreRow row)
	{
		PurchaseSnapshot snapshot = _client.Sales.Purchases.Snapshot;
		StoreCardPlan card = _client.Sales.PlanFor(row.Item, row.State == StoreRowState.Downloaded);
		string? monthly = snapshot.Prices.GetValueOrDefault(SubscriptionProducts.Monthly);
		bool bought = BookAccess.BoughtProduct(row.Item, snapshot.Owned) is not null;
		bool gone = row.Error?.Kind == HttpErrorKind.NotFound;
		PriceNotice notice = PriceNoticeNow();
		return new BookPageInput(card, row.IsFree, _client.Sales.IsIncluded(row.Item), bought, row.IsDownloading, row.State == StoreRowState.Failed, gone, monthly, BookPagePriceState.Of(notice, monthly), notice);
	}

	// Slice 647's page-wide price notice, read the same way for the list's message and the book page (None while books are not sold).
	private PriceNotice PriceNoticeNow()
	{
		if (!_client.Sales.SwitchKnownOn)
		{
			return PriceNotice.None;
		}

		HashSet<string> onShelf = [.. _allRows.Where(r => r.State == StoreRowState.Downloaded).Select(r => r.Item.Id)];
		return _client.Sales.NoticeOf(_allRows.Select(r => r.Item), onShelf);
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
		BookPlusButton.IsVisible = plan.DinoPlusButton;
		BookPlusLabel.Text = BookPageText.PlusButton(plan.PlusMonthlyPrice);
		SemanticProperties.SetDescription(BookPlusPress, BookPlusLabel.Text); // the focusable element is the inner button (the wrapper and the drawn border are hidden from the tree)
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[BookPage] draw id={row.Item.Id} main={plan.Main} price={plan.BuyPrice ?? "none"} plus={plan.DinoPlusButton} plusPrice={plan.PlusMonthlyPrice ?? "none"} included={plan.IncludedLine}");
#endif
	}

	private void DrawBookMain(StoreRow row, BookPagePlan plan)
	{
		BookGetButton.IsVisible = plan.Main is BookMain.Get or BookMain.GetForFree;
		BookGetLabel.Text = plan.Main == BookMain.GetForFree ? AppResources.BookPage_GetForFree : AppResources.Store_Get;
		SemanticProperties.SetDescription(BookGetPress, StoreText.GetHint(row.Title));
		BookBuyButton.IsVisible = plan.Main == BookMain.Buy;
		BookBuyLabel.Text = plan.BuyPrice is { } price ? AppResources.Format(AppResources.BookPage_Buy, price) : string.Empty;
		SemanticProperties.SetDescription(BookBuyPress, row.GetHint);
		BookIncludedLine.IsVisible = plan.IncludedLine;
		BookTryAgainButton.IsVisible = plan.Main == BookMain.TryAgain;
		SemanticProperties.SetDescription(BookTryAgainPress, StoreText.GetHint(row.Title)); // the card's old Try again pill said "Get <title>" to VoiceOver too (Slice 630)
		BookDownloading.IsVisible = plan.Main == BookMain.Downloading;
		BookRing.Progress = row.Progress;
		BookProgressText.Text = row.ProgressText;
		BookCancelWait.IsVisible = row.IsWaitingForStore;
		SemanticProperties.SetDescription(BookDownloading, row.ProgressHint);
		BookOnShelf.IsVisible = plan.Main == BookMain.OnShelf;
		BookWaiting.IsVisible = plan.Main == BookMain.Waiting;
		BookPricesFailed.IsVisible = plan.Main == BookMain.PricesFailed; // PricesLoading, ConnectToBuy and NotForSaleNow show the row's own strips (BookStrips)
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
		DetachRowCardWatchers(); // the cards of the book shown before are gone
		IReadOnlyList<StoreItem> listed = [.. _allRows.Select(r => r.Item)];
		IReadOnlyList<StoreItem> sameAuthor = BookPageRows.SameAuthor(row.Item, listed);
		IReadOnlyList<StoreItem> like = BookPageRows.IfYouLike(row.Item, listed, sameAuthor);
		FillBookRow(BookAuthorSection, BookAuthorRow, sameAuthor);
		FillBookRow(BookLikeSection, BookLikeRow, like);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[BookPage] opened id={row.Item.Id} author={sameAuthor.Count} like={like.Count}");
#endif
	}

	private void FillBookRow(View section, HorizontalStackLayout host, IReadOnlyList<StoreItem> items)
	{
		host.Children.Clear();
		Dictionary<string, StoreRow> rows = _allRows.ToDictionary(r => r.Item.Id);
		foreach (StoreItem item in items)
		{
			if (rows.TryGetValue(item.Id, out StoreRow? other))
			{
				host.Children.Add(NewRowCard(other));
			}
		}

		section.IsVisible = host.Children.Count > 0; // a row with no books is hidden
	}

	private View NewRowCard(StoreRow row)
	{
		var cover = new Image { Aspect = Aspect.AspectFill, Source = row.Cover };
		if (row.Cover is null)
		{
			LoadRowCover(row, cover, _bookVisit);
		}

		var coverBox = new Border
		{
			WidthRequest = RowCardWidth,
			HeightRequest = RowCoverHeight,
			BackgroundColor = Color.FromArgb("#efe6d2"),
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = 12 },
			Shadow = new Shadow { Brush = Color.FromArgb("#2b2540"), Offset = new Point(0, 3), Radius = 8, Opacity = 0.15f },
			Content = cover,
		};
		var title = new Label { Text = row.Title, FontFamily = row.TitleFont, FontSize = 13.5, FontAttributes = FontAttributes.Bold, LineHeight = 1.2, TextColor = Color.FromArgb("#2b2540"), MaxLines = 2, LineBreakMode = LineBreakMode.TailTruncation };
		var card = new VerticalStackLayout { WidthRequest = RowCardWidth, Spacing = 5, Children = { coverBox, title } };
		var pillHost = new ContentView(); // the pill and the card's spoken name follow the row's live state (Slice 648c review #1 and #6)
		card.Children.Add(pillHost);
		void Redraw()
		{
			pillHost.Content = NewRowPill(row);
			SemanticProperties.SetDescription(card, row.CardDescription);
		}

		Redraw();
		WatchRowCard(row, Redraw);
		card.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => OpenBookPage(row)) }); // no-tap-count: opening a book is navigation
		AutomationProperties.SetIsInAccessibleTree(card, true);
		return card;
	}

	// A row card redraws when its row's CardDescription changes (raised with every pill and progress change); the handlers are removed when the page closes or opens another book, so none outlives the cards.
	private void WatchRowCard(StoreRow row, Action redraw)
	{
		PropertyChangedEventHandler handler = (_, e) =>
		{
			if (e.PropertyName == nameof(StoreRow.CardDescription))
			{
				Dispatcher.Dispatch(redraw);
			}
		};
		row.PropertyChanged += handler;
		_rowCardWatchers.Add((row, handler));
	}

	private void DetachRowCardWatchers()
	{
		foreach ((StoreRow row, PropertyChangedEventHandler handler) in _rowCardWatchers)
		{
			row.PropertyChanged -= handler;
		}

		_rowCardWatchers.Clear();
	}

	private void LoadRowCover(StoreRow row, Image cover, int visit)
	{
		BackgroundWork.Run(FallbackArea.Store, async () =>
		{
			string? path = await _client.CoverPathAsync(row.Item, _bookCancel?.Token ?? CancellationToken.None);
			Dispatcher.Dispatch(() =>
			{
				if (visit == _bookVisit && path is not null)
				{
					cover.Source = ImageSource.FromFile(path);
				}
			});
		}, FallbackReason.StoreFailed);
	}

	// The pill under a row card (boards Book, MemberBook): the same rule as the card (StorePills); a book that is none of Free, Included, on the shelf or priced has none.
	private static Border? NewRowPill(StoreRow row)
	{
		(string Text, Color Fill, Color Ink, Color? Edge) look = row.Pill switch
		{
			StorePill.Free => (AppResources.Store_Free, Color.FromArgb("#DFF0DA"), Color.FromArgb("#2E7D32"), null),
			StorePill.Included => (AppResources.Store_Included, Color.FromArgb("#FFF0C2"), Color.FromArgb("#6b4a00"), null),
			StorePill.OnYourShelf => (AppResources.BookPage_OnYourShelf, Color.FromArgb("#ECE7FF"), Color.FromArgb("#3f3bc4"), null),
			StorePill.Price => (row.Price, Colors.White, Color.FromArgb("#2b2540"), Color.FromArgb("#e6dcc8")),
			_ => (string.Empty, Colors.White, Colors.White, null),
		};
		if (row.Pill == StorePill.None)
		{
			return null;
		}

		return new Border
		{
			HeightRequest = 22,
			Padding = new Thickness(9, 0),
			BackgroundColor = look.Fill,
			Stroke = look.Edge ?? Colors.Transparent,
			StrokeThickness = look.Edge is null ? 0 : 1.5,
			StrokeShape = new RoundRectangle { CornerRadius = 11 },
			HorizontalOptions = LayoutOptions.Start,
			Content = new Label { Text = look.Text, FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = look.Ink, VerticalOptions = LayoutOptions.Center },
		};
	}
}
