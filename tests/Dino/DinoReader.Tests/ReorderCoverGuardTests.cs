using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 788: a cover the Windows system drag hid is shown again however the drag ends, and the three reorder counts plus reorder_cover_restored are sent from the view (read from source: the view is MAUI).</summary>
public sealed class ReorderCoverGuardTests
{
    private const string View = "src/Dino/DinoReader.App/ShelfReorderView.cs";
    private const string Usage = "src/Dino/DinoReader.App/UiUsage.cs";

    // The view before the fix: the cover is hidden by the delayed hide and shown only by a normal end.
    private sealed class OldView
    {
        public bool CoverHidden;
        private bool _dragging;

        public void Lift() => _dragging = true;

        public void DelayedHide()
        {
            if (_dragging)
            {
                CoverHidden = true;
            }
        }

        public void NormalEnd()
        {
            _dragging = false;
            CoverHidden = false;
        }
    }

    [Fact]
    public void Without_the_guard_a_drag_whose_both_end_events_never_come_leaves_the_cover_hidden()
    {
        var old = new OldView();
        old.Lift();
        old.DelayedHide(); // neither Drop nor DropCompleted follows
        Assert.True(old.CoverHidden);

        var guard = new ShelfCoverGuard();
        CoverLift lift = guard.Lift("a", 0);
        Assert.True(guard.ShouldHide(lift.Serial));
        Assert.Equal("a", guard.HiddenId);
        Assert.Equal("a", guard.Abandon()); // the mode closes, or the next lift, or the drag went quiet
        Assert.Null(guard.HiddenId);
        Assert.Equal(1, guard.Restored);
    }

    [Fact]
    public void A_normal_end_shows_the_cover_and_is_not_counted_and_late_or_doubled_ends_do_nothing()
    {
        var guard = new ShelfCoverGuard();
        guard.ShouldHide(guard.Lift("a", 0).Serial);
        Assert.Equal("a", guard.End());
        Assert.Null(guard.End()); // DropCompleted after Drop
        Assert.Null(guard.Abandon()); // a late abandon after a normal end
        Assert.Equal(0, guard.Restored);
        Assert.Null(guard.Active);
    }

    [Fact]
    public void The_delayed_hide_never_hides_after_the_drag_ended_also_when_the_same_book_is_lifted_again()
    {
        var guard = new ShelfCoverGuard();
        int first = guard.Lift("a", 0).Serial;
        guard.End();
        Assert.False(guard.ShouldHide(first)); // the drag ended before the 100 ms passed

        int second = guard.Lift("a", 10).Serial;
        Assert.False(guard.ShouldHide(first)); // the first drag's timer fires during the second drag of the same book
        Assert.True(guard.ShouldHide(second));
    }

    [Fact]
    public void The_next_lift_returns_the_earlier_hidden_cover_once_and_counts_it()
    {
        var guard = new ShelfCoverGuard();
        guard.ShouldHide(guard.Lift("a", 0).Serial);
        CoverLift next = guard.Lift("b", 50);
        Assert.Equal("a", next.RestoreId);
        Assert.Equal(1, guard.Restored);
        Assert.Equal("b", guard.Active);
        Assert.Null(guard.Lift("c", 60).RestoreId); // b was never hidden yet: nothing to show again, nothing counted
        Assert.Equal(1, guard.Restored);
    }

    [Fact]
    public void A_live_drag_is_never_lost_while_the_pointer_is_down_or_it_still_sends_signs_of_life()
    {
        var guard = new ShelfCoverGuard();
        guard.ShouldHide(guard.Lift("a", 0).Serial);
        Assert.False(guard.IsLost(10_000, pointerDown: true)); // Windows stops pointer events during a system drag; the button is still down
        Assert.False(guard.IsLost(ShelfCoverGuard.QuietMilliseconds - 1, pointerDown: false));
        Assert.True(guard.IsLost(ShelfCoverGuard.QuietMilliseconds, pointerDown: false));
        guard.NoteActivity(2_000); // a drag-over
        Assert.False(guard.IsLost(2_000 + ShelfCoverGuard.QuietMilliseconds - 1, pointerDown: false));
        guard.End();
        Assert.False(guard.IsLost(99_000, pointerDown: false)); // no drag, nothing lost
    }

    [Fact]
    public void An_abandoned_drag_ends_as_a_cancelled_one_and_the_order_is_never_half_applied()
    {
        string[] before = ["a", "b", "c"];
        string[] moved = ["b", "c", "a"];
        var session = new ShelfDragSession();
        session.Begin(before);
        ShelfDragOutcome outcome = session.Completed(moved, 1_000); // what AbandonDrag asks
        Assert.Equal(before, outcome.Order);
        Assert.True(outcome.EndVisual);
        Assert.Equal(ShelfDragOutcome.None, session.Completed(moved, 1_100)); // a doubled end
    }

    [Fact]
    public void Every_way_out_of_the_view_shows_the_cover_and_the_hide_asks_the_guard()
    {
        string source = SourceText.Read(View);

        Assert.Contains("RestoreHiddenCover();", SourceText.BodyOf(source, "Close")); // the mode closing: Done, Cancel, an auto-lock
        Assert.Contains("RestoreHiddenCover();", SourceText.BodyOf(source, "StartDrag")); // the next lift
        Assert.Contains("AbandonDrag();", SourceText.BodyOf(source, "StopFrames")); // the gallery left the screen
        Assert.Contains("_cover.IsLost(", SourceText.BodyOf(source, "StartCoverWatch")); // the pointer released with no end event
        Assert.Contains("_cover.ShouldHide(lift.Serial)", SourceText.BodyOf(source, "StartDrag"));
        Assert.Contains("_cover.End();", SourceText.BodyOf(source, "EndDrag"));
        Assert.Contains("UiUsage.ReorderCoverRestored();", SourceText.BodyOf(source, "RestoreHiddenCover"));
        Assert.DoesNotContain("ReorderCoverRestored", SourceText.BodyOf(source, "EndDrag")); // a normal end is never counted
        Assert.DoesNotContain("Opacity = 0", SourceText.BodyOf(source, "PanBegin")); // Android and iOS never hide a cover
    }

    [Fact]
    public void The_reorder_counts_are_sent_by_the_view_and_by_the_ui_usage_class()
    {
        string view = SourceText.Read(View);
        Assert.Contains("BeginUsage(tiles);", SourceText.BodyOf(view, "Open"));
        Assert.Contains("UiUsage.ReorderEntered(tiles.Count);", SourceText.BodyOf(view, "BeginUsage"));
        Assert.Contains("UiUsage.ReorderMoved();", SourceText.BodyOf(view, "NoteMoved"));
        Assert.Contains("NoteMoved();", SourceText.BodyOf(view, "ApplyDragOutcome"));
        Assert.Contains("UiUsage.ReorderLeft(moved);", SourceText.BodyOf(view, "EndUsage"));
        Assert.Contains("EndUsage(saved);", SourceText.BodyOf(view, "Close"));

        string usage = SourceText.Read(Usage);
        Assert.Contains("Record(UsageEventName.ReorderEntered,", SourceText.BodyOf(usage, "ReorderEntered"));
        Assert.Contains("Record(UsageEventName.ReorderMoved,", SourceText.BodyOf(usage, "ReorderMoved"));
        Assert.Contains("Record(UsageEventName.ReorderLeft,", SourceText.BodyOf(usage, "ReorderLeft"));
        Assert.Contains("Record(UsageEventName.ReorderCoverRestored, string.Empty)", SourceText.BodyOf(usage, "ReorderCoverRestored"));
    }

    [Fact]
    public void A_visit_counts_one_moved_and_a_left_that_says_moved()
    {
        var visit = new ReorderUsageSession();
        visit.Open(["a", "b"]);
        Assert.True(visit.NoteOrder(["b", "a"]));
        Assert.False(visit.NoteOrder(["b", "a"]));
        Assert.True(visit.Close(["b", "a"], saved: true));
    }
}
