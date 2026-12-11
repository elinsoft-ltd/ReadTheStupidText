#if DEBUG || DINO_TEST_BOOKS // Debug app builds and the DinoReader.Tests link (it defines DINO_TEST_BOOKS); never in a Release app
namespace DinoReader.Testing;

/// <summary>
/// Pure part of the Debug <c>lock-countdown mode=hide|show</c> hook (Slice 504 item 7b): while hidden, the grown-ups corner's "Unlocked · NNNs" chip (id <c>LockChip</c>, <c>UnlockChip</c> in
/// <c>LockBar.cs</c>) keeps its lock icon but shows no words, so a store shot 6 carries no live countdown that differs per device. The flag is process-wide and starts off (shown).
/// </summary>
internal static class CountdownHidePlan
{
	internal const string HideName = "hide";
	internal const string ShowName = "show";

	/// <summary>True while the chip's countdown words are held back.</summary>
	internal static bool Hidden { get => _hidden; private set => _hidden = value; } // the hook thread writes it, the UI thread reads it: volatile

	private static volatile bool _hidden;

	/// <summary>Reads the <c>mode</c> word: false (with the reason) for anything but <c>hide</c> and <c>show</c>.</summary>
	internal static bool TryApply(string mode, out string error)
	{
		error = string.Empty;
		if (mode is HideName or ShowName)
		{
			Hidden = mode == HideName;
			return true;
		}

		error = $"bad mode '{mode}'";
		return false;
	}

	/// <summary>The chip's words: the empty string while hidden, else <paramref name="text"/> unchanged.</summary>
	internal static string TextFor(string text) => Hidden ? string.Empty : text;
}
#endif
