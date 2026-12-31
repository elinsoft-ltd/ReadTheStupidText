#if DEBUG
using System.Globalization;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader;

/// <summary>
/// Slice 638: the gate side of the Debug hook <c>gate-solve</c>. Armed, the next gate that reaches its question step (after the real 1 s hold, which the flow still does) types the answer in the digits the pad shows, on the pad's own path, and presses OK,
/// then logs <c>HOOK gate-solve passed</c> or <c>failed &lt;reason&gt;</c>. It works once per arming.
/// </summary>
public partial class GatePage
{
	// Long enough for the finger that held the ring to be lifted before the gate closes under it.
	private static readonly TimeSpan SolveDelay = TimeSpan.FromMilliseconds(1500);

	internal static bool SolveNextSum { get; set; }

	partial void SumStepShown()
	{
		if (!SolveNextSum)
		{
			return;
		}

		SolveNextSum = false;
		Dispatcher.DispatchDelayed(SolveDelay, SolveSum);
	}

	private void SolveSum()
	{
		if (_closing)
		{
			TestHookLog.Write($"{TestHookLog.HookPrefix} gate-solve {TestHookDispatcher.Failed} gate closed before the answer");
			return;
		}

		foreach (char digit in NativeDigits.Shown(_challenge.Answer.ToString(CultureInfo.InvariantCulture), AppResources.BackCover_Digits))
		{
			OnKey(digit.ToString());
		}

		OnKey(OkKey);
		TestHookLog.Write($"{TestHookLog.HookPrefix} gate-solve {(_closing ? "passed" : $"{TestHookDispatcher.Failed} answer refused")}");
	}
}
#endif
