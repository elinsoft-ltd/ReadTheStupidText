using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Mobile.Shared.Waiting;

namespace DinoReader;

// Slice 648 part F3 (the Duo boards: DuoMain, DuoAllBooks, DuoPlans): the store on an unfolded fold-out phone is two panes, the sides of the fold, with a 1 px line on the fold. The page keeps the one tree it has: StoreRoot has three columns (left pane,
// line, right pane; 0 wide, 0 wide and the whole width off two panes), the home and All books's list stay in the left pane, and the book page, the filters (the docked panel of All books) and the member sheet take the right pane. What is open is one
// pure record (StoreOpen, Core's StorePaneRules), so a fold or unfold draws the same state in the other shape and loses nothing.
public partial class StorePage
{
	private static readonly Color CreamFill = Color.FromArgb("#FFF6E6");
	private static readonly Color PaneLineInk = Color.FromArgb("#2b2540");
	private static readonly Color PanelLineLight = Color.FromArgb("#ece4d4");
	private const double TwoPaneTitleSize = 24;
	private const double PanelBottomPad = 22;

	private readonly List<StoreRow> _bookTrail = []; // the books opened before the one on screen, oldest first (two panes: Back returns to the one before; a phone's Back closes the page, as it always did)
	private bool _peek; // the right pane shows the home's first book before anybody tapped one: no back button, no count of an opening
	private StoreRow? _firstHomeBook;

	/// <summary>True while the page draws two panes (an unfolded fold-out phone from two panes of 380).</summary>
	public bool TwoPanes => _sizes.IsTwoPane;

	/// <summary>Slice 648 F3 (D4): the bar's header row steps aside while a sub page is open and, in two panes, always (the home draws its own "Store" title in the left pane and the right pane starts at the top).</summary>
	public bool HeaderStepsAside => SubPageOpen || _authorOpen || _sizes.IsTwoPane; // Slice 776 B: the author page is a sub page too (opened from a book page it closes that page)

	/// <summary>Slice 648 F3 (D4): the bottom bar is drawn on the home only (the boards draw none on All books, the preview or Dino Plus); everywhere else it is always drawn.</summary>
	public bool BarShown => StorePaneRules.Resolve(OpenState(), _sizes.IsTwoPane, _firstHomeBook?.Item.Id).BarShown;

	// The 1 px line on the fold, drawn only between two panes that have content (the home, All books or Dino Plus), never across the loading, offline or empty state.
	private void SyncPaneLine()
	{
		PaneLine.IsVisible = _sizes.IsTwoPane && !_searchOpen && !_authorOpen && (ListPanel.IsVisible || AllBooksPage.IsVisible || PlusPage.IsVisible); // Slice 776: no line over the search page or the author page
		ApplyAuthorCover(); // every SyncCoveredPages ends here: the author page's own cover state (Slice 776 B; StorePage.Author.cs)
	}

	// A book action (Free preview, Get, Buy) started on the right pane's first book: the grown-up now works with it, so it is an opened book (D9: a fold keeps it, and its preview and end choice find it) with a back button. Not an opening: nothing is counted.
	private void PromotePeek(StoreRow row)
	{
		if (_peek && ReferenceEquals(_bookRow, row))
		{
			_peek = false;
			SyncRightPane();
		}
	}

	/// <summary>The width of the left pane, the bar's width under it in two panes; 0 elsewhere.</summary>
	public double LeftPaneWidth => _sizes.Panes?.Left ?? 0;

	/// <summary>Slice 648 F3 (board DuoMain): the bar's height the home's list leaves free at its foot while the bar stands under the left pane (0 elsewhere). The right pane and the pane line run to the window's bottom.</summary>
	public void ApplyBarClearance(Element root, double? barTop)
	{
		double clearance = 0;
		if (barTop is { } top && ListPanel.Height > 0 && OffsetIn(ListPanel, root) is { } listTop)
		{
			clearance = StoreLayout.BarClearance(listTop, ListPanel.Height + ListPanel.Margin.Bottom, top); // where the list's room ends less where the bar starts, whatever system inset the bar or an ancestor already holds
		}

		if (Math.Abs(ListPanel.Margin.Bottom - clearance) > 0.5)
		{
			ListPanel.Margin = new Thickness(0, 0, 0, clearance); // the margin moves the list's bottom edge only (its room, height plus margin, stays), so the next pass finds the same answer
		}
	}

	/// <summary>Raised when the home's list is laid out in two panes, so the gallery works out the bar's clearance again (the bar's top may have moved with no change of its size).</summary>
	public event EventHandler? HomeListLaidOut;

	private void OnListPanelSizeChanged(object? sender, EventArgs e)
	{
		if (_sizes.IsTwoPane)
		{
			HomeListLaidOut?.Invoke(this, EventArgs.Empty);
		}
	}

	// The view's top edge counted from <paramref name="root"/> (the sum of each parent-relative Y); null when the view is not under the root.
	private static double? OffsetIn(VisualElement view, Element root)
	{
		double y = 0;
		Element? at = view;
		while (at is not null && !ReferenceEquals(at, root))
		{
			if (at is VisualElement visual)
			{
				y += visual.Y;
			}

			at = at.Parent;
		}

		return at is null ? null : y;
	}

	/// <summary>What is open, as the pure rules see it (peeking is not open: nobody tapped the book).</summary>
	private StoreOpen OpenState()
	{
		List<string> books = _bookTrail.Select(r => r.Item.Id).ToList();
		if (_bookOpen && !_peek && _bookRow is { } current)
		{
			books.Add(current.Item.Id);
		}

		return new StoreOpen(_allBooksOpen, books, _plusOpen);
	}

	// The columns, the line, where the book page and the member sheet sit and the panel's and the Plus page's own look: written from the sizes, only when they changed. Run from ApplySizes.
	private void ApplyPanes()
	{
		bool two = _sizes.IsTwoPane && _sizes.Panes is not null;
		StorePanes panes = _sizes.Panes ?? default;
		SetColumn(0, two ? new GridLength(panes.Left) : GridLength.Star);
		SetColumn(1, new GridLength(two ? panes.Line : 0));
		SetColumn(2, new GridLength(two ? panes.Right : 0));
		SyncPaneLine();
		Grid.SetColumn(BookPage, 0);
		Grid.SetColumnSpan(BookPage, 3); // Slice 698 C3: the book page is one page over both screens (the left screen's cover and buttons, the right screen's About and rows)
		ApplyBookPaneColumns(two, panes);
		ApplyBottomSafeArea(two);
		TwoPaneTitle.IsVisible = two;
		TwoPaneTitle.FontSize = TwoPaneTitleSize;
		TwoPaneTitle.Text = AppResources.Store_Title;
		ApplyHomePaneGrid(two, panes);
		PlaceNotices(two, panes);
		PlaceAllBooksPanes(two, panes);
		PlaceSearchPanes(two, panes);
		PlaceAuthorPanes(two, panes);
		ApplyFilterPanelLook();
		ApplyShopLanguageButtons(); // Slice 750 R2: a fold or unfold with a book page open draws or hides the two-pane home's own button at once, not only when the page is backed out
		if (MemberSheetView.IsVisible)
		{
			ShapeMemberSheet();
		}
	}

	// The loading, offline and empty states stand in the middle of the left screen, never across the fold. The wait's scrim still covers both screens (nothing can be tapped during it); only its words and Cancel keep to the left one.
	private void PlaceNotices(bool two, StorePanes panes)
	{
		foreach (View state in new View[] { LoadingView, OfflineView, EmptyView })
		{
			Grid.SetColumnSpan(state, two ? 1 : 3);
		}

		if (_waitOverlay is not null)
		{
			_waitOverlay.Padding = two ? new Thickness(StoreLayout.DuoSide, 0, DuoShopRules.NoticeRight(panes), 0) : default;
		}
	}

	private WaitOverlay? _waitOverlay;

	// Slice 698 C1 and C5 (boards duo_Home_fa, duo_Main): the home reaches across both screens (its rows are in HomeDuoGrid, a column per screen); the header row is 64 high: "Store" at the left, the member badge and the language button at the right screen's
	// right edge (so nothing sits on the fold).
	private void ApplyHomePaneGrid(bool two, StorePanes panes)
	{
		Grid.SetColumnSpan(ListPanel, two ? 3 : 1);
		if (two)
		{
			HomeDuoGrid.ColumnDefinitions[0].Width = new GridLength(panes.Left);
			HomeDuoGrid.ColumnDefinitions[1].Width = new GridLength(panes.Line);
			HomeDuoGrid.ColumnDefinitions[2].Width = new GridLength(panes.Right);
		}

		Grid.SetColumn(MemberBadgeRow, two ? 2 : 0);
		MemberBadgeRow.Padding = two ? new Thickness(StoreLayout.DuoSide, 0) : new Thickness(_sizes.SidePad, 4, _sizes.SidePad, 2);
		MemberBadgeRow.HeightRequest = two ? StoreLayout.DuoHeaderHeight : -1;
		TwoPaneTitle.Padding = two ? new Thickness(StoreLayout.DuoSide, 0) : new Thickness(18, 22, 18, 10);
		TwoPaneTitle.HeightRequest = two ? StoreLayout.DuoHeaderHeight : -1;
		PlaceHomeSearchField(two, panes);
	}

	// Slice 776: the home's search field stays on the left screen in two panes, off the fold.
	private void PlaceHomeSearchField(bool two, StorePanes panes)
	{
		StoreSearchHomeField.HorizontalOptions = two ? LayoutOptions.Start : LayoutOptions.Fill;
		StoreSearchHomeField.WidthRequest = two ? panes.Left - (2 * StoreLayout.DuoSide) : -1;
		StoreSearchHomeField.Margin = new Thickness(two ? StoreLayout.DuoSide : 18, 0);
	}

	// Slice 776: the search page in two panes: the header across both (Back at the left, the language button at the right), the field on the left screen and the results on the right one, so nothing lies on the fold.
	private void PlaceSearchPanes(bool two, StorePanes panes)
	{
		SearchPage.ColumnDefinitions = two
			? [new ColumnDefinition(panes.Left), new ColumnDefinition(panes.Line), new ColumnDefinition(panes.Right)]
			: [new ColumnDefinition(GridLength.Star)];
		Grid.SetColumnSpan(SearchHeader, two ? 3 : 1);
		SearchHeader.MinimumHeightRequest = two ? StoreLayout.DuoHeaderHeight : -1;
		Grid.SetColumn(SearchScroll, two ? 2 : 0);
		Grid.SetRow(SearchScroll, two ? 1 : 2);
		Grid.SetRowSpan(SearchScroll, two ? 2 : 1);
	}

	// Slice 698 C2 and C5 (board duo_All_fa): All books on two panes is Back, the title, the chips, the count and the first row of three covers at the left, the 4-across grid at the right (no filter panel: the chips and the sheet do it), and the language button at
	// the top right of the right screen. The header of the list (chips, count, notes) is one view that moves between its host in the list and the left screen; the same page, the same chips, nothing is rebuilt but the two parts of the list.
	// Only the host is ever the list's Header: Android's list keeps the native view of a header it drew even after Header = null, so a view taken out of the Header itself cannot be added anywhere else (the filters vanished on the second unfold).
	private void PlaceAllBooksPanes(bool two, StorePanes panes)
	{
		ColumnDefinitionCollection columns = AllBooksPage.ColumnDefinitions;
		if (two)
		{
			if (columns.Count != 3)
			{
				AllBooksPage.ColumnDefinitions = [new ColumnDefinition(panes.Left), new ColumnDefinition(panes.Line), new ColumnDefinition(panes.Right)];
			}
			else
			{
				columns[0].Width = new GridLength(panes.Left);
				columns[1].Width = new GridLength(panes.Line);
				columns[2].Width = new GridLength(panes.Right);
			}
		}
		else if (columns.Count != 2)
		{
			AllBooksPage.ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(new GridLength(0))];
		}

		AllBooksLeft.IsVisible = two;
		AllBooksHeader.MinimumHeightRequest = two ? StoreLayout.DuoHeaderHeight : -1;
		if (two)
		{
			AllBooksLeft.MoveInto(AllBooksListHeader, 0);
			AllBooksList.Header = null; // no empty header row above the right screen's covers
			Grid.SetColumn(AllBooksList, 2);
			AllBooksList.HorizontalOptions = LayoutOptions.Start;
			AllBooksList.MaximumWidthRequest = (StoreLayout.DuoRightAcross * StoreLayout.DuoRightCover) + ((StoreLayout.DuoRightAcross - 1) * StoreLayout.DuoGap);
		}
		else
		{
			AllBooksHeaderHost.MoveInto(AllBooksListHeader);
			AllBooksList.Header = AllBooksHeaderHost;
			Grid.SetColumn(AllBooksList, 0);
			AllBooksList.HorizontalOptions = LayoutOptions.Fill;
		}

		PlaceAllBooksLanguage(two);
		if (_allBooksOpen && _gridDuo != two)
		{
			Dispatcher.Dispatch(RenderAllBooks); // the list is split in two (or whole again) for the new shape
		}
	}

	private (LayoutOptions Horizontal, LayoutOptions Vertical, Thickness Margin)? _allBooksLanguageHome;

	// The All books button sits in the header's third column; on two panes it moves to the page's right screen (the header is only the left one's), 64 high row, 16 from the edge.
	private void PlaceAllBooksLanguage(bool two)
	{
		if (_allBooksLanguage is null)
		{
			return;
		}

		if (two && ReferenceEquals(_allBooksLanguage.Parent, AllBooksHeader))
		{
			_allBooksLanguageHome = (_allBooksLanguage.HorizontalOptions, _allBooksLanguage.VerticalOptions, _allBooksLanguage.Margin);
			AllBooksPage.MoveInto(_allBooksLanguage);
			Grid.SetRow(_allBooksLanguage, 0);
			Grid.SetColumn(_allBooksLanguage, 2);
			_allBooksLanguage.HorizontalOptions = LayoutOptions.End;
			_allBooksLanguage.VerticalOptions = LayoutOptions.Center;
			_allBooksLanguage.Margin = new Thickness(0, 0, StoreLayout.DuoSide, 0);
			_allBooksLanguage.ZIndex = 2;
		}
		else if (!two && ReferenceEquals(_allBooksLanguage.Parent, AllBooksPage) && _allBooksLanguageHome is { } home)
		{
			AllBooksHeader.MoveInto(_allBooksLanguage);
			Grid.SetColumn(_allBooksLanguage, 2);
			Grid.SetRow(_allBooksLanguage, 0);
			_allBooksLanguage.HorizontalOptions = home.Horizontal;
			_allBooksLanguage.VerticalOptions = home.Vertical;
			_allBooksLanguage.Margin = home.Margin;
			_allBooksLanguage.ZIndex = 0;
		}
	}

	// The book page's own two columns: the left screen, the fold line and the right screen (one star column elsewhere). The language button of the page sits at the top right of the right screen, off the fold.
	private void ApplyBookPaneColumns(bool two, StorePanes panes)
	{
		ColumnDefinitionCollection columns = BookPage.ColumnDefinitions;
		if (two)
		{
			if (columns.Count != 3)
			{
				BookPage.ColumnDefinitions = [new ColumnDefinition(panes.Left), new ColumnDefinition(panes.Line), new ColumnDefinition(panes.Right)];
			}
			else
			{
				columns[0].Width = new GridLength(panes.Left);
				columns[1].Width = new GridLength(panes.Line);
				columns[2].Width = new GridLength(panes.Right);
			}
		}
		else if (columns.Count != 1)
		{
			BookPage.ColumnDefinitions = [new ColumnDefinition(GridLength.Star)];
		}

		if (_bookLanguage is not null) // null while the constructor has not built the buttons yet; it places them itself
		{
			PlaceBookLanguage(two);
		}
	}

	// Slice 780 A5: the one place that says where the book page's language button stands, for the constructor and every new shape. Its side is the book page's own (20 on a phone), so the button ends at the page's right margin.
	private void PlaceBookLanguage(bool two)
	{
		Grid.SetColumn(_bookLanguage, two ? 2 : 0);
		_bookLanguage.HorizontalOptions = LayoutOptions.End;
		_bookLanguage.Margin = two ? new Thickness(0, (StoreLayout.DuoHeaderHeight - StoreLayout.DuoLanguageButtonHeight) / 2, StoreLayout.DuoSide, 0) : new Thickness(0, ShopButtonTop, _sizes.BookSide, 0);
	}

	// In two panes the pages reach the window's bottom (the bar no longer takes a row under them), so their last content keeps clear of the system gesture area itself. Only the bottom edge, written when it changes.
	private void ApplyBottomSafeArea(bool two)
	{
		foreach (Layout page in new Layout[] { BookPage, PlusPage, AllBooksPage, SearchPage, AuthorPage })
		{
			SafeAreaEdges own = _ownSafeArea.TryGetValue(page, out SafeAreaEdges kept) ? kept : _ownSafeArea[page] = page.SafeAreaEdges; // what the page had before the panes touched it: phone, tablet and Windows keep it
			SafeAreaEdges edges = two ? new SafeAreaEdges(own.Left, own.Top, own.Right, SafeAreaRegions.Container) : own;
			if (!page.SafeAreaEdges.Equals(edges))
			{
				page.SafeAreaEdges = edges;
			}
		}
	}

	private readonly Dictionary<Layout, SafeAreaEdges> _ownSafeArea = [];

	private void SetColumn(int index, GridLength width)
	{
		if (StoreRoot.ColumnDefinitions[index].Width != width)
		{
			StoreRoot.ColumnDefinitions[index].Width = width;
		}
	}

	// The panel is the Windows one (white, a light line, 22 padding, groups 18 apart) or the Duo's (cream, the dark pane line, sides 20, top 18, groups 16 apart).
	private void ApplyFilterPanelLook()
	{
		if (!_sizes.FilterPanel)
		{
			return;
		}

		FilterPanelView.BackgroundColor = _sizes.PanelCream ? CreamFill : Colors.White;
		FilterPanelLine.Color = _sizes.PanelCream ? PaneLineInk : PanelLineLight;
		FilterPanelColumn.Padding = new Thickness(_sizes.PanelPadX, _sizes.PanelPadTop, _sizes.PanelPadX, PanelBottomPad);
		FilterPanelColumn.Spacing = _sizes.PanelGroupGap;
		FilterPanelGroups.Spacing = _sizes.PanelGroupGap;
		if (FilterPanelView.IsVisible && AllBooksPage.ColumnDefinitions[1].Width.Value != _sizes.FilterPanelWidth)
		{
			AllBooksPage.ColumnDefinitions[1].Width = new GridLength(_sizes.FilterPanelWidth); // the fold moved: the panel follows the right pane
		}
	}

	// The Dino Plus page in two panes (board DuoPlans): headline, covers and comparison in the left pane (sides 24), the two plans, Continue and the links in the right pane from 40 below the top. The same two stacks as Windows' two columns, with the panes' widths.
	private void PlacePlusTwoPanes()
	{
		StorePanes panes = _sizes.Panes ?? default;
		PlusColumnStack.Padding = new Thickness(0, 0, 0, 28);
		PlusColumnStack.ColumnDefinitions[0].Width = new GridLength(panes.Left + panes.Line);
		PlusColumnStack.ColumnDefinitions[1].Width = new GridLength(panes.Right);
		PlusColumnStack.ColumnSpacing = 0;
		PlusLeft.Padding = new Thickness(_sizes.PlusSide, StoreLayout.DuoPlusBackRow, _sizes.PlusSide, 0); // the left pane starts under the back button
		PlusRight.Padding = new Thickness(_sizes.PlusSide, _sizes.PlusPaneTop, _sizes.PlusSide, 0);
		PlacePlusScroll(true);
	}

	// The back button row sits above the scrolling page on a phone, a tablet and Windows (the page starts under it). In two panes the row belongs to the left pane only, so the scrolling page runs from the top and the right pane starts 40 below the top, not below the row.
	private void PlacePlusScroll(bool twoPanes)
	{
		Grid.SetRow(PlusScroll, twoPanes ? 0 : 1);
		Grid.SetRowSpan(PlusScroll, twoPanes ? 2 : 1);
		PlusTitle.IsVisible = !twoPanes; // centred, the name would lie on the fold and over the scrolling page; the Close button stays (its ZIndex keeps it above the page)
	}

	// What the right pane shows when nobody tapped a book: the first book of the home's first row, without a back button. It comes and goes with the shape, the home and All books; it never counts as an opening.
	private void SyncRightPane()
	{
		StoreShown shown = StorePaneRules.Resolve(OpenState(), _sizes.IsTwoPane, _firstHomeBook?.Item.Id);
		bool want = shown.Right == StoreRightPane.FirstBook && _onScreen && ListPanel.IsVisible; // the rules say whether the home's first book belongs in the right pane; the page adds only what it knows of itself
		if (want && _firstHomeBook is { } first)
		{
			if (!_bookOpen || (_peek && !ReferenceEquals(_bookRow, first)))
			{
				OpenBookPage(first, BookOpen.Peek);
			}
		}
		else if (_bookOpen && _peek)
		{
			CloseBookPage();
		}

		BookBackHost.IsVisible = !_peek;
		BookColumn.Padding = new Thickness(0, _peek ? BookBackTop + 44 : 0, 0, 28);
		SyncCoveredPages(); // the covered pages follow the shape too, and the gallery hears of a changed header or bar (ReportSubPage)
	}

#if DEBUG
	// What a fold or unfold kept, for the flows: which pane holds what, the open book and how many books lie behind it.
	private string DescribeOpen()
	{
		StoreShown shown = StorePaneRules.Resolve(OpenState(), _sizes.IsTwoPane, _firstHomeBook?.Item.Id);
		return $"left={shown.Left.ToString().ToLowerInvariant()} right={shown.Right.ToString().ToLowerInvariant()} book={shown.BookId ?? "none"} back={shown.RightBack} bar={shown.BarShown} trail={_bookTrail.Count} filters={string.Join('+', _selection.Choices.Select(c => c.Key))}";
	}
#endif

	// One line per change of what the panes show (the shape, the sizes, what is open): written after the right pane was filled, so "left=home right=firstbook book=<id>" appears; the fold flow reads it. Debug only.
	private void LogPanes()
	{
#if DEBUG
		string line = $"[StorePanes] shape={_sizes.Shape.ToString().ToLowerInvariant()} left={_sizes.Panes?.Left ?? 0:0} right={_sizes.Panes?.Right ?? 0:0} {DescribeOpen()}";
		if (line != _lastPanesLine)
		{
			_lastPanesLine = line;
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(line);
		}

		ScheduleDuoLog();
#endif
	}

	// Asks for the [StoreDuo] line again after anything it measures changed (the rows were filled, a notice came or went, another page shows). It is written once things have been quiet for a moment, and only when it differs from the last one. Debug only.
	private void ScheduleDuoLog()
	{
#if DEBUG
		if (!_sizes.IsTwoPane)
		{
			_lastDuoLine = null; // the next unfold writes its line again, also when nothing changed
			return;
		}

		_duoLogTries = 0;
		QueueDuoLog();
#endif
	}

#if DEBUG
	private string? _lastPanesLine;
	private string? _lastDuoLine;
	private int _duoLogAsked;
	private int _duoLogTries;
	private const int DuoLogDelayMilliseconds = 700; // the page's covers are drawn and laid out by then
	private const int DuoLogMostTries = 5; // covers still without a size after these: the line is written as it is (covers=cut), so a flow sees it instead of waiting

	private void QueueDuoLog()
	{
		int asked = ++_duoLogAsked;
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(DuoLogDelayMilliseconds), () =>
		{
			if (asked == _duoLogAsked)
			{
				LogDuoPage();
			}
		});
	}

	/// <summary>A shown page for the [StoreDuo] line: what stands on each screen, its language button and the notices it can show.</summary>
	private sealed record DuoPage(string Name, View? Left, View? Right, View? Button, View[] Notices, int LeftFits, int RightFits, bool HasBooks);

	private DuoPage ShownDuoPage(StorePanes panes)
	{
		int Fits(double pane, double card, int wanted) => DuoShopRules.CardsAcross(pane, StoreLayout.DuoSide, card, StoreLayout.DuoGap, wanted);
		int leftFits = Fits(panes.Left, StoreLayout.DuoLeftCover, StoreLayout.DuoLeftAcross);
		int rightFits = Fits(panes.Right, StoreLayout.DuoRightCover, StoreLayout.DuoRightAcross);
		if (_bookOpen && !_peek)
		{
			return new("book", BookScroll, BookRightScroll, _bookLanguage, [BookPreviewFailed, BookStrips, BookPricesFailed], 0, rightFits, false); // a book may have no row of others, so none is waited for
		}

		if (_allBooksOpen)
		{
			return new("allbooks", AllBooksLeft, AllBooksList, _allBooksLanguage, [AllBooksPricesFailed, AllBooksPricesLoading, AllBooksNoMatch], leftFits, rightFits, _gridRows.Count > 0);
		}

		return OfflineView.IsVisible ? new("offline", null, null, null, [], 0, 0, false)
			: EmptyView.IsVisible ? new("empty", null, null, null, [], 0, 0, false)
			: !ListPanel.IsVisible ? new("loading", null, null, null, [], 0, 0, false)
			: new("home", HomeRowsLeft, HomeRowsRight, _homeLanguage, [PricesFailedBlock, PricesLoadingBlock, PurchaseFooter], leftFits, rightFits, _allRows.Count > 0);
	}

	// Slice 698 C5: what the shown page really has on each screen, measured on the drawn views: whether every row shows all the whole covers it can (as many as fit, or all its books when the live store has fewer), the screen its language button is on, and whether a pane, the button or a notice lies on the fold.
	// Then, for the reader: the whole covers, the books and the places of the fullest row on each screen, and how many notices show. For the flows; Debug only.
	private void LogDuoPage()
	{
		if (_sizes.Panes is not { } panes || !_sizes.IsTwoPane || _plusOpen || !_onScreen || ViewPlace.ScreenOrigin(StoreRoot) is null)
		{
			return; // nothing can be measured while another tab or page is up; AppearingAsync asks again
		}

		DuoPage page = ShownDuoPage(panes);
		List<(int Standing, int Books)> left = RowsOf(page.Left, 0, panes.Left);
		List<(int Standing, int Books)> right = RowsOf(page.Right, panes.Left, panes.Total);
		bool whole = left.All(row => DuoShopRules.ShowsWholeCovers(row.Standing, row.Books, page.LeftFits)) && right.All(row => DuoShopRules.ShowsWholeCovers(row.Standing, row.Books, page.RightFits));
		bool missing = page.HasBooks && left.Count + right.Count == 0;
		if ((missing || !whole) && ++_duoLogTries < DuoLogMostTries)
		{
			QueueDuoLog(); // the covers have no size yet
			return;
		}

		string covers = missing || !whole ? "cut" : left.Count + right.Count == 0 ? "none" : "whole";
		List<View> notices = [.. page.Notices.Append(LoadingView).Append(OfflineView).Append(EmptyView).Append(RestoreResultView).Append(WaitWords).OfType<View>().Where(view => IsShown(view) && view.Height > 0)];
		bool button = page.Button is not null && IsShown(page.Button);
		bool Crosses(View view) => ViewPlace.Of(view, StoreRoot) is { } at && DuoShopRules.CrossesHinge(panes, at.X + 0.5, view.Width - 1); // half a dp each side: the platforms round to whole pixels
		bool crossed = notices.Append(page.Left).Append(page.Right).Append(button ? page.Button : null).OfType<View>().Any(Crosses);
		string language = !button ? "none" : ViewPlace.Of(page.Button!, StoreRoot) is { } place && place.X >= panes.Left ? "right" : "left";
		(int Standing, int Books) mostLeft = left.DefaultIfEmpty().MaxBy(row => row.Books); // a pane with no row of covers reads 0/0
		(int Standing, int Books) mostRight = right.DefaultIfEmpty().MaxBy(row => row.Books);
		string line = $"[StoreDuo] page={page.Name} covers={covers} language={language} hinge={(crossed ? "crossed" : "clear")} left={mostLeft.Standing} right={mostRight.Standing} books={mostLeft.Books}/{mostRight.Books} fit={page.LeftFits}/{page.RightFits} notices={notices.Count}";
		if (line != _lastDuoLine)
		{
			_lastDuoLine = line;
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(line);
		}
	}

	private View? WaitWords => _waitOverlay is { IsVisible: true } overlay ? overlay.Children.FirstOrDefault() as View : null;

	private static bool IsShown(Element? view)
	{
		for (Element? at = view; at is not null; at = at.Parent)
		{
			if (at is VisualElement { IsVisible: false })
			{
				return false;
			}
		}

		return true;
	}

	// Each row of covers of a pane: the covers standing whole between two x values, counted by their left edges (a row that scrolls sideways has more, cut at the pane's edge), and the books the row has. The All books grid is one row here: a list draws only the cells near the screen, so its books come from its rows.
	private List<(int Standing, int Books)> RowsOf(View? pane, double from, double to)
	{
		if (pane is null)
		{
			return [];
		}

		IEnumerable<StoreCardView> cards = ((IVisualTreeElement)pane).GetVisualTreeDescendants().OfType<StoreCardView>().Where(IsShown);
		if (ReferenceEquals(pane, AllBooksList))
		{
			int books = _gridRows.Count - AllBooksFirstRow.Children.Count;
			return books > 0 ? [(Standing(cards, 0, from, to), books)] : [];
		}

		return [.. cards.GroupBy(card => card.Parent).Select(row => (Standing(row, (row.Key?.Parent as ScrollView)?.ScrollX ?? 0, from, to), row.Count()))]; // counted as the row stands at its start, however far it was swiped
	}

	private int Standing(IEnumerable<StoreCardView> cards, double scrolled, double from, double to) => cards
		.Where(card => card.Width > 0)
		.Select(card => (X: ViewPlace.Of(card, StoreRoot) is { } at ? at.X + scrolled : -1, card.Width))
		.Where(card => card.X >= from && card.X + card.Width <= to + 0.5)
		.Select(card => Math.Round(card.X))
		.Distinct()
		.Count();
#endif

	// Back from the book page: in two panes to the book before it (or to the first book, or to the filters, when it was the first one opened), on a phone the page closes.
	private void GoBackFromBook()
	{
		if (StorePaneRules.NextBack(OpenState(), _sizes.IsTwoPane) == StoreBackStep.PopBook && _bookTrail.Count > 0)
		{
			StoreRow previous = _bookTrail[^1];
			_bookTrail.RemoveAt(_bookTrail.Count - 1);
			OpenBookPage(previous, BookOpen.Back);
			return;
		}

		CloseBookPage();
	}
}

/// <summary>How a book page is opened: by a tap (counted, and the one on screen goes onto the trail), as the right pane's first book (nobody tapped it) or back to the book before.</summary>
internal enum BookOpen
{
	Tap,
	Peek,
	Back,
}
