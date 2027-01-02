using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 826 D3, D7: what the lock's passcode screen does with a key, a wrong try and the 30-second wait.</summary>
public sealed class PasscodeTypingTests
{
    [Fact]
    public void The_fourth_number_sends_the_try_once_and_the_dots_stay_full_while_it_is_checked()
    {
        var typing = new PasscodeTyping();

        Assert.Null(typing.Press('7'));
        Assert.Null(typing.Press('3'));
        Assert.Null(typing.Press('9'));
        Assert.Equal(3, typing.Typed);
        Assert.Equal("7391", typing.Press('1'));
        Assert.True(typing.Checking);
        Assert.Equal(4, typing.Typed);
        Assert.Null(typing.Press('1'));
        typing.Delete();
        Assert.Equal(4, typing.Typed);
    }

    [Fact]
    public void A_wrong_try_clears_the_dots_and_its_message_goes_with_the_next_number()
    {
        PasscodeTyping typing = Sent();

        typing.Answered(new PasscodeCheck(PasscodeOutcome.Wrong, 0, 4));

        Assert.Equal((0, PasscodeLine.Wrong, true), (typing.Typed, typing.Line, typing.KeysWork));
        typing.Press('1');
        Assert.Equal(PasscodeLine.Empty, typing.Line);
    }

    [Theory]
    [InlineData(PasscodeOutcome.WaitStarted, 30)]
    [InlineData(PasscodeOutcome.Waiting, 12)]
    public void A_wait_stops_the_keys_until_its_seconds_are_over(PasscodeOutcome outcome, int seconds)
    {
        PasscodeTyping typing = Sent();

        typing.Answered(new PasscodeCheck(outcome, seconds, 0));

        Assert.Equal((seconds, PasscodeLine.Wait, false), (typing.SecondsLeft, typing.Line, typing.KeysWork));
        Assert.Null(typing.Press('1'));
        Assert.Equal(0, typing.Typed);
        typing.Wait(1);
        Assert.False(typing.KeysWork);
        typing.Wait(0);
        Assert.Equal((PasscodeLine.Empty, true), (typing.Line, typing.KeysWork));
    }

    [Fact]
    public void Delete_takes_back_one_number_and_an_empty_row_stays_empty()
    {
        var typing = new PasscodeTyping();
        typing.Press('1');
        typing.Press('2');

        typing.Delete();
        Assert.Equal(1, typing.Typed);
        typing.Delete();
        typing.Delete();
        Assert.Equal(0, typing.Typed);
    }

    [Fact]
    public void Another_way_clears_what_was_typed_and_keeps_a_running_wait()
    {
        var typing = new PasscodeTyping();
        typing.Press('1');
        typing.Clear();
        Assert.Equal(0, typing.Typed);

        typing.Wait(20);
        typing.Clear();
        Assert.Equal((20, PasscodeLine.Wait), (typing.SecondsLeft, typing.Line));
    }

    [Theory]
    [InlineData('a')]
    [InlineData('۷')] // the page hands over 0-9 only, whatever digits it shows
    public void Only_0_to_9_count(char other)
    {
        var typing = new PasscodeTyping();

        Assert.Null(typing.Press(other));
        Assert.Equal(0, typing.Typed);
    }

    [Fact]
    public void It_never_says_what_was_typed()
    {
        var typing = new PasscodeTyping();
        typing.Press('7');
        typing.Press('3');

        Assert.DoesNotContain("73", typing.ToString());
        Assert.DoesNotContain(typeof(PasscodeTyping).GetProperties(), property => property.PropertyType == typeof(string));
    }

    private static PasscodeTyping Sent()
    {
        var typing = new PasscodeTyping();
        foreach (char digit in "7391")
        {
            typing.Press(digit);
        }

        return typing;
    }
}
