using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 826 B2, B3: the only class that reaches the passcode's secure storage. The numbers go in once as a salted slow hash (<see cref="Passcode"/>) and never come back out; the wrong-try count and the wait survive a restart.
/// SecureStorage is the Keychain on iPhone and the Keystore on Android. Nothing here logs, counts or returns the numbers.
/// </summary>
internal static class PasscodeStore
{
	private static readonly IPasscodeSecrets Secrets = new SecureStorageSecrets();
	private static readonly PasscodeVault Vault = new(Secrets);
	private static readonly PasscodeLock Gate = new(Vault, new PasscodeTries(Secrets, new SystemPasscodeClock(), PasscodeUsageCounter.Events.Wait));

	private static Task _fresh = Task.CompletedTask; // the first-run clean-up; every call below waits for it

	public static async Task<bool> ExistsAsync()
	{
		await _fresh;
		return await Vault.ExistsAsync();
	}

	/// <summary>Keeps <paramref name="digits"/> (4 numbers) as a salted hash, writing the new one first so a failed write keeps the old passcode, then forgetting the wrong tries.</summary>
	public static async Task SaveAsync(string digits)
	{
		await _fresh;
		await Vault.SaveAsync(digits);
		PasscodeFreshInstall.AfterSave(new PreferencesMark()); // this install wrote it: the next start never wipes it as a leftover
	}

	/// <summary>Erases the passcode and its tries; false when it could not be erased (the old code then opens nothing until a new one is made).</summary>
	public static async Task<bool> ClearAsync()
	{
		await _fresh;
		return await Vault.ClearAsync();
	}

	/// <summary>One try: right, wrong, the wait started, or waiting (part D's lock page).</summary>
	public static async Task<PasscodeCheck> CheckAsync(string digits)
	{
		await _fresh;
		return await Gate.CheckAsync(digits);
	}

	/// <summary>Seconds left of the 30-second wait, 0 when none runs (also after a restart of the app).</summary>
	public static async Task<int> WaitLeftAsync()
	{
		await _fresh;
		return await Gate.WaitLeftAsync();
	}

	/// <summary>A reinstall starts clean, also on iPhone where the Keychain outlives the app: on the first run of an install the lock's own entries are cleared and read back (called once at start; it never blocks the start, and every call here waits for it).</summary>
	public static void ResetOnFreshInstall() => _fresh = ResetAsync();

	private static async Task ResetAsync()
	{
		try
		{
			await Task.Run(() => PasscodeFreshInstall.ApplyAsync(new PreferencesMark(), Secrets));
		}
		catch (Exception)
		{
			// no-fallback: an unreadable secure store at start is "no passcode" (the lock then uses its other ways), the mark stays unset so the next start tries again, and the app still opens
		}
	}

	private sealed class PreferencesMark : IInstallMark
	{
		public bool IsSet => Preferences.Default.Get(PasscodeFreshInstall.MarkKey, false); // Preferences, which an uninstall clears

		public void Set() => Preferences.Default.Set(PasscodeFreshInstall.MarkKey, true);
	}

	private sealed class SecureStorageSecrets : IPasscodeSecrets
	{
		public Task<string?> GetAsync(string key) => SecureStorage.Default.GetAsync(key);

		public Task SetAsync(string key, string value) => SecureStorage.Default.SetAsync(key, value);

		public void Remove(string key) => SecureStorage.Default.Remove(key);
	}
}
