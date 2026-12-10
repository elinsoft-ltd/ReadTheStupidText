#if DEBUG
using System.Diagnostics;
using DinoReader.Core;

namespace DinoReader.Testing;

/// <summary>
/// Slice 601 (Debug builds only, never Release, never analytics): the main-thread stall meter. The layout tally counts layout events and the age of a burst, not main-thread time (a 3-book shelf printed 371 to 1043 ms with no hang), so the verdict is this meter: a background timer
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
		string line = $"[Main] worst stall ms={Meter.TakeWorst()} since={(string.IsNullOrWhiteSpace(label) ? "start" : label.Trim())}";
		LayoutPassTrace.Note(line);
		return line;
	}

	private static void Tick()
	{
		if (Meter.OnTimer(Clock.ElapsedMilliseconds) is { } tick)
		{
			MainThread.BeginInvokeOnMainThread(() => Ran(tick));
		}
	}

	private static void Ran(StallTick tick)
	{
		if (Meter.OnTickRan(tick, Clock.ElapsedMilliseconds) is { } stall)
		{
			LayoutPassTrace.Note($"[Main] stall ms={stall}");
		}
	}
}
#endif
