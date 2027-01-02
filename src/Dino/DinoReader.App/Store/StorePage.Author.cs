using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

// Slice 776 part B (board Author): a writer's page. The logic (who is on it, the three sortings, what Back returns to) is Core's StoreAuthors and AuthorPages; this file only draws.
// It opens from a search result, from a book page's "See all" and from the writer's name there; Back returns to that place (the search with its words, or the book page).
public partial class StorePage
{
	private const double AuthorChipHeight = 34; // drawn; the press surface over it is TouchTarget high
	private static readonly Color ChipOn = Color.FromArgb("#2b2540");
	private static readonly Color ChipEdge = Color.FromArgb("#d9cfbb");

	private readonly AuthorPages<StoreRow> _authors = new();
	private bool _authorWired;
	private readonly Dictionary<AuthorSort, (Border Chip, Label Text, Button Press)> _authorChips = [];

	private bool _authorOpen => _authors.IsOpen;

	private AuthorPages<StoreRow>.Frame CurrentAuthor => _authors.Top;

	/// <summary>Opens <paramref name="writer"/>'s page. <paramref name="from"/> is the StoreUsage.AuthorFrom... word; <paramref name="fromBook"/> is the book page it was opened from (that page closes and Back brings it back).</summary>
	private void OpenAuthor(string writer, string from, StoreRow? fromBook = null)
	{
		string language = StoryLanguages.ShopContentLanguage();
		if (StoreAuthors.PageOf(SearchItems(), writer, language) is not { } page)
		{
			return; // "Traditional", a retelling credit or a writer with no readable book: no page (Decision 179)
		}

		WireAuthor();
		StoryLanguages.PickChanged -= OnAuthorStoryPickChanged; // one watch while any author page is open
		StoryLanguages.PickChanged += OnAuthorStoryPickChanged;
		_usage.RecordGeneral(UsageEventName.AuthorOpened, UsageEvent.NoLanguage, from);
		_authors.RememberPlace(_authorFirstIndex); // Slice 831 item 3: an author page under the new one is shown again where it stood
		_authors.Open(page.Writer, fromBook, _bookTrail); // before the book page closes: closing it forgets its trail
		_authors.RememberBookScroll(fromBook is null ? 0 : BookPageScrollY()); // Slice 831 item 3: Back shows the book page where it was left
		_authorFirstIndex = 0;
		if (fromBook is not null)
		{
			CloseBookPage();
		}

		StoryLanguageMenu.DismissOpen(StoreRoot);
		HideSearchKeyboard();
		ShowPage(AuthorPage);
		SyncCoveredPages();
		ApplyAuthorGrid();
		RenderAuthor();
	}

	private int _authorFirstIndex; // the first cover showing on the top author page, kept by the list's own scrolling

	// Slice 831 item 3: how far the book page on screen is scrolled (the right screen's own scroll in two panes).
	private double BookPageScrollY() => _sizes.IsTwoPane && _sizes.Panes is not null ? BookRightScroll.ScrollY : BookScroll.ScrollY;

	// Back to a book page: it shows at the place it was left (the "More by" row and what lies under it), once its rows are laid out.
	private void RestoreBookScroll(double y)
	{
		if (y <= 0)
		{
			return;
		}

		ScrollView scroll = _sizes.IsTwoPane && _sizes.Panes is not null ? BookRightScroll : BookScroll;
		TryRestoreBookScroll(scroll, y, RestoreTries);
	}

	private const int RestoreTries = 10;
	private const int RestoreStepMs = 100; // the book page fills its rows and the list under them after it opens

	// The scroll is clamped to the content, so it waits until the content is tall enough to reach the place (or the tries run out), then scrolls once.
	private void TryRestoreBookScroll(ScrollView scroll, double y, int triesLeft)
	{
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(RestoreStepMs), () =>
		{
			bool reaches = scroll.ContentSize.Height - scroll.Height >= y - 1;
			if (!reaches && triesLeft > 1 && _bookOpen)
			{
				TryRestoreBookScroll(scroll, y, triesLeft - 1);
				return;
			}

			if (_bookOpen)
			{
				BackgroundWork.Run(FallbackArea.Store, () => scroll.ScrollToAsync(0, y, false), FallbackReason.StoreFailed);
			}
		});
	}

	private void OnAuthorBooksScrolled(object? sender, ItemsViewScrolledEventArgs e) => _authorFirstIndex = Math.Max(0, e.FirstVisibleItemIndex);

	// Puts the list back at the cover it was left at, once the new list is laid out.
	private void ScrollAuthorTo(int index)
	{
		_authorFirstIndex = 0; // the rebound list stands at the top until its own Scrolled event says otherwise
		if (index > 0)
		{
			TryScrollAuthor(index, RestoreTries);
		}
	}

	// A list just rebound may not be measured yet, and ScrollTo then does nothing: ask again until the list's own Scrolled event reports that index, or the tries run out.
	private void TryScrollAuthor(int index, int triesLeft)
	{
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(RestoreStepMs), () =>
		{
			if (!_authorOpen)
			{
				return;
			}

			AuthorBooks.ScrollTo(index, position: ScrollToPosition.Start, animate: false);
			if (triesLeft > 1 && _authorFirstIndex < index)
			{
				TryScrollAuthor(index, triesLeft - 1);
			}
		});
	}

	// Made on the first opening: the three sort chips and the watch on the story-language pick.
	private void WireAuthor()
	{
		if (_authorWired)
		{
			return;
		}

		_authorWired = true;
		AuthorBooks.Scrolled += OnAuthorBooksScrolled;
		AddAuthorChip(AuthorSort.Popular, AppResources.BookPage_SortPopular, "StoreAuthorSortPopular");
		AddAuthorChip(AuthorSort.Newest, AppResources.BookPage_SortNewest, "StoreAuthorSortNewest");
		AddAuthorChip(AuthorSort.AToZ, AppResources.BookPage_SortAZ, "StoreAuthorSortAZ");
		DinoFonts.ApplyBoldTree(AuthorSortRow);
	}

	private void OnAuthorStoryPickChanged(string language)
	{
		MainThread.BeginInvokeOnMainThread(() =>
		{
			if (_authorOpen)
			{
				RenderAuthor(); // the name, the order of A-Z and the titles follow the picked story language
			}
		});
	}

	private void AddAuthorChip(AuthorSort sort, string text, string id)
	{
		var label = new Label { Text = text, FontSize = 14, FontAttributes = FontAttributes.Bold, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
		var chip = new Border { HeightRequest = AuthorChipHeight, Padding = new Thickness(14, 0), StrokeThickness = 1.5, StrokeShape = new RoundRectangle { CornerRadius = AuthorChipHeight / 2 }, VerticalOptions = LayoutOptions.Center, Content = label, InputTransparent = true };
		// no-tap-count: a sort choice is counted as author_sorted (only when it changes the sort), Slice 776 part B
		var press = new Button { AutomationId = id, Style = (Style)Resources["CardPressButton"], CornerRadius = (int)(TouchTarget / 2) };
		press.Clicked += (_, _) => ChooseAuthorSort(sort);
		var cell = new Grid { HeightRequest = TouchTarget };
		cell.Children.Add(chip);
		cell.Children.Add(press);
		AuthorSortRow.Children.Add(cell);
		_authorChips[sort] = (chip, label, press);
	}

	private void ChooseAuthorSort(AuthorSort sort)
	{
		if (!_authorOpen || CurrentAuthor.Sort == sort)
		{
			return; // the sort already chosen counts nothing
		}

		_authors.Choose(sort);
		_usage.RecordGeneral(UsageEventName.AuthorSorted, UsageEvent.NoLanguage, StoreUsage.AuthorSortDetail(sort));
		RenderAuthor();
	}

	// keepPlace: the same page drawn again (a list change, or Back to it) stays at its cover; a new sort or a new page starts at the top, as All books does.
	private void RenderAuthor(bool keepPlace = false)
	{
		if (!_authorOpen)
		{
			return;
		}

		string language = StoryLanguages.ShopContentLanguage();
		AuthorPages<StoreRow>.Frame frame = CurrentAuthor;
		if (StoreAuthors.PageOf(SearchItems(), frame.Writer, language) is not { } page)
		{
			CloseAuthors(); // the list changed under the page and the writer has no book now
			return;
		}

		SetAuthorHeader(page);
		RenderAuthorSort(frame.Sort);
		int place = keepPlace ? frame.FirstIndex : 0;
		AuthorBooks.ItemsSource = null;
		List<StoreRow> books = StoreAuthors.Sorted(page.Books, frame.Sort, language).Select(item => _allRows.FirstOrDefault(row => row.Item.Id == item.Id)).OfType<StoreRow>().ToList();
		AuthorBooks.ItemsSource = books;
		ScrollAuthorTo(Math.Min(place, Math.Max(0, books.Count - 1)));
	}

	// The covers stand as the board draws them: as many across as the window fits (Core's StoreLayout.AuthorGrid). In two panes the grid is the right screen's, as All books' is.
	private void ApplyAuthorGrid()
	{
		(int columns, double side, double gapX, double gapY) = StoreLayout.AuthorGrid(_sizes, _contentWidth);
		double cellSide = DesktopTips.IsWindows ? gapX / 2 : 0; // Windows puts half of each gap around every cell, outside ones too
		bool two = _sizes.IsTwoPane && _sizes.Panes is not null;
		AuthorBooks.Margin = new Thickness(side - cellSide, 0);
		AuthorBooks.HorizontalOptions = two ? LayoutOptions.Start : LayoutOptions.Fill;
		AuthorBooks.MaximumWidthRequest = two ? (StoreLayout.DuoRightAcross * StoreLayout.DuoRightCover) + ((StoreLayout.DuoRightAcross - 1) * StoreLayout.DuoGap) : _sizes.AllBooksMaxWidth;
		if (AuthorBooks.ItemsLayout is GridItemsLayout grid)
		{
			grid.Span = columns;
			grid.HorizontalItemSpacing = gapX;
			grid.VerticalItemSpacing = gapY;
		}
	}

	// Two panes: the header across both screens, the writer and the sort chips at the left, the covers at the right, so nothing lies on the fold.
	private void PlaceAuthorPanes(bool two, StorePanes panes)
	{
		AuthorPage.ColumnDefinitions = two
			? [new ColumnDefinition(panes.Left), new ColumnDefinition(panes.Line), new ColumnDefinition(panes.Right)]
			: [new ColumnDefinition(GridLength.Star)];
		Grid.SetColumnSpan(AuthorHeader, two ? 3 : 1);
		AuthorHeader.MinimumHeightRequest = two ? StoreLayout.DuoHeaderHeight : -1;
		Grid.SetColumn(AuthorBooks, two ? 2 : 0);
		Grid.SetRow(AuthorBooks, two ? 1 : 2);
		Grid.SetRowSpan(AuthorBooks, two ? 2 : 1);
	}

	private void SetAuthorHeader(StoreAuthors.Page page)
	{
		AuthorName.Text = page.Name;
		AuthorName.FlowDirection = UiFlow.ForText(page.Name);
		AuthorName.FontFamily = DinoFonts.ForText(page.Name, DinoFonts.Ui);
		AuthorName.FontAttributes = FontAttributes.Bold; // an earlier walk left the SemiBold face and no attribute, so the family write alone draws it regular (board: 600)
		AuthorOriginal.Text = page.Original ?? string.Empty;
		AuthorOriginal.IsVisible = page.Original is not null;
		AuthorCount.Text = page.Books.Count == 1 ? AppResources.StoreSearch_BooksOne : AppResources.Format(AppResources.StoreSearch_BooksMany, page.Books.Count);
		AuthorCount.FlowDirection = UiFlow.ForText(AuthorCount.Text);
		SemanticProperties.SetDescription(AuthorName, page.Name);
		DinoFonts.ApplyBoldTree(AuthorName);
	}

	private void RenderAuthorSort(AuthorSort chosen)
	{
		foreach ((AuthorSort sort, (Border chip, Label text, Button press)) in _authorChips)
		{
			bool on = sort == chosen;
			chip.BackgroundColor = on ? ChipOn : Colors.Transparent;
			chip.Stroke = new SolidColorBrush(on ? ChipOn : ChipEdge);
			text.TextColor = on ? Colors.White : Ink;
			SemanticProperties.SetDescription(press, AppResources.Format(AppResources.BookPage_SortBy, text.Text));
			SemanticProperties.SetHint(press, on ? text.Text : string.Empty);
		}
	}

	private void OnAuthorBackClicked(object? sender, EventArgs e) // no-tap-count: leaving the author page is navigation
	{
		StoryLanguageMenu.DismissOpen(StoreRoot); // the list lies on StoreRoot, so it would stay over the page underneath
		CloseAuthorTop();
	}

	/// <summary>Back and Esc on the author page: an open story-language list first, else one step back to where it was opened from; false while a book page, the Plus page or a sheet is over it, so those close first.</summary>
	public bool HandleAuthorBack()
	{
		if (!_authorOpen || _bookOpen || _plusOpen || ThankYouShown || MemberSheetView.IsVisible)
		{
			return false;
		}

		if (!StoryLanguageMenu.DismissOpen(StoreRoot))
		{
			CloseAuthorTop();
		}

		return true;
	}

	// One step back: the writer page under this one (or none), and the book page this one was opened from, with its trail. Never a new opening: nothing is counted.
	private void CloseAuthorTop()
	{
		if (_authors.Back() is not { } left)
		{
			return;
		}

		if (_authorOpen)
		{
			RenderAuthor(keepPlace: true); // the writer before this one (a book page of two writers), at the cover it was left at
		}
		else
		{
			HideAuthorPage();
		}

		if (left.Book is { } book)
		{
			_bookTrail.Clear();
			_bookTrail.AddRange(left.Trail);
			OpenBookPage(book, BookOpen.Back);
			RestoreBookScroll(left.BookScroll);
		}
	}

	/// <summary>Closes every author page at once; the end of a store visit calls it.</summary>
	private void CloseAuthors()
	{
		if (!_authorOpen)
		{
			return;
		}

		_authors.Clear();
		HideAuthorPage();
	}

	private void HideAuthorPage()
	{
		StoryLanguages.PickChanged -= OnAuthorStoryPickChanged;
		AuthorPage.IsVisible = false;
		AuthorBooks.ItemsSource = null;
		SyncCoveredPages(); // the pages under it are reachable again
	}

	// Called inside every SyncCoveredPages (from SyncPaneLine): the pages under the author page stay out of reach of screen readers and the keyboard, and it is out of reach itself while a book page or the Plus page covers it.
	private void ApplyAuthorCover()
	{
		bool over = BookPage.IsVisible || PlusPage.IsVisible || MemberSheetView.IsVisible || ThankYouShown || FilterSheetView.IsVisible;
		CoveredView.SetHidden(AuthorPage, AuthorPage.IsVisible && over);
		if (!AuthorPage.IsVisible)
		{
			return;
		}

		CoveredView.SetHidden(SearchPage, true);
		CoveredView.SetHidden(ListPanel, true);
		CoveredView.SetHidden(TwoPaneTitle, true);
		CoveredView.SetHidden(MemberBadgeRow, true);
		CoveredView.SetHidden(AllBooksPage, true);
	}
}
