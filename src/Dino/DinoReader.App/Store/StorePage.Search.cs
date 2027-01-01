using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

// Slice 776 part A (boards Search, SearchFa): the store's search. It runs on the phone over the saved list (no word leaves it, it works offline) in the user's own story languages, through Core's StoreSearch.
// The page only draws: authors (a person icon) and stories (a cover), the typed letters marked in the words as shown, "nothing found", and the line naming the languages searched.
// An author result has no page of its own yet (part B), so it opens that writer's books in this page (Back returns to the results).
public partial class StorePage
{
	private const int SearchSettleMilliseconds = 500;
	private const double SearchRowPad = 18;
	private const double SearchCover = 48;
	private const double SearchPillMostWidth = 118; // the card's width: a long pill wraps inside it instead of taking the title's room
	private const string PersonPath = "M8 8a4 4 0 1 0 8 0a4 4 0 1 0 -8 0 M4 21c1.5-4 4.5-6 8-6s6.5 2 8 6";
	private const string ChevronPath = "M9 6l6 6-6 6";
	private static readonly Color SearchMark = Color.FromArgb("#FFE27A");

	private readonly StoreSearchCounter _searchCounter = new();
	private bool _searchOpen;
	private bool _searchWired;
	private string? _searchWriter;
	private IDispatcherTimer? _searchTimer;

	private void OnSearchOpenClicked(object? sender, EventArgs e) => OpenSearch(ReferenceEquals(sender, StoreSearchAllPress) ? StoreUsage.SearchFromAllBooks : StoreUsage.SearchFromHome);

	private void OnSearchBackClicked(object? sender, EventArgs e)
	{
		StoryLanguageMenu.DismissOpen(StoreRoot);
		LeaveSearch();
	}

	// The caret stays in the field. On Windows MAUI's Focus() left the focus on the results, so the button never takes it (OnSearchClearHandlerChanged) and the native text box does.
	private void OnSearchClearClicked(object? sender, EventArgs e)
	{
#if WINDOWS
		SearchEntry.Text = string.Empty;
		FocusSearchBoxWhenSettled();
#else
		SearchEntry.Focus();
		SearchEntry.Text = string.Empty;
		Dispatcher.Dispatch(RefocusSearchField);
#endif
	}

	// Windows: a Clear button that cannot take the focus cannot hand it on when it is hidden. Tab skips it, as it does the TextBox's own delete button: by keyboard, select all and Delete empties the field.
	private void OnSearchClearHandlerChanged(object? sender, EventArgs e)
	{
#if WINDOWS
		if ((sender as Button)?.Handler?.PlatformView is Microsoft.UI.Xaml.Controls.Control press)
		{
			press.IsTabStop = false;
			press.AllowFocusOnInteraction = false;
		}
#endif
	}

#if WINDOWS
	// Low priority: after the emptied field and the hidden button are laid out.
	private void FocusSearchBoxWhenSettled()
	{
		if (SearchEntry.Handler?.PlatformView is Microsoft.UI.Xaml.Controls.Control box)
		{
			box.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
			{
				if (_searchOpen)
				{
					box.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
				}
			});
		}
	}
#else
	private void RefocusSearchField()
	{
		if (_searchOpen)
		{
			SearchEntry.Focus();
		}
	}
#endif

	// The home field's font (an Entry takes none from the app's Label style), or the script's own one for the typed words; the placeholder's while the field is empty.
	private void ApplySearchFont()
	{
		SearchEntry.FontFamily = DinoFonts.ForText(string.IsNullOrEmpty(SearchEntry.Text) ? SearchEntry.Placeholder : SearchEntry.Text, DinoFonts.Ui);
	}

	private void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
	{
		_searchWriter = null;
		SearchClearHost.IsVisible = !string.IsNullOrEmpty(e.NewTextValue);
		ApplySearchFont();
		RenderSearch();
		_searchTimer?.Stop();
		_searchTimer?.Start();
	}

	private void OpenSearch(string from)
	{
		if (_searchOpen)
		{
			return;
		}

		_usage.RecordGeneral(UsageEventName.StoreSearchOpened, UsageEvent.NoLanguage, from);
		WireSearch();
		_searchOpen = true;
		_searchWriter = null;
		_searchCounter.Reset();
		SearchEntry.Text = string.Empty;
		SearchClearHost.IsVisible = false;
		ApplySearchFont(); // no TextChanged when the field was empty already
		ShowPage(SearchPage);
		SyncCoveredPages();
		RenderSearch();
		SearchEntry.Focus();
	}

	// Made on the first opening. The search closes with the store visit (EndVisitCounts calls CloseSearch: a lock, another tab), so the next visit starts clean.
	private void WireSearch()
	{
		if (_searchWired)
		{
			return;
		}

		_searchWired = true;
		_searchTimer = Dispatcher.CreateTimer();
		_searchTimer.Interval = TimeSpan.FromMilliseconds(SearchSettleMilliseconds);
		_searchTimer.IsRepeating = false;
		_searchTimer.Tick += (_, _) => CountSettledSearch();
	}

	/// <summary>Closes the search page; the end of a store visit calls it.</summary>
	private void CloseSearch()
	{
		if (!_searchOpen)
		{
			return;
		}

		_searchTimer?.Stop();
		_searchOpen = false;
		_searchWriter = null;
		StoryLanguageMenu.DismissOpen(StoreRoot);
		HideSearchKeyboard();
		SearchPage.IsVisible = false;
		SearchResults.Children.Clear();
		SyncCoveredPages();
	}

	/// <summary>Back and Esc: closes an open story-language list, else goes one step up (an author's books to the results) or out of the search, before anything under it; false while a book page or the Plus page is over it, so those close first.</summary>
	public bool HandleSearchBack()
	{
		if (!_searchOpen || _bookOpen || _plusOpen || ThankYouShown || MemberSheetView.IsVisible)
		{
			return false;
		}

		if (!StoryLanguageMenu.DismissOpen(StoreRoot))
		{
			LeaveSearch();
		}

		return true;
	}

	private void LeaveSearch()
	{
		if (_searchWriter is not null)
		{
			_searchWriter = null;
			RenderSearch();
			return;
		}

		CloseSearch();
	}

	private IReadOnlyList<string> SearchLanguages()
	{
		string shown = StoryLanguages.ShopContentLanguage();
		return [shown, .. StoryLanguages.Current().All.Where(language => !string.Equals(language, shown, StringComparison.Ordinal))];
	}

	private IReadOnlyList<StoreItem> SearchItems() => [.. _allRows.Select(row => row.Item)];

	// One count per search, when typing stops: found or nothing, never the words.
	private void CountSettledSearch()
	{
		if (!_searchOpen || _searchWriter is not null)
		{
			return;
		}

		string? detail = _searchCounter.Settled(SearchEntry.Text, StoreSearch.Run(SearchItems(), SearchEntry.Text, SearchLanguages()));
		if (detail is not null)
		{
			_usage.RecordGeneral(UsageEventName.StoreSearch, UsageEvent.NoLanguage, detail);
		}
	}

	private void RenderSearch()
	{
		SearchResults.Children.Clear();
		if (_searchWriter is { } writer)
		{
			RenderWriterBooks(writer);
			return;
		}

		IReadOnlyList<string> languages = SearchLanguages();
		StoreSearch.Result result = StoreSearch.Run(SearchItems(), SearchEntry.Text, languages);
		if (string.IsNullOrWhiteSpace(SearchEntry.Text))
		{
			SearchResults.Children.Add(SearchNote(AppResources.StoreSearch_Hint));
		}
		else if (result.IsEmpty)
		{
			SearchResults.Children.Add(SearchNote(AppResources.StoreSearch_Nothing));
		}

		AddAuthorSection(result.Authors);
		AddStorySection(AppResources.StoreSearch_Stories, result.Stories);
		string searched = StoreSearch.ListOf([.. languages.Select(LanguageNames.NativeName)], AppResources.BackCover_And, LanguageChoice.Current()); // the languages' own names are data; the "and" and the sentence around them are app text
		SearchResults.Children.Add(SearchNote(AppResources.Format(AppResources.StoreSearch_Languages, searched)));
	}

	private void RenderWriterBooks(string writer)
	{
		IReadOnlyList<string> languages = SearchLanguages();
		IReadOnlyList<StoreItem> theirs = [.. SearchItems().Where(item => item.IsReadable && item.AuthorNames.Contains(writer, StringComparer.OrdinalIgnoreCase))];
		string shown = StoreSearch.NameIn(theirs, writer, languages[0]);
		SearchResults.Children.Add(SectionLabel(shown));
		AddStorySection(null, [.. theirs.Select(item => new StoreSearch.StoryHit(item, languages[0], item.TitleIn(languages[0]) ?? item.Title, null))]);
	}

	private void AddAuthorSection(IReadOnlyList<StoreSearch.AuthorHit> authors)
	{
		if (authors.Count == 0)
		{
			return;
		}

		SearchResults.Children.Add(SectionLabel(AppResources.StoreSearch_Authors));
		foreach (StoreSearch.AuthorHit hit in authors)
		{
			SearchResults.Children.Add(AuthorRow(hit));
		}
	}

	private void AddStorySection(string? heading, IReadOnlyList<StoreSearch.StoryHit> stories)
	{
		if (stories.Count == 0)
		{
			return;
		}

		if (heading is not null)
		{
			SearchResults.Children.Add(SectionLabel(heading));
		}

		foreach (StoreSearch.StoryHit hit in stories)
		{
			if (_allRows.FirstOrDefault(row => row.Item.Id == hit.Item.Id) is { } row)
			{
				SearchResults.Children.Add(StoryRow(hit, row));
			}
		}
	}

	private static Label SectionLabel(string text) => new()
	{
		Text = text, TextTransform = TextTransform.Uppercase, FontSize = 13, FontAttributes = FontAttributes.Bold, CharacterSpacing = 0.8, TextColor = Quiet,
		Margin = new Thickness(SearchRowPad, 14, SearchRowPad, 4), FlowDirection = UiFlow.ForText(text),
	};

	private static Label SearchNote(string text) => new()
	{
		Text = text, FontSize = 13, LineHeight = 1.4, TextColor = Quiet, Margin = new Thickness(SearchRowPad, 16, SearchRowPad, 0), FlowDirection = UiFlow.ForText(text),
	};

	// The words as shown with the typed letters marked (yellow, the mock's #FFE27A); an RTL text takes its own direction.
	private static Label MarkedLabel(string text, SearchText.Mark? mark, double size, FontAttributes weight, Color color)
	{
		var label = new Label { FontSize = size, FontAttributes = weight, TextColor = color, FlowDirection = UiFlow.ForText(text), LineBreakMode = LineBreakMode.WordWrap };
		if (mark is not { } found || found.Start < 0 || found.Start + found.Length > text.Length || found.Length <= 0)
		{
			label.Text = text;
			return label;
		}

		var formatted = new FormattedString();
		if (found.Start > 0)
		{
			formatted.Spans.Add(new Span { Text = text[..found.Start] });
		}

		formatted.Spans.Add(new Span { Text = text.Substring(found.Start, found.Length), BackgroundColor = SearchMark });
		if (found.Start + found.Length < text.Length)
		{
			formatted.Spans.Add(new Span { Text = text[(found.Start + found.Length)..] });
		}

		label.FormattedText = formatted;
		return label;
	}

	private Grid AuthorRow(StoreSearch.AuthorHit hit)
	{
		var icon = new Border { WidthRequest = SearchCover, HeightRequest = SearchCover, BackgroundColor = Color.FromArgb("#ECE7FF"), StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = SearchCover / 2 }, InputTransparent = true };
		icon.Content = new Microsoft.Maui.Controls.Shapes.Path { Data = (Geometry?)new PathGeometryConverter().ConvertFromInvariantString(PersonPath), Stroke = Link, StrokeThickness = 2.2, Aspect = Stretch.Uniform, WidthRequest = 24, HeightRequest = 24, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		var words = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
		words.Children.Add(MarkedLabel(hit.Shown, hit.ShownMark, 16, FontAttributes.Bold, Ink));
		if (hit.Original is { } original)
		{
			words.Children.Add(MarkedLabel(original, hit.OriginalMark, 13, FontAttributes.None, Quiet));
		}

		words.Children.Add(new Label { Text = hit.BookCount == 1 ? AppResources.StoreSearch_BooksOne : AppResources.Format(AppResources.StoreSearch_BooksMany, hit.BookCount), FontSize = 13, TextColor = Quiet, FlowDirection = UiFlow.ForText(hit.Shown) });
		var chevron = new Microsoft.Maui.Controls.Shapes.Path { Data = (Geometry?)new PathGeometryConverter().ConvertFromInvariantString(ChevronPath), Stroke = Quiet, StrokeThickness = 2.2, Aspect = Stretch.Uniform, WidthRequest = 14, HeightRequest = 14, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
		return PressRow([icon, words, chevron], "StoreSearchAuthor", hit.Shown, () => OpenWriter(hit.Writer));
	}

	private Grid StoryRow(StoreSearch.StoryHit hit, StoreRow row)
	{
		var cover = new Border { WidthRequest = SearchCover, HeightRequest = SearchCover * 4 / 3, BackgroundColor = Color.FromArgb("#efe6d2"), StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 8 }, InputTransparent = true };
		var picture = new Image { Aspect = Aspect.AspectFill, InputTransparent = true };
		picture.SetBinding(Image.SourceProperty, new Binding(nameof(StoreRow.Cover), source: row)); // the cover may arrive after the row is drawn
		cover.Content = picture;
		var words = new VerticalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
		words.Children.Add(MarkedLabel(hit.Title, hit.Mark, 16, FontAttributes.Bold, Ink));
		string credits = string.Join(", ", hit.Item.AuthorNames.Select(name => StoreSearch.NameIn([hit.Item], name, hit.Language)));
		if (credits.Length > 0)
		{
			words.Children.Add(new Label { Text = credits, FontSize = 13, TextColor = Quiet, FlowDirection = UiFlow.ForText(credits) });
		}

		var pill = new StoreCardView.Pill(row) { MaximumWidthRequest = SearchPillMostWidth, InputTransparent = true }; // the card's own pill: free, Plus, on the shelf, a price or an offer, and it follows the row
		Grid line = PressRow([cover, words, pill], "StoreSearchStory", row.CardDescription, () => OpenSearchedStory(hit, row));
		pill.VerticalOptions = LayoutOptions.Start; // board Search: the pill stands at the top of the row
		line.Children.OfType<Button>().First().SetBinding(SemanticProperties.DescriptionProperty, new Binding(nameof(StoreRow.CardDescription), source: row));
		return line;
	}

	// Three columns (picture, words, end) under one press surface: the whole row is the button, read as its words.
	private Grid PressRow(View[] parts, string automationId, string description, Action tapped)
	{
		var row = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 12, Padding = new Thickness(SearchRowPad, 6), MinimumHeightRequest = 56 };
		for (int column = 0; column < parts.Length; column++)
		{
			parts[column].VerticalOptions = LayoutOptions.Center;
			row.Add(parts[column], column);
		}

		// no-tap-count: a result tap is counted as store_search_tapped (author or story) inside `tapped`, Slice 776 part A
		var press = new Button { AutomationId = automationId, Style = (Style)Resources["CardPressButton"] };
		SemanticProperties.SetDescription(press, description);
		press.Clicked += (_, _) => tapped();
		row.Add(press, 0);
		Grid.SetColumnSpan(press, parts.Length);
		return row;
	}

	private void OpenWriter(string writer)
	{
		_usage.RecordGeneral(UsageEventName.StoreSearchTapped, UsageEvent.NoLanguage, StoreUsage.SearchTapAuthor);
		_searchWriter = writer;
		StoryLanguageMenu.DismissOpen(StoreRoot);
		HideSearchKeyboard();
		RenderSearch();
	}

	private void OpenSearchedStory(StoreSearch.StoryHit hit, StoreRow row)
	{
		_usage.RecordShelfBook(UsageEventName.StoreSearchTapped, hit.Item.Id, hit.Item.Language, StoreUsage.SearchTapStory);
		StoryLanguageMenu.DismissOpen(StoreRoot);
		HideSearchKeyboard();
		OpenBookPage(row);
	}

	// A tapped result, or the search closed: the keyboard goes down so the page is in full view (Unfocus alone leaves it up on Android).
	private void HideSearchKeyboard()
	{
		BackgroundWork.Run(FallbackArea.Store, () => SearchEntry.HideSoftInputAsync(CancellationToken.None), FallbackReason.StoreFailed);
		SearchEntry.Unfocus();
	}
}
