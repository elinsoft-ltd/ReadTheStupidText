namespace DinoReader.Core;

/// <summary>
/// Slice 624 item 1 (Debug test hook <c>reorder-perf [wiggle=on|off] [shadow=on|off] [clip=on|off]</c>): which per-tile costs of the reorder mode are switched off, so one device run can split the wiggle from the static render cost.
/// All on is the normal app. <see cref="Current"/> is only ever changed by the Debug hook; a Release build always reads all on. A word that is neither <c>on</c> nor <c>off</c>, or none, keeps the switch on.
/// </summary>
public sealed record ReorderPerfSwitches(bool Wiggle, bool Shadow, bool Clip)
{
    /// <summary>Every cost on: the app as shipped.</summary>
    public static readonly ReorderPerfSwitches AllOn = new(true, true, true);

    private static volatile ReorderPerfSwitches _current = AllOn;

    /// <summary>What the next reorder open builds with.</summary>
    public static ReorderPerfSwitches Current
    {
        get => _current;
        set => _current = value;
    }

    /// <summary>The switches for the hook's three arguments (null or empty: on); only the word <c>off</c> (any case) turns one off.</summary>
    public static ReorderPerfSwitches Parse(string? wiggle, string? shadow, string? clip) => new(!IsOff(wiggle), !IsOff(shadow), !IsOff(clip));

    /// <summary>The line the hook answers and the app logs, <c>wiggle=on shadow=off clip=on</c>.</summary>
    public string Describe() => $"wiggle={Word(Wiggle)} shadow={Word(Shadow)} clip={Word(Clip)}";

    private static bool IsOff(string? word) => string.Equals(word?.Trim(), "off", StringComparison.OrdinalIgnoreCase);

    private static string Word(bool on) => on ? "on" : "off";
}
