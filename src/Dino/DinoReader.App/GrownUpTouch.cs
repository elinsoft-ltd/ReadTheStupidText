using DinoReader.Core;
using Microsoft.Maui.Handlers;

namespace DinoReader;

/// <summary>
/// Slice 691: the one entry for "a finger touched the screen" on every platform. Each head has a passive watcher (Android's <c>DispatchTouchEvent</c>, a window-level recogniser on iOS, pointer events on the
/// window's root on Windows) that never swallows or delays a touch and calls <see cref="Observe"/>; typing in a text field calls <see cref="Typed"/>. While the shelf is locked this returns at once, a finger that moves is passed on
/// at most twice a second (<see cref="TouchThrottle"/>), and the clock decides by the area the grown-up is in (a story never gains time, the Store and the other grown-up places do).
/// </summary>
internal static class GrownUpTouch
{
	private static readonly TouchThrottle Throttle = new(TouchThrottle.DefaultMoveIntervalMilliseconds, () => Environment.TickCount64);
	private static GrownUpMode? _mode;

	/// <summary>A finger went down, moved or lifted. Cheap: nothing happens while the shelf is locked.</summary>
	public static void Observe(LockTouchPhase phase)
	{
		GrownUpMode? mode = Mode();
		if (mode is not { IsGrownUp: true } || !Throttle.Allow(phase))
		{
			return;
		}

		mode.Touch(phase);
		if (phase == LockTouchPhase.Down)
		{
			Log($"touch area={mode.Clock.Area} left={mode.Clock.SecondsLeft}"); // Debug only (Log is [Conditional]: no string and no clock read in Release): the flows read which area a touch restarted
		}
	}

	/// <summary>Text changed in a field (the on-screen keyboard may have a window of its own that no touch watcher sees): counts like a moving finger.</summary>
	public static void Typed() => Observe(LockTouchPhase.Move);

	/// <summary>A key press on a desktop keyboard (a page turn in a free preview, arrows in the Store): counts only in the Store, where every action does; the other places already count their keys (<see cref="UiUsage.NoteGrownUpKey"/>).</summary>
	public static void KeyInStore()
	{
		if (Mode()?.Clock.Area == LockArea.Store)
		{
			Observe(LockTouchPhase.Move);
		}
	}

	/// <summary>Registers the text-change watcher once, for every entry and editor of the app.</summary>
	public static void RegisterTyping()
	{
		EntryHandler.Mapper.AppendToMapping(nameof(IText.Text), (handler, _) => TypedIn(handler.VirtualView));
		EditorHandler.Mapper.AppendToMapping(nameof(IText.Text), (handler, _) => TypedIn(handler.VirtualView));
	}

	// Only typing counts: a programmatic set (a handler connecting, a cleared filter) leaves the field unfocused.
	private static void TypedIn(IView? view)
	{
		if (view is VisualElement { IsFocused: true })
		{
			Typed();
		}
	}

	private static GrownUpMode? Mode() => _mode ??= IPlatformApplication.Current?.Services.GetService<GrownUpMode>();

	[System.Diagnostics.Conditional("DEBUG")]
	private static void Log(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Lock] {line}"); // the lock flows' expect-log markers (RTST-TEST tag)
#endif
	}
}
