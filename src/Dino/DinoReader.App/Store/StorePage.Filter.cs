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
	private const double SheetTickSize = 16;
	private const double SheetCornerRadius = 28;
	private const double SheetScrollShare = 0.55; // of the page's height
	private const double SheetScrollFloor = 160;
	private static readonly Color SheetChipEdge = Color.FromArgb("#e6dcc8");
	private const string TickGlyph = "M4 12.5l5 5L20 6.5";

	private bool _filterOpen;
	private readonly Dictionary<StoreChoice, (Border Chip, Label Label, View Tick)> _sheetChips = [];

	private void OnFilterCloseTapped(object? sender, TappedEventArgs e) // no-tap-count: closing the filter sheet is navigation
	{
		CloseFilterSheet();
	}

	private void OnFilterShowClicked(object? sender, EventArgs e) // no-tap-count: "Show N books" only closes the sheet; the list already shows them
	{
		CloseFilterSheet();
	}

	private void OnFilterClearAllTapped(object? sender, TappedEventArgs e) // no-tap-count: a filter is not a counted control
	{
		ChangeSelection(_selection.Cleared());
	}

	private void OpenFilterSheet()
	{
		if (!_allBooksOpen || _filterOpen)
		{
			return;
		}

		FillFilterGroups();
		ShapeFilterSheet();
		_filterOpen = true;
		FilterSheetView.IsVisible = true;
		SyncCoveredPages();
		RefreshFilterSheet();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Filter] sheet opened groups={_sheetChips.Keys.Select(c => c.Group).Distinct().Count()} chips={_sheetChips.Count} popup={FilterIsPopup}");
#endif
	}

	private void CloseFilterSheet()
	{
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

	private void FillFilterGroups()
	{
		_sheetChips.Clear();
		FilterGroups.Children.Clear();
		StoreOffer offer = StoreFilter.Offered(_allRows, r => r.Item, r => r.IsOnShelf, _selection);
		foreach (StoreFilterGroup group in Enum.GetValues<StoreFilterGroup>().Where(g => offer.In(g).Count > 0))
		{
			var section = new VerticalStackLayout { Spacing = SheetChipGap };
			var heading = new Label { Text = GroupTitle(group), FontSize = 13, FontAttributes = FontAttributes.Bold, CharacterSpacing = 0.6, TextColor = Color.FromArgb("#5a5470") };
			SemanticProperties.SetHeadingLevel(heading, SemanticHeadingLevel.Level2);
			section.Children.Add(heading);
			var chips = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, Direction = Microsoft.Maui.Layouts.FlexDirection.Row, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Start, JustifyContent = Microsoft.Maui.Layouts.FlexJustify.Start };
			foreach (StoreChoice choice in offer.In(group))
			{
				chips.Children.Add(NewSheetChip(choice));
			}

			section.Children.Add(chips);
			FilterGroups.Children.Add(section);
		}
	}

	private static string GroupTitle(StoreFilterGroup group) => group switch
	{
		StoreFilterGroup.Highlights => AppResources.StoreHome_Highlights,
		StoreFilterGroup.Themes => AppResources.StoreHome_GroupThemes,
		StoreFilterGroup.Age => AppResources.StoreHome_GroupAge,
		_ => AppResources.StoreHome_GroupPrice,
	};

	// A chip of the sheet: 40 high, radius 20, off white with a 2 px edge, on dark with a tick before the name. Its look follows the selection in place (RefreshFilterSheet), so the tapped chip is never rebuilt.
	private View NewSheetChip(StoreChoice choice)
	{
		var label = new Label { Text = StoreHomeText.Name(choice), FontSize = 15, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center };
		Microsoft.Maui.Controls.Shapes.Path tick = NewChipIcon(TickGlyph, Colors.White);
		tick.WidthRequest = SheetTickSize;
		tick.HeightRequest = SheetTickSize;
		var chip = new Border
		{
			HeightRequest = SheetChipHeight,
			Padding = new Thickness(16, 0),
			StrokeThickness = 2,
			StrokeShape = new RoundRectangle { CornerRadius = SheetChipRadius },
			Content = new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center, Children = { tick, label } },
			AutomationId = "FilterSheet" + StoreHomeText.ChoiceId(choice),
		};
		AutomationProperties.SetIsInAccessibleTree(chip, true);
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) =>
		{
			UiUsage.Tap(UiControls.Filter); // Slice 352: a filter chip (which filter is never counted)
			ChangeSelection(_selection.Toggle(choice));
		};
		chip.GestureRecognizers.Add(tap);
		_sheetChips[choice] = (chip, label, tick);
		return new ContentView { Content = chip, Margin = new Thickness(0, 0, SheetChipGap, SheetChipGap) };
	}

	// The sheet follows the selection: each chip on or off (and spoken so), the live count on the button, "Clear all" only while a filter is on.
	private void RefreshFilterSheet()
	{
		if (!_filterOpen)
		{
			return;
		}

		foreach ((StoreChoice choice, (Border chip, Label label, View tick)) in _sheetChips)
		{
			bool on = _selection.IsOn(choice);
			chip.BackgroundColor = on ? AppliedChipFill : Colors.White;
			chip.Stroke = on ? AppliedChipFill : SheetChipEdge;
			label.TextColor = on ? Colors.White : AppliedChipFill;
			tick.IsVisible = on;
			SemanticProperties.SetDescription(chip, AppResources.Format(on ? AppResources.StoreHome_ChipOn : AppResources.StoreHome_ChipOff, label.Text));
		}

		int count = StoreFilter.Count(_allRows, r => r.Item, r => r.IsOnShelf, _selection);
		FilterTitle.Text = AppResources.StoreHome_FilterBooks;
		FilterClearAll.Text = AppResources.StoreHome_ClearAll;
		FilterClearAll.IsVisible = !_selection.IsEmpty;
		FilterShowLabel.Text = StoreHomeText.Show(count);
		SemanticProperties.SetDescription(FilterShowPress, FilterShowLabel.Text);
		DinoFonts.ApplyBoldTree(FilterSheetCard); // Slice 648 D item 3: the title, "Clear all", the group headings, the chips and the coral button take the SemiBold face
	}
}
