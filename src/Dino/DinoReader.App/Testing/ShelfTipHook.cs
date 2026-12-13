#if DEBUG || DINO_TEST_BOOKS
using DinoReader.Core;

namespace DinoReader.Testing;

/// <summary>
/// Slice 618 review: <c>shelf-tip mode=on|off|reset</c>. A test build keeps the one-time shelf menu tip off (<see cref="ShelfMenuTip.Suppressed"/>), because the flows and VM checks tap a book's dots button
/// (TileMore) right after the first unlock and the dimming tip would swallow that tap. <c>on</c> lets the tip show at the next unlock (the check of the tip itself), <c>off</c> suppresses it again, <c>reset</c> clears the
/// shown key so it can show again. Reachable in a Release test package through the Windows head's <c>shelf-tip.request</c> file (<c>Platforms/Windows/FullShelfRequest.cs</c>); outcome <c>HOOK shelf-tip ok &lt;mode&gt;</c>.
/// </summary>
internal static class ShelfTipHook
{
	internal const string Name = "shelf-tip";
	internal const string ModeOn = "on";
	internal const string ModeOff = "off";
	internal const string ModeReset = "reset";

	/// <summary>Applies the mode; returns the outcome text that follows <c>HOOK shelf-tip</c>.</summary>
	internal static string Apply(string mode)
	{
		switch (mode)
		{
			case ModeOn:
				ShelfMenuTip.Suppressed = false;
				break;
			case ModeOff:
				ShelfMenuTip.Suppressed = true;
				break;
			case ModeReset:
				Preferences.Default.Remove(ShelfMenuTipRule.ShownKey);
				break;
			default:
				return $"failed bad mode {mode}";
		}

		return $"ok {mode}";
	}
}
#endif
