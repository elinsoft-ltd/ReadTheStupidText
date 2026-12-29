#if DINO_STALL_SPANS
using System.Diagnostics;
using DinoReader.Core;

namespace DinoReader.Testing;

/// <summary>
/// Slice 601 (Debug builds, and since Slice 672 a Release measuring build with <c>DINO_STALL_SPANS</c>; never a store build, never analytics): the main-thread stall meter. The layout tally counts layout events and the age of a burst, not main-thread time (a 3-book shelf printed 371 to 1043 ms with no hang), so the verdict is this meter: a background timer
/// posts a tick to the main thread every <see cref="PeriodMilliseconds"/> and <see cref="MainThreadStallMeter"/> measures how long it waited to run. A wait of 250 ms or more writes <c>[Main] stall ms=&lt;n&gt;</c> when the stall ENDS (through <see cref="LayoutPassTrace.Note"/>:
/// the hook log and layout-trace.log); the <c>main-stall</c> hook writes <c>[Main] worst stall ms=&lt;n&gt; since=&lt;label&gt;</c> and starts counting again. It starts with the Debug hooks (<see cref="Start"/>), once.
/// </summary>
internal static class MainThreadStallTrace
{
	private const int PeriodMilliseconds = 100;

	private static readonly MainThreadStallMeter Meter = new();
	private static readonly Stopwatch Clock = Stopwatch.StartNew();
	private static Timer? _timer;

	/// <summary>Starts the timer once; a second call does nothing.</summary>
	internal static void Start() => _timer ??= new Timer(_ => Tick(), null, PeriodMilliseconds, PeriodMilliseconds);

	/// <summary>The <c>main-stall</c> hook: writes the worst stall since the last report under <paramref name="label"/> (what the flow just did) and starts counting again.</summary>
	internal static string Report(string label)
	{
		long worst = Meter.TakeWorst();
		string spans;
		lock (Gate)
		{
			spans = worst > 0 && worst == _worstStall ? _worstSpans : MainThreadSpanRecorder.Format(worst, []); // a worst wait under the stall threshold has no spans kept
			_worstStall = 0;
			_worstSpans = string.Empty;
		}

		string line = $"[Main] worst stall ms={worst} since={(string.IsNullOrWhiteSpace(label) ? "start" : label.Trim())} {spans}";
		LayoutPassTrace.Note(line);
		return line;
	}

	// Slice 746 line g: Windows finds its main thread through the active window, and MainThread throws "Unable to find main thread" on the timer's thread (the app ends) until there is one.
	// The timer starts in MauiProgram, before the first window, so its ticks are skipped (not posted, not counted as a wait) until then. Android and iOS always have one.
	private static bool HasMainThread =>
#if WINDOWS
		WindowStateManager.Default.GetActiveWindow()?.DispatcherQueue is not null;
#else
		true;
#endif

	private static void Tick()
	{
		if (HasMainThread && Meter.OnTimer(Clock.ElapsedMilliseconds) is { } tick)
		{
			MainThreadSpans.Recorder.ResetWindow(); // the window is what the main thread did from this post to the tick running
			MainThread.BeginInvokeOnMainThread(() => Ran(tick));
		}
	}

	// Main thread. The window is taken at every run (it starts again with the next post); a stall's line names what filled it (Slice 601: the meter said how long, not what).
	private static void Ran(StallTick tick)
	{
		IReadOnlyList<SpanTotal> window = MainThreadSpans.Recorder.TakeWindow();
		if (Meter.OnTickRan(tick, Clock.ElapsedMilliseconds) is { } stall)
		{
			string spans = MainThreadSpanRecorder.Format(stall, window);
			lock (Gate)
			{
				if (stall >= _worstStall)
				{
					_worstStall = stall;
					_worstSpans = spans;
				}
			}

			LayoutPassTrace.Note($"[Main] stall ms={stall} {spans}");
		}
	}

	private static readonly object Gate = new();
	private static long _worstStall; // the worst stall since the last Report, and its span text
	private static string _worstSpans = string.Empty;
}
#endif
