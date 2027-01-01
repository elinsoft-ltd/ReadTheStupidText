using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

// Slice 648 D1 (boards Main, MemberMain, phone layout): the store home. The rules (which rows and tiles show, their books and order) are DinoReader.Core's StoreHome; this file only draws them.
// The rows are built again only when what they hold changed (the plan's key), never for a price read: each card follows its StoreRow itself (StoreCardView).
public partial class StorePage
{
	// Slice 648 F2: the home's widths are StoreLayout's (the phone's 18, 118, 12, 19 and 12.5, the iPad boards' 28, 140, 14, 20 and 13); the page holds none of its own.
	private double HomeSidePad => _sizes.SidePad;
	private double HomeCardWidth => _sizes.CardWidth;
	private double HomeCardGap => _sizes.CardGap;
	private double HomeRowTitleSize => _sizes.RowTitle;
	private double HomeLineSize => _sizes.RowLine;
	private const double SeeAllSize = 14;
	private const double TouchTarget = 44;
	private const double TileHeight = 60;
	private const double TileRadius = 16;
	private const double TileIconSize = 24;
	private int TileColumns => _sizes.ThemeColumns;
	private const double LabelSize = 13;
	private const double GroupGap = 14;
	private const string StoreSeeAllFreeId = "StoreSeeAllFree";
	private const string JustArrivedId = "StoreJustArrived";
	private static readonly Color Ink = Color.FromArgb("#2b2540");
	private static readonly Color Quiet = Color.FromArgb("#5a5470");
	private static readonly Color Link = Color.FromArgb("#5B57E8");

	private const string StaleHomeKey = "stale"; // drawn, but to be drawn again: never equals a real key (HomeKeyOf joins with '|'), and unlike empty it still lets a price read draw (RenderHomeAfterPriceRead)
	private string _homeKey = string.Empty;
	private bool _homeDrawnWithoutFree; // Slice 701 part D: the last drawn home had no free row (the plan said so)

	// Draws the home from the rows. Nothing is rebuilt when the plan, the app language and the just-arrived books are what they were.
	private void RenderHome()
	{
		StoreHomePlan<StoreRow> plan = HomePlan();
		_firstHomeBook = plan.Free.FirstOrDefault() ?? plan.Highlights.Select(h => h.Books.FirstOrDefault()).FirstOrDefault(b => b is not null); // Slice 648 F3 (D3): the right pane's first book is the home's first row's first book
		HomeAllBooksLabel.Text = AppResources.Store_AllBooks;
		SemanticProperties.SetDescription(HomeAllBooksPress, AppResources.Store_AllBooks);
		_homeDrawnWithoutFree = !plan.ShowFree;
		string key = HomeKeyOf(plan);
		if (key == _homeKey)
		{
			UpdateTopRows(plan); // a late price read or a new list changes only the On offer and Paperbacks rows, each on its own
			CountTopRowsShown();
			return;
		}

		_homeKey = key;
		_tourFreeRow = null;
		ReleaseHomeCards();
		_topRows.Clear();
		_shifts.Clear(); // the whole home is drawn again: no row of the last drawing moves the scroll any more
		HomeRows.Children.Clear();
		_tourGrid = null; // the grid the tour put there went with HomeRows' children; a field still holding it would make every later row change rebuild the whole home (TourRowsKey)
		PlaceHomePanes(false); // the themes and the All books button go back to the one column first, so clearing the right screen never drops them
		HomeRowsLeft.Children.Clear();
		HomeRowsRight.Children.Clear();
		HomeRows.IsVisible = !_sizes.IsTwoPane;
		if (_sizes.IsTwoPane)
		{
			FillHomeDuo(plan);
			PlaceHomePanes(true); // after the rows: the themes and the button stand under them
		}
		else
		{
			foreach (StoreTopRow row in plan.TopRows)
			{
				HomeRows.Children.Add(DrawTopRow(row, plan, null).Section); // Free books, On offer, Paperbacks, in that order
			}
		}

		if (!_sizes.IsTwoPane && plan.Highlights.Count > 0)
		{
			HomeRows.Children.Add(NewHighlights(plan));
		}

		FillTiles(plan.Tiles);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StoreHome] shown free={plan.Free.Count} highlights={string.Join('+', plan.Highlights.Select(r => r.Kind))} tiles={plan.Tiles.Count} onoffer={plan.OnOffer.Count} paperbacks={plan.Paperbacks.Count}");
#endif
		ScheduleDuoLog();
		CountTopRowsShown();
	}

	// The row's box ends at the "Free" badges, so its ring would cross them: room under them inside the box, taken back by the margin so nothing below moves.
	private static void KeepRoomUnderFreeBadges(VerticalStackLayout freeRow)
	{
		freeRow.Padding = new Thickness(0, 0, 0, TourGeometry.FreeRowRoomBelow);
		freeRow.Margin = new Thickness(0, 0, 0, -TourGeometry.FreeRowRoomBelow);
	}

	private string HomeKeyOf(StoreHomePlan<StoreRow> plan) =>
		string.Join('|', _sizes.Shape, ShopStoryLanguage.TitleCacheLanguage(StoryLanguages.Pick(), LanguageChoice.Current()), string.Join(',', plan.Free.Select(r => r.Item.Id)), string.Join(';', plan.Highlights.Select(h => h.Kind + ":" + string.Join(',', h.Books.Select(r => r.Item.Id)))), string.Join(',', plan.Tiles), _justArrivedIds.Count, TourRowsKey(plan));

	// Slice 698 C1 (boards duo_Home_fa, duo_Main): Free books and Just arrived at the left (covers 92 x 123, three across), Kids' favourites and Popular at the right (88 x 117, four across); headings 18, sections 18 apart, cards 12 apart, sides 16.
	// The rows come from the same plan as the phone's (which rows show, their books and order are Core's StoreHome); only the pane of each is DuoShopRules'.
	private void FillHomeDuo(StoreHomePlan<StoreRow> plan)
	{
		foreach (StoreTopRow row in plan.TopRows)
		{
			DuoPane pane = DuoShopRules.HomePaneOf(DuoRowOf(row));
			(pane == DuoPane.Left ? HomeRowsLeft : HomeRowsRight).Children.Add(DrawTopRow(row, plan, pane).Section); // before the highlight rows: the top rows lead each screen
		}

		foreach (StoreHomeRow<StoreRow> row in plan.Highlights)
		{
			DuoPane pane = DuoShopRules.HomePaneOf(DuoRowOf(row.Kind));
			string? sectionId = row.Kind == StoreHighlightRow.JustArrived && _justArrivedIds.Count > 0 ? JustArrivedId : null;
			VerticalStackLayout section = NewHomeRow(StoreHomeText.RowTitle(row.Kind), string.Empty, StoreHomeText.SeeAllId(row.Kind), sectionId, row.Books, () => OpenAllBooks(StoreHome.FilterOf(row.Kind)), pane);
			(pane == DuoPane.Left ? HomeRowsLeft : HomeRowsRight).Children.Add(section);
		}
	}

	private static DuoHomeRow DuoRowOf(StoreTopRow row) => row switch
	{
		StoreTopRow.Free => DuoHomeRow.Free,
		StoreTopRow.OnOffer => DuoHomeRow.OnOffer,
		_ => DuoHomeRow.Paperbacks,
	};

	private static DuoHomeRow DuoRowOf(StoreHighlightRow kind) => kind switch
	{
		StoreHighlightRow.JustArrived => DuoHomeRow.JustArrived,
		StoreHighlightRow.KidsFavourites => DuoHomeRow.KidsFavourites,
		_ => DuoHomeRow.Popular,
	};

	// The two-pane home draws its rows in HomeDuoGrid (a column per screen: the fold's sides) and gives the themes and the All books button to the right screen; any other shape has them in the one column as before.
	private void PlaceHomePanes(bool two)
	{
		HomeDuoGrid.IsVisible = two;
		if (two)
		{
			HomeRowsRight.MoveInto(HomeThemes);
			HomeRowsRight.MoveInto(HomeAllBooks);
			return;
		}

		int at = HomeStack.IndexOf(HomeDuoGrid) + 1;
		HomeStack.MoveInto(HomeThemes, at);
		HomeStack.MoveInto(HomeAllBooks, at + 1);
	}

	private VerticalStackLayout NewHighlights(StoreHomePlan<StoreRow> plan)
	{
		var stack = new VerticalStackLayout { Spacing = HomeRowGap };
		stack.Children.Add(NewGroupLabel(AppResources.StoreHome_Highlights, HomeSidePad));
		foreach (StoreHomeRow<StoreRow> row in plan.Highlights)
		{
			string? sectionId = row.Kind == StoreHighlightRow.JustArrived && _justArrivedIds.Count > 0 ? JustArrivedId : null; // the notification's books lead this row: a flow finds it by this id
			stack.Children.Add(NewHomeRow(StoreHomeText.RowTitle(row.Kind), StoreHomeText.RowLine(row.Kind), StoreHomeText.SeeAllId(row.Kind), sectionId, row.Books, () => OpenAllBooks(StoreHome.FilterOf(row.Kind))));
		}

		return stack;
	}

	// The board's gap between sections is 22 from a row's last card to the next title's top; the app's title row is 44 high with the title centred, 10.5 lower than the board's 24 high row, so 22 - 10.5 lies between the rows of the Highlights group.
	private const double HomeRowGap = 11.5;
	private const double HomeLineOverlap = 9; // the line label's top lies this far inside the 44 high title row: its centre is 21 under the title's centre
	private const double GroupLabelOverlap = 10; // the board's HIGHLIGHTS heading has margin-bottom -10

	private static Label NewGroupLabel(string text, double sidePad) => new()
	{
		Text = text,
		FontSize = LabelSize,
		FontAttributes = FontAttributes.Bold,
		CharacterSpacing = 0.6,
		TextColor = Quiet,
		Margin = new Thickness(sidePad, 0, sidePad, -GroupLabelOverlap),
	};

	// One row: the title with "See all" at the end (Auto, * columns would cut a long title; a star title column and an Auto link measure right), its line, then the covers that scroll sideways.
	private VerticalStackLayout NewHomeRow(string title, string line, string seeAllId, string? sectionId, IReadOnlyList<StoreRow> books, Action seeAllPressed, DuoPane? duoPane = null)
	{
		double cardWidth = duoPane is { } pane ? DuoShopRules.HomeCoverOf(pane) : HomeCardWidth;
		var header = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = HomeCardGap, Margin = new Thickness(HomeSidePad, 0) };
		header.Add(new Label { Text = title, FontSize = HomeRowTitleSize, FontAttributes = FontAttributes.Bold, TextColor = Ink, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 }, 0);
		header.Add(NewSeeAll(title, seeAllId, seeAllPressed), 1);
		var cards = new HorizontalStackLayout { Spacing = HomeCardGap, Padding = new Thickness(HomeSidePad, 0) };
		foreach (StoreRow book in books)
		{
			StoreCardView card = NewRowCard(book, cardWidth);
			card.Opened -= OnCardOpened;
			card.Opened += OnHomeCardOpened; // Slice 701 part D: at tour step T1 a free book's tap shelves it
			_homeCards.Add(card);
			cards.Children.Add(card);
		}

		var scroll = new ScrollView { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never, Content = cards };
		// Slice 648 D item 5 (board Main): the title row is 44 high for "See all"'s touch area, but the board's title row is about 24 high with the line 2 under it; the line is pulled up over the row's empty lower part (it takes no touch), so the title centre and the line centre are 21 apart as on the board, never 33.
		var lineLabel = new Label { Text = line, FontSize = HomeLineSize, TextColor = Quiet, InputTransparent = true, Margin = new Thickness(HomeSidePad, -HomeLineOverlap, HomeSidePad, 8) };
		var section = new VerticalStackLayout { Spacing = 0, Children = { header, lineLabel, scroll } };
		if (duoPane is not null)
		{
			section.Children.Remove(lineLabel); // the Duo boards draw no line under the heading; the covers follow it
			scroll.Margin = new Thickness(0, 0, 0, 0);
		}

		if (sectionId is not null)
		{
			section.AutomationId = sectionId;
		}

		return section;
	}

	private Label NewSeeAll(string rowTitle, string id, Action pressed)
	{
		var seeAll = new Label { Text = AppResources.StoreHome_SeeAll, AutomationId = id, FontSize = SeeAllSize, FontAttributes = FontAttributes.Bold, TextColor = Link, HeightRequest = TouchTarget, MinimumWidthRequest = TouchTarget, VerticalTextAlignment = TextAlignment.Center, HorizontalTextAlignment = TextAlignment.End };
		SemanticProperties.SetDescription(seeAll, AppResources.Format(AppResources.StoreHome_SeeAllOf, rowTitle)); // a screen reader says which row it opens
		AutomationProperties.SetIsInAccessibleTree(seeAll, true);
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => pressed(); // no-tap-count: a home row's opens All books (navigation); the book page's is counted in OnBookLikeSeeAll
		seeAll.GestureRecognizers.Add(tap);
		return seeAll;
	}

	// The cards of the rows that were drawn are let go of (their watch on the row ends) before the rows are drawn again.
	private readonly List<StoreCardView> _homeCards = [];

	private void ReleaseHomeCards()
	{
		foreach (StoreCardView card in _homeCards)
		{
			card.Row = null;
		}

		_homeCards.Clear();
	}

	// BROWSE BY THEME: the tiles that qualify, two to a row; the label and the grid are hidden when none does.
	private void FillTiles(IReadOnlyList<StoreTile> tiles)
	{
		HomeThemes.IsVisible = tiles.Count > 0;
		HomeThemesLabel.Text = AppResources.StoreHome_ByTheme;
		HomeTiles.Children.Clear();
		HomeTiles.RowDefinitions.Clear();
		HomeTiles.ColumnDefinitions = [.. Enumerable.Range(0, TileColumns).Select(_ => new ColumnDefinition(GridLength.Star))]; // 2 columns on the phone, 3 on a tablet
		for (int i = 0; i < tiles.Count; i++)
		{
			if (i % TileColumns == 0)
			{
				HomeTiles.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
			}

			HomeTiles.Add(NewTile(tiles[i]), i % TileColumns, i / TileColumns);
		}
	}

	// A tile: 60 high, radius 16, a 24 px line icon and the name (a Grid with Auto, * columns, so the name wraps instead of being cut).
	private View NewTile(StoreTile tile)
	{
		string name = StoreHomeText.TileName(tile);
		var inside = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 10, VerticalOptions = LayoutOptions.Center };
		inside.Add(NewTileIcon(tile), 0);
		inside.Add(new Label { Text = name, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Ink, VerticalOptions = LayoutOptions.Center }, 1);
		var border = new Border
		{
			MinimumHeightRequest = TileHeight, // review s648d 9: the tile grows with a long name (de, ru, fi, a large system font), the name is never cut
			Padding = new Thickness(14, 8),
			BackgroundColor = TileFill(tile),
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = TileRadius },
			Content = inside,
			AutomationId = "StoreTheme" + tile,
		};
		SemanticProperties.SetDescription(border, name);
		AutomationProperties.SetIsInAccessibleTree(border, true);
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => OpenAllBooks(StoreHome.FilterOf(tile)); // no-tap-count: opening All books is navigation
		border.GestureRecognizers.Add(tap);
		return border;
	}

	private static Microsoft.Maui.Controls.Shapes.Path NewTileIcon(StoreTile tile) => new()
	{
		Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(TileGlyph(tile))!,
		Stroke = new SolidColorBrush(Ink),
		StrokeThickness = 2,
		StrokeLineCap = PenLineCap.Round,
		StrokeLineJoin = PenLineJoin.Round,
		Aspect = Stretch.Uniform,
		WidthRequest = TileIconSize,
		HeightRequest = TileIconSize,
		VerticalOptions = LayoutOptions.Center,
	};

	private static Color TileFill(StoreTile tile) => Color.FromArgb(tile switch
	{
		StoreTile.Bedtime => "#E3E0FF",
		StoreTile.Animals => "#DFF0DA",
		StoreTile.Funny => "#FFF0C2",
		StoreTile.FairyTales => "#FFE3D6",
		StoreTile.ShortReads => "#D9EEF5",
		_ => "#F3E6F7",
	});

	// The tiles' line icons on the 24-unit grid: a moon, a paw, a smile, a sparkle, a clock and a gift.
	private static string TileGlyph(StoreTile tile) => tile switch
	{
		StoreTile.Bedtime => "M20 14.5A8 8 0 1 1 9.5 4a6.5 6.5 0 0 0 10.5 10.5z",
		StoreTile.Animals => "M12 11.5c-3 0-5.5 2-5.5 4.2 0 1.6 1.4 2.6 3 2.6.9 0 1.5-.4 2.5-.4s1.6.4 2.5.4c1.6 0 3-1 3-2.6 0-2.2-2.5-4.2-5.5-4.2zM4.6 10a1.4 1.9 0 1 0 2.8 0a1.4 1.9 0 1 0-2.8 0M8.6 6.5a1.4 1.9 0 1 0 2.8 0a1.4 1.9 0 1 0-2.8 0M12.6 6.5a1.4 1.9 0 1 0 2.8 0a1.4 1.9 0 1 0-2.8 0M16.6 10a1.4 1.9 0 1 0 2.8 0a1.4 1.9 0 1 0-2.8 0",
		StoreTile.Funny => "M3 12a9 9 0 1 0 18 0a9 9 0 1 0-18 0M8.5 14.5c.9 1.5 2.1 2.2 3.5 2.2s2.6-.7 3.5-2.2M9 9.5v.01M15 9.5v.01",
		StoreTile.FairyTales => "M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8zM19 16l.7 1.8 1.8.7-1.8.7L19 21l-.7-1.8-1.8-.7 1.8-.7z",
		StoreTile.ShortReads => "M3 12a9 9 0 1 0 18 0a9 9 0 1 0-18 0M12 7v5l3 2",
		_ => "M4 11h16v9H4zM3 7h18v4H3zM12 7v13M12 7c-1-3-5-3-5-1s3 1 5 1c2 0 5 1 5-1s-4-2-5 1",
	};
}
