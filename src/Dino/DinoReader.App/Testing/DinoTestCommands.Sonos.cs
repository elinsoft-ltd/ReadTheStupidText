#if DEBUG
namespace DinoReader.Testing;

/// <summary>
/// Slice 504 item B4 (Debug only): <c>sonos-hand-back</c> arms a one-time test hand-back. A Connect on the Sonos link page asks the grown-up gate first, as always; the first one that passes it takes
/// the hook, sends nothing to the Worker or the store, remembers no proof, and hands back <c>dinoreader://sonos-done/addAccount?code=..&amp;state=..</c> (made-up values). On Android a Sonos caller that waits for a result gets those values as the
/// activity result; with no caller nothing takes that address, so it is a failed hand-back ("Try again"). On iOS the app itself takes it (its own scheme) and <c>SonosLinkRouter</c> ignores it, so the app stays in front.
/// Outcome: <c>HOOK sonos-hand-back armed</c>.
/// Slice 771 part C: while the pretend store is on (<c>fake-purchases mode=on</c>) the Connect first runs the Plus rule against it, still without the Worker: <c>fake-subscription state=active</c> is "with Plus" (the armed hand-back then runs, logging
/// <c>[SonosLink] test hand-back after the plus rule</c>), <c>state=expired</c> is "without Plus" (<c>[SonosLink] store says no plan</c>, nothing is linked, the button opens Dino Plus) and <c>fake-purchases ... offline=1</c> is "store not reached"
/// (<c>[SonosLink] store not reached</c>). With no pretend store the hook is as before: no store, no Worker.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string SonosHandBackName = "sonos-hand-back";

	private static void SonosHandBackHook()
	{
		SonosTestHandBack.Arm();
		Log($"{SonosHandBackName} armed");
	}
}

/// <summary>The armed state of the Sonos test hand-back; taken once by the link page's Connect.</summary>
internal static class SonosTestHandBack
{
	internal static readonly Uri Callback = new("dinoreader://sonos-done");
	private static bool _armed;

	internal static void Arm() => _armed = true;

	/// <summary>True once after <see cref="Arm"/>: the caller uses <see cref="Callback"/> instead of asking the Worker.</summary>
	internal static bool TryTake()
	{
		bool was = _armed;
		_armed = false;
		return was;
	}
}
#endif
