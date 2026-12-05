#if DEBUG
using DinoReader.Core;
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader.Testing;

/// <summary>
/// Slice 403 item 13: <c>fold-state mode=none|fold8-outer|fold8-inner|ultra-outer|ultra-inner|duo-outer|duo-inner</c> sets <see cref="FoldState"/> as the platform adapter would (an inner screen's gutter is the middle of the window),
/// so a Maestro flow on an emulator sized as a Fold profile (<c>tools/emulator/fold-profiles.json</c>, <c>new-avd.ps1 -Fold</c>) shows the open book, and a fold or unfold is two calls. The real hinge is owed to a foldable device
/// (the slice's Not yet verified). Outcome: <c>HOOK fold-state ok &lt;mode&gt;</c> or <c>failed bad mode</c>.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string FoldStateName = "fold-state";

	private static double WindowWidth()
	{
		double window = Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Width ?? -1;
		if (window > 0)
		{
			return window;
		}

		Microsoft.Maui.Devices.DisplayInfo display = Microsoft.Maui.Devices.DeviceDisplay.Current.MainDisplayInfo;
		return display.Width / display.Density; // no window yet: the display is the best answer
	}

	private static string FoldStateHook(TestHookCommand command)
	{
		string mode = command.Get(ModeKey, string.Empty);
		double width = WindowWidth(); // review 2 #10: the window's width (split-screen and free-form windows are narrower than the display)
		if (!FoldLayout.TryParseHook(mode, width, out FoldScreen screen, out FoldGutter? gutter))
		{
			Log($"{FoldStateName} failed bad mode {mode}");
			return StartedOutcome;
		}

		MainThread.BeginInvokeOnMainThread(() => FoldState.Set(screen, gutter));
		Log($"{FoldStateName} ok {mode}");
		return StartedOutcome;
	}
}
#endif
