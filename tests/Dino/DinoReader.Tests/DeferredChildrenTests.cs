using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 672 item 2: a Store page taken out of the tree until first shown goes back at its first place.
public class DeferredChildrenTests
{
    private static readonly object A = new(), B = new(), C = new(), D = new(), Extra = new();

    [Fact]
    public void Goes_before_the_first_later_child()
    {
        Assert.Equal(1, DeferredChildren.InsertIndex([A, B, C, D], [A, C, D], B));
    }

    [Fact]
    public void Goes_last_when_nothing_later_is_left()
    {
        Assert.Equal(2, DeferredChildren.InsertIndex([A, B, C, D], [A, B], D));
    }

    [Fact]
    public void Goes_first_when_all_others_come_after()
    {
        Assert.Equal(0, DeferredChildren.InsertIndex([A, B, C], [B, C], A));
    }

    [Fact]
    public void A_later_added_child_does_not_move_it()
    {
        Assert.Equal(2, DeferredChildren.InsertIndex([A, B, C, D], [A, Extra, C, D], B));
    }

    [Fact]
    public void Two_deferred_children_keep_their_order_in_either_return_order()
    {
        object[] original = [A, B, C, D];
        List<object> current = [A, D];
        current.Insert(DeferredChildren.InsertIndex(original, current, C), C);
        current.Insert(DeferredChildren.InsertIndex(original, current, B), B);
        Assert.Equal(original, current);
    }

    [Fact]
    public void A_page_lands_after_the_wait_overlay_added_before_the_pinned_message_and_before_it()
    {
        // StoreRoot: pane line, [page], result message. The constructor then inserts the wait overlay before the message (Slice 672 R3).
        object paneLine = new(), page = new(), result = new(), overlay = new();
        Assert.Equal(2, DeferredChildren.InsertIndex([paneLine, page, result], [paneLine, overlay, result], page));
    }

    [Fact]
    public void A_page_added_on_top_stays_over_a_page_put_back_later_and_under_the_wait_overlay_and_the_message()
    {
        object bookPage = new(), plusPage = new(), paneLine = new(), result = new(), overlay = new(), thanks = new();
        List<object> original = [bookPage, plusPage, paneLine, result];
        List<object> current = [bookPage, paneLine, overlay, result]; // the Plus page is still out
        current.Insert(DeferredChildren.AddOnTop(original, current, thanks, overlay, result), thanks);
        Assert.Equal([bookPage, paneLine, thanks, overlay, result], current);

        current.Insert(DeferredChildren.InsertIndex(original, current, plusPage), plusPage);
        Assert.Equal([bookPage, plusPage, paneLine, thanks, overlay, result], current);
    }
}
