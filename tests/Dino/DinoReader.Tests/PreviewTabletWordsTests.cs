using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 648 F2: the free preview's 24 px words on a tablet (PadPreview) and the tablet Store header without the Dino icon (PadMain).</summary>
public class PreviewTabletWordsTests
{
    [Theory]
    [InlineData(800, 1280, false, true)]
    [InlineData(1280, 800, false, true)]
    [InlineData(393, 852, false, false)]
    [InlineData(852, 393, false, false)]
    [InlineData(1280, 800, true, false)]
    public void Only_a_tablet_window_off_Windows_takes_the_preview_words(double w, double h, bool windows, bool expected) =>
        Assert.Equal(expected, ReadingLayoutRules.PreviewTabletWords(w, h, windows, FoldScreen.None));

    [Theory]
    [InlineData(867, 613)]
    [InlineData(613, 867)]
    public void A_fold_out_phones_inner_screen_keeps_the_normal_preview(double w, double h) =>
        Assert.False(ReadingLayoutRules.PreviewTabletWords(w, h, false, new FoldScreen(FoldDevice.Fold8, true)));

    [Fact]
    public void The_preview_words_follow_the_stores_shape_decision() =>
        Assert.Equal(StoreLayout.ShapeOf(1280, 800, false, FoldScreen.None) == StoreShape.Tablet, ReadingLayoutRules.PreviewTabletWords(1280, 800, false, FoldScreen.None));

    [Theory]
    [InlineData(800, 1280, ReadingMode.PictureAndText, ReadingLayout.Upright)]
    [InlineData(1280, 800, ReadingMode.PictureAndText, ReadingLayout.Upright)]
    [InlineData(800, 1280, ReadingMode.Text, ReadingLayout.Upright)]
    [InlineData(1280, 800, ReadingMode.Text, ReadingLayout.TextRow)]
    [InlineData(1280, 800, ReadingMode.PictureOnly, ReadingLayout.PictureSide)]
    public void The_tablet_preview_uses_the_phones_box_over_the_picture(double w, double h, ReadingMode mode, ReadingLayout expected) =>
        Assert.Equal(expected, ReadingLayoutRules.ForPreview(w, h, mode, true, tabletWords: true));

    [Theory]
    [InlineData(800, 1280, ReadingMode.PictureAndText)]
    [InlineData(1280, 800, ReadingMode.PictureAndText)]
    [InlineData(800, 1280, ReadingMode.Text)]
    [InlineData(393, 852, ReadingMode.PictureAndText)]
    public void Without_tablet_words_the_preview_is_the_normal_reading_layout(double w, double h, ReadingMode mode) =>
        Assert.Equal(ReadingLayoutRules.For(w, h, mode, true), ReadingLayoutRules.ForPreview(w, h, mode, true, tabletWords: false));

    [Fact]
    public void The_preview_words_are_the_board_numbers()
    {
        Assert.Equal(24, ReadingLayoutRules.PreviewWordsSize);
        Assert.Equal(1.55, ReadingLayoutRules.PreviewWordsLineHeight);
        Assert.Equal(0.95f, ReadingLayoutRules.PreviewWordsAlpha);
    }

    [Theory]
    [InlineData(false, false, CornerTab.Store, true)]
    [InlineData(false, true, CornerTab.Store, false)]
    [InlineData(false, true, CornerTab.Books, true)]
    [InlineData(false, false, CornerTab.Settings, false)]
    [InlineData(true, false, CornerTab.Store, true)]
    public void The_tablet_store_header_has_no_icon(bool rail, bool tabletBar, CornerTab tab, bool expected) =>
        Assert.Equal(expected, CornerLayout.HeaderShowsIcon(rail, tabletBar, tab));
}
