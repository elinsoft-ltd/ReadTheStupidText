namespace DinoReader.Core;

/// <summary>How a passcode page ended (Slice 826 B5): the first word of the <c>passcode_set</c> detail.</summary>
public enum PasscodeHow
{
    Made,
    Skipped,
    Changed,
    Reset,

    /// <summary>The page was left with the system's Back, nothing saved (never in setup, which has no way back).</summary>
    Left,
}

/// <summary>Where the passcode page was opened: the second word of the <c>passcode_set</c> detail, the whole detail of <c>passcode_shown</c>.</summary>
public enum PasscodeWhere
{
    Setup,
    Update,
    Settings,

    /// <summary>"Forgot the passcode?" on the lock itself (part D).</summary>
    Lock,
}

/// <summary>
/// The passcode's three counts (Slice 826 B5), about no book. <c>passcode_shown</c>: detail "&lt;where&gt;", the Make a passcode page was shown. <c>passcode_set</c>: detail "&lt;how&gt;:&lt;where&gt;" from closed words, how the page ended
/// (Continue: made, changed or reset; "Skip the passcode": skipped; Back: left). <c>passcode_wait</c>: no detail, when the 5th wrong try starts the 30-second wait.
/// Never the numbers, never a count of tries. The Worker's closed list must carry all three names and these words.
/// </summary>
public static class PasscodeUsage
{
    public const string SetEvent = "passcode_set";
    public const string WaitEvent = "passcode_wait";
    public const string ShownEvent = "passcode_shown";
    public static readonly string[] Hows = ["made", "skipped", "changed", "reset", "left"];
    public static readonly string[] Wheres = ["setup", "update", "settings", "lock"];

    public static string SetDetail(PasscodeHow how, PasscodeWhere where) => $"{Hows[(int)how]}:{Wheres[(int)where]}";
}

/// <summary>Sends the counts through <paramref name="record"/> (name, detail), which the App points at the usage counter.</summary>
public sealed class PasscodeEvents(Action<string, string> record)
{
    public void Set(PasscodeHow how, PasscodeWhere where) => record(PasscodeUsage.SetEvent, PasscodeUsage.SetDetail(how, where));

    public void Wait() => record(PasscodeUsage.WaitEvent, string.Empty);

    public void Shown(PasscodeWhere where) => record(PasscodeUsage.ShownEvent, PasscodeUsage.Wheres[(int)where]);
}
