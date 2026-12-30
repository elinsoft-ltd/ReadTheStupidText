using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 775 part C: the end of a free preview is the board's full page on a phone held upright, a bottom sheet held sideways, a centred pop-up on a tablet and Windows, and its own on two panes.
public class PreviewEndShapeTests
{
    private static PreviewEndShape ShapeOf(double width, double height, bool windows = false)
    {
        StoreSizes sizes = StoreLayout.SizesOf(width, height, windows, FoldScreen.None);
        return StoreLayout.EndShapeOf(sizes.IsTwoPane, sizes.PopupSheets, width, height);
    }

    [Theory]
    [InlineData(390, 844, PreviewEndShape.Page)] // the board
    [InlineData(360, 640, PreviewEndShape.Page)] // a small phone
    [InlineData(844, 390, PreviewEndShape.Sheet)] // a phone held sideways
    [InlineData(568, 320, PreviewEndShape.Sheet)]
    [InlineData(500, 500, PreviewEndShape.Sheet)] // not taller than wide
    [InlineData(0, 0, PreviewEndShape.Sheet)] // not measured yet
    public void A_phone_ends_a_preview_on_a_page_only_when_upright(double width, double height, PreviewEndShape expected)
    {
        Assert.Equal(expected, ShapeOf(width, height));
    }

    [Theory]
    [InlineData(800, 1280)] // an Android tablet upright
    [InlineData(1194, 834)] // an iPad sideways
    public void A_tablet_keeps_the_pop_up(double width, double height)
    {
        Assert.Equal(PreviewEndShape.Popup, ShapeOf(width, height));
    }

    [Fact]
    public void Windows_keeps_the_pop_up_even_in_a_tall_window()
    {
        Assert.Equal(PreviewEndShape.Popup, ShapeOf(500, 900, windows: true));
    }

    [Fact]
    public void Two_panes_keep_their_own_shape_even_in_a_tall_window()
    {
        Assert.Equal(PreviewEndShape.TwoPane, StoreLayout.EndShapeOf(twoPane: true, popupSheets: false, 867, 1000));
    }

    [Theory]
    [InlineData(844, 440)] // the board: 440 of 844
    [InlineData(640, 333.649)] // 360 x 640: the board's share still leaves 300 below
    [InlineData(560, 260)] // lower part first: the picture gives way
    [InlineData(300, 120)] // never under the floor
    [InlineData(0, 120)]
    public void The_pages_picture_gives_way_to_the_words_and_buttons(double height, double expected)
    {
        Assert.Equal(expected, StoreLayout.EndPageImageHeight(height), 3);
    }
}
