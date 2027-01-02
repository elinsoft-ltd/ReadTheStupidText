using System.Globalization;
using System.Security.Cryptography;

namespace DinoReader.Core;

/// <summary>The names the lock's secrets are kept under in the phone's secure storage (Slice 826 part B). Only the App's <c>PasscodeStore</c> reads them.</summary>
public static class PasscodeKeys
{
    public const string Hash = "dino.lock.passcode";
    public const string Tries = "dino.lock.tries";
}

/// <summary>The phone's secure storage as the passcode sees it (Keychain on iPhone, Keystore on Android): text in, text out, by key.</summary>
public interface IPasscodeSecrets
{
    Task<string?> GetAsync(string key);

    Task SetAsync(string key, string value);

    void Remove(string key);
}

/// <summary>
/// The Dino passcode (Slice 826 B2): 4 numbers, kept only as a random salt and a slow hash (PBKDF2, SHA-256), never as the numbers. The stored text is
/// <c>v1$sha256$&lt;iterations&gt;$&lt;salt&gt;$&lt;hash&gt;</c>. Four numbers are few, so the tries limit (<see cref="PasscodeTries"/>) is the real guard; the hash only keeps the numbers off the disk.
/// </summary>
public static class Passcode
{
    public const int Length = 4;
    public const int SaltBytes = 16;
    public const int HashBytes = 32;
    public const int Iterations = 210_000;
    private const int MaxIterations = 5_000_000;
    private const string Version = "v1";
    private const string Algorithm = "sha256";
    private const char Separator = '$';

    public static bool IsValid(string? digits) => digits is { Length: Length } && digits.All(c => c is >= '0' and <= '9');

    /// <summary>The text to store for <paramref name="digits"/>: a new salt each time.</summary>
    public static string Make(string digits, int iterations = Iterations)
    {
        if (!IsValid(digits))
        {
            throw new ArgumentException("A passcode is 4 numbers.", nameof(digits)); // never the text itself
        }

        byte[] salt = RandomNumberGenerator.GetBytes(SaltBytes);
        byte[] hash = Derive(digits, salt, iterations, HashBytes);
        return string.Join(Separator, Version, Algorithm, iterations.ToString(CultureInfo.InvariantCulture), Convert.ToBase64String(salt), Convert.ToBase64String(hash));
    }

    /// <summary>True only when <paramref name="digits"/> are the numbers <paramref name="stored"/> was made from; a damaged or foreign stored text is never a match and never throws.</summary>
    public static bool Verify(string stored, string digits)
    {
        if (!IsValid(digits) || !TryParse(stored, out int iterations, out byte[] salt, out byte[] expected))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(Derive(digits, salt, iterations, expected.Length), expected);
    }

    /// <summary>False for a damaged or foreign stored text: no number can ever match it, so it is not a passcode.</summary>
    public static bool IsReadable(string stored) => TryParse(stored, out _, out _, out _);

    private static byte[] Derive(string digits, byte[] salt, int iterations, int bytes) =>
        Rfc2898DeriveBytes.Pbkdf2(System.Text.Encoding.ASCII.GetBytes(digits), salt, iterations, HashAlgorithmName.SHA256, bytes);

    private static bool TryParse(string stored, out int iterations, out byte[] salt, out byte[] hash)
    {
        iterations = 0;
        salt = hash = [];
        string[] parts = stored.Split(Separator);
        if (parts.Length != 5 || parts[0] != Version || parts[1] != Algorithm
            || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out iterations) || iterations is < 1 or > MaxIterations)
        {
            return false;
        }

        try
        {
            salt = Convert.FromBase64String(parts[3]);
            hash = Convert.FromBase64String(parts[4]);
        }
        catch (FormatException)
        {
            // no-fallback: a damaged stored text is simply "no match"; the lock then offers the other ways, so nobody is locked out
            return false;
        }

        return salt.Length > 0 && hash.Length > 0;
    }
}

/// <summary>The steps of typing a passcode twice (the board PassMake): type it, type it once more, saved.</summary>
public enum PasscodeStep
{
    First,
    Again,
    Saved,
}

/// <summary>
/// What a number pad does to a passcode being made (Slice 826 B1, the logic of the PassMake board): 4 numbers, then the same 4 again; a mismatch starts over and says so until the next number.
/// It keeps the numbers only while they are typed, and prints nothing of them.
/// </summary>
public sealed class PasscodeEntry
{
    private string _typed = string.Empty;
    private string? _first;
    private string? _saved;

    public PasscodeStep Step => _saved is not null ? PasscodeStep.Saved : _first is not null ? PasscodeStep.Again : PasscodeStep.First;

    /// <summary>How many numbers are typed now (what the dots and a screen reader say), never which.</summary>
    public int Typed => _saved is not null ? Passcode.Length : _typed.Length;

    /// <summary>True from a mismatch until the next number is typed: the page shows "The two didn't match. Start again."</summary>
    public bool Mismatched { get; private set; }

    /// <summary>The passcode, once it was typed twice the same; else null.</summary>
    public string? Value => _saved;

    public void Press(char digit)
    {
        if (_saved is not null || digit is < '0' or > '9' || _typed.Length >= Passcode.Length)
        {
            return;
        }

        _typed += digit;
        if (_typed.Length < Passcode.Length)
        {
            Mismatched = false;
            return;
        }

        Complete();
    }

    public void Delete()
    {
        if (_saved is null && _typed.Length > 0)
        {
            _typed = _typed[..^1];
        }
    }

    // Overridden so no log line, exception or debugger text built from the entry can hold the numbers.
    public override string ToString() => $"{nameof(PasscodeEntry)}({Step})";

    private void Complete()
    {
        if (_first is null)
        {
            _first = _typed;
            _typed = string.Empty;
            Mismatched = false;
        }
        else if (_first == _typed)
        {
            _saved = _typed;
        }
        else
        {
            _first = null;
            _typed = string.Empty;
            Mismatched = true;
        }
    }
}

/// <summary>The passcode's place in the secure storage: exists, save, verify, clear (Slice 826 B2). An unreadable store counts as "no passcode", so the lock offers the other ways and nobody is locked out.</summary>
public sealed class PasscodeVault(IPasscodeSecrets secrets)
{
    private volatile bool _unerased; // a clear that could not be read back (Slice 826 E): the old code opens nothing until a new one is saved

    /// <summary>A passcode that can open the lock: a damaged stored text is none (Slice 826 part D), or a family whose only way is the passcode would be asked for numbers that can never be right. A code that could not be erased is none too.</summary>
    public async Task<bool> ExistsAsync() => !_unerased && await ReadAsync() is { } stored && Passcode.IsReadable(stored);

    public Task SaveAsync(string digits) => SaveAsync(digits, Passcode.Iterations);

    /// <summary>Writes the new hash first (so a failed write keeps the old passcode and its wait), then forgets the wrong tries.</summary>
    public async Task SaveAsync(string digits, int iterations)
    {
        await secrets.SetAsync(PasscodeKeys.Hash, Passcode.Make(digits, iterations));
        _unerased = false; // the new code is the one kept now
        await PasscodeErase.AskAsync(secrets, PasscodeKeys.Tries);
    }

    public async Task<bool> VerifyAsync(string digits) => !_unerased && await ReadAsync() is { } stored && Passcode.Verify(stored, digits);

    /// <summary>
    /// Removes the passcode and its try count (reset, Skip after a passcode was made, the Settings switch turned off). True when both read back as cleared. False when the code could not be erased: the caller sees it, and until a new code is saved
    /// the old one opens nothing (<see cref="ExistsAsync"/> and <see cref="VerifyAsync"/> say no), so a passcode that was switched off never opens the lock.
    /// </summary>
    public async Task<bool> ClearAsync()
    {
        bool hash = await PasscodeErase.AskAsync(secrets, PasscodeKeys.Hash);
        bool tries = await PasscodeErase.AskAsync(secrets, PasscodeKeys.Tries);
        _unerased = !hash;
        return hash && tries;
    }

    // An empty text is a removal that the store would not finish (see PasscodeErase): it counts as no passcode.
    private async Task<string?> ReadAsync()
    {
        try
        {
            return await secrets.GetAsync(PasscodeKeys.Hash) is { Length: > 0 } stored ? stored : null;
        }
        catch (Exception)
        {
            // no-fallback: an unreadable secure store is "no passcode"; the lock then uses the other ways
            return null;
        }
    }
}

/// <summary>
/// Removing a key from the phone's secure storage can fail without an exception (the MAUI call answers false; a busy Keychain item stays). So a removal first writes an empty text over the value (a tombstone every reader counts as "nothing kept"),
/// then removes the key, and is done only when a read-back finds nothing. The same way <c>SonosProofVault</c> does it.
/// </summary>
public static class PasscodeErase
{
    /// <summary>True when the key reads back as nothing kept (absent or empty); false when it still holds a value or cannot be read.</summary>
    public static async Task<bool> AskAsync(IPasscodeSecrets secrets, string key)
    {
        try
        {
            await secrets.SetAsync(key, string.Empty);
        }
        catch (Exception)
        {
            // no-fallback: the tombstone is a first try; the removal below and the read-back decide
        }

        try
        {
            secrets.Remove(key);
            return await secrets.GetAsync(key) is not { Length: > 0 };
        }
        catch (Exception)
        {
            // no-fallback: a store that cannot be read or cleared reports "not erased", and the caller tries again at its next chance
            return false;
        }
    }
}

/// <summary>The mark that says this install has run before; it lives in Preferences, which an uninstall clears (Slice 826 B3).</summary>
public interface IInstallMark
{
    bool IsSet { get; }

    void Set();
}

/// <summary>A reinstall starts clean (Slice 826 B3): the iPhone Keychain outlives an uninstall, so on the first run of an install the lock's own entries are removed. Nothing else in the store is touched (Sonos keeps its own).</summary>
public static class PasscodeFreshInstall
{
    public const string MarkKey = "dino.lock.install_seen";

    /// <summary>A passcode this install wrote is never a leftover of an earlier install: the mark is set after a save, so a clean-up that could not finish earlier never wipes it at the next start.</summary>
    public static void AfterSave(IInstallMark mark) => mark.Set();

    /// <summary>True when this was the first run of the install and both entries read back as cleared; the mark is set only then, so a removal that did not work is tried again at the next start.</summary>
    public static async Task<bool> ApplyAsync(IInstallMark mark, IPasscodeSecrets secrets)
    {
        if (mark.IsSet)
        {
            return false;
        }

        bool hash = await PasscodeErase.AskAsync(secrets, PasscodeKeys.Hash);
        bool tries = await PasscodeErase.AskAsync(secrets, PasscodeKeys.Tries);
        if (!hash || !tries)
        {
            return false;
        }

        mark.Set();
        return true;
    }
}
