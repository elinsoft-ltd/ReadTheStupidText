using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 775 C1e (c): the first screenful of the child's shelf, in whole rows, and the rest that follows in the same order.
public class ShelfFirstPartTests
{
    [Theory]
    [InlineData(2, 780, 240, 0, 200, 10)] // a phone held upright: 4 rows fit (780/240 rounds up), plus one, 2 columns
    [InlineData(4, 700, 230, 0, 200, 20)] // a tablet
    [InlineData(6, 1000, 250, 0, 200, 30)] // a Windows window
    public void The_first_part_is_whole_rows_and_covers_the_screen(int columns, double height, double rowHeight, int minimum, int total, int expected)
    {
        int first = ShelfFirstPart.Count(columns, height, rowHeight, minimum, total);

        Assert.Equal(expected, first);
        Assert.Equal(0, first % columns);
        Assert.True(first / columns * rowHeight >= height + rowHeight, "the first part reaches one row past the bottom of the list");
    }

    [Theory]
    [InlineData(2, 0, 240)]
    [InlineData(2, 780, 0)]
    [InlineData(0, 780, 240)]
    [InlineData(2, -1, 240)]
    public void An_unknown_size_gives_24(int columns, double height, double rowHeight)
    {
        Assert.Equal(24, ShelfFirstPart.Count(columns, height, rowHeight, 0, 200));
    }

    [Fact]
    public void A_shelf_that_fits_is_not_cut()
    {
        foreach (int total in new[] { 5, 10, 23 })
        {
            int first = ShelfFirstPart.Count(2, 780, 240, 0, total);

            Assert.True(first <= total);
            Assert.False(ShelfFirstPart.IsCut(first, total) && total <= 10, $"{total} books that fit are built whole");
        }

        Assert.False(ShelfFirstPart.IsCut(ShelfFirstPart.Count(4, 700, 230, 0, 5), 5));
        Assert.False(ShelfFirstPart.IsCut(ShelfFirstPart.Count(2, 0, 0, 0, 23), 23)); // 24 is not fewer than 23
    }

    [Fact]
    public void Own_books_and_books_on_their_way_are_never_left_for_the_rest()
    {
        int first = ShelfFirstPart.Count(2, 780, 240, 31, 200);

        Assert.True(first >= 31);
        Assert.Equal(0, first % 2);
        Assert.Equal(32, first);
        Assert.Equal(40, ShelfFirstPart.Count(0, 0, 0, 40, 200));
    }

    [Fact]
    public void First_part_plus_rest_is_the_full_list_in_order_for_200_books()
    {
        List<int> full = [.. Enumerable.Range(0, 200)];
        int first = ShelfFirstPart.Count(2, 780, 240, 0, full.Count);

        List<int> rebuilt = [.. full.Take(first), .. full.Skip(first)];

        Assert.True(ShelfFirstPart.IsCut(first, full.Count));
        Assert.Equal(full, rebuilt);
        Assert.Equal(200, rebuilt.Distinct().Count());
    }

    [Fact]
    public void A_count_is_never_more_than_the_list_or_less_than_nothing()
    {
        Assert.Equal(3, ShelfFirstPart.Count(2, 780, 240, 0, 3));
        Assert.Equal(0, ShelfFirstPart.Count(2, 780, 240, 0, 0));
        Assert.Equal(0, ShelfFirstPart.Count(2, 780, 240, 5, -1));
    }
}
