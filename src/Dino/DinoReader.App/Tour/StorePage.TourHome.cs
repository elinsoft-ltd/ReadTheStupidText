using DinoReader.Core;

namespace DinoReader;

// Slice 701 part E (board duo_T1): while the tour runs on an open foldable the Store's home shows its rows of books two to a screen, none on the fold: Free books and the first highlight on the left screen, the next two on the right one. The rows are the ones
// RenderHome builds; they are only put in other places. When the tour is over the page is the two panes again (StoreLayout), which draws its home from scratch.
public partial class StorePage
{
	private const int LeftScreen = 0;
	private const int RightScreen = 2;

	private BookPages? _tourPages; // the two screens, or null when the home keeps its own shape
	private Grid? _tourGrid;
	private bool _tourRowsQueued;

	/// <summary>The sizes of the home while the tour runs on an open foldable, or null for the page's own.</summary>
	private StoreSizes? TourSizes(double windowWidth, double windowHeight)
	{
		_tourPages = TourSession.Current is null || DesktopTips.IsWindows ? null : TourWideLayout.PagesOf(FoldState.Screen, windowWidth, windowHeight, FoldState.Gutter);
		if (_tourPages is null)
		{
			RestoreTourRows();
			return null;
		}

		HomeRows.ChildAdded -= OnHomeRowAdded;
		HomeRows.ChildAdded += OnHomeRowAdded;
		_tourSizes = TourWideLayout.StoreSizesOf(windowWidth, TourRailWidth()); // before the columns: the page's own _sizes is assigned only after this returns
		PlaceTourColumns();
		QueueTourRows(); // rows drawn before the fold opened
		return _tourSizes;
	}

	private StoreSizes? _tourSizes;

	private double TourRailWidth() => CornerLayout.NarrowRail + SideInsets.Of(this).Left;

	private void OnHomeRowAdded(object? sender, ElementEventArgs e)
	{
		if (!ReferenceEquals(e.Element, _tourGrid))
		{
			QueueTourRows();
		}
	}

	// After RenderHome has added all its rows, once.
	private void QueueTourRows()
	{
		if (_tourPages is not null && !_tourRowsQueued)
		{
			_tourRowsQueued = true;
			Dispatcher.Dispatch(ArrangeTourRows);
		}
	}

	private void ArrangeTourRows()
	{
		_tourRowsQueued = false;
		List<View> rows = HomeRowsAsBuilt();
		if (_tourPages is null || rows.Count == 0)
		{
			return;
		}

		foreach (View row in rows)
		{
			(row.Parent as Layout)?.Remove(row); // a view has one parent
		}

		HomeRows.Children.Clear(); // the "Highlights" word goes with the group it named: the board draws none
		_tourGrid = NewTourGrid(rows);
		PlaceTourColumns();
		HomeRows.Children.Add(_tourGrid);
		TourSession.Changed(); // the Free books row stands somewhere else now
	}

	// What RenderHome put there: the Free books row and the group of highlights, whose rows follow its word. Nothing when the rows stand in the grid already.
	private List<View> HomeRowsAsBuilt()
	{
		List<View> rows = [];
		foreach (VerticalStackLayout child in HomeRows.Children.OfType<VerticalStackLayout>())
		{
			if (ReferenceEquals(child, _tourFreeRow) || StoreHomeText.IsTopRowId(child.AutomationId)) // Slice 776 part C: On offer and Paperbacks are rows of their own, like Free books
			{
				rows.Add(child);
			}
			else
			{
				rows.AddRange(child.Children.OfType<VerticalStackLayout>());
			}
		}

		return rows;
	}

	private static Grid NewTourGrid(List<View> rows)
	{
		var grid = new Grid { RowSpacing = TourWideLayout.StoreRowGap, ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(new GridLength(0)), new ColumnDefinition(GridLength.Star)] };
		for (int i = 0; i < rows.Count; i++)
		{
			(int screen, int line) = TourWideLayout.StoreCell(i);
			while (grid.RowDefinitions.Count <= line)
			{
				grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
			}

			grid.Add(rows[i], screen == 0 ? LeftScreen : RightScreen, line);
		}

		return grid;
	}

	private void PlaceTourColumns()
	{
		if (_tourGrid is null || _tourPages is not { } pages)
		{
			return;
		}

		(double left, double fold) = TourWideLayout.StoreColumns(pages, TourRailWidth());
		_tourGrid.ColumnDefinitions[LeftScreen].Width = new GridLength(left);
		_tourGrid.ColumnDefinitions[LeftScreen + 1].Width = new GridLength(fold);
		NarrowTourRows(left, pages.Right.Width);
	}

	// Slice 757 (board duo_T1): a row's sideways scroll view shows whole covers only while the tour runs, so the ring's edge never runs through a peeking cover; the next book is still a scroll away.
	private void NarrowTourRows(double leftRoom, double rightRoom)
	{
		StoreSizes sizes = _tourSizes ?? _sizes;
		foreach (VerticalStackLayout row in _tourGrid!.Children.OfType<VerticalStackLayout>())
		{
			double room = Grid.GetColumn(row) == LeftScreen ? leftRoom : rightRoom;
			foreach (ScrollView scroll in row.Children.OfType<ScrollView>())
			{
				scroll.HorizontalOptions = LayoutOptions.Start;
				scroll.WidthRequest = TourWideLayout.WholeCoversWidth(room, sizes.SidePad, sizes.CardWidth, sizes.CardGap);
				if (!_tourNarrowed.Contains(scroll))
				{
					_tourNarrowed.Add(scroll);
				}
			}
		}
	}

	private readonly List<ScrollView> _tourNarrowed = [];

	// The tour is over or the fold closed: the rows have their own width back.
	private void RestoreTourRows()
	{
		foreach (ScrollView scroll in _tourNarrowed)
		{
			scroll.WidthRequest = -1;
			scroll.HorizontalOptions = LayoutOptions.Fill;
		}

		_tourNarrowed.Clear();
		if (_tourGrid is not null)
		{
			_tourGrid = null;
			_homeKey = StaleHomeKey; // the rows still stand in the grid: the next RenderHome puts them back where they belong, and from then on On offer and Paperbacks change on their own again
		}
	}
}
