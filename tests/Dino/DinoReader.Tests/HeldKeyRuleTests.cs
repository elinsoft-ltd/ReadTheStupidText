using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 750 P2: a held one-shot key acts once, used by the router or not.</summary>
public class HeldKeyRuleTests
{
    [Theory]
    [InlineData(true, true, true, false, true)]   // used first press: swallowed, as before
    [InlineData(true, true, false, false, true)]  // not used (a focused button took it): swallowed now, so it cannot act on the next page
    [InlineData(true, true, false, true, false)]  // typing in a text field keeps its repeat
    [InlineData(true, true, true, true, true)]
    [InlineData(false, true, false, false, false)] // the first press is never swallowed
    [InlineData(true, false, false, false, false)] // a key that is not one-shot (an arrow) repeats
    public void Repeat_of_a_one_shot_key(bool repeat, bool oneShot, bool used, bool textField, bool swallowed) =>
        Assert.Equal(swallowed, HeldKeyRule.SwallowRepeat(repeat, oneShot, used, textField));

    [Fact]
    public void The_windows_keyboard_asks_the_rule_and_still_traces_the_first_unused_press()
    {
        string dir = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(dir, "ReadTheStupidText.slnx")))
        {
            dir = Path.GetDirectoryName(dir)!;
        }

        string source = File.ReadAllText(Path.Combine(dir, "src", "Dino", "DinoReader.App", "Platforms", "Windows", "DinoKeyboard.cs"));
        Assert.Contains("HeldKeyRule.SwallowRepeat(e.KeyStatus.WasKeyDown, IsOneShotKey(key), _used.Contains(e.Key), TextFieldHasFocus(sender))", source);
        Assert.Contains("not used", source);
    }
}
