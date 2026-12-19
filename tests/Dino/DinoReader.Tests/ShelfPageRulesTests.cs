using DinoReader.Core;

namespace DinoReader.Tests;

public class ShelfPageRulesTests
{
    [Theory]
    [InlineData(CornerTab.Store, ContentHeaderTitle.Store)]
    [InlineData(CornerTab.Settings, ContentHeaderTitle.Settings)]
    [InlineData(CornerTab.Books, ContentHeaderTitle.Books)]
    public void The_header_names_the_open_tab(CornerTab tab, ContentHeaderTitle expected) =>
        Assert.Equal(expected, ShelfPageRules.HeaderTitleOf(tab));

    [Fact]
    public void The_shelf_is_free_only_when_nothing_is_open_over_it()
    {
        Assert.True(ShelfPageRules.FreeForSwap(false, false, false, 0, true, true, false));
        Assert.False(ShelfPageRules.FreeForSwap(true, false, false, 0, true, true, false));
        Assert.False(ShelfPageRules.FreeForSwap(false, true, false, 0, true, true, false));
        Assert.False(ShelfPageRules.FreeForSwap(false, false, true, 0, true, true, false));
        Assert.False(ShelfPageRules.FreeForSwap(false, false, false, 1, true, true, false));
        Assert.False(ShelfPageRules.FreeForSwap(false, false, false, 0, false, true, false));
        Assert.False(ShelfPageRules.FreeForSwap(false, false, false, 0, true, listVisible: false, sheetActionRunning: false)); // the Store or Settings tab hides the list
        Assert.False(ShelfPageRules.FreeForSwap(false, false, false, 0, true, listVisible: true, sheetActionRunning: true)); // a sheet row hid the sheet and its action has not ended
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    public void A_staged_text_is_applied_only_when_pending_and_free(bool pending, bool free, bool expected) =>
        Assert.Equal(expected, ShelfPageRules.ShouldApplyPendingStaged(pending, free));

    // Slice 648 D item 1: under a bar the header row steps aside only for a Store sub page (All books, a book page, the Plus page); the Settings and Playlists sub pages keep it, a rail keeps its name row.
    [Theory]
    [InlineData(false, CornerTab.Store, true, false)]
    [InlineData(false, CornerTab.Store, false, true)]
    [InlineData(false, CornerTab.Books, true, true)] // the flag is the Store view's; on another tab the header is back
    [InlineData(false, CornerTab.Settings, true, true)]
    [InlineData(false, CornerTab.Playlists, true, true)]
    [InlineData(true, CornerTab.Store, true, true)]
    [InlineData(true, CornerTab.Store, false, true)]
    public void The_bars_header_row_steps_aside_only_for_a_store_sub_page(bool rail, CornerTab tab, bool storeSubPageOpen, bool expected) =>
        Assert.Equal(expected, ShelfPageRules.BarHeaderShown(rail, tab, storeSubPageOpen));

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, true)]
    [InlineData(false, false, true)] // the header row is gone, so the content keeps clear of the status bar itself
    [InlineData(false, true, false)] // the header row carries the inset
    public void The_content_keeps_the_top_inset_beside_a_rail_or_once_the_header_row_is_gone(bool rail, bool headerShown, bool expected) =>
        Assert.Equal(expected, ShelfPageRules.ContentKeepsTopInset(rail, headerShown));

    [Theory]
    [InlineData(true, false, false, false, true)]
    [InlineData(true, true, false, false, false)]
    [InlineData(true, false, true, false, false)]
    [InlineData(true, false, false, true, false)]
    [InlineData(false, false, false, false, false)]
    public void The_rails_title_row_steps_aside_for_a_sub_page_of_any_tab(bool rail, bool settings, bool playlists, bool store, bool expected) =>
        Assert.Equal(expected, ShelfPageRules.RailTitleRowShown(rail, settings, playlists, store));

    [Theory]
    [InlineData(CornerTab.Books, false, true)]
    [InlineData(CornerTab.Store, false, false)]
    [InlineData(CornerTab.Store, true, true)] // the cream sub page fills the top: no sand band above it
    [InlineData(CornerTab.Settings, true, false)]
    public void The_content_is_cream_on_books_and_under_a_store_sub_page(CornerTab tab, bool storeSubPageOpen, bool expected) =>
        Assert.Equal(expected, ShelfPageRules.ContentIsCream(tab, storeSubPageOpen));

    [Theory]
    [InlineData(DinoKeyAction.ReorderCancel, ReorderKeyRoute.Cancel)]
    [InlineData(DinoKeyAction.ReorderDone, ReorderKeyRoute.Done)]
    [InlineData(DinoKeyAction.Back, ReorderKeyRoute.Layer)]
    public void A_key_in_the_reorder_layer_is_routed(DinoKeyAction action, ReorderKeyRoute expected) =>
        Assert.Equal(expected, ShelfReorderRules.RouteOf(action));

    [Theory]
    [InlineData(true, true, ReorderShapeKind.Desktop)]
    [InlineData(true, false, ReorderShapeKind.Desktop)]
    [InlineData(false, true, ReorderShapeKind.Shelf)]
    [InlineData(false, false, ReorderShapeKind.Phone)]
    public void The_reorder_layer_takes_desktop_first_then_shelf_then_phone(bool desktop, bool shelf, ReorderShapeKind expected) =>
        Assert.Equal(expected, ShelfReorderRules.ShapeOf(desktop, shelf));
}
