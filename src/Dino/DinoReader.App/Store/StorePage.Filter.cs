using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

// Slice 648 D3 (board 1c, phone sheet and iPad pop-up): the filter sheet over All books. Groups HIGHLIGHTS, THEMES, AGE and PRICE of chips, "Clear all" and "Show N books" with the live count. The chips are the selection itself, so the grid
// behind the sheet changes as they are tapped; "Show N books" only closes the sheet. A choice no book carries is not offered (StoreFilter.Offered). Windows and Duo get the always-open panel without the button in part F.
public partial class StorePage
{
	private const double SheetChipHeight = 40;
	private const double SheetChipRadius = 20;
	private const double SheetChipGap = 8;
	private const double SheetCornerRadius = 28;
	private const double SheetScrollShare = 0.55; // of the page's height
	private const double SheetScrollFloor = 160;
	private static readonly Color SheetChipEdge = Color.FromArgb("#e6dcc8");
	private const string TickGlyph = "M5 12l5 5 9-10";

	private bool _filterOpen;
	private string _panelKey = string.Empty; // what the panel was built from (PanelKey)
	private string _sheetKey = string.Empty; // what the open sheet was built from (PanelKey): a late offer changes it
	private bool _panelFilled; // Slice 648 F1: the Windows panel's chips are built (they are the same chips as the sheet's, in place, and never both are on screen)
	private readonly Dictionary<StoreChoice, (Border Chip, Label Label, View Tick, View Described)> _sheetChips = [];

	/// <summary>The Windows panel is docked at the right of All books: no sheet, no "Add filter" (Slice 648 F1, W5).</summary>
	private bool PanelDocked => _allBooksOpen && _sizes.FilterPanel;

	private void OnFilterPanelClearClicked(object? sender, EventArgs e)
	{
		if (!_selection.IsEmpty)
		{
			UiUsage.Tap(UiControls.FilterClear); // Slice 724 part C: "Clear all" counts only while a filter is on
		}

		ChangeSelection(_selection.Cleared());
	}

	// The panel shows while All books is open and the window is wide enough; its chips are built once and then follow the selection in place, so the chip pressed (and the keyboard focus on it) is never rebuilt.
	private void SyncFilterPanel()
	{
		bool docked = PanelDocked;
		if (FilterPanelView.IsVisible != docked)
		{
			FilterPanelView.IsVisible = docked;
			if (!_sizes.IsTwoPane)
			{
				AllBooksPage.ColumnDefinitions[1].Width = new GridLength(docked ? _sizes.FilterPanelWidth : 0); // two panes keep their fold line there (Slice 698 C2: no panel)
			}
 // a fixed width, never Auto: the column must not wait for the panel to be measured
		}

		if (!docked)
		{
			if (_panelFilled)
			{
				_panelFilled = false;
				_sheetChips.Clear();
				FilterPanelGroups.Children.Clear();
			}

			return;
		}

		string key = PanelKey();
		if (!_panelFilled || _panelKey != key)
		{
			FillFilterGroups(FilterPanelGroups, panel: true); // built again only when the choices the books offer (or the app language) changed, never for a filter tap
			_panelFilled = true;
			_panelKey = key;
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Filter] panel shown groups={_sheetChips.Keys.Select(c => c.Group).Distinct().Count()} chips={_sheetChips.Count}");
#endif
		}
	}

	// The app language and every choice the books offer with no filter on: a book bought or downloaded can add or remove one, a filter tap never changes it.
	private string PanelKey()
	{
		StoreOffer offer = StoreFilter.Offered(_allRows, r => r.Item, r => r.IsOnShelf, StoreFilterSelection.None, FilterContext());
		return LanguageChoice.Current() + "|" + StoryLanguages.ShopContentLanguage() + "|" + string.Join(',', Enum.GetValues<StoreFilterGroup>().SelectMany(offer.In).Select(c => c.Group + ":" + c.Key));
	}

	// The window crossed the panel's width (W6): a panel that is no longer wanted goes, a pop-up that is open when the panel arrives closes; the chosen filters stay. The list and chips draw again after this layout pass.
	private void ApplyFilterPanelMode(StoreSizes before)
	{
		if (FilterPanelView.WidthRequest != _sizes.FilterPanelWidth && _sizes.FilterPanelWidth > 0)
		{
			FilterPanelView.WidthRequest = _sizes.FilterPanelWidth;
		}

		if (before.FilterPanel == _sizes.FilterPanel)
		{
			return;
		}

		if (_sizes.FilterPanel)
		{
			CloseFilterSheet();
		}

		_chipsKey = string.Empty;
		if (_allBooksOpen)
		{
			Dispatcher.Dispatch(RenderAllBooks);
		}
	}

	private void OnFilterCloseTapped(object? sender, TappedEventArgs e) // no-tap-count: closing the filter sheet is navigation
	{
		CloseFilterSheet();
	}

	private void OnFilterShowClicked(object? sender, EventArgs e) // no-tap-count: "Show N books" only closes the sheet; the list already shows them
	{
		CloseFilterSheet();
	}

	private void OnFilterClearAllTapped(object? sender, TappedEventArgs e)
	{
		if (!_selection.IsEmpty)
		{
			UiUsage.Tap(UiControls.FilterClear);
		}

		ChangeSelection(_selection.Cleared());
	}

	private bool FilterSheetOpenable => _allBooksOpen && !_filterOpen && !PanelDocked;

	private void OpenFilterSheet()
	{
		if (!FilterSheetOpenable)
		{
			return;
		}

		FillFilterGroups(FilterGroups, panel: false);
		ShapeFilterSheet();
		_filterOpen = true;
		ShowPage(FilterSheetView);
		SyncCoveredPages();
		RefreshFilterSheet();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Filter] sheet opened groups={_sheetChips.Keys.Select(c => c.Group).Distinct().Count()} chips={_sheetChips.Count} popup={FilterIsPopup}");
#endif
	}

	private void CloseFilterSheet()
	{
		CloseAuthorPick(); // the writers' list lies over the sheet and goes with it
		if (!_filterOpen)
		{
			return;
		}

		_filterOpen = false;
		FilterSheetView.IsVisible = false;
		SyncCoveredPages();
		_sheetChips.Clear();
		FilterGroups.Children.Clear();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Filter] sheet closed filters={string.Join('+', _selection.Choices.Select(c => c.Key))}");
#endif
	}

	// A bottom sheet on a phone, a centred 520 wide pop-up on a wide screen (the same content).
	private void ShapeFilterSheet()
	{
		bool popup = FilterIsPopup;
		FilterSheetCard.VerticalOptions = popup ? LayoutOptions.Center : LayoutOptions.End;
		FilterSheetCard.HorizontalOptions = popup ? LayoutOptions.Center : LayoutOptions.Fill;
		FilterSheetCard.WidthRequest = popup ? StoreLayout.SheetWidth(StoreRoot.Width, _sizes.FilterPopupWidth) : -1; // never wider than the window
		FilterSheetShape.CornerRadius = SheetCorners(popup);
		FilterGrabber.IsVisible = !popup;
		FilterScroll.MaximumHeightRequest = StoreLayout.SheetScrollMax(StoreRoot.Height, SheetScrollShare, SheetScrollFloor);
	}

	private bool FilterIsPopup => StoreLayout.FilterIsPopup(_sizes, _contentWidth);

	// All four corners round as a centred pop-up, the top two as a bottom sheet (the one helper the filter, the end of preview and the member sheet share, Core's StoreLayout.SheetRadii).
	private static CornerRadius SheetCorners(bool popup)
	{
		(double topLeft, double topRight, double bottomRight, double bottomLeft) = StoreLayout.SheetRadii(popup, SheetCornerRadius);
		return new CornerRadius(topLeft, topRight, bottomRight, bottomLeft);
	}

	private void FillFilterGroups(Layout host, bool panel)
	{
		_sheetChips.Clear();
		host.Children.Clear();
		_sheetKey = PanelKey();
		StoreOffer offer = StoreFilter.Offered(_allRows, r => r.Item, r => r.IsOnShelf, _selection, FilterContext());
		foreach (StoreFilterGroup group in Enum.GetValues<StoreFilterGroup>().Where(g => offer.In(g).Count > 0))
		{
			var section = new VerticalStackLayout { Spacing = SheetChipGap };
			var heading = new Label { Text = GroupTitle(group), FontSize = 13, FontAttributes = FontAttributes.Bold, CharacterSpacing = 0.6, TextColor = Color.FromArgb("#5a5470") };
			SemanticProperties.SetHeadingLevel(heading, SemanticHeadingLevel.Level2);
			section.Children.Add(heading);
			if (group == StoreFilterGroup.Author)
			{
				section.Children.Add(NewAuthorRow(panel)); // one row that opens the searchable list (StorePage.AuthorPick.cs)
				host.Children.Add(section);
				continue;
			}

			var chips = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, Direction = Microsoft.Maui.Layouts.FlexDirection.Row, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Start, JustifyContent = Microsoft.Maui.Layouts.FlexJustify.Start, Margin = new Thickness(0, 0, 0, -SheetChipGap) }; // a chip's gap is padding under and after it (a FlexLayout counts an item's margin twice); the last row's is taken back here
			foreach (StoreChoice choice in offer.In(group))
			{
				chips.Children.Add(NewSheetChip(choice, panel));
			}

			section.Children.Add(chips);
			host.Children.Add(section);
		}
	}

	private static string GroupTitle(StoreFilterGroup group) => group switch
	{
		StoreFilterGroup.Highlights => AppResources.StoreHome_Highlights,
		StoreFilterGroup.Themes => AppResources.StoreHome_GroupThemes,
		StoreFilterGroup.Age => AppResources.StoreHome_GroupAge,
		StoreFilterGroup.Paperback => AppResources.StoreHome_GroupPaperback,
		StoreFilterGroup.Author => AppResources.StoreHome_GroupAuthor,
		_ => AppResources.StoreHome_GroupPrice,
	};

	// A chip of the sheet: 40 high, radius 20, off white with a 2 px edge, on dark with a tick before the name. Its look follows the selection in place (RefreshFilterSheet), so the tapped chip is never rebuilt.
	// In the Windows panel the chip is drawn input-transparent with a real transparent Button over it (the way the book page's buttons are made), so Tab reaches it and Enter or Space press it (W11).
	private View NewSheetChip(StoreChoice choice, bool panel)
	{
		var label = new Label { Text = StoreHomeText.Name(choice), FontSize = 15, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center };
		Microsoft.Maui.Controls.Shapes.Path tick = NewChipIcon(TickGlyph, Colors.White, 14, 3);
		var chip = new Border
		{
			HeightRequest = SheetChipHeight,
			Padding = new Thickness(16, 0),
			StrokeThickness = 2,
			StrokeShape = new RoundRectangle { CornerRadius = SheetChipRadius },
			Content = new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center, Children = { tick, label } },
			AutomationId = (panel ? "FilterPanel" : "FilterSheet") + StoreHomeText.ChoiceId(choice), // Slice 648 F3: the Duo's always-open filters are tapped by the fold flow
		};
		void Toggle()
		{
			UiUsage.Tap(UiControls.Filter); // Slice 352: a filter chip (which filter is never counted)
			ChangeSelection(_selection.Toggle(choice));
		}

		if (panel)
		{
			return NewPanelChip(choice, chip, label, tick, Toggle);
		}

		AutomationProperties.SetIsInAccessibleTree(chip, true);
		var tap = new TapGestureRecognizer(); // no-tap-count: counted as UiControls.Filter inside Toggle
		tap.Tapped += (_, _) => Toggle();
		chip.GestureRecognizers.Add(tap);
		_sheetChips[choice] = (chip, label, tick, chip);
		return new ContentView { Content = chip, Padding = new Thickness(0, 0, SheetChipGap, SheetChipGap) };
	}

	private View NewPanelChip(StoreChoice choice, Border chip, Label label, View tick, Action toggle)
	{
		chip.InputTransparent = true;
		AutomationProperties.SetIsInAccessibleTree(chip, false);
		var press = new Button { AutomationId = "FilterPanel" + StoreHomeText.ChoiceId(choice), BackgroundColor = Colors.Transparent, TextColor = Colors.Transparent, BorderWidth = 0, Padding = 0, MinimumHeightRequest = 0, CornerRadius = (int)SheetChipRadius };
		press.Clicked += (_, _) => toggle(); // no-tap-count: counted as UiControls.Filter inside the toggle
		_sheetChips[choice] = (chip, label, tick, press);
		return new ContentView { Content = new Grid { Children = { chip, press } }, Padding = new Thickness(0, 0, SheetChipGap, SheetChipGap) };
	}

	// The sheet follows the selection: each chip on or off (and spoken so), the live count on the button, "Clear all" only while a filter is on.
	private void RefreshFilterSheet()
	{
		if (!_filterOpen && !_panelFilled)
		{
			return;
		}

		RefreshAuthorRow();

		if (_filterOpen && !_panelFilled && _sheetKey != PanelKey())
		{
			FillFilterGroups(FilterGroups, panel: false); // a late price read brought (or ended) an offer while the sheet is open: only the choices change, and "Show N books" below is worked out again
		}

		foreach ((StoreChoice choice, (Border chip, Label label, View tick, View described)) in _sheetChips)
		{
			bool on = _selection.IsOn(choice);
			chip.BackgroundColor = on ? AppliedChipFill : Colors.White;
			chip.Stroke = on ? AppliedChipFill : SheetChipEdge;
			label.TextColor = on ? Colors.White : AppliedChipFill;
			tick.IsVisible = on;
			SemanticProperties.SetDescription(described, AppResources.Format(on ? AppResources.StoreHome_ChipOn : AppResources.StoreHome_ChipOff, label.Text));
		}

		if (_panelFilled)
		{
			RefreshFilterPanelTexts();
			return;
		}

		int count = StoreFilter.Count(_allRows, r => r.Item, r => r.IsOnShelf, _selection, FilterContext());
		FilterTitle.Text = AppResources.StoreHome_FilterBooks;
		FilterClearAll.Text = AppResources.StoreHome_ClearAll;
		FilterClearAll.IsVisible = !_selection.IsEmpty;
		FilterShowLabel.Text = StoreHomeText.Show(count);
		SemanticProperties.SetDescription(FilterShowPress, FilterShowLabel.Text);
		DinoFonts.ApplyBoldTree(FilterSheetCard); // Slice 648 D item 3: the title, "Clear all", the group headings, the chips and the coral button take the SemiBold face
	}

	// The panel's title and "Clear all" (only while a filter is on, board WinAllBooks; none on WinAllBooksNone); there is no "Show N books": the list changes at once.
	private void RefreshFilterPanelTexts()
	{
		FilterPanelTitle.Text = AppResources.StoreHome_FilterPanelTitle; // "Filters" as the board draws the panel; the pop-ups keep "Filter books"
		FilterPanelClearLabel.Text = AppResources.StoreHome_ClearAll;
		SemanticProperties.SetDescription(FilterPanelClearPress, AppResources.StoreHome_ClearAll);
		FilterPanelClearHost.IsVisible = !_selection.IsEmpty;
		DinoFonts.ApplyBoldTree(FilterPanelView);
	}
}
