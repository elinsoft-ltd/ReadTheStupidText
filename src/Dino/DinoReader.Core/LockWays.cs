namespace DinoReader.Core;

/// <summary>A way a family can choose to open the grown-up lock (Slice 826). The order here is the order of the cards and of "the next way that is on".</summary>
public enum LockWay
{
    /// <summary>Face or fingerprint, in the phone's own box (Windows Hello on Windows).</summary>
    Face,

    /// <summary>The Dino passcode, 4 numbers.</summary>
    Passcode,

    /// <summary>Hold for 1 second, then a sum.</summary>
    Sum,
}

/// <summary>
/// Which ways are on and which one is the default (Slice 826 D2). It cannot hold a wrong mix: at least one way is on, and the default is always a way that is on.
/// Nothing saved is <c>null</c>, never a value of this type: the lock is then the hold and the sum, as before.
/// </summary>
public sealed record LockWays
{
    private const string Version = "v1";
    private const char Separator = '|';
    private const char ListSeparator = ',';
    private const int PartCount = 3;
    private static readonly LockWay[] Order = [LockWay.Face, LockWay.Passcode, LockWay.Sum];
    private static readonly string[] Words = ["face", "passcode", "sum"];

    private readonly bool _face;
    private readonly bool _passcode;
    private readonly bool _sum;

    private LockWays(bool face, bool passcode, bool sum, LockWay standard)
    {
        _face = face;
        _passcode = passcode;
        _sum = sum || (!face && !passcode); // never nothing: the hold and the sum is the way that always works
        Default = IsOn(standard) ? standard : Order.First(IsOn);
    }

    /// <summary>The state of the control the first time it is shown: every way on, face or fingerprint first.</summary>
    public static LockWays AllOn { get; } = new(true, true, true, LockWay.Face);

    /// <summary>Only the hold and the sum.</summary>
    public static LockWays SumOnly { get; } = new(false, false, true, LockWay.Sum);

    public LockWay Default { get; }

    /// <summary>The ways that are on, in order.</summary>
    public IReadOnlyList<LockWay> On => [.. Order.Where(IsOn)];

    /// <summary>A mix as wished for; with nothing on the sum is on, and a default that is off moves to the first way that is on.</summary>
    public static LockWays Of(bool face, bool passcode, bool sum, LockWay standard) => new(face, passcode, sum, standard);

    public static string NameOf(LockWay way) => Words[(int)way];

    public bool IsOn(LockWay way) => way switch
    {
        LockWay.Face => _face,
        LockWay.Passcode => _passcode,
        _ => _sum,
    };

    /// <summary>False for the last way left on.</summary>
    public bool CanTurnOff(LockWay way) => IsOn(way) && On.Count > 1;

    /// <summary>Switches a way; the last one left on stays on.</summary>
    public LockWays Turn(LockWay way, bool on) => on || CanTurnOff(way) ? With(way, on) : this;

    /// <summary>Makes a way that is on the default; a way that is off changes nothing.</summary>
    public LockWays MakeDefault(LockWay way) => IsOn(way) ? new LockWays(_face, _passcode, _sum, way) : this;

    /// <summary>No face or finger is saved on this phone: that way is out. If it was the only one, the sum is on.</summary>
    public LockWays WithoutFace() => With(LockWay.Face, false);

    /// <summary>"Skip the passcode": that way is off. If it was the only one, the sum is on.</summary>
    public LockWays WithoutPasscode() => With(LockWay.Passcode, false);

    /// <summary>The text to save: <c>v1|face,sum|face</c>. It holds no secret.</summary>
    public string Write() => string.Join(Separator, Version, string.Join(ListSeparator, On.Select(NameOf)), NameOf(Default));

    /// <summary>The ways in <paramref name="text"/>; null when nothing was saved or the text is damaged, and the lock is then the hold and the sum.</summary>
    public static LockWays? Read(string? text)
    {
        string[] parts = text?.Split(Separator) ?? [];
        if (parts.Length != PartCount || parts[0] != Version)
        {
            return null;
        }

        int[] on = [.. parts[1].Split(ListSeparator).Select(word => Array.IndexOf(Words, word))];
        int standard = Array.IndexOf(Words, parts[2]);
        return on.Contains(-1) || !on.Contains(standard)
            ? null
            : new LockWays(on.Contains((int)LockWay.Face), on.Contains((int)LockWay.Passcode), on.Contains((int)LockWay.Sum), (LockWay)standard);
    }

    private LockWays With(LockWay way, bool on) => new(
        way == LockWay.Face ? on : _face,
        way == LockWay.Passcode ? on : _passcode,
        way == LockWay.Sum ? on : _sum,
        Default);
}
