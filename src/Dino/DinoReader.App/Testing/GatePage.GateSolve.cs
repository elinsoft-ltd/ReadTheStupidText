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

	/// <summary>The way the next gate is opened by; null when nothing is armed.</summary>
	internal static LockDoor? SolveNext { get; set; }

	partial void SumStepShown()
	{
		if (SolveNext != LockDoor.Sum)
		{
			return;
		}

		SolveNext = null;
		Dispatcher.DispatchDelayed(SolveDelay, SolveSum);
	}

	// Slice 826: a gate that opened on another way goes to the armed one; there the passcode is typed on the pad's own path. A face, a finger and the phone's code are answered by the device-unlock hook.
	partial void DoorShown()
	{
		if (SolveNext is not { } way)
		{
			return;
		}

		if (_flow!.Door != way)
		{
			Dispatcher.DispatchDelayed(SolveDelay, () => OpenArmed(way));
		}
		else if (way != LockDoor.Sum)
		{
			SolveNext = null;
			Dispatcher.DispatchDelayed(SolveDelay, () => SolveWay(way));
		}
	}

	private void OpenArmed(LockDoor way)
	{
		if (!_closing && _flow!.Door != way)
		{
			OpenDoor(way);
		}
	}

	private void SolveWay(LockDoor way)
	{
		if (way == LockDoor.Passcode)
		{
			foreach (char digit in DinoReader.Testing.DinoTestCommands.TestPasscode)
			{
				PressPasscodeKey(digit.ToString());
			}
		}

		Dispatcher.DispatchDelayed(SolveDelay, () => TestHookLog.Write($"{TestHookLog.HookPrefix} gate-solve {(_closing ? "passed" : $"{TestHookDispatcher.Failed} {LockDoors.NameOf(way)} refused")}"));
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
