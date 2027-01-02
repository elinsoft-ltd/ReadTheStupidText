using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 830 part A, batch 5: the high review's F1 to F3 and the bottom bar (F4).
public class Slice830ReviewFixTests
{
    private static readonly CornerLayout.TipKey Key = new(700, 40, false);

    [Fact]
    public void F1_a_tip_found_cut_is_forgotten_when_the_lock_or_a_row_height_changes()
    {
        Assert.Equal(Key, CornerLayout.CutAfter(Key, lockChanged: false, rowHeightChanged: false));
        Assert.Null(CornerLayout.CutAfter(Key, lockChanged: true, rowHeightChanged: false));
        Assert.Null(CornerLayout.CutAfter(Key, lockChanged: false, rowHeightChanged: true));
        Assert.Null(CornerLayout.CutAfter(null, lockChanged: true, rowHeightChanged: true));
        Assert.True(CornerLayout.TipShown(true, CornerLayout.CutAfter(Key, true, false), Key)); // forgotten: asked again, shown
    }

    [Theory]
    [InlineData(1.0, 1.0, false)]
    [InlineData(1.0, 1.005, false)]
    [InlineData(1.0, 1.3, true)]
    [InlineData(1.2, 1.3, true)]
    [InlineData(1.3, 1.0, true)]
    public void F2_a_text_size_change_inside_one_line_band_reconfigures_the_titles(double configured, double now, bool moved) =>
        Assert.Equal(moved, ShelfTitleRules.TextScaleMoved(configured, now));

    [Fact]
    public void F2_100_and_130_percent_share_a_line_band_yet_count_as_moved()
    {
        Assert.Equal(ShelfTitleRules.ExtraTitleLines(1.0), ShelfTitleRules.ExtraTitleLines(1.3));
        Assert.True(ShelfTitleRules.TextScaleMoved(1.0, 1.3));
    }

    [Theory]
    [InlineData("おやすみなさい ことり", "")]
    [InlineData("小鸟晚安", "")]
    [InlineData("カタカナのえほん", "")]
    [InlineData("Goodnight Moon", "Goodnight")]
    [InlineData("잘 자요 달님", "자요")]
    [InlineData("Ein Gutenachtlied", "Gutenachtlied")]
    public void F3_text_that_wraps_between_characters_has_no_whole_word_to_keep(string title, string expected) =>
        Assert.Equal(expected, ShelfTitleRules.WordToKeepWhole(title));

    [Fact]
    public void F4_names_that_fit_keep_their_size()
    {
        Assert.Equal(11.5, LabelFit.BarSize(11.5, [40, 42, 38, 30, 36], [80, 80, 80, 80, 80]));
    }

    [Fact]
    public void F4_all_names_take_the_same_smaller_size_and_keep_a_gap()
    {
        double[] naturals = [50, 64, 60, 48, 56]; // at 11.5
        double[] rooms = [66, 66, 66, 66, 66];
        double size = LabelFit.BarSize(11.5, naturals, rooms);
        Assert.True(size < 11.5);
        for (int i = 0; i < naturals.Length; i++)
        {
            Assert.True(naturals[i] * size / 11.5 <= rooms[i] - LabelFit.BarGap, $"name {i} keeps its gap");
        }
    }

    [Fact]
    public void F4_a_name_that_only_fits_without_the_gap_still_shrinks()
    {
        Assert.True(LabelFit.BarSize(11.5, [64], [66]) < 11.5);
        Assert.Equal(11.5, LabelFit.BarSize(11.5, [60], [66]));
    }

    [Fact]
    public void F4_an_unmeasured_name_asks_for_nothing()
    {
        Assert.Equal(11.5, LabelFit.BarSize(11.5, [0, 30], [0, 80]));
        Assert.Equal(11.5, LabelFit.BarSize(11.5, [], []));
    }
}
