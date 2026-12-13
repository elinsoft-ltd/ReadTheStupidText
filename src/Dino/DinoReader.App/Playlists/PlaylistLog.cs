using System.Diagnostics;

namespace DinoReader;

/// <summary>Slice 598 item 14: the playlists' Debug-only log lines. They go to the debug output and to the test log (<c>[Playlist] ...</c>), where a Maestro flow's <c># expect-log:</c> reads which branch ran. Nothing in a release build.</summary>
internal static class PlaylistLog
{
	private const string Prefix = "[Playlist]";

	[Conditional("DEBUG")]
	public static void Write(string line)
	{
		Debug.WriteLine($"{Prefix} {line}");
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"{Prefix} {line}");
#endif
	}
}
