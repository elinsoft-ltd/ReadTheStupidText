using System.Globalization;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 753: the rule behind the Debug hook shelf-columns. Numbers are dp: a 360 dp wide phone, two columns of 160 dp, a 6 dp gap (the S21 at 3 px per dp).</summary>
public class ShelfColumnsCheckTests
{
    private const double Gap = 6;
    private const double Width = 160;
    private const double Height = 200;
    private const double Row = 212;

    private static CoverFrame Cover(double left, int row, double width = Width) => new(left, 10 + (row * Row), width, Height);

    private static List<CoverFrame> Grid(int rows, int covers, double firstLeft = 14, double gap = Gap)
    {
        List<CoverFrame> frames = [];
        for (int i = 0; i < covers; i++)
        {
            frames.Add(Cover(firstLeft + ((i % 2) * (Width + gap)), i / 2));
        }

        return frames;
    }

    [Fact]
    public void A_full_grid_is_in_line()
    {
        Assert.Null(ShelfColumnsCheck.Judge(Grid(3, 6), Gap, 2, false));
    }

    [Fact]
    public void A_last_row_that_is_not_full_holds_the_first_column()
    {
        Assert.Null(ShelfColumnsCheck.Judge(Grid(3, 5), Gap, 2, false));
    }

    [Fact]
    public void A_last_row_that_is_not_full_in_right_to_left_holds_the_last_column()
    {
        List<CoverFrame> frames = Grid(3, 4);
        frames.Add(Cover(14 + Width + Gap, 2));
        Assert.Null(ShelfColumnsCheck.Judge(frames, Gap, 2, true));
        Assert.Contains("column", ShelfColumnsCheck.Judge(frames, Gap, 2, false));
    }

    [Fact]
    public void One_row_only_is_not_enough()
    {
        string? problem = ShelfColumnsCheck.Judge(Grid(1, 2), Gap, 2, false);
        Assert.Equal("fewer than two rows (1, 2 covers)", problem);
    }

    [Fact]
    public void A_wrong_gap_is_named()
    {
        List<CoverFrame> frames = Grid(2, 4);
        frames[3] = Cover(14 + Width + 3, 1);
        string? problem = ShelfColumnsCheck.Judge(frames, Gap, 2, false);
        Assert.Equal("gap in row 2 is 3, wanted 6", problem);
    }

    [Fact]
    public void The_owners_shelf_fails_rows_two_and_three_start_six_dp_right_of_row_one()
    {
        // 1080 px wide at 3 px per dp: row 1 at x 42-522 and 540-1020, rows 2 and 3 at 60-540 and 540-1020.
        List<CoverFrame> frames = [Cover(14, 0), Cover(180, 0), Cover(20, 1), Cover(180, 1), Cover(20, 2), Cover(180, 2)];
        Assert.NotNull(ShelfColumnsCheck.Judge(frames, Gap, 2, false));
    }

    [Fact]
    public void A_whole_row_that_starts_six_dp_right_names_the_column()
    {
        List<CoverFrame> frames = [Cover(14, 0), Cover(180, 0), Cover(20, 1), Cover(186, 1), Cover(20, 2), Cover(186, 2)];
        Assert.Equal("column 1 left edges differ: 14 to 20", ShelfColumnsCheck.Judge(frames, Gap, 2, false));
    }

    [Fact]
    public void A_wrong_width_is_named()
    {
        List<CoverFrame> frames = Grid(2, 4);
        frames[2] = Cover(14, 1, 150);
        Assert.Equal("covers differ in width: 160 and 150", ShelfColumnsCheck.Judge(frames, Gap, 2, false));
    }

    [Fact]
    public void A_first_cover_of_width_zero_does_not_make_the_others_differ()
    {
        List<CoverFrame> frames = Grid(2, 4);
        frames[0] = Cover(14, 0, 0);
        string? problem = ShelfColumnsCheck.Judge(frames, Gap, 2, false);
        Assert.DoesNotContain("covers differ in width", problem ?? "");
    }

    [Fact]
    public void Too_many_covers_in_a_row_are_named()
    {
        List<CoverFrame> frames = [Cover(14, 0), Cover(180, 0), Cover(346, 0), Cover(14, 1)];
        Assert.Equal("row 1 holds 3 covers for 2 columns", ShelfColumnsCheck.Judge(frames, Gap, 2, false));
    }

    [Fact]
    public void An_edge_within_one_dp_is_the_same_edge()
    {
        List<CoverFrame> frames = Grid(2, 4);
        frames[2] = Cover(14.8, 1);
        frames[3] = Cover(180.8, 1);
        Assert.Null(ShelfColumnsCheck.Judge(frames, Gap, 2, false));
    }

    [Fact]
    public void Describe_writes_dots_in_any_culture()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("14.5,10,160,200;180,10,160,200", ShelfColumnsCheck.Describe([new CoverFrame(14.5, 10, 160, 200), new CoverFrame(180, 10, 160, 200)]));
            Assert.Equal("covers differ in width: 160.5 and 150", ShelfColumnsCheck.Judge([Cover(14, 0, 160.5), Cover(180, 0, 150), Cover(14, 1), Cover(180, 1)], Gap, 2, false));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void Same_frames_need_the_same_count_and_numbers_within_half_a_dp()
    {
        Assert.True(ShelfColumnsCheck.SameFrames(Grid(2, 4), Grid(2, 4)));
        Assert.True(ShelfColumnsCheck.SameFrames([Cover(14, 0)], [Cover(14.4, 0)]));
        Assert.False(ShelfColumnsCheck.SameFrames([Cover(14, 0)], [Cover(15, 0)]));
        Assert.False(ShelfColumnsCheck.SameFrames(Grid(2, 4), Grid(2, 3)));
    }

    [Fact]
    public void A_short_screen_needs_more_rows_and_a_scrolled_read_adds_them()
    {
        List<CoverFrame> first = [Cover(14, 0), Cover(180, 0)];
        Assert.True(ShelfColumnsCheck.NeedsMoreRows(first));

        // Scrolled down by one row (212 dp): the second read sees row 1 at the top and row 2 below it.
        List<CoverFrame> second = [new(14, 10, Width, Height), new(180, 10, Width, Height), new(14, 10 + Row, Width, Height), new(180, 10 + Row, Width, Height)];
        IReadOnlyList<CoverFrame> all = ShelfColumnsCheck.Combine(first, second, Row);

        Assert.Equal(6, all.Count);
        Assert.False(ShelfColumnsCheck.NeedsMoreRows(all));
        Assert.Null(ShelfColumnsCheck.Judge(all, Gap, 2, false));
    }

    [Fact]
    public void Combine_keeps_a_cover_seen_in_both_reads_once()
    {
        List<CoverFrame> first = [Cover(14, 0), Cover(180, 0), Cover(14, 1), Cover(180, 1)];
        Assert.Equal(4, ShelfColumnsCheck.Combine(first, [Cover(14, 0)], 0).Count);
        Assert.Equal(4, ShelfColumnsCheck.Combine(first, [new(14, 10 + Row, Width, Height)], -Row).Count);
    }

    [Fact]
    public void Combine_corrects_an_upward_scroll_and_still_finds_a_wrong_edge()
    {
        List<CoverFrame> first = [Cover(14, 1), Cover(180, 1)];
        // Scrolled up by one row (-212): the list moved down, so the second read shows row 0 at top 222 and row 1 at 434; corrected they are at 10 and 222.
        List<CoverFrame> second = [new(20, 10 + Row, Width, Height), new(186, 10 + Row, Width, Height), new(14, 10 + (2 * Row), Width, Height), new(180, 10 + (2 * Row), Width, Height)];
        IReadOnlyList<CoverFrame> all = ShelfColumnsCheck.Combine(first, second, -Row);

        Assert.Equal(4, all.Count);
        Assert.Equal(10, all.Min(f => f.Top));
        Assert.Equal("column 1 left edges differ: 14 to 20", ShelfColumnsCheck.Judge(all, Gap, 2, false));
    }
}
