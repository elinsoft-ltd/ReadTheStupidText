namespace DinoReader.Core;

/// <summary>The line under the dots of the lock's passcode screen.</summary>
public enum PasscodeLine
{
    Empty,

    /// <summary>"Not the right passcode. Try again." It goes away with the next number.</summary>
    Wrong,

    /// <summary>The 30-second wait, with the seconds left.</summary>
    Wait,
}

/// <summary>
/// What is typed on the lock's passcode screen (Slice 826 D3, the board PassEnter): the fourth number sends the try by itself, and the 30-second wait stops only the keys.
/// The numbers leave it once, for the check, and are forgotten there; the screen reads only how many there are.
/// </summary>
public sealed class PasscodeTyping
{
    private string _digits = string.Empty;
    private int _sent;

    /// <summary>How many dots are filled; all of them while a try is checked.</summary>
    public int Typed => Checking ? _sent : _digits.Length;

    /// <summary>A try is being checked.</summary>
    public bool Checking { get; private set; }

    /// <summary>Seconds left of the wait; 0 when none runs.</summary>
    public int SecondsLeft { get; private set; }

    public PasscodeLine Line { get; private set; }

    /// <summary>The number keys and Delete do something now.</summary>
    public bool KeysWork => !Checking && SecondsLeft == 0;

    /// <summary>One number, '0' to '9'. The four numbers when this was the fourth, to be checked at once; else null.</summary>
    public string? Press(char digit)
    {
        if (!KeysWork || !char.IsAsciiDigit(digit))
        {
            return null;
        }

        Line = PasscodeLine.Empty;
        _digits += digit;
        if (_digits.Length < Passcode.Length)
        {
            return null;
        }

        string ready = _digits;
        _sent = ready.Length;
        _digits = string.Empty;
        Checking = true;
        return ready;
    }

    public void Delete()
    {
        if (KeysWork && _digits.Length > 0)
        {
            _digits = _digits[..^1];
        }
    }

    /// <summary>Another way was chosen, or the screen opens again: nothing stays typed. A running wait stays.</summary>
    public void Clear()
    {
        _digits = string.Empty;
        Line = SecondsLeft > 0 ? PasscodeLine.Wait : PasscodeLine.Empty;
    }

    /// <summary>The try was checked; nothing stays typed.</summary>
    public void Answered(PasscodeCheck check)
    {
        Checking = false;
        Line = check.Outcome == PasscodeOutcome.Wrong ? PasscodeLine.Wrong : PasscodeLine.Empty;
        Wait(check.Outcome is PasscodeOutcome.WaitStarted or PasscodeOutcome.Waiting ? check.SecondsLeft : 0);
    }

    /// <summary>The seconds left of the wait, as the store says; 0 ends it.</summary>
    public void Wait(int seconds)
    {
        SecondsLeft = Math.Max(0, seconds);
        if (SecondsLeft > 0)
        {
            _digits = string.Empty;
            Line = PasscodeLine.Wait;
        }
        else if (Line == PasscodeLine.Wait)
        {
            Line = PasscodeLine.Empty;
        }
    }
}
