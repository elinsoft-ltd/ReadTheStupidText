using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 830 part B and Slice 836: the grown-ups' lock at a large text size, in a tall window and on a phone held sideways.</summary>
public sealed class GateLargeTextLayoutTests
{
    [Theory]
    [InlineData(0.5, 1)]
    [InlineData(1, 1)]
    [InlineData(1.3, 1.3)]
    [InlineData(2.25, OnboardingLayout.GateCardMaxGrowth)]
    public void Growth_follows_the_text_scale_up_to_the_cap(double scale, double expected) =>
        Assert.Equal(expected, OnboardingLayout.GrowthFor(scale), 5);

    [Fact]
    public void Card_is_normal_width_at_normal_text()
    {
        Assert.Equal(OnboardingLayout.GateCardWidth, OnboardingLayout.Gate(1100, 760).CardWidth);
        Assert.Equal(OnboardingLayout.GateCardWidth, OnboardingLayout.Gate(1100, 760, 1).CardWidth);
    }

    [Fact]
    public void Card_grows_at_large_text_but_never_past_the_window()
    {
        GateShape wide = OnboardingLayout.Gate(1400, 900, 2.25);
        Assert.Equal(OnboardingLayout.GateCardWidth * OnboardingLayout.GateCardMaxGrowth, wide.CardWidth, 5);

        GateShape narrow = OnboardingLayout.Gate(640, 900, 2.25);
        Assert.Equal(640 - (2 * OnboardingLayout.GateCardMargin), narrow.CardWidth, 5);
    }

    [Fact]
    public void Short_card_grows_too_and_keeps_the_window_margin()
    {
        GateShape shape = OnboardingLayout.Gate(852, 393, 2);
        Assert.True(shape.Short);
        Assert.Equal(OnboardingLayout.GateShortCardWidth * OnboardingLayout.GateCardMaxGrowth, shape.CardWidth, 5);
        Assert.Equal(400 - (2 * OnboardingLayout.GateCardMargin), OnboardingLayout.Gate(400, 393, 2).CardWidth, 5);
    }

    [Fact]
    public void The_sheet_has_no_card_width()
    {
        Assert.Equal(0, OnboardingLayout.Gate(360, 800, 2).CardWidth);
    }

    [Theory]
    [InlineData(900, 852)]
    [InlineData(393, 345)]
    [InlineData(10, 0)]
    public void Card_height_is_bounded_by_the_window_less_its_margins(double window, double expected) =>
        Assert.Equal(expected, GateLayout.CardMaxHeight(window), 5);

    [Fact]
    public void A_sideways_phone_needs_scroll_when_the_content_is_taller()
    {
        Assert.True(GateLayout.NeedsScroll(400, 393));
        Assert.False(GateLayout.NeedsScroll(300, 393));
    }

    [Theory]
    [InlineData(393)]
    [InlineData(360)]
    [InlineData(300)]
    [InlineData(200)]
    public void Sideways_pad_and_way_back_fit_the_card_or_the_keys_sit_at_the_floor(double windowHeight)
    {
        double key = GateLayout.ShortKeyHeightFor(windowHeight);
        Assert.InRange(key, GateLayout.ShortKeyHeightFloor, GateLayout.ShortKeyHeight);
        double content = (GateLayout.PadRows * key) + ((GateLayout.PadRows - 1) * GateLayout.ShortKeyGap) + GateLayout.ShortCardChrome;
        Assert.True(content <= GateLayout.CardMaxHeight(windowHeight) || key == GateLayout.ShortKeyHeightFloor);
    }

    [Fact]
    public void Insets_and_large_text_make_the_keys_smaller()
    {
        double plain = GateLayout.ShortKeyHeightFor(400);
        Assert.True(GateLayout.ShortKeyHeightFor(400, 24) <= plain);
        Assert.True(GateLayout.ShortKeyHeightFor(400, 0, 2) <= plain);
        Assert.Equal(GateLayout.ShortKeyHeightFloor, GateLayout.ShortKeyHeightFor(360, 24, 2));
    }

    [Fact]
    public void Tall_sideways_window_keeps_full_keys() => Assert.Equal(GateLayout.ShortKeyHeight, GateLayout.ShortKeyHeightFor(540));

    private const double BackHeight = 44;

    [Theory]
    [InlineData(320)]
    [InlineData(360)]
    [InlineData(384)]
    public void Sideways_pad_column_fits_the_card_without_scrolling(double windowHeight)
    {
        double key = GateLayout.ShortKeyHeightFor(windowHeight);
        double pad = (GateLayout.PadRows * key) + ((GateLayout.PadRows - 1) * GateLayout.ShortKeyGap) + GateLayout.ShortCardChrome;
        Assert.True(pad <= GateLayout.CardMaxHeight(windowHeight));
    }

    [Theory]
    [InlineData(320, true)]
    [InlineData(360, true)]
    [InlineData(384, true)]
    [InlineData(320, false)]
    [InlineData(360, false)]
    [InlineData(384, false)]
    public void Sideways_words_column_keeps_Back_whole_at_normal_text(double windowHeight, bool question)
    {
        double words = GateLayout.ShortFrame + GateLayout.ShortHeadHeight + (question ? GateLayout.ShortFieldBlock : 0) + GateLayout.ShortFootGap + BackHeight;
        Assert.True(words <= GateLayout.CardMaxHeight(windowHeight));
        Assert.True(GateLayout.ShortFootRoom(windowHeight, question) >= BackHeight || words > GateLayout.CardMaxHeight(windowHeight));
    }

    [Fact]
    public void Foot_room_never_drops_below_the_floor_and_shrinks_with_text_and_insets()
    {
        Assert.Equal(GateLayout.ShortFootFloor, GateLayout.ShortFootRoom(200, true, 24, 2));
        double plain = GateLayout.ShortFootRoom(400, false);
        Assert.True(GateLayout.ShortFootRoom(400, false, 24) <= plain);
        Assert.True(GateLayout.ShortFootRoom(400, false, 0, 2) <= plain);
        Assert.True(GateLayout.ShortFootRoom(400, true) <= plain);
    }

    [Fact]
    public void Foot_room_follows_the_measured_words_when_they_wrap_taller()
    {
        double estimated = GateLayout.ShortFootRoom(360, false);
        double wrapped = GateLayout.ShortFootRoomFor(360, GateLayout.ShortWordsHeight(GateLayout.ShortHeadHeight + 30, -1));
        Assert.True(wrapped < estimated);
        Assert.Equal(estimated, GateLayout.ShortFootRoomFor(360, GateLayout.ShortWordsHeight(GateLayout.ShortHeadHeight, -1)));
        Assert.Equal(GateLayout.ShortFootFloor, GateLayout.ShortFootRoomFor(320, 400));
    }

    [Fact]
    public void Words_height_counts_the_field_and_its_gap_only_when_there_is_one()
    {
        Assert.Equal(80, GateLayout.ShortWordsHeight(80, -1));
        Assert.Equal(80 + 62 + GateLayout.ShortFootGap, GateLayout.ShortWordsHeight(80, 62));
        Assert.Equal(0, GateLayout.ShortWordsHeight(-5, -1));
    }

    [Fact]
    public void Foot_room_shrinks_when_only_the_window_height_shrinks()
    {
        Assert.True(GateLayout.ShortFootRoom(330, false) < GateLayout.ShortFootRoom(400, false));
    }

    [Theory]
    [InlineData(800, 360, true)]
    [InlineData(740, 320, true)]
    [InlineData(360, 800, false)]
    [InlineData(1100, 760, false)]
    [InlineData(0, 0, false)]
    public void Passcode_page_is_sideways_only_on_a_short_wide_window(double width, double height, bool expected)
    {
        Assert.Equal(expected, GateLayout.PasscodeSideways(width, height));
        Assert.Equal(expected ? GateLayout.PasscodeSidewaysKeyHeight : GateLayout.KeyHeight, GateLayout.PasscodeKeyHeight(expected));
    }

    [Fact]
    public void Sideways_passcode_pad_fits_a_short_window_with_the_dots()
    {
        double pad = (GateLayout.PadRows * GateLayout.PasscodeSidewaysKeyHeight) + ((GateLayout.PadRows - 1) * GateLayout.KeyGap);
        Assert.True(pad + 20 + 22 + 48 <= 360);
    }

    [Fact]
    public void Farsi_words_get_smaller_not_cut_at_large_text()
    {
        double room = GateLayout.KeyRoom(OnboardingLayout.Gate(1100, 760, 2.25), 1100, GateLayout.PadColumns, GateLayout.KeyGap);
        double size = GateLayout.LineSize("\u062d\u0630\u0641 \u06a9\u0631\u062f\u0646", GateLayout.DeleteSize, room, 2.25);
        Assert.InRange(size, 1, GateLayout.DeleteSize);
    }
}
