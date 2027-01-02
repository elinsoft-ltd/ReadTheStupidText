namespace DinoReader.Core;

/// <summary>How a passcode was set (Slice 826 B5): the first word of the <c>passcode_set</c> detail.</summary>
public enum PasscodeHow
{
    Made,
    Skipped,
    Changed,
    Reset,
}

/// <summary>Where the passcode page was opened: the second word of the <c>passcode_set</c> detail.</summary>
public enum PasscodeWhere
{
    Setup,
    Update,
    Settings,
}

/// <summary>
/// The passcode's two counts (Slice 826 B5), about no book. <c>passcode_set</c>: detail "&lt;how&gt;:&lt;where&gt;" from closed words; <c>passcode_wait</c>: no detail, when the 5th wrong try starts the 30-second wait.
/// Never the numbers, never a count of tries. The Worker's closed list must carry both names and these words.
/// </summary>
public static class PasscodeUsage
{
    public const string SetEvent = "passcode_set";
    public const string WaitEvent = "passcode_wait";
    public static readonly string[] Hows = ["made", "skipped", "changed", "reset"];
    public static readonly string[] Wheres = ["setup", "update", "settings"];

    public static string SetDetail(PasscodeHow how, PasscodeWhere where) => $"{Hows[(int)how]}:{Wheres[(int)where]}";
}

/// <summary>Sends the two counts through <paramref name="record"/> (name, detail), which the App points at the usage counter.</summary>
public sealed class PasscodeEvents(Action<string, string> record)
{
    public void Set(PasscodeHow how, PasscodeWhere where) => record(PasscodeUsage.SetEvent, PasscodeUsage.SetDetail(how, where));

    public void Wait() => record(PasscodeUsage.WaitEvent, string.Empty);
}
