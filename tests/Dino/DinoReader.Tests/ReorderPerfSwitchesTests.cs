using DinoReader.Core;

namespace DinoReader.Tests;

public sealed class ReorderPerfSwitchesTests
{
    [Fact]
    public void No_arguments_leave_everything_on()
    {
        Assert.Equal(ReorderPerfSwitches.AllOn, ReorderPerfSwitches.Parse(null, string.Empty, null));
    }

    [Theory]
    [InlineData("off", "on", "on", false, true, true)]
    [InlineData("on", "off", "on", true, false, true)]
    [InlineData("on", "on", "OFF", true, true, false)]
    [InlineData(" off ", "off", "off", false, false, false)]
    public void Only_the_word_off_turns_a_switch_off(string wiggle, string shadow, string clip, bool w, bool s, bool c)
    {
        Assert.Equal(new ReorderPerfSwitches(w, s, c), ReorderPerfSwitches.Parse(wiggle, shadow, clip));
    }

    [Fact]
    public void An_unknown_word_keeps_the_switch_on()
    {
        Assert.Equal(ReorderPerfSwitches.AllOn, ReorderPerfSwitches.Parse("maybe", "0", "false"));
    }

    [Fact]
    public void Describe_names_each_switch()
    {
        Assert.Equal("wiggle=off shadow=on clip=off", new ReorderPerfSwitches(false, true, false).Describe());
    }
}
