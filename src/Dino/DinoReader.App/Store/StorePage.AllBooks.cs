using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

// Slice 648 D2 (boards AllBooksNone, AllBooks, phone layout): All books, one grid of every book with the applied filter chips, "Add filter" and the count line. It opens over the home inside the Store tab (as the book page does) with the filter
// a "See all" or a theme tile carries; a book opened from it returns to it with its filters and scroll position. The rules are Core's (StoreFilter, StoreFilterSelection); this file draws them.
public partial class StorePage
{
	private const double AppliedChipHeight = 36;
	private const double AppliedChipRadius = 18;
	private const double ChipTouchHeight = 44;
	private const double ChipGap = 8; // the board's gap between chips; the rows are 8 apart because each 44 high touch row holds a 36 high chip
	private const double ChipIconSize = 16;
	private const double ChipIconUnits = 24; // the boards draw each chip icon on a 24 unit canvas shown 16 wide
	private const double ChipFontSize = 14;
	private static readonly Color AppliedChipFill = Color.FromArgb("#2b2540");
	private static readonly Color AddChipEdge = Color.FromArgb("#c9c2ea");
	private const string CrossGlyph = "M7 7l10 10M17 7L7 17";
	private const string PlusChipGlyph = "M12 5v14M5 12h14";

	private StoreFilterSelection _selection = StoreFilterSelection.None;
	private bool _allBooksOpen;
	private IReadOnlyList<StoreRow> _gridRows = [];
	private string _gridLanguage = string.Empty;
	private string _chipsKey = string.Empty;
	private bool _gridDuo;

	private void OnAllBooksButtonClicked(object? sender, EventArgs e)
	{
		if (!_allBooksOpen)
		{
			UiUsage.Tap(UiControls.AllBooksOpen); // Slice 724 part C: not counted while All books is already open
		}

		OpenAllBooks(null);
	}

	private void OnAllBooksBackClicked(object? sender, EventArgs e)
	{
		if (_allBooksOpen)
		{
			UiUsage.Tap(UiControls.AllBooksClose);
		}

		CloseAllBooks();
	}

	/// <summary>Opens All books over the home with <paramref name="filter"/> on (none for the "All books" button).</summary>
	private void OpenAllBooks(StoreChoice? filter)
	{
		CloseFilterSheet();
		_selection = filter is { } choice ? StoreFilterSelection.Restore([choice]) : StoreFilterSelection.None; // Slice 776 part C: a linked or restored choice goes through Restore, so an old age key means the new filter
		RecordFiltersApplied(_selection.Choices); // Slice 648 E5b: "See all" and a theme tile open All books with a filter on
		_allBooksOpen = true;
		if (_bookOpen && StorePaneRules.OpenAllBooks(OpenState()).Books.Count == 0)
		{
			CloseBookPage(); // Slice 648 F3 review 4 (D5): All books opened from the home closes the right pane's book and its trail so the filters show; Back returns to the home with its first book
		}

		ShowPage(AllBooksPage);
		SyncCoveredPages();
		_chipsKey = string.Empty;
		RenderAllBooks();
		SyncRightPane(); // Slice 648 F3 (D5): the right pane is the filters, not the home's first book
		// Review s648d 2: no ScrollTo: CloseAllBooks clears the source and RenderAllBooks sets it again, which starts at the top with the header (Back, chips, count) in view.
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[AllBooks] opened filters={string.Join('+', _selection.Choices.Select(c => c.Key))} shown={_gridRows.Count}");
		Testing.LayoutPassTrace.NoteWhenSettled(Dispatcher, this, "[AllBooks] settled", () => _allBooksOpen);
#endif
	}

	private void CloseAllBooks()
	{
		if (!_allBooksOpen)
		{
			return;
		}

		CloseFilterSheet();
		_allBooksOpen = false;
		_selection = StoreFilterSelection.None; // the filters belong to the visit: the next All books starts clean
		AllBooksPage.IsVisible = false;
		SyncCoveredPages();
		AllBooksList.ItemsSource = null;
		ReleaseRowCards(AllBooksFirstRow);
		_gridRows = [];
		AllBooksChips.Children.Clear();
		_chipsKey = string.Empty;
		SyncFilterPanel(); // the panel goes with the page; the next opening builds it again from the books then
		SyncRightPane(); // Slice 648 F3: the home's first book is back in the right pane
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[AllBooks] closed");
#endif
	}

	private void RenderAllBooksIfOpen()
	{
		if (_allBooksOpen)
		{
			RenderAllBooks();
		}
	}

	// Draws the grid, the chips and the count line from the selection. The grid's source changes only when the books shown (or the app language) changed, so a price read or a ring never reloads it or moves its scroll.
	private void RenderAllBooks()
	{
		IReadOnlyList<StoreRow> shown = StoreFilter.Apply(_allRows, r => r.Item, r => r.IsOnShelf, _selection, FilterContext());
		string language = ShopStoryLanguage.AppTextLanguage(StoryLanguages.Pick(), LanguageChoice.Current()); // app text (the chips) stays in the app language
		string titleLanguage = ShopStoryLanguage.TitleCacheLanguage(StoryLanguages.Pick(), language); // a row's Title reads the language without a change notice, so a new story language needs new item views (Slice 698 A1)
		bool duo = _sizes.IsTwoPane;
		if (!shown.SequenceEqual(_gridRows) || titleLanguage != _gridLanguage || duo != _gridDuo)
		{
			_gridRows = shown;
			_gridLanguage = titleLanguage;
			_gridDuo = duo;
			AllBooksList.ItemsSource = _gridRows.Skip(FillFirstRow(duo)).ToList();
		}

		AllBooksTitle.Text = AppResources.Store_AllBooks;
		AllBooksCountLabel.Text = _selection.CountLine(shown.Count, StoreHomeText.Books, choice => StoreHomeText.Name(choice, ShownWriter));
		DinoFonts.ApplyBold(AllBooksTitle);
		AllBooksNoMatch.Text = AppResources.StoreHome_NoMatch;
		AllBooksNoMatch.IsVisible = shown.Count == 0 && _allRows.Count > 0; // a filter that matches nothing says so in one line; the chips stay so it can be removed
		AllBooksPricesFailed.IsVisible = PricesFailedBlock.IsVisible;
		AllBooksPricesLoading.IsVisible = PricesLoadingBlock.IsVisible;
		FillAppliedChips(language);
		SyncFilterPanel(); // Slice 648 F1: the Windows panel (always open, no sheet) takes the sheet's place
		RefreshFilterSheet();
		ScheduleDuoLog();
	}

	// Slice 698 C2 (board duo_All_fa): on two panes the first row of three covers (92 x 123) is drawn under the count line in the left screen and the grid at the right holds the rest, four across; elsewhere the one grid holds every book. Answers how many books the first row took.
	private int FillFirstRow(bool duo)
	{
		ReleaseRowCards(AllBooksFirstRow);
		if (!duo)
		{
			return 0;
		}

		(int left, _) = DuoShopRules.AllBooksSplit(_gridRows.Count,DuoShopRules.CardsAcross(_sizes.Panes?.Left ?? 0, StoreLayout.DuoSide, StoreLayout.DuoLeftCover, StoreLayout.DuoGap, StoreLayout.DuoLeftAcross));
		foreach (StoreRow row in _gridRows.Take(left))
		{
			AllBooksFirstRow.Children.Add(NewRowCard(row, StoreLayout.DuoLeftCover));
		}

		return left;
	}

	// The chips are built again only when the selection (or the language) changed.
	private void FillAppliedChips(string language)
	{
		bool addFilter = !PanelDocked; // the Windows panel is always open: no "Add filter" (boards WinAllBooks, WinAllBooksNone)
		string key = language + "|" + StoryLanguages.ShopContentLanguage() + "|" + addFilter + "|" + string.Join(',', _selection.Choices.Select(c => c.Group + ":" + c.Key));
		if (key == _chipsKey)
		{
			return;
		}

		_chipsKey = key;
		AllBooksChips.Children.Clear();
		foreach (StoreChoice choice in _selection.Choices)
		{
			AllBooksChips.Children.Add(NewAppliedChip(choice));
		}

		if (addFilter)
		{
			AllBooksChips.Children.Add(NewAddFilterChip());
		}
		DinoFonts.ApplyBoldTree(AllBooksChips); // Slice 648 D item 3: the chips' words take the SemiBold face
	}

	// An applied chip: dark, 36 high, the name and a ×; the whole chip removes the filter. It sits in a 44 high row so the touch target is 44.
	private View NewAppliedChip(StoreChoice choice)
	{
		string name = StoreHomeText.Name(choice, ShownWriter);
		var inside = new HorizontalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.Center };
		inside.Children.Add(new Label { Text = name, FontSize = ChipFontSize, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, VerticalOptions = LayoutOptions.Center });
		inside.Children.Add(NewChipIcon(CrossGlyph, Colors.White, 10, 2.4));
		var chip = new Border { HeightRequest = AppliedChipHeight, Padding = new Thickness(14, 0, 8, 0), BackgroundColor = AppliedChipFill, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = AppliedChipRadius }, VerticalOptions = LayoutOptions.Center, Content = inside, InputTransparent = true };
		// The gap is padding, never a margin: a FlexLayout counts an item's margin twice.
		var host = new Grid { HeightRequest = ChipTouchHeight, Padding = new Thickness(0, 0, ChipGap, 0), AutomationId = "FilterChip" + StoreHomeText.ChoiceId(choice), Children = { chip } };
		SemanticProperties.SetDescription(host, AppResources.Format(AppResources.StoreHome_RemoveFilter, name));
		AutomationProperties.SetIsInAccessibleTree(host, true);
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) =>
		{
			UiUsage.Tap(UiControls.Filter); // Slice 352: a filter chip (which filter is never counted)
			ChangeSelection(_selection.Without(choice));
		};
		host.GestureRecognizers.Add(tap);
		return host;
	}

	// "Add filter": 36 high, a dashed 2 px edge, a plus and the words in the brand colour; it opens the filter sheet.
	private View NewAddFilterChip()
	{
		var inside = new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center };
		inside.Children.Add(NewChipIcon(PlusChipGlyph, Color.FromArgb("#5B57E8"), 14, 2.2));
		inside.Children.Add(new Label { Text = AppResources.StoreHome_AddFilter, FontSize = ChipFontSize, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5B57E8"), VerticalOptions = LayoutOptions.Center });
		var chip = new Border
		{
			HeightRequest = AppliedChipHeight,
			Padding = new Thickness(12, 0, 14, 0),
			StrokeThickness = 2,
			Stroke = AddChipEdge,
			StrokeDashArray = [4, 3],
			StrokeShape = new RoundRectangle { CornerRadius = AppliedChipRadius },
			VerticalOptions = LayoutOptions.Center,
			Content = inside,
			InputTransparent = true,
		};
		var host = new Grid { HeightRequest = ChipTouchHeight, Padding = new Thickness(0, 0, ChipGap, 0), AutomationId = "AllBooksAddFilter", Children = { chip } };
		SemanticProperties.SetDescription(host, AppResources.StoreHome_AddFilter);
		AutomationProperties.SetIsInAccessibleTree(host, true);
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) =>
		{
			if (FilterSheetOpenable)
			{
				UiUsage.Tap(UiControls.FilterOpen); // Slice 724 part C
				OpenFilterSheet();
			}
		};
		host.GestureRecognizers.Add(tap);
		return host;
	}

	// A chip's icon in a 16 wide box: the glyph keeps the size the board draws it at (glyphUnits of the 24), since a Path stretches its glyph over its whole width.
	private static Microsoft.Maui.Controls.Shapes.Path NewChipIcon(string glyph, Color color, double glyphUnits, double strokeUnits)
	{
		double size = (glyphUnits + strokeUnits) * ChipIconSize / ChipIconUnits;
		return new()
		{
			Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(glyph)!,
			Stroke = new SolidColorBrush(color),
			StrokeThickness = strokeUnits * ChipIconSize / ChipIconUnits,
			StrokeLineCap = PenLineCap.Round,
			StrokeLineJoin = PenLineJoin.Round,
			Aspect = Stretch.Uniform,
			WidthRequest = size,
			HeightRequest = size,
			Margin = new Thickness((ChipIconSize - size) / 2, 0),
			VerticalOptions = LayoutOptions.Center,
		};
	}

	// A change of the selection (a ×, a chip in the sheet, Clear all): the list and the chips are drawn again after the tap's own handler ended, so the tapped chip is never torn down inside it.
	private void ChangeSelection(StoreFilterSelection next)
	{
		RecordFiltersApplied(next.Choices.Except(_selection.Choices)); // Slice 648 E5b: only a filter switched on counts
		_selection = next;
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[AllBooks] filters={string.Join('+', _selection.Choices.Select(c => c.Key))}");
#endif
		Dispatcher.Dispatch(RenderAllBooks);
	}
}
