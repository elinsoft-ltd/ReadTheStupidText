#if DEBUG || DINO_TEST_BOOKS
using DinoReader.Core;

namespace DinoReader.Testing;

/// <summary>
/// Slice 701 part D: <c>tour mode=done|reset|step1..step5|state</c> (step3 to step5 are the retired stops an older app saved; the tour settles them as done, Slice 778). A first run now ends in the two-stop tour, so a flow about something else sets it <c>done</c> (the next end of setup then lands as before), and the
/// tour's own flows use <c>reset</c> (nothing saved, not done) and <c>stepN</c> (resume at step N, as a closed app would). Reachable in a Release test package through the Windows head's <c>tour.request</c> file
/// (<c>Platforms/Windows/FullShelfRequest.cs</c>); outcome <c>HOOK tour ok &lt;mode&gt;</c>, and <c>state</c> logs <c>[Tour] state step=N done=yes|no</c>.
/// </summary>
internal static class TourHook
{
	internal const string Name = "tour";
	internal const string ModeDone = "done";
	internal const string ModeReset = "reset";
	internal const string ModeState = "state";
	private const string StepPrefix = "step";

	/// <summary>
	/// Slice 701 part F: <c>skip-first-run</c> calls this. Every install with no tour state would now get the tour at its first unlock, so a skipped first run marks a tour that never began as done; a flow about the tour
	/// or an old-app user opts in with <c>tour mode=reset</c> afterwards. A tour already saved part way (or done) is left as it is.
	/// </summary>
	internal static void MarkDoneUnlessStarted()
	{
		var store = new PreferencesTourStore();
		if (new TourProgress(store).NeverStarted)
		{
			store.Done = true;
		}
	}

	/// <summary>Applies the mode; returns the outcome text that follows <c>HOOK tour</c>.</summary>
	internal static string Apply(string mode)
	{
		var store = new PreferencesTourStore();
		if (mode == ModeDone)
		{
			store.Done = true;
			store.Step = 0;
		}
		else if (mode == ModeReset)
		{
			store.Done = false;
			store.Step = 0;
		}
		else if (mode.StartsWith(StepPrefix, StringComparison.Ordinal) && int.TryParse(mode.AsSpan(StepPrefix.Length), out int number) && TourSteps.IsSavedNumber(number))
		{
			store.Done = false;
			store.Step = number;
		}
		else if (mode != ModeState)
		{
			return $"failed bad mode {mode}";
		}

#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Tour] state step={store.Step} done={(store.Done ? "yes" : "no")}"); // Mobile.Shared's TestHookLog is compiled in Debug only (as FakePurchases does)
#endif
		TourSession.RewindForTest();
		TourSession.Changed();
		return $"ok {mode}";
	}
}
#endif
