using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 826 D2: the family's choice of ways to open the grown-up lock (which are on, and the default), kept in the app's own settings. It holds no secret: the passcode lives in <see cref="PasscodeStore"/> and the faces and fingers stay with the phone.
/// Nothing saved, or a damaged record, is null: the lock is then the hold and the sum, as before. Part E's page saves it; until then only the Debug hook <c>lock-ways</c> does.
/// </summary>
internal static class LockWaysStore
{
	private const string WaysKey = "dino.lock.ways";

	public static LockWays? Read() => LockWays.Read(Preferences.Default.Get<string?>(WaysKey, null));

	public static void Save(LockWays ways) => Preferences.Default.Set(WaysKey, ways.Write());

	public static void Clear() => Preferences.Default.Remove(WaysKey);
}
