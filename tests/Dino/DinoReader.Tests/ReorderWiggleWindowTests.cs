using DinoReader.Core;

namespace DinoReader.Tests;

public sealed class ReorderWiggleWindowTests
{
    // 3 columns, tiles 100 dp high with a 20 dp gap (stride 120), the grid starting 10 dp down: row r spans 10 + 120r to 110 + 120r.
    private static readonly ShelfOrderGrid Grid = new(3, 80, 100, 10, 20, 16, 10);

    [Fact]
    public void No_books_means_an_empty_window()
    {
        Assert.Equal((0, 0), ReorderWiggleWindow.Slots(Grid, 0, 0, 600));
    }

    [Fact]
    public void A_few_books_all_wiggle()
    {
        Assert.Equal((0, 5), ReorderWiggleWindow.Slots(Grid, 5, 0, 600));
    }

    [Fact]
    public void At_the_top_the_visible_rows_and_one_below_wiggle_and_the_rest_stay_still()
    {
        // 26 books = 9 rows; 600 dp from the top shows rows 0-4 (row 4 starts at 490); the margin adds row 5.
        Assert.Equal((0, 18), ReorderWiggleWindow.Slots(Grid, 26, 0, 600));
    }

    [Fact]
    public void Scrolled_down_the_rows_above_and_below_the_screen_wiggle_too()
    {
        // 600 dp from 500: rows 4 (starts at 490, ends 590) to 9 clamp to row 8 (last); one row above is row 3.
        Assert.Equal((9, 26), ReorderWiggleWindow.Slots(Grid, 26, 500, 600));
    }

    [Fact]
    public void In_the_middle_the_window_is_the_visible_rows_plus_one_row_each_side()
    {
        // 240 dp from 300 (to 540): row 2 (250-350) is the first visible row and row 4 (490-590) the last.
        (int first, int end) = ReorderWiggleWindow.Slots(Grid, 26, 300, 240);
        Assert.Equal(3, first); // row 1 is the margin row above row 2
        Assert.Equal(18, end); // rows 1-5: row 5 is the margin row below row 4
    }

    [Fact]
    public void A_row_whose_edge_only_touches_the_viewport_is_not_visible()
    {
        // The viewport ends exactly where row 3 starts (370): row 2 is the last visible row; the margin makes it row 3.
        (int _, int end) = ReorderWiggleWindow.Slots(Grid, 26, 0, 370 - 0);
        Assert.Equal(12, end);
        // The viewport starts exactly where row 2 ends (350): row 3 is the first visible row (row 2 only touches); the margin makes it row 2.
        (int first, int _) = ReorderWiggleWindow.Slots(Grid, 26, 350, 100);
        Assert.Equal(6, first);
    }

    [Fact]
    public void A_viewport_not_measured_yet_still_starts_the_first_rows()
    {
        Assert.Equal((0, 6), ReorderWiggleWindow.Slots(Grid, 26, 0, 0));
    }

    [Fact]
    public void A_scroll_past_the_end_keeps_the_last_rows()
    {
        Assert.Equal((21, 26), ReorderWiggleWindow.Slots(Grid, 26, 5000, 600));
    }

    [Fact]
    public void A_negative_scroll_from_an_overscroll_counts_as_the_top()
    {
        Assert.Equal(ReorderWiggleWindow.Slots(Grid, 26, 0, 600), ReorderWiggleWindow.Slots(Grid, 26, -40, 600));
    }

    [Fact]
    public void A_grid_with_no_columns_or_no_row_height_gives_an_empty_window()
    {
        Assert.Equal((0, 0), ReorderWiggleWindow.Slots(new ShelfOrderGrid(0, 80, 100, 10, 20, 16, 10), 26, 0, 600));
        Assert.Equal((0, 0), ReorderWiggleWindow.Slots(new ShelfOrderGrid(3, 80, 0, 10, 0, 16, 10), 26, 0, 600));
    }

    [Fact]
    public void No_margin_gives_exactly_the_visible_rows()
    {
        Assert.Equal((0, 15), ReorderWiggleWindow.Slots(Grid, 26, 0, 600, marginRows: 0));
    }
}
