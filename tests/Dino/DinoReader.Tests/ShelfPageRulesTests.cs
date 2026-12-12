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
