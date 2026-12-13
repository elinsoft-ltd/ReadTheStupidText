using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 628: the hit-test and slot maths with a scroll offset (a long shelf scrolled down: the book under the finger is the one shown there, and the drop spot is its slot), and source guards for "no tile is
/// selected or lifted on entering the reorder mode" and "a plain drag needs no select step" (the view is a MAUI type this test project does not build).
/// </summary>
public sealed class ReorderScrolledDropTests
{
    // 3 columns, tiles 100 dp high with a 20 dp gap (stride 120), the grid starting 10 dp down; tile 80 wide, 10 gap, 16 left (stride 90).
    private static readonly ShelfOrderGrid Grid = new(3, 80, 100, 10, 20, 16, 10);

    [Theory]
    [InlineData(0, 50, 0)] // top of the shelf, first row
    [InlineData(600, 50, 15)] // scrolled 600 dp: a finger 50 dp from the top of the visible part is on surface row 5 (y 650), slot 15
    [InlineData(600, 700, 30)] // 700 dp down the visible part is on surface y 1300: row 10, slot 30
    public void The_slot_under_a_finger_includes_the_scroll_offset(double scrollY, double viewportY, int expectedSlot)
    {
        int slot = Grid.SlotAt(20, ReorderPan.SurfaceY(viewportY, scrollY), 36); // 36 books, 12 rows, first column

        Assert.Equal(expectedSlot, slot);
    }

    [Fact]
    public void A_book_at_the_top_of_the_visible_part_is_hit_where_it_is_shown_not_at_the_bottom_of_the_shelf()
    {
        const double scrolled = 840; // row 7 starts at 10 + 7 * 120 = 850: it is the first row shown, 10 dp below the top edge
        int hit = Grid.SlotAt(20, ReorderPan.SurfaceY(40, scrolled), 36);
        int withoutOffset = Grid.SlotAt(20, 40, 36);

        Assert.Equal(21, hit); // row 7, first column
        Assert.Equal(0, withoutOffset); // the offset ignored picks the top of the shelf
    }

    [Fact]
    public void The_viewport_position_and_the_surface_position_convert_both_ways()
    {
        Assert.Equal(40, ReorderPan.ViewportY(ReorderPan.SurfaceY(40, 840), 840));
        Assert.Equal(880, ReorderPan.SurfaceY(40, 840));
    }

    [Fact]
    public void A_drag_that_began_on_a_scrolled_book_and_scrolls_on_keeps_the_finger_on_the_surface_row_it_is_over()
    {
        (double cx, double cy) = Grid.Origin(21); // the book dragged: row 7
        (double x, double y) = ReorderPan.FingerOnSurface(cx, cy, 20, 30, 0, -120, 0); // the finger moved up one row on screen, the shelf not scrolled
        Assert.Equal(18, Grid.SlotAt(x, y, 36)); // y 760: row 6

        (x, y) = ReorderPan.FingerOnSurface(cx, cy, 20, 30, 0, 0, 240); // the finger still, the shelf scrolled two rows under it
        Assert.Equal(27, Grid.SlotAt(x, y, 36));
    }

    [Fact]
    public void The_drop_spot_after_scrolling_is_clamped_to_the_last_book()
    {
        Assert.Equal(24, Grid.SlotAt(20, ReorderPan.SurfaceY(500, 5000), 26)); // 26 books = 9 rows: the last row's first column
    }

    [Fact]
    public void The_edge_band_is_measured_in_the_visible_part_so_a_scrolled_top_row_is_at_the_top_edge()
    {
        Assert.Equal(10, ReorderPan.ViewportY(850, 840));
    }

    [Fact]
    public void Entering_the_mode_lifts_no_book()
    {
        string view = Source("ShelfReorderView.cs");

        Assert.DoesNotMatch(@"public void Open\([^)]*liftedId", view);
        Assert.DoesNotContain("Lifted = tile.Story.Id", view);
        Assert.DoesNotContain("LiftedId", view);
    }

    [Fact]
    public void Every_entry_route_opens_the_mode_with_no_lifted_book()
    {
        string gallery = Source("GalleryPage.xaml.cs");

        Assert.DoesNotMatch(@"OpenReorder\([^)]", gallery);
        Assert.Matches(@"_reorder\.Open\(tiles, _reorderGeometry", gallery);
    }

    [Fact]
    public void A_plain_drag_needs_no_select_step_so_a_tile_has_no_tap_that_lifts()
    {
        string attach = BodyOf(Source("ShelfReorderView.cs"), "AttachGestures");

        Assert.DoesNotContain("TapGestureRecognizer", attach);
        Assert.DoesNotContain("Lift(", attach);
        Assert.Contains("ReorderTouchPan.Attach(", attach);
        Assert.Contains("DragGestureRecognizer", attach);
    }

    [Fact]
    public void The_touch_drag_reads_the_finger_on_the_surface_and_the_edge_band_from_that()
    {
        string update = BodyOf(Source("ShelfReorderView.cs"), "PanUpdate");

        Assert.Contains("CurrentFinger()", update);
        Assert.DoesNotContain("_scroll.ScrollY", update);
    }

    private static string Source(string file) => File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", file));

    private static string BodyOf(string source, string name)
    {
        Match start = Regex.Match(source, @"\b(void|bool)\s+" + name + @"\s*\(");
        if (!start.Success)
        {
            return string.Empty;
        }

        int open = source.IndexOf('{', start.Index);
        int depth = 0;
        for (int i = open; i < source.Length; i++)
        {
            depth += source[i] == '{' ? 1 : source[i] == '}' ? -1 : 0;
            if (depth == 0)
            {
                return source[start.Index..(i + 1)];
            }
        }

        return string.Empty;
    }

    private static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !Directory.Exists(Path.Combine(dir, "src", "Dino", "DinoReader.App")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return dir ?? throw new DirectoryNotFoundException("Repo root not found.");
    }
}
