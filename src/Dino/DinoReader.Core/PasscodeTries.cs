using System.Globalization;

namespace DinoReader.Core;

/// <summary>The two clocks the wait reads (Slice 826 B2): the wall clock, which a person can set by hand, and a count of milliseconds since the phone started, which no setting changes.</summary>
public interface IPasscodeClock
{
    DateTimeOffset UtcNow { get; }

    long BootMs { get; }
}

/// <summary>The real clocks.</summary>
public sealed class SystemPasscodeClock : IPasscodeClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public long BootMs => Environment.TickCount64;
}

/// <summary>The wrong-try count and, while a wait runs, when it started on both clocks. Kept in the secure storage so a restart keeps it. Only counts and times, never the numbers.</summary>
public readonly record struct PasscodeTriesState(int Wrong, bool Waiting, long WallMs, long BootMs)
{
    private const string Version = "v1";
    private const char Separator = '|';

    public static string Write(PasscodeTriesState state) =>
        string.Join(Separator, Version, state.Wrong.ToString(CultureInfo.InvariantCulture), state.Waiting ? "1" : "0", state.WallMs.ToString(CultureInfo.InvariantCulture), state.BootMs.ToString(CultureInfo.InvariantCulture));

    /// <summary>The state in <paramref name="text"/>; a missing or damaged record is "no wrong tries".</summary>
    public static PasscodeTriesState Read(string? text)
    {
        string[] parts = text?.Split(Separator) ?? [];
        bool ok = parts.Length == 5 && parts[0] == Version
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int wrong)
            && long.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out long wall)
            && long.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out long boot);
        return ok ? new PasscodeTriesState(int.Parse(parts[1], CultureInfo.InvariantCulture), parts[2] == "1", long.Parse(parts[3], CultureInfo.InvariantCulture), long.Parse(parts[4], CultureInfo.InvariantCulture)) : default;
    }
}

/// <summary>
/// 5 wrong tries start a 30-second wait that a restart keeps (Slice 826 B1, B2). While the phone stays on, the wait follows the count since the phone started, so a clock set by hand cannot end or stretch it.
/// After a restart of the phone only the wall clock is left: a clock set back starts the 30 seconds again once (never more than 30), one set forward can shorten it. The wait is never longer than 30 seconds.
/// </summary>
public sealed class PasscodeTries(IPasscodeSecrets secrets, IPasscodeClock clock, Action? waitStarted = null)
{
    public const int MaxWrong = 5;
    public const int WaitSeconds = 30;
    private const long WaitMs = WaitSeconds * 1000L;
    private PasscodeTriesState? _unsaved; // the state a store that refuses to write would have lost: the tries still count until the app closes

    /// <summary>Seconds left of a running wait, 0 when none; a finished wait is cleared.</summary>
    public async Task<int> SecondsLeftAsync()
    {
        PasscodeTriesState state = await LoadAsync();
        if (!state.Waiting)
        {
            return 0;
        }

        (long left, PasscodeTriesState current) = Remaining(state);
        if (left <= 0)
        {
            await SaveAsync(default);
            return 0;
        }

        if (current != state)
        {
            await SaveAsync(current);
        }

        return (int)Math.Min(WaitSeconds, (left + 999) / 1000);
    }

    /// <summary>Counts one wrong try; true when it was the fifth and started the wait (and <c>waitStarted</c> ran). A try made during a wait is not counted.</summary>
    public async Task<bool> RecordWrongAsync()
    {
        if (await SecondsLeftAsync() > 0)
        {
            return false;
        }

        PasscodeTriesState state = await LoadAsync();
        int wrong = state.Wrong + 1;
        if (wrong < MaxWrong)
        {
            await SaveAsync(new PasscodeTriesState(wrong, false, 0, 0));
            return false;
        }

        await SaveAsync(new PasscodeTriesState(wrong, true, clock.UtcNow.ToUnixTimeMilliseconds(), clock.BootMs));
        waitStarted?.Invoke();
        return true;
    }

    /// <summary>A right try forgets the wrong tries. True when the count reads back as cleared; false when the erase failed (the count is then kept in memory until the app closes, and the caller sees it).</summary>
    public async Task<bool> RecordRightAsync()
    {
        await SaveAsync(default);
        return _unsaved is null;
    }

    public async Task<int> TriesLeftAsync() => Math.Max(0, MaxWrong - (await LoadAsync()).Wrong);

    private (long Left, PasscodeTriesState State) Remaining(PasscodeTriesState state)
    {
        long bootElapsed = clock.BootMs - state.BootMs;
        if (bootElapsed >= 0)
        {
            return (Math.Min(WaitMs, WaitMs - bootElapsed), state);
        }

        long wallElapsed = clock.UtcNow.ToUnixTimeMilliseconds() - state.WallMs;
        if (wallElapsed >= 0)
        {
            return (Math.Min(WaitMs, WaitMs - wallElapsed), state);
        }

        return (WaitMs, state with { WallMs = clock.UtcNow.ToUnixTimeMilliseconds(), BootMs = clock.BootMs }); // a clock set back: the 30 seconds run from now, once
    }

    private async Task<PasscodeTriesState> LoadAsync()
    {
        if (_unsaved is { } unsaved)
        {
            return unsaved;
        }

        try
        {
            return PasscodeTriesState.Read(await secrets.GetAsync(PasscodeKeys.Tries));
        }
        catch (Exception)
        {
            // no-fallback: an unreadable record counts as no wrong tries; the passcode still has to be right
            return default;
        }
    }

    private async Task SaveAsync(PasscodeTriesState state)
    {
        if (state == default)
        {
            _unsaved = await PasscodeErase.AskAsync(secrets, PasscodeKeys.Tries) ? null : state;
            return;
        }

        try
        {
            await secrets.SetAsync(PasscodeKeys.Tries, PasscodeTriesState.Write(state));
            _unsaved = null;
        }
        catch (Exception)
        {
            // no-fallback: a store that cannot write must not stop the lock from answering; the count is kept here until the app closes
            _unsaved = state;
        }
    }
}

/// <summary>How one try of the passcode ended.</summary>
public enum PasscodeOutcome
{
    /// <summary>There is no passcode (none made, or the store cannot be read): the lock uses its other ways.</summary>
    NoPasscode,

    /// <summary>The numbers are right.</summary>
    Right,

    /// <summary>Wrong; more tries are left.</summary>
    Wrong,

    /// <summary>Wrong, and it was the fifth: the 30-second wait has started.</summary>
    WaitStarted,

    /// <summary>A wait is running; the try was not looked at.</summary>
    Waiting,
}

/// <summary>The answer to one try: its outcome, the seconds of wait left and the tries left before a wait.</summary>
public readonly record struct PasscodeCheck(PasscodeOutcome Outcome, int SecondsLeft, int TriesLeft);

/// <summary>
/// The one place a try of the passcode is judged (Slice 826 B1): the vault says right or wrong, the tries count and keep the wait.
/// One try at a time (part D): two at once would both read the same count, and a wrong one would go uncounted.
/// </summary>
public sealed class PasscodeLock(PasscodeVault vault, PasscodeTries tries)
{
    private readonly SemaphoreSlim _one = new(1, 1);

    public Task<PasscodeCheck> CheckAsync(string digits) => AloneAsync(() => JudgeAsync(digits));

    /// <summary>Seconds left of a running wait, 0 when none: what the passcode screen shows when it opens.</summary>
    public Task<int> WaitLeftAsync() => AloneAsync(tries.SecondsLeftAsync);

    private async Task<T> AloneAsync<T>(Func<Task<T>> work)
    {
        await _one.WaitAsync();
        try
        {
            return await work();
        }
        finally
        {
            _one.Release();
        }
    }

    private async Task<PasscodeCheck> JudgeAsync(string digits)
    {
        if (!await vault.ExistsAsync())
        {
            return new PasscodeCheck(PasscodeOutcome.NoPasscode, 0, PasscodeTries.MaxWrong);
        }

        int waiting = await tries.SecondsLeftAsync();
        if (waiting > 0)
        {
            return new PasscodeCheck(PasscodeOutcome.Waiting, waiting, 0);
        }

        if (await vault.VerifyAsync(digits))
        {
            await tries.RecordRightAsync();
            return new PasscodeCheck(PasscodeOutcome.Right, 0, PasscodeTries.MaxWrong);
        }

        bool started = await tries.RecordWrongAsync();
        return started
            ? new PasscodeCheck(PasscodeOutcome.WaitStarted, PasscodeTries.WaitSeconds, 0)
            : new PasscodeCheck(PasscodeOutcome.Wrong, 0, await tries.TriesLeftAsync());
    }
}
