namespace DinoReader.Core;

/// <summary>How a card's line under the name reads (board LockSettings): the default way, a way that can be made the default, or a way that is off.</summary>
public enum LockDefaultLabel
{
    Default,
    MakeDefault,
    TurnedOff,
}

/// <summary>One card of the choose-your-ways control (Slice 826 E1): a way, its switch, whether that switch can be pressed, and the words on its right.</summary>
public sealed record LockWayCard(LockWay Way, bool On, bool IsDefault, bool SwitchEnabled, LockDefaultLabel Label);

/// <summary>Where the choose-your-ways control is shown (the second word of <c>lock_method_set</c> and <c>lock_ways_page</c>): the same control serves setup (part F), the page after the update (part G) and Settings.</summary>
public enum LockWaysWhere
{
    Setup,
    Update,
    Settings,
}

/// <summary>How the page of the control ended (<c>lock_ways_page</c>): shown, Continue (setup and the update page), or left.</summary>
public enum LockWaysEnd
{
    Shown,
    Continue,
    Left,
}

/// <summary>
/// The decisions behind the choose-your-ways control (Slice 826 E1), all pure so they are tested in Core; the App files only ask the phone and draw. Nothing here saves, asks a box or reads a store.
/// </summary>
public static class LockWaysPlan
{
    /// <summary>
    /// The ways the control shows. <paramref name="saved"/> null (nothing saved yet) is <paramref name="firstShown"/>: every way on for the first time setup and the update page show it, else only the hold and the sum, which is what the lock is before a
    /// family chooses. A face that is not saved on the phone is out (the passcode then leads if it is on), and a passcode counts as on only while a code exists.
    /// </summary>
    public static LockWays Start(LockWays? saved, bool firstShown, bool faceSaved, bool passcodeExists)
    {
        LockWays ways = saved ?? (firstShown ? LockWays.AllOn : LockWays.SumOnly);
        if (!faceSaved)
        {
            ways = ways.WithoutFace();
        }

        return passcodeExists ? ways : ways.WithoutPasscode();
    }

    /// <summary>The cards, in card order. The face card is left out when <paramref name="faceOffered"/> is false; the last switch left on is disabled.</summary>
    public static IReadOnlyList<LockWayCard> Cards(LockWays ways, bool faceOffered) =>
    [
        .. new[] { LockWay.Face, LockWay.Passcode, LockWay.Sum }
            .Where(way => faceOffered || way != LockWay.Face)
            .Select(way => Card(ways, way)),
    ];

    /// <summary>The ways to offer in the lock at the moment: what <see cref="Start"/> says, for a family that has saved its choice.</summary>
    public static LockWay DefaultOf(LockWays? saved, bool faceSaved, bool passcodeExists) => Start(saved, false, faceSaved, passcodeExists).Default;

    /// <summary>The phone's box for face or fingerprint ended: only a match turns the way on (and the phone's faces and fingers are then trusted); cancelled, not matched, locked out, not available or failed leaves it off.</summary>
    public static LockWaysChange AfterFaceAsk(LockWays ways, DeviceUnlockResult result) =>
        result == DeviceUnlockResult.Matched ? new LockWaysChange(ways.Turn(LockWay.Face, true), TrustFaces: true) : new LockWaysChange(ways.Turn(LockWay.Face, false), TrustFaces: false);

    /// <summary>Make a passcode ended: only "made" turns the way on; Skip and Back change nothing (a way that was off stays off, and Change passcode keeps the way on).</summary>
    public static LockWays AfterPasscodeMake(LockWays ways, bool made) => made ? ways.Turn(LockWay.Passcode, true) : ways;

    /// <summary>The passcode switch was turned off: the way is off (the last way on cannot be turned off, so the caller checks <see cref="LockWays.CanTurnOff"/> first).</summary>
    public static LockWays AfterPasscodeOff(LockWays ways) => ways.Turn(LockWay.Passcode, false);

    /// <summary>Whether a press on <paramref name="way"/>'s switch may start anything: a way that is the last one on cannot be turned off.</summary>
    public static bool SwitchMayChange(LockWays ways, LockWay way) => !ways.IsOn(way) || ways.CanTurnOff(way);

    /// <summary>Whether "Change passcode" shows: only when the passcode is on.</summary>
    public static bool ChangePasscodeShown(LockWays ways) => ways.IsOn(LockWay.Passcode);

    /// <summary>Whether the face card's line speaks of signing in to a computer, not unlocking a phone: only for Windows Hello.</summary>
    public static bool FaceLineIsComputer(BiometricName name) => name == BiometricName.WindowsHello;

    /// <summary>
    /// A card's name as drawn: on a right-to-left app language the name is wrapped in a right-to-left isolate, so a Latin name ("Windows Hello", "Face ID") still reads left to right
    /// but sits at the start (right) edge like the card's other text; otherwise unchanged.
    /// </summary>
    public static string NameShown(string name, bool appRightToLeft) => appRightToLeft ? RightToLeftIsolate + name + PopIsolate : name;

    public const string RightToLeftIsolate = "\u2067";

    public const string PopIsolate = "\u2069";

    private static LockWayCard Card(LockWays ways, LockWay way)
    {
        bool on = ways.IsOn(way);
        bool isDefault = on && ways.Default == way;
        LockDefaultLabel label = isDefault ? LockDefaultLabel.Default : on ? LockDefaultLabel.MakeDefault : LockDefaultLabel.TurnedOff;
        return new LockWayCard(way, on, isDefault, SwitchEnabled: !on || ways.CanTurnOff(way), label);
    }
}

/// <summary>The ways after a phone box, and whether the phone's faces and fingers are now the trusted set.</summary>
public readonly record struct LockWaysChange(LockWays Ways, bool TrustFaces);

/// <summary>
/// The counts of part E (Slice 826 E4), from closed words only. <c>lock_method_set</c>: "&lt;ways&gt;:&lt;default&gt;:&lt;where&gt;" (the ways on, joined by "-", in card order) when the ways are saved.
/// <c>lock_ways_page</c>: "&lt;where&gt;:&lt;end&gt;" when the page is shown and how it ended. <c>settings_row</c>: "grown_up_lock" on a tap of the Settings row. The Worker's lists must equal these.
/// </summary>
public static class LockWaysUsage
{
    public const string MethodSetEvent = "lock_method_set";
    public const string PageEvent = "lock_ways_page";
    public const string SettingsRowEvent = "settings_row";
    public const string GrownUpLockRow = "grown_up_lock";
    public const char WaysJoiner = '-';
    public static readonly string[] Wheres = ["setup", "update", "settings"];
    public static readonly string[] Ends = ["shown", "continue", "left"];

    /// <summary>Every mix a family can save, in card order: the seven words of the ways on.</summary>
    public static readonly string[] WaysMixes = ["face", "passcode", "sum", "face-passcode", "face-sum", "passcode-sum", "face-passcode-sum"];

    public static string MethodSetDetail(LockWays ways, LockWaysWhere where) =>
        string.Join(':', string.Join(WaysJoiner, ways.On.Select(LockWays.NameOf)), LockWays.NameOf(ways.Default), Wheres[(int)where]);

    public static string PageDetail(LockWaysWhere where, LockWaysEnd end) => $"{Wheres[(int)where]}:{Ends[(int)end]}";
}

/// <summary>Sends the counts of the control through <paramref name="record"/> (name, detail), which the App points at the usage counter.</summary>
public sealed class LockWaysEvents(Action<string, string> record)
{
    public void MethodSet(LockWays ways, LockWaysWhere where) => record(LockWaysUsage.MethodSetEvent, LockWaysUsage.MethodSetDetail(ways, where));

    public void Page(LockWaysWhere where, LockWaysEnd end) => record(LockWaysUsage.PageEvent, LockWaysUsage.PageDetail(where, end));

    public void SettingsRowTapped() => record(LockWaysUsage.SettingsRowEvent, LockWaysUsage.GrownUpLockRow);
}
