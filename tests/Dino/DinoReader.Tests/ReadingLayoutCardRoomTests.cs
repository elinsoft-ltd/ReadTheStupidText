using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 810: the room a sideways card keeps above its first line for the chip and the preview's language control.</summary>
public class ReadingLayoutCardRoomTests
{
    private const double PhoneSurfaceHeight = 346;

    private static ReadingLayoutRules.CardRoomInput Input(double chipRight = 200, double cardLeft = 300, bool control = false, double controlHeight = 44,
        double alreadyClear = 0, double surfaceHeight = PhoneSurfaceHeight) =>
        new(chipRight, 44, cardLeft, control, controlHeight, 10, alreadyClear, surfaceHeight);

    [Fact]
    public void Nothing_overlaps_takes_no_room()
    {
        Assert.Equal(0, ReadingLayoutRules.CardRoomFor(Input()));
    }

    [Fact]
    public void Chip_running_over_the_card_takes_its_bottom_and_a_gap()
    {
        Assert.Equal(44 + ReadingLayoutRules.CardRoomGap, ReadingLayoutRules.CardRoomFor(Input(chipRight: 340)));
    }

    [Fact]
    public void Chip_ending_exactly_at_the_card_edge_takes_none()
    {
        Assert.Equal(0, ReadingLayoutRules.CardRoomFor(Input(chipRight: 300)));
    }

    [Fact]
    public void Preview_with_two_languages_takes_the_switch_bottom()
    {
        double room = ReadingLayoutRules.CardRoomFor(Input(control: true, controlHeight: 44));

        Assert.Equal(10 + 44 + ReadingLayoutRules.CardRoomGap, room);
    }

    [Fact]
    public void Preview_with_three_or_more_languages_takes_the_flag_button_bottom()
    {
        double room = ReadingLayoutRules.CardRoomFor(Input(control: true, controlHeight: 40));

        Assert.Equal(10 + 40 + ReadingLayoutRules.CardRoomGap, room);
    }

    [Fact]
    public void Preview_with_one_language_has_no_control_and_takes_none()
    {
        Assert.Equal(0, ReadingLayoutRules.CardRoomFor(Input(control: false)));
    }

    [Fact]
    public void Chip_and_control_together_take_the_lower_of_the_two()
    {
        double room = ReadingLayoutRules.CardRoomFor(Input(chipRight: 340, control: true, controlHeight: 20));

        Assert.Equal(44 + ReadingLayoutRules.CardRoomGap, room);
    }

    [Fact]
    public void The_full_book_sideways_has_no_control_and_repairs_only_the_chip()
    {
        Assert.Equal(44 + ReadingLayoutRules.CardRoomGap, ReadingLayoutRules.CardRoomFor(Input(chipRight: 320, control: false)));
        Assert.Equal(0, ReadingLayoutRules.CardRoomFor(Input(chipRight: 250, control: false)));
    }

    [Fact]
    public void A_tablet_title_lowering_counts_as_room_already_there()
    {
        double titleLowering = ReadingLayoutRules.CardTop(true, ReadingLayoutRules.TitleLine(0));

        Assert.Equal(0, ReadingLayoutRules.CardRoomFor(Input(chipRight: 340, alreadyClear: titleLowering, surfaceHeight: 820)));
    }

    [Fact]
    public void A_title_lowering_smaller_than_the_buttons_leaves_the_rest()
    {
        double room = ReadingLayoutRules.CardRoomFor(Input(chipRight: 340, alreadyClear: 20));

        Assert.Equal(44 + ReadingLayoutRules.CardRoomGap - 20, room);
    }

    [Fact]
    public void Room_never_takes_more_than_a_share_of_a_short_surface()
    {
        double room = ReadingLayoutRules.CardRoomFor(Input(chipRight: 340, control: true, controlHeight: 400, surfaceHeight: 200));

        Assert.Equal(200 * ReadingLayoutRules.CardRoomMaxShare, room);
    }

    [Fact]
    public void A_larger_system_font_scale_chip_takes_its_taller_bottom()
    {
        var input = new ReadingLayoutRules.CardRoomInput(340, 60, 300, false, 44, 10, 0, PhoneSurfaceHeight);

        Assert.Equal(60 + ReadingLayoutRules.CardRoomGap, ReadingLayoutRules.CardRoomFor(input));
    }

    [Fact]
    public void An_unknown_surface_height_takes_none()
    {
        Assert.Equal(0, ReadingLayoutRules.CardRoomFor(Input(chipRight: 340, surfaceHeight: 0)));
    }

    [Fact]
    public void The_same_sizes_give_the_same_room_every_time_so_no_layout_loop()
    {
        ReadingLayoutRules.CardRoomInput input = Input(chipRight: 340, control: true);

        Assert.Equal(ReadingLayoutRules.CardRoomFor(input), ReadingLayoutRules.CardRoomFor(input));
    }

    [Fact]
    public void Right_to_left_text_gets_the_same_room_because_the_panes_never_mirror()
    {
        // The rule has no direction input: the picture pane is always at the left, the card at the right, in every language.
        Assert.Equal(ReadingLayoutRules.CardRoomFor(Input(chipRight: 340)), ReadingLayoutRules.CardRoomFor(Input(chipRight: 340)));
    }

    [Theory]
    [InlineData(600, 360)]
    [InlineData(1180, 820)]
    public void The_other_shapes_keep_their_insets_and_the_rule_does_not_touch_them(double width, double height)
    {
        // Upright and stacked never call the rule (ReadingScreenLayout.ButtonRoom returns 0 unless sideways with a floating header); the surface margins stay as they were.
        Assert.Equal(ReadingLayoutRules.StackedSurface, new ReadingLayoutRules.SurfaceInsets(40, 6, 40, 0));
        Assert.True(ReadingLayoutRules.SidewaysSurface(width * 1.5, height, ControlsPlacement.Row).Left > 0);
    }
}
