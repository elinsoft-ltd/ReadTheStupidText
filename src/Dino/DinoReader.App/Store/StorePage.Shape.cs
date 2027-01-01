using DinoReader.Core;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

// Slice 648 part F2 (the Pad boards): the store's shape. The gallery tells the page its window's size on every layout pass (ApplyShape); the page asks Core's StoreLayout for that shape's numbers and writes the ones that
// changed onto the views it already has, so a turn of the device or a resize never rebuilds the open book page, the filters or the scroll position. The phone's numbers are the xaml's own, except the book page's two headings and
// flags and blurb, which the xaml places for the phone (the blurb in the buttons, the flags under the info): a phone's sizes never change, so ApplySizes never runs there. A tablet's, Windows' and two panes' numbers are StoreLayout's;
// a tablet also moves the headings, the blurb and the flags under the header (PlaceBlurbUnderHeader).
public partial class StorePage
{
	private const double BookBackTop = 14;
	private const double MemberSheetScrollShare = 0.85; // of the window's height, the member pop-up's content scrolls past it
	private const double MemberSheetPadding = 34; // the card's own 10 above and 24 below the scrolling part
	private const double MemberSheetScrollFloor = 200;

	private readonly ScrollView _memberScroll = new() { VerticalOptions = LayoutOptions.Start }; // Start, not Fill: a ScrollView in an End or Center card takes the whole height it is offered otherwise
	private StoreSizes _sizes =StoreLayout.SizesOf(StoreShape.Phone, 0);

	/// <summary>The gallery passes the content column's width (the window less a rail, which a tablet's bottom bar no longer has) and the window's size; the store follows the shape that window is.</summary>
	public void ApplyShape(double contentWidth, double windowWidth = -1, double windowHeight = -1)
	{
		_contentWidth = contentWidth;
		if (windowWidth > 0 && windowHeight > 0)
		{
			StoreSizes next = TourSizes(windowWidth, windowHeight) ?? StoreLayout.SizesOf(windowWidth, windowHeight, DesktopTips.IsWindows, FoldState.Screen, FoldState.Gutter, DuoRailWidth(windowWidth, windowHeight));
			if (next != _sizes || _halfAppliedFrom is not null)
			{
				StoreSizes before = _halfAppliedFrom ?? _sizes;
				_sizes = next;
				_halfAppliedFrom = before; // Slice 698 C: a pass that throws half-way (the gallery catches it) is done again on the next one, never left half in the old shape
				ApplySizes(before);
				_halfAppliedFrom = null;
			}

			ReshapeOpenSheets(); // a turn or resize can change the window without changing the sizes record (834x1194 to 1194x834), so the open pop-ups follow the window every time
			SyncRightPane(); // Slice 648 F3: a fold or unfold shows the same open state in the other shape: the first book appears in the right pane, or goes
			ApplyAuthorGrid(); // Slice 776 B: as the pop-ups, its columns follow the window even when the sizes record did not change
		}
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Redesign] store content={contentWidth:0} window={windowWidth:0} rows={_allRows.Count} shape={_sizes.Shape.ToString().ToLowerInvariant()} columns={_sizes.AllBooksColumns} themes={_sizes.ThemeColumns} popups={_sizes.PopupSheets}");
#endif
	}

	// Slice 698 C5 (boards D1 to D5): an unfolded Duo has the 84 rail left of the Store, which takes its width out of the left pane so the pane line stays on the fold; 0 everywhere else.
	private double DuoRailWidth(double windowWidth, double windowHeight) =>
		DesktopTips.IsWindows || FoldLayout.DuoPagesOf(FoldState.Screen, windowWidth, windowHeight, FoldState.Gutter) is null ? 0 : TourRailWidth();

	private double _contentWidth;
	private StoreSizes? _halfAppliedFrom;

	private void ApplySizes(StoreSizes before)
	{
		ApplyHomeSizes(before);
		ApplyAllBooksSizes();
		ApplyFilterPanelMode(before);
		ApplyBookPageSizes();
		ApplyPlusSizes();
		ApplyPanes();
	}

	// An open filter or member pop-up takes its width and scroll cap from the window as it is now. They write only WidthRequest and MaximumHeightRequest of their own card, never a size read back from the pop-up, so no layout loop.
	// Run from the gallery's layout pass (the old StoreRoot size may still stand there) and from StoreRoot's SizeChanged (the new one).
	private void ReshapeOpenSheets()
	{
		if (_filterOpen)
		{
			ShapeFilterSheet(); // a turn while the pop-up is open: it stays open, with its chips
		}

		if (MemberSheetView.IsVisible)
		{
			ShapeMemberSheet();
		}
	}

	private void OnStoreRootSizeChanged(object? sender, EventArgs e) => ReshapeOpenSheets();

	// The home's own side margins, and its rows and tiles when what they draw changed (the card width, the gaps, the sizes of the words, the theme columns). A turn of a tablet changes none of these, so the rows keep their sideways scroll.
	private void ApplyHomeSizes(StoreSizes before)
	{
		Thickness sides = new(_sizes.SidePad, 0);
		Thickness notice = _sizes.IsTwoPane && _sizes.Panes is { } panes ? new(StoreLayout.DuoSide, 0, DuoShopRules.NoticeRight(panes), 0) : sides; // Slice 698 C: the home reaches over both screens; its notices and footer stay on the left one
		SetIfChanged(PricesFailedBlock, notice);
		SetIfChanged(PricesLoadingBlock, notice);
		SetIfChanged(HomeAllBooks, sides);
		SetPaddingIfChanged(HomeThemes, sides);
		SetPaddingIfChanged(HomeFooterSlot, notice);
		MemberBadgeRow.Padding = new Thickness(_sizes.SidePad, 4, _sizes.SidePad, 2);
		bool rowsChanged = before.SidePad != _sizes.SidePad || before.CardWidth != _sizes.CardWidth || before.CardGap != _sizes.CardGap || before.RowTitle != _sizes.RowTitle || before.RowLine != _sizes.RowLine || before.ThemeColumns != _sizes.ThemeColumns;
		if (rowsChanged)
		{
			_homeKey = string.Empty;
			if (_allRows.Count > 0)
			{
				RenderHome();
				DinoFonts.ApplyBoldTree(HomeStack); // as every other RenderHome caller: the rebuilt headings and "See all" take the SemiBold face
			}
		}
	}

	private static void SetIfChanged(View view, Thickness margin)
	{
		if (view.Margin != margin)
		{
			view.Margin = margin; // a set of the same value still lays the view out again
		}
	}

	private static void SetPaddingIfChanged(Layout layout, Thickness padding)
	{
		if (layout.Padding != padding)
		{
			layout.Padding = padding;
		}
	}

	private void ApplyAllBooksSizes()
	{
		AllBooksHeader.Padding = new Thickness(_sizes.AllBooksBackLeft, BookBackTop, _sizes.AllBooksSide, 0);
		// Windows puts half of each gap around every grid cell, outside ones too: the list starts that much further out and its header (chips, count line) comes back in, so both line up at the board's side.
		double cellSide = DesktopTips.IsWindows ? _sizes.AllBooksGapX / 2 : 0;
		double cellTop = DesktopTips.IsWindows ? _sizes.AllBooksGapY / 2 : 0;
		AllBooksList.Margin = new Thickness(_sizes.AllBooksSide - cellSide, 0);
		AllBooksListHeader.Padding = new Thickness(cellSide, 0);
		AllBooksCountLabel.Margin = new Thickness(0, 6, 0, Math.Max(0, CountLineGap - cellTop));
		AllBooksList.MaximumWidthRequest = _sizes.AllBooksMaxWidth;
		if (AllBooksList.ItemsLayout is GridItemsLayout grid)
		{
			grid.Span = _sizes.AllBooksColumns;
			grid.HorizontalItemSpacing = _sizes.AllBooksGapX;
			grid.VerticalItemSpacing = _sizes.AllBooksGapY;
		}

		Resources[GridCoverRadiusKey] = _sizes.GridCoverRadius;
		Resources[GridTitleSizeKey] = _sizes.GridTitle;
	}

	private const double CountLineGap = 8; // the count line to the first row of covers
	private const string GridCoverRadiusKey = "StoreGridCoverRadius";
	private const string GridTitleSizeKey = "StoreGridTitleSize";

	// The book page: the cover, the words and the rows take the shape's sizes; on a tablet the buttons sit under the title and info beside the cover (the iPad board).
	private void ApplyBookPageSizes()
	{
		StoreSizes s = _sizes;
		BookColumn.MaximumWidthRequest = s.BookMaxWidth;
		BookBackHost.Margin = new Thickness(s.PageBackLeft, BookBackTop, 0, 0);
		PlaceBookPanes(s.IsTwoPane); // before the blurb's own placement: it takes back what the right screen held
		BookHeaderGrid.Padding = new Thickness(s.BookSide, 4, s.BookSide, 0);
		BookHeaderGrid.ColumnSpacing = s.BookHeaderGap;
		BookCoverBox.WidthRequest = s.BookCover;
		BookCoverBox.HeightRequest = s.BookCover * 4 / 3;
		BookCoverShape.CornerRadius = new CornerRadius(s.BookCoverRadius);
		Grid.SetRowSpan(BookCoverBox, s.BlurbBesideCover ? 3 : s.ButtonsBesideCover ? 2 : 1);
		BookTitle.FontSize = s.BookTitle;
		BookInfo.FontSize = s.BookInfo;
		PlaceBookButtons(s);
		PlaceBookBlurb(s);
		ApplyBookButtonLook(s.IsTwoPane);
		BookBlurb.FontSize = s.BookBlurb;
		ApplyBookSection(BookInsideSection, BookInsideTitle, BookInsideTiles, s.BookInsideTop, s.InsideGap);
		ApplyBookSection(BookAuthorSection, BookAuthorTitle, BookAuthorRow, s.BookRowTop, 12);
		ApplyBookSection(BookLikeSection, BookLikeTitle, BookLikeRow, s.BookRowTop, 12);
		ApplyBookLikeHeader(s.IsTwoPane);
		foreach (Border tile in BookInsideTiles.Children.OfType<Border>())
		{
			tile.WidthRequest = s.InsideTileWidth;
			tile.HeightRequest = s.InsideTileHeight;
		}

		foreach (StoreCardView card in BookAuthorRow.Children.OfType<StoreCardView>().Concat(BookLikeRow.Children.OfType<StoreCardView>()))
		{
			card.CardWidth = s.BookRowCard;
		}
	}

	// Slice 698 C3 (board duo_Book_fa): on two panes the book page is one page over both screens. The left holds Back, the cover, the title, author, info, "Listen to 2 pages free" and Buy (BookColumn); the right holds "About this book" and the blurb,
	// "Languages" and the flags, "If you like this one" (88 x 117 covers), then Inside and the same author's books (BookRightColumn, its top under the language button's row). The same views move between the two and back; nothing is rebuilt.
	private void PlaceBookPanes(bool two)
	{
		View[] right = [BookAboutTitle, BookBlurb, BookLanguagesTitle, BookLanguages, BookLikeSection, BookInsideSection, BookAuthorSection];
		if (two)
		{
			for (int at = 0; at < right.Length; at++)
			{
				BookRightColumn.MoveInto(right[at], at);
			}
		}
		else if (ReferenceEquals(BookLikeSection.Parent, BookRightColumn))
		{
			BookDetails.MoveInto(BookLanguages);
			BookColumn.MoveInto(BookInsideSection); // the blurb goes back to the buttons in PlaceBookBlurb
			BookColumn.MoveInto(BookAuthorSection);
			BookColumn.MoveInto(BookLikeSection);
		}

		BookRightScroll.IsVisible = two;
		Grid.SetColumn(BookRightScroll, two ? 2 : 0);
		BookRightColumn.Padding = new Thickness(0, StoreLayout.DuoBookRightTop, 0, 28);
		BookLanguages.Margin = two ? new Thickness(_sizes.BookSide, StoreLayout.DuoBookHeadingGap, _sizes.BookSide, 0) : default;
	}

	// Slice 698 C3 (board D5): on two panes "If you like this one" is 18 with "See all" at its right, 16 under the flags. The link's 44 high touch row reaches into the gaps above and below, so the words stand where the board has them.
	private void ApplyBookLikeHeader(bool duo)
	{
		_bookLikeSeeAll.IsVisible = duo;
		_bookLikeSeeAll.Margin = new Thickness(0, 0, _sizes.BookSide, 0);
		BookLikeHeader.Margin = new Thickness(0, duo ? -StoreLayout.DuoBookLikeOverlap : 0);
		if (duo)
		{
			BookLikeTitle.FontSize = StoreLayout.DuoBookLikeTitle;
			BookLikeSection.Padding = new Thickness(0, StoreLayout.DuoBookLikeTop, 0, 0);
		}
	}

	// The book buttons on two panes are 52 high, radius 26 and 16 / 600 (board D5); elsewhere 54, 27 and 17 as before.
	private void ApplyBookButtonLook(bool duo)
	{
		double height = duo ? StoreLayout.DuoButtonHeight : 54;
		double radius = duo ? StoreLayout.DuoButtonRadius : 27;
		double text = duo ? StoreLayout.DuoButtonText : 17;
		foreach (Grid host in new[] { BookPreviewButton, BookGetButton, BookBuyButton, BookTryAgainButton })
		{
			// Every pill, never the first child: Buy has a darker edge pill under its face (StorePage.xaml), and both take the size.
			foreach (Border pill in host.Children.OfType<Border>())
			{
				pill.HeightRequest = height;
				pill.StrokeShape = new RoundRectangle { CornerRadius = radius };
				foreach (Label label in LabelsOf(pill))
				{
					label.FontSize = text;
				}
			}

			if (host.Children.OfType<Button>().FirstOrDefault() is { } press)
			{
				press.CornerRadius = (int)radius;
			}
		}
	}

	private static IEnumerable<Label> LabelsOf(Border face) => face.Content switch
	{
		Label label => [label],
		HorizontalStackLayout row => row.Children.OfType<Label>(),
		_ => [],
	};

	private void ApplyBookSection(VerticalStackLayout section, Label title, HorizontalStackLayout row, double top, double gap)
	{
		section.Padding = new Thickness(0, top, 0, 0);
		title.FontSize = _sizes.BookRowTitle;
		title.Margin = new Thickness(_sizes.BookSide, 0);
		row.Padding = new Thickness(_sizes.BookSide, 0);
		row.Spacing = gap;
	}

	// The buttons are one view with a single parent: under the page's header on the phone, in the header grid's second row (beside the cover) on a tablet.
	private void PlaceBookButtons(StoreSizes s)
	{
		if (s.ButtonsBesideCover)
		{
			Grid.SetColumn(BookButtons, 1); // its row is set below
			BookHeaderGrid.MoveInto(BookButtons);
		}
		else
		{
			BookColumn.MoveInto(BookButtons, 1);
		}

		BookButtons.Padding = s.BlurbBesideCover ? new Thickness(0, WindowsButtonsTop, 0, 0) : s.ButtonsBesideCover ? new Thickness(0, 8, 0, 0) : new Thickness(s.BookSide, 18, s.BookSide, 0);
		Grid.SetRow(BookButtons, s.BlurbBesideCover ? 2 : 1);
		// Beside the cover the column is capped by giving the buttons the column's width up to the cap, from its left edge (a Fill view with a finite maximum is centred, a Start one sizes to its widest label).
		BookButtons.MaximumWidthRequest = double.PositiveInfinity;
		BookButtons.HorizontalOptions = s.BlurbBesideCover ? LayoutOptions.Start : LayoutOptions.Fill;
		FitBookButtonsColumn();
	}

	private void OnBookHeaderSizeChanged(object? sender, EventArgs e) => FitBookButtonsColumn();

	// The grid's width does not depend on its children, so setting a child's width here cannot start a layout loop.
	private void FitBookButtonsColumn()
	{
		double width = _sizes.BlurbBesideCover
			? StoreLayout.ButtonsColumnWidth(BookHeaderGrid.Width, BookHeaderGrid.Padding.HorizontalThickness, BookCoverBox.WidthRequest, BookHeaderGrid.ColumnSpacing, _sizes.ButtonsMaxWidth)
			: -1; // unset: the phone's and tablet's buttons fill their place
		if (_sizes.BlurbBesideCover && BookHeaderGrid.Width <= 0)
		{
			width = -1; // not measured yet: the size change will come
		}

		if (Math.Abs(BookButtons.WidthRequest - width) > 0.5)
		{
			BookButtons.WidthRequest = width;
		}
	}

	private const double WindowsButtonsTop = 16; // the board: 6 above the buttons on top of the column's 10 gap
	private const double WindowsBlurbTop = 14; // the board: 4 above the blurb on top of the column's 10 gap
	private const double WindowsDetailsSpacing = 10;
	private const double PhoneDetailsSpacing = 7;

	private const double BlurbInButtonsTop = 6; // on the column's 10 gap: the mock's 16 under the Preview button
	private const double BookSectionTop = 18; // the tablet's gaps: above "About this book", under each heading, above "Languages"
	private const double BookSectionGap = 6;
	private const double BookLanguagesTop = 14;
	private static readonly Thickness RightAboutTitleMargin = new(16, 0); // the right column's two headings, as the xaml has them
	private static readonly Thickness RightLanguagesTitleMargin = new(16, 14, 16, 0);

	// Windows (board WinBook): the blurb is the details column's third piece (badges, title and info; blurb; buttons), at most 520 wide beside the cover. On two panes it stands in the right screen (PlaceBookPanes). On a phone (mock Book)
	// it is a piece of the buttons stack, after Preview and before "Keep the story going". A tablet has it at full width under the header, with its heading and the flags. One view, one parent.
	private void PlaceBookBlurb(StoreSizes s)
	{
		if (!s.BlurbUnderHeader)
		{
			TakeBackBookHeadings();
		}

		if (s.BlurbUnderHeader)
		{
			PlaceBlurbUnderHeader(s);
		}
		else if (s.BlurbBesideCover)
		{
			if (!ReferenceEquals(BookBlurb.Parent, BookHeaderGrid))
			{
				Grid.SetColumn(BookBlurb, 1);
				Grid.SetRow(BookBlurb, 1);
				BookHeaderGrid.MoveInto(BookBlurb);
			}
		}
		else if (!s.IsTwoPane)
		{
			BookButtons.MoveInto(BookBlurb, BookButtons.Children.IndexOf(BookKeepGoingTitle));
			PlaceBlurbInButtons(_blurbAtTheCards); // a turn or resize with the page open puts it back where the last draw had it
		}

		BookDetails.MaximumWidthRequest = s.BlurbBesideCover ? s.DetailsMaxWidth : double.PositiveInfinity;
		BookDetails.HorizontalOptions = s.BlurbBesideCover ? LayoutOptions.Start : LayoutOptions.Fill;
		BookDetails.Spacing = s.BlurbBesideCover ? WindowsDetailsSpacing : PhoneDetailsSpacing;
		BookBlurb.MaximumWidthRequest = s.BlurbBesideCover ? s.DetailsMaxWidth : double.PositiveInfinity;
		BookBlurb.HorizontalOptions = s.BlurbBesideCover ? LayoutOptions.Start : LayoutOptions.Fill;
		BookBlurb.Margin = BlurbMargin(s);
		ShowBookHeadings(); // a turn, resize or fold with the page open
	}

	private static Thickness BlurbMargin(StoreSizes s) => s switch
	{
		{ BlurbBesideCover: true } => new Thickness(0, WindowsBlurbTop, 0, 0),
		{ IsTwoPane: true } => new Thickness(s.BookSide, s.BookBlurbTop, s.BookSide, 0),
		{ BlurbUnderHeader: true } => new Thickness(s.BookSide, BookSectionGap, s.BookSide, 0),
		_ => new Thickness(0, BlurbInButtonsTop, 0, 0),
	};

	// A tablet: the two headings, the blurb and the flags at full width under the header, before Inside (the arrangement it had before Slice 775 part D batch 3).
	private void PlaceBlurbUnderHeader(StoreSizes s)
	{
		foreach (View view in (View[])[BookAboutTitle, BookBlurb, BookLanguagesTitle, BookLanguages])
		{
			BookColumn.MoveInto(view, BookColumn.Children.IndexOf(BookInsideSection));
		}

		BookAboutTitle.Margin = new Thickness(s.BookSide, BookSectionTop, s.BookSide, 0);
		BookLanguagesTitle.Margin = new Thickness(s.BookSide, BookLanguagesTop, s.BookSide, 0);
		BookLanguages.Margin = new Thickness(s.BookSide, BookSectionGap, s.BookSide, 0);
	}

	// Every other shape: the headings stand in the right column (seen on two panes only) and the flags under the facts. What PlaceBookPanes put in the right screen stays there.
	private void TakeBackBookHeadings()
	{
		if (ReferenceEquals(BookLanguages.Parent, BookColumn))
		{
			BookDetails.MoveInto(BookLanguages);
		}

		BookRightColumn.MoveInto(BookAboutTitle, 0);
		BookRightColumn.MoveInto(BookLanguagesTitle, 1);
		BookAboutTitle.Margin = RightAboutTitleMargin;
		BookLanguagesTitle.Margin = RightLanguagesTitleMargin;
	}

	// The Dino Plus page: one column, 480 inside the phone's 20 sides, 500 on a tablet, centred under the row with Close and the name.
	private void ApplyPlusSizes()
	{
		PlusBackHost.Margin = new Thickness(_sizes.PlusCloseLeft, BookBackTop, 0, 0);
		PlusColumnStack.Padding = new Thickness(_sizes.PlusSide, _sizes.PlusTop, _sizes.PlusSide, 28);
		PlusColumnStack.MaximumWidthRequest = _sizes.PlusTwoColumns ? double.PositiveInfinity : _sizes.PlusColumn + (2 * _sizes.PlusSide);
		PlacePlusPlans(_sizes);
		PlacePlusScroll(false);
		if (_sizes.IsTwoPane)
		{
			PlacePlusTwoPanes(); // Slice 648 F3 (board DuoPlans): after the Windows placement, which it widens to the two panes
		}
	}

	private const double WindowsPlansTop = 12;
	private const double PlusColumnSpacing = 18; // Slice 777 part A (mock PlusLibrary)

	// Windows (board WinPlans): headline, covers and comparison at the left, the plans column (400) at the right with 48 between; one column otherwise. The same two stacks, placed in the grid, so nothing is rebuilt or reparented.
	private void PlacePlusPlans(StoreSizes s)
	{
		bool two = s.PlusTwoColumns;
		PlusColumnStack.ColumnDefinitions[0].Width = GridLength.Star; // two panes give it the left pane's width (PlacePlusTwoPanes)
		PlusLeft.Padding = Thickness.Zero;
		PlusColumnStack.ColumnDefinitions[1].Width = two ? new GridLength(s.PlusPlansColumn) : new GridLength(0);
		PlusColumnStack.ColumnSpacing = two ? s.PlusColumnGap : 0;
		PlusColumnStack.RowSpacing = two ? 0 : PlusColumnSpacing;
		Grid.SetRow(PlusRight, two ? 0 : 1);
		Grid.SetColumn(PlusRight, two ? 1 : 0);
		PlusRight.Padding = new Thickness(0, two ? WindowsPlansTop : 0, 0, 0);
	}

	// The member sheet: a bottom sheet on the phone, a centred pop-up with all corners round on a tablet; its content scrolls when the window is shorter than it.
	private void ShapeMemberSheet()
	{
		if (_sizes.IsTwoPane)
		{
			ShapeMemberPane();
			return;
		}

		Grid.SetColumn(MemberSheetView, 0);
		Grid.SetColumnSpan(MemberSheetView, 3);
		MemberScrim.IsVisible = true;
		MemberColumn.MaximumWidthRequest = MemberColumnMax;
		bool popup = _sizes.PopupSheets;
		MemberSheetCard.VerticalOptions = popup ? LayoutOptions.Center : LayoutOptions.End;
		MemberSheetCard.HorizontalOptions = popup ? LayoutOptions.Center : LayoutOptions.Fill;
		MemberSheetCard.WidthRequest = popup ? StoreLayout.SheetWidth(StoreRoot.Width, _sizes.MemberPopupWidth) : -1;
		MemberSheetShape.CornerRadius = SheetCorners(popup);
		MemberGrabber.IsVisible = !popup;
		HostMemberColumn(popup);
		if (popup)
		{
			_memberScroll.MaximumHeightRequest = Math.Max(MemberSheetScrollFloor, StoreLayout.SheetScrollMax(StoreRoot.Height, MemberSheetScrollShare, MemberSheetScrollFloor) - MemberSheetPadding);
		}
	}

	private const double MemberColumnMax = 520;

	// Slice 648 F3 (D8): in two panes the member sheet is the right pane with the same content and its Close link: no scrim, no grabber, square corners, scrolling when the pane is shorter than it.
	private void ShapeMemberPane()
	{
		Grid.SetColumn(MemberSheetView, 2);
		Grid.SetColumnSpan(MemberSheetView, 1);
		MemberScrim.IsVisible = false;
		MemberSheetCard.VerticalOptions = LayoutOptions.Fill;
		MemberSheetCard.HorizontalOptions = LayoutOptions.Fill;
		MemberSheetCard.WidthRequest = -1;
		MemberSheetShape.CornerRadius = new CornerRadius(0);
		MemberGrabber.IsVisible = false;
		MemberColumn.MaximumWidthRequest = double.PositiveInfinity;
		HostMemberColumn(true);
		_memberScroll.MaximumHeightRequest = Math.Max(MemberSheetScrollFloor, StoreRoot.Height - MemberSheetPadding);
	}

	// Only the tablet's pop-up scrolls. Every other shape keeps the 520 column directly in the card, centred as it was on origin/main (a Fill view with a maximum width inside a ScrollView is not centred).
	private void HostMemberColumn(bool scrolls)
	{
		View host = scrolls ? _memberScroll : MemberColumn;
		if (ReferenceEquals(MemberSheetCard.Content, host))
		{
			return;
		}

		MemberSheetCard.Content = null;
		_memberScroll.Content = null;
		if (scrolls)
		{
			_memberScroll.Content = MemberColumn;
		}

		MemberSheetCard.Content = host;
	}
}
