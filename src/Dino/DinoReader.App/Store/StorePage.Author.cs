using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

// Slice 776 part B (board Author): a writer's page. The logic (who is on it, the three sortings) is Core's StoreAuthors; this file only draws and keeps where to return to.
// It opens from a search result, from a book page's "See all" and from the writer's name there; Back returns to that place (the search with its words, or the book page).
public partial class StorePage
{
	private const double AuthorChipHeight = 40;
	private static readonly Color ChipOn = Color.FromArgb("#5B57E8");
	private static readonly Color ChipOff = Color.FromArgb("#ECE7FF");

	// One step of the writer pages the person went through: the writer, the sort chosen there and the book page to come back to (null when the page was opened from the search, which stays under it).
	private sealed record AuthorFrame(string Writer, AuthorSort Sort, StoreRow? ReopenBook);

	private readonly List<AuthorFrame> _authorStack = [];
	private bool _authorWired;
	private readonly Dictionary<AuthorSort, (Border Chip, Label Text, Button Press)> _authorChips = [];

	private bool _authorOpen => _authorStack.Count > 0;

	private AuthorFrame CurrentAuthor => _authorStack[^1];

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
		if (fromBook is not null)
		{
			CloseBookPage();
		}

		if (!_authorOpen || !string.Equals(CurrentAuthor.Writer, page.Writer, StringComparison.OrdinalIgnoreCase))
		{
			_authorStack.Add(new AuthorFrame(page.Writer, AuthorSort.Popular, fromBook));
		}

		StoryLanguageMenu.DismissOpen(StoreRoot);
		HideSearchKeyboard();
		ShowPage(AuthorPage);
		SyncCoveredPages();
		RenderAuthor();
		BackgroundWork.Run(Sirous.Reading.Application.Usage.FallbackArea.Store, () => AuthorScroll.ScrollToAsync(0, 0, false), Sirous.Reading.Application.Usage.FallbackReason.StoreFailed);
	}

	// Made on the first opening: the three sort chips and the watch on the story-language pick.
	private void WireAuthor()
	{
		if (_authorWired)
		{
			return;
		}

		_authorWired = true;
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
		var chip = new Border { HeightRequest = AuthorChipHeight, Padding = new Thickness(16, 0), StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = AuthorChipHeight / 2 }, Content = label, InputTransparent = true };
		// no-tap-count: a sort choice is counted as author_sorted (only when it changes the sort), Slice 776 part B
		var press = new Button { AutomationId = id, Style = (Style)Resources["CardPressButton"], CornerRadius = (int)(AuthorChipHeight / 2) };
		press.Clicked += (_, _) => ChooseAuthorSort(sort);
		var cell = new Grid { HeightRequest = AuthorChipHeight };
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

		_authorStack[^1] = CurrentAuthor with { Sort = sort };
		_usage.RecordGeneral(UsageEventName.AuthorSorted, UsageEvent.NoLanguage, StoreUsage.AuthorSortDetail(sort));
		RenderAuthor();
	}

	private void RenderAuthor()
	{
		if (!_authorOpen)
		{
			return;
		}

		string language = StoryLanguages.ShopContentLanguage();
		AuthorFrame frame = CurrentAuthor;
		if (StoreAuthors.PageOf(SearchItems(), frame.Writer, language) is not { } page)
		{
			CloseAuthors(); // the list changed under the page and the writer has no book now
			return;
		}

		SetAuthorHeader(page);
		RenderAuthorSort(frame.Sort);
		AuthorBooks.Children.Clear();
		foreach (StoreItem item in StoreAuthors.Sorted(page.Books, frame.Sort, language))
		{
			if (_allRows.FirstOrDefault(row => row.Item.Id == item.Id) is { } row)
			{
				var hit = new StoreSearch.StoryHit(item, language, StoreAuthors.TitleShown(item, language), null);
				AuthorBooks.Children.Add(StoryRow(hit, row, () => OpenBookPage(row), showCredits: false)); // no-tap-count: opening a book page is navigation
			}
		}
	}

	private void SetAuthorHeader(StoreAuthors.Page page)
	{
		AuthorName.Text = page.Name;
		AuthorName.FlowDirection = UiFlow.ForText(page.Name);
		AuthorName.FontFamily = DinoFonts.ForText(page.Name, DinoFonts.Ui);
		AuthorOriginal.Text = page.Original ?? string.Empty;
		AuthorOriginal.IsVisible = page.Original is not null;
		string books = page.Books.Count == 1 ? AppResources.StoreSearch_BooksOne : AppResources.Format(AppResources.StoreSearch_BooksMany, page.Books.Count);
		AuthorCount.Text = $"{AppResources.BookPage_Author} \u00B7 {books}";
		AuthorCount.FlowDirection = UiFlow.ForText(AuthorCount.Text);
		SemanticProperties.SetDescription(AuthorName, page.Name);
		DinoFonts.ApplyBoldTree(AuthorName);
	}

	private void RenderAuthorSort(AuthorSort chosen)
	{
		foreach ((AuthorSort sort, (Border chip, Label text, Button press)) in _authorChips)
		{
			bool on = sort == chosen;
			chip.BackgroundColor = on ? ChipOn : ChipOff;
			text.TextColor = on ? Colors.White : Link;
			SemanticProperties.SetDescription(press, AppResources.Format(AppResources.BookPage_SortBy, text.Text));
			SemanticProperties.SetHint(press, on ? text.Text : string.Empty);
		}
	}

	private void OnAuthorBackClicked(object? sender, EventArgs e) // no-tap-count: leaving the author page is navigation
	{
		CloseAuthorTop();
	}

	/// <summary>Back and Esc on the author page: one step back to where it was opened from; false while a book page, the Plus page or a sheet is over it, so those close first.</summary>
	public bool HandleAuthorBack()
	{
		if (!_authorOpen || _bookOpen || _plusOpen || ThankYouShown || MemberSheetView.IsVisible)
		{
			return false;
		}

		CloseAuthorTop();
		return true;
	}

	private void CloseAuthorTop()
	{
		if (!_authorOpen)
		{
			return;
		}

		AuthorFrame left = CurrentAuthor;
		_authorStack.RemoveAt(_authorStack.Count - 1);
		if (_authorOpen)
		{
			RenderAuthor(); // the writer before this one (a book page of two writers)
		}
		else
		{
			HideAuthorPage();
		}

		if (left.ReopenBook is { } book)
		{
			OpenBookPage(book);
		}
	}

	/// <summary>Closes every author page at once; the end of a store visit calls it.</summary>
	private void CloseAuthors()
	{
		if (!_authorOpen)
		{
			return;
		}

		_authorStack.Clear();
		HideAuthorPage();
	}

	private void HideAuthorPage()
	{
		StoryLanguages.PickChanged -= OnAuthorStoryPickChanged;
		AuthorPage.IsVisible = false;
		AuthorBooks.Children.Clear();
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
