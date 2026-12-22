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
    [InlineData(867, 613)] // two panes (Slice 648 F3): the open book's own preview, not the tablet's words
    [InlineData(857, 643)]
    public void A_fold_out_phones_two_pane_inner_screen_keeps_the_normal_preview(double w, double h) =>
        Assert.False(ReadingLayoutRules.PreviewTabletWords(w, h, false, new FoldScreen(FoldDevice.Fold8, true)));

    [Theory]
    [InlineData(613, 867)] // Slice 648 F3, D1: an inner screen turned narrower than two panes is the tablet shape, so its preview follows it
    [InlineData(643, 857)]
    public void A_fold_out_phones_narrow_inner_screen_takes_the_tablet_preview(double w, double h) =>
        Assert.True(ReadingLayoutRules.PreviewTabletWords(w, h, false, new FoldScreen(FoldDevice.Fold8, true)));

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

    // Slice 648 F1 review 1 item 3: the split look only where picture and words are drawn side by side (content = window less the 210 rail).
    [Theory]
    [InlineData(900, 600, true, true)] // a wide Windows content column
    [InlineData(690, 900, true, false)] // 900x900 window: taller than wide, the phone's preview
    [InlineData(690, 1200, true, false)] // 900x1200
    [InlineData(500, 400, true, false)] // under 600: the phone's preview
    [InlineData(900, 600, false, false)] // not Windows
    public void The_split_preview_needs_the_sideways_picture_layout(double width, double height, bool windows, bool expected) =>
        Assert.Equal(expected, ReadingLayoutRules.PreviewSplitFor(width, height, windows, isPictureTextBook: true));

    [Fact]
    public void A_book_whose_pages_do_not_change_with_the_words_is_never_split()
    {
        Assert.False(ReadingLayoutRules.PreviewSplitFor(900, 600, windows: true, isPictureTextBook: false));
    }

    [Fact]
    public void The_split_preview_takes_no_saved_reading_mode()
    {
        // The rule has no mode argument: a saved Text mode still splits, and the layout it draws is the picture-over-words one.
        Assert.True(ReadingLayoutRules.PreviewSplitFor(900, 600, windows: true, isPictureTextBook: true));
        Assert.Equal(ReadingLayout.PictureOverlay, ReadingLayoutRules.ForPreview(900, 600, ReadingMode.PictureAndText, true, tabletWords: false));
        Assert.Equal(ReadingLayout.TextRow, ReadingLayoutRules.ForPreview(900, 600, ReadingMode.Text, true, tabletWords: false)); // what the saved mode alone would give, so the page must pass PictureAndText
    }

    // Slice 648 F1 review 1 item 7: the buttons take the details column up to the 420 cap, from its left edge.
    [Theory]
    [InlineData(1000, 40, 250, 16, 420)] // 694 of room, capped
    [InlineData(600, 40, 250, 16, 294)] // narrow: the column itself
    [InlineData(200, 40, 250, 16, 0)] // no room
    public void The_book_buttons_fill_the_details_column_up_to_the_cap(double grid, double sides, double cover, double gap, double expected) =>
        Assert.Equal(expected, StoreLayout.ButtonsColumnWidth(grid, sides, cover, gap, 420));

    [Theory]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    public void The_preview_rail_shows_only_while_the_corner_is_unlocked(bool built, bool unlocked, bool expected) =>
        Assert.Equal(expected, DinoKeyMap.PreviewRailShown(built, unlocked));

    [Theory]
    [InlineData(false, false, DinoScreen.Reading)]
    [InlineData(false, true, DinoScreen.ReadingBackCover)]
    [InlineData(true, false, DinoScreen.ReadingPreview)]
    [InlineData(true, true, DinoScreen.ReadingPreviewBackCover)]
    public void The_reading_screen_names_the_preview_on_its_back_cover_too(bool rail, bool backCover, DinoScreen expected) =>
        Assert.Equal(expected, DinoKeyMap.ReadingScreenOf(rail, backCover));

    [Fact]
    public void The_preview_back_cover_keeps_Space_and_the_rails_shortcuts()
    {
        Assert.Equal(DinoKeyMap.Resolve(DinoKey.Space, DinoScreen.ReadingBackCover, false, keyDown: true), DinoKeyMap.Resolve(DinoKey.Space, DinoScreen.ReadingPreviewBackCover, false, keyDown: true));
        Assert.Equal(DinoKeyAction.CornerStore, DinoKeyMap.ResolveShortcut(DinoKey.Digit3, DinoScreen.ReadingPreviewBackCover));
        Assert.Equal(DinoKeyAction.None, DinoKeyMap.ResolveShortcut(DinoKey.Digit3, DinoScreen.ReadingBackCover)); // a normal book's back cover has none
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
