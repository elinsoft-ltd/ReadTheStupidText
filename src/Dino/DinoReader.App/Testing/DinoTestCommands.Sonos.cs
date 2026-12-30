#if DEBUG
namespace DinoReader.Testing;

/// <summary>
/// Slice 504 item B4 (Debug only): <c>sonos-hand-back</c> arms a one-time test hand-back. The next Connect on the Sonos link page sends nothing to the Worker or the store and goes straight to the
/// gate-and-open step with <c>dinoreader://sonos-done</c> (our own scheme, which <c>SonosLinkRouter</c> ignores, so the app stays in front). The proof is not remembered on this path.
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
