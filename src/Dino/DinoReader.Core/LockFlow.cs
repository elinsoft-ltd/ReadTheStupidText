namespace DinoReader.Core;

/// <summary>What the lock asks for now, and the <c>method</c> of its counts: one of the family's ways, or the phone's own code when no way is left.</summary>
public enum LockDoor
{
    Face,
    Passcode,
    Sum,
    PhoneCode,
}

/// <summary>The words of <see cref="LockDoor"/> that the counts carry.</summary>
public static class LockDoors
{
    public static readonly string[] Names = ["face", "passcode", "sum", "phone_code"];

    public static string NameOf(LockDoor door) => Names[(int)door];

    public static LockDoor Of(LockWay way) => way switch
    {
        LockWay.Face => LockDoor.Face,
        LockWay.Passcode => LockDoor.Passcode,
        _ => LockDoor.Sum,
    };
}

/// <summary>What the lock knows of the phone when it opens.</summary>
/// <param name="State">What the phone can do now.</param>
/// <param name="PasscodeWorks">A passcode is stored and can be read. A missing, damaged or unreadable one is false: it can open nothing.</param>
/// <param name="FaceChanged">A face or finger was added or changed since Dino last trusted them.</param>
public sealed record LockPhone(DeviceUnlockState State, bool PasscodeWorks, bool FaceChanged)
{
    /// <summary>Nothing could be read: the lock is then the hold and the sum.</summary>
    public static readonly LockPhone Unknown = new(DeviceUnlockState.Nothing, false, false);
}

/// <summary>
/// The rules of the grown-up lock (Slice 826 D1): which way it opens on, which buttons it offers, and what happens when a way fails, so that nobody is ever locked out.
/// The page shows <see cref="Door"/> and <see cref="Others"/> and tells this class how each ask ended; it never sees a face, a finger or a number of the passcode.
/// When none of the family's ways can open the lock, the phone's own code does; with no phone code, or when that box cannot be shown, the hold and the sum does.
/// </summary>
public sealed class LockFlow
{
    private readonly LockPhone _phone;
    private readonly List<LockDoor> _usable;
    private bool _faceBroken; // the face box failed by itself (an error, a lockout, nothing to ask), not because the person gave up

    /// <param name="saved">The ways the family chose; null when they chose none: the hold and the sum, as before.</param>
    /// <param name="phone">What the phone can do now.</param>
    public LockFlow(LockWays? saved, LockPhone phone)
    {
        _phone = phone;
        LockWays ways = saved ?? LockWays.SumOnly;
        FaceWaitsForAnotherWay = ways.IsOn(LockWay.Face) && phone.State.BiometricSaved && phone.FaceChanged;
        _usable = [.. ways.On.Where(CanOpen).Select(LockDoors.Of)];
        Door = _usable.Contains(LockDoors.Of(ways.Default)) ? LockDoors.Of(ways.Default) : First();
    }

    /// <summary>What the lock asks for now.</summary>
    public LockDoor Door { get; private set; }

    /// <summary>The face or fingerprint ask ended without a match: the "didn't work" screen.</summary>
    public bool FaceFailed { get; private set; }

    /// <summary>"Forgot the passcode?" was pressed and the grown-up is now proving who they are; the next right answer leads to a new passcode.</summary>
    public bool Forgot { get; private set; }

    /// <summary>A face or finger was added or changed, so face or fingerprint is not offered until another way has opened the lock; the page then trusts the new ones.</summary>
    public bool FaceWaitsForAnotherWay { get; }

    /// <summary>The buttons under the way shown: the other ways that are on and can open the lock. When face or fingerprint is the only one and it failed, the way out that is left.</summary>
    public IReadOnlyList<LockDoor> Others
    {
        get
        {
            List<LockDoor> others = [.. _usable.Where(door => door != Door)];
            if (others.Count == 0 && Door == LockDoor.Face && FaceFailed && WayOut() is { } way)
            {
                others.Add(way);
            }

            return others;
        }
    }

    /// <summary>A button was pressed: that way is asked now. It also ends a "Forgot the passcode?" that was not finished.</summary>
    public void Open(LockDoor door)
    {
        Door = door;
        FaceFailed = false;
        Forgot = false;
    }

    /// <summary>The phone's face or fingerprint box closed; true when the lock opens.</summary>
    public bool FaceAnswered(DeviceUnlockResult result)
    {
        if (result == DeviceUnlockResult.Matched)
        {
            return true;
        }

        FaceFailed = true;
        _faceBroken = IsBroken(result);
        return false;
    }

    /// <summary>"Forgot the passcode?": the phone's own code proves the grown-up, asked over the passcode screen; a phone with no code asks the hold and the sum instead.</summary>
    public LockDoor ForgotPasscode()
    {
        Forgot = true;
        if (!_phone.State.PhoneHasCode)
        {
            Door = LockDoor.Sum;
        }

        return _phone.State.PhoneHasCode ? LockDoor.PhoneCode : LockDoor.Sum;
    }

    /// <summary>
    /// The phone's own code box closed; true when it was right. Given up, or locked out for a while on a phone with a code: the same screen stays, and it can be asked again.
    /// A box that failed or cannot be shown is no way out, so the hold and the sum is asked instead.
    /// </summary>
    public bool PhoneCodeAnswered(DeviceUnlockResult result)
    {
        if (result == DeviceUnlockResult.Matched)
        {
            return true;
        }

        if (IsBroken(result))
        {
            Door = LockDoor.Sum;
        }
        else
        {
            Forgot = false;
        }

        return false;
    }

    /// <summary>The passcode can no longer be read while the lock is open: it is no way any more, and the lock asks the next one.</summary>
    public void PasscodeGone()
    {
        _usable.Remove(LockDoor.Passcode);
        Open(First());
    }

    /// <summary>The reset made or skipped the passcode page: the ways to save. Skipping turns the passcode off; if it was the only way, the sum stays on.</summary>
    public static LockWays AfterReset(LockWays? saved, bool made) => made ? saved ?? LockWays.SumOnly : (saved ?? LockWays.SumOnly).WithoutPasscode();

    // A box that the person gave up on works. A lockout ends by itself, so on a phone with a code it opens no easier way either.
    private bool IsBroken(DeviceUnlockResult result) => result switch
    {
        DeviceUnlockResult.Cancelled or DeviceUnlockResult.NotMatched => false,
        DeviceUnlockResult.LockedOut => !_phone.State.PhoneHasCode,
        _ => true,
    };

    private bool CanOpen(LockWay way) => way switch
    {
        LockWay.Face => _phone.State.BiometricSaved && !FaceWaitsForAnotherWay,
        LockWay.Passcode => _phone.PasscodeWorks,
        _ => true,
    };

    private LockDoor First() => _usable.Count > 0 ? _usable[0] : LastDoor();

    private LockDoor LastDoor() => _phone.State.PhoneHasCode ? LockDoor.PhoneCode : LockDoor.Sum;

    // The Windows Hello box already takes the PIN, which is that phone's own code: a second button for it would open the same box. Only when the box itself is broken is another way out needed, and that is the sum.
    private LockDoor? WayOut()
    {
        if (_phone.State.Name != BiometricName.WindowsHello)
        {
            return LastDoor();
        }

        return _faceBroken ? LockDoor.Sum : null;
    }
}

/// <summary>
/// Reads what the lock needs to know of the phone (Slice 826 D2). Every read is guarded and has a time limit, because a read that throws or never ends must not keep a grown-up out:
/// an unreadable phone is "nothing saved, no code" and an unreadable passcode is "no passcode", so the lock falls back to the hold and the sum.
/// </summary>
public static class LockPhoneReader
{
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);

    public static async Task<LockPhone> ReadAsync(LockWays ways, IDeviceUnlock phone, Func<Task<bool>> passcodeWorks, TimeSpan limit)
    {
        Task<DeviceUnlockState> state = SafeAsync(phone.GetStateAsync, DeviceUnlockState.Nothing, limit);
        Task<bool> passcode = ways.IsOn(LockWay.Passcode) ? SafeAsync(passcodeWorks, false, limit) : Task.FromResult(false);
        // Not knowing counts as "changed": another way is asked once, which locks nobody out, and a face nobody checked is never trusted.
        Task<bool> changed = ways.IsOn(LockWay.Face) ? SafeAsync(phone.ChangedSinceTrustedAsync, true, limit) : Task.FromResult(false);
        return new LockPhone(await state, await passcode, await changed);
    }

    /// <summary>One box of the phone; a box that throws is an error, never an exception at the lock.</summary>
    public static async Task<DeviceUnlockResult> AskAsync(Func<Task<DeviceUnlockResult>> ask)
    {
        try
        {
            return await ask();
        }
        catch (Exception)
        {
            // no-fallback: the lock shows the family's other ways, and the service under it has already traced the fault
            return DeviceUnlockResult.Error;
        }
    }

    private static async Task<T> SafeAsync<T>(Func<Task<T>> read, T unreadable, TimeSpan limit)
    {
        try
        {
            return await read().WaitAsync(limit);
        }
        catch (Exception)
        {
            // no-fallback: the value for "could not be read" always leaves a way to open the lock
            return unreadable;
        }
    }
}
