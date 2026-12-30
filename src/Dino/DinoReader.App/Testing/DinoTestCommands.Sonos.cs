#if DEBUG
using Microsoft.Extensions.DependencyInjection;

namespace DinoReader.Testing;

/// <summary>
/// Slice 504 item B4 (Debug only): <c>sonos-hand-back</c> arms a one-time test hand-back. A Connect on the Sonos link page asks the grown-up gate first, as always; the first one that passes it takes
/// the hook, sends nothing to the Worker or the store, remembers no proof, and hands back <c>dinoreader://sonos-done/addAccount?code=..&amp;state=..</c> (made-up values). On Android a Sonos caller that waits for a result gets those values as the
/// activity result; with no caller nothing takes that address, so it is a failed hand-back ("Try again"). On iOS the app itself takes it (its own scheme) and <c>SonosLinkRouter</c> ignores it, so the app stays in front.
/// Outcome: <c>HOOK sonos-hand-back armed</c>.
/// Slice 771 part C: while the pretend store is on (<c>fake-purchases mode=on</c>) the Connect first runs the Plus rule against it, still without the Worker: <c>fake-subscription state=active</c> is "with Plus" (the armed hand-back then runs, logging
/// <c>[SonosLink] test hand-back after the plus rule</c>), <c>state=expired</c> is "without Plus" (<c>[SonosLink] store says no plan</c>, nothing is linked, the button opens Dino Plus) and <c>fake-purchases ... offline=1</c> is "store not reached"
/// (<c>[SonosLink] store not reached</c>). With no pretend store the hook is as before: no store, no Worker.
/// Slice 771 G1 (a check on a real Sonos): sent again while still armed, the hook makes the next Connects REAL ones without a plan. It turns the paid-books switch off for this process, as the remote config would, so the page asks no store and
/// posts the real confirm with no proof (the Worker takes it only while "Sonos needs Plus" is off there; a stored proof of that home is then gone). The second send logs <c>HOOK sonos-hand-back real</c>, a third <c>HOOK sonos-hand-back off</c>;
/// the end of the app's process ends it too. On Android the result logs <c>[SonosLink] result state left out|sent</c>. The Worker counts no confirm of a 99.0.0 build.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string SonosHandBackName = "sonos-hand-back";

	private static void SonosHandBackHook()
	{
		bool wasReal = SonosTestHandBack.ConnectsForReal;
		string step = SonosTestHandBack.Next();
		if (wasReal || SonosTestHandBack.ConnectsForReal) // the plain "armed" leaves a pretend store's forced switch alone
		{
			IPlatformApplication.Current!.Services.GetRequiredService<BookSales>().ForcedEnabled = SonosTestHandBack.ConnectsForReal ? false : null;
		}

		Log($"{SonosHandBackName} {step}");
	}
}

/// <summary>The armed state of the Sonos test hand-back; taken once by the link page's Connect.</summary>
internal static class SonosTestHandBack
{
	internal static readonly Uri Callback = new("dinoreader://sonos-done");
	private const int Armed = 1;
	private const int Real = 2;
	private static readonly string[] StepNames = ["off", "armed", "real"];
	private static int _step;

	/// <summary>True in the "real" step: Connect posts the real confirm, with no proof and no store read.</summary>
	internal static bool ConnectsForReal => _step == Real;

	/// <summary>Goes one step on (armed, real, off) and returns its name.</summary>
	internal static string Next()
	{
		_step = (_step + 1) % StepNames.Length;
		return StepNames[_step];
	}

	/// <summary>True once after the hook armed it: the caller uses <see cref="Callback"/> instead of asking the Worker.</summary>
	internal static bool TryTake()
	{
		bool was = _step == Armed;
		_step = was ? 0 : _step;
		return was;
	}
}
#endif
