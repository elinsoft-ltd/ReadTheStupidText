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
    [InlineData(400, 300, true)]
    [InlineData(300, 300, false)]
    [InlineData(300.5, 300, false)]
    [InlineData(301.5, 300, true)]
    [InlineData(500, 0, false)]
    public void The_one_scroll_view_scrolls_only_when_the_content_is_taller_than_its_room(double content, double room, bool expected) =>
        Assert.Equal(expected, GateLayout.Overflows(content, room));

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
    public void Farsi_words_get_smaller_not_cut_at_large_text()
    {
        double room = GateLayout.KeyRoom(OnboardingLayout.Gate(1100, 760, 2.25), 1100, GateLayout.PadColumns, GateLayout.KeyGap);
        double size = GateLayout.LineSize("\u062d\u0630\u0641 \u06a9\u0631\u062f\u0646", GateLayout.DeleteSize, room, 2.25);
        Assert.InRange(size, 1, GateLayout.DeleteSize);
    }

    [Fact]
    public void Two_words_side_by_side_stack_when_the_longest_word_does_not_fit_half_the_width_at_large_text()
    {
        string[] words = ["Passcode", "Fingerprint"];
        double room = 100; // half of a 360 dp phone less the button's padding and icon
        Assert.False(GateLayout.WordBreaks(words, 16, room, 1));
        Assert.True(GateLayout.WordBreaks(words, 16, room, 2));
    }

    [Fact]
    public void A_word_that_fits_never_asks_to_stack_and_a_space_lets_a_long_name_wrap()
    {
        Assert.False(GateLayout.WordBreaks(["Face ID", "Passcode"], 16, 200, 2));
        Assert.False(GateLayout.WordBreaks(["Phone passcode"], 16, 110, 1)); // two short words wrap between them, no word breaks
        Assert.False(GateLayout.WordBreaks(["Passcode"], 16, 0, 2)); // nothing measured yet
    }
}
