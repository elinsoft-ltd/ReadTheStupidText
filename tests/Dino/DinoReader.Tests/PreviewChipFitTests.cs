using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 820: the free-preview chip's words stay on one line; the size shrinks only when the room is smaller than the words.</summary>
public class PreviewChipFitTests
{
    private const double Full = 13;

    [Theory]
    [InlineData(120, 200)]
    [InlineData(120, 120)]
    public void Words_that_fit_keep_full_size(double natural, double room) => Assert.Equal(Full, PreviewChipFit.SizeFor(Full, natural, room));

    [Theory]
    [InlineData(180, 120)]
    [InlineData(260, 130)]
    [InlineData(150, 149)]
    public void Words_wider_than_the_room_shrink_until_they_fit(double natural, double room)
    {
        double size = PreviewChipFit.SizeFor(Full, natural, room);
        Assert.InRange(size, PreviewChipFit.MinimumSize, Full - 0.1);
        Assert.True(natural * size / Full <= room, $"{natural} at {size} must fit {room}");
    }

    [Fact]
    public void A_bigger_system_text_size_is_a_wider_measure_and_shrinks_the_same_way()
    {
        double normal = PreviewChipFit.SizeFor(Full, 140, 150);
        double large = PreviewChipFit.SizeFor(Full, 140 * 1.5, 150);
        Assert.Equal(Full, normal);
        Assert.True(large < Full);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public void No_room_never_goes_below_the_smallest_size(double room) => Assert.Equal(PreviewChipFit.MinimumSize, PreviewChipFit.SizeFor(Full, 140, room));

    [Fact]
    public void Room_that_comes_back_returns_to_full_size()
    {
        Assert.True(PreviewChipFit.SizeFor(Full, 200, 100) < Full);
        Assert.Equal(Full, PreviewChipFit.SizeFor(Full, 200, 260));
    }

    [Fact]
    public void Unknown_room_keeps_full_size() => Assert.Equal(Full, PreviewChipFit.SizeFor(Full, 140, double.NaN));

    [Fact]
    public void No_columns_give_the_header_the_whole_page() => Assert.Equal(700, PreviewChipFit.ColumnsWidth(700, [], 0, 1));

    [Fact]
    public void The_rail_takes_its_width_off_the_header_column() => Assert.Equal(640, PreviewChipFit.ColumnsWidth(700, [null, 60], 0, 1));

    [Fact]
    public void An_open_book_header_has_its_page_column_only() => Assert.Equal(500, PreviewChipFit.ColumnsWidth(1000, [500, null], 0, 1));

    [Fact]
    public void A_header_across_both_pages_has_both_columns() => Assert.Equal(1000, PreviewChipFit.ColumnsWidth(1000, [500, null], 0, 2));

    [Fact]
    public void A_column_span_past_the_last_column_stops_there() => Assert.Equal(500, PreviewChipFit.ColumnsWidth(1000, [500, null], 1, 5));

    [Fact]
    public void The_rails_auto_column_is_its_width_plus_its_margin_and_the_header_gets_the_rest() => Assert.Equal(614, PreviewChipFit.ColumnsWidth(700, [null, 60 + 26], 0, 1));

    [Fact]
    public void Room_is_the_page_less_the_other_parts_and_the_padding() => Assert.Equal(86, PreviewChipFit.RoomFor(360, 250, 24));
}
