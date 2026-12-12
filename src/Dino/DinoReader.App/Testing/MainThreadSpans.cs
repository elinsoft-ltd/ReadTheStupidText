#if DEBUG
using System.Diagnostics;
using DinoReader.Core;
#else
using System.Runtime.CompilerServices;
#endif

namespace DinoReader.Testing;

#if DEBUG
/// <summary>
/// Slice 601 (Debug builds only; a Release build compiles <c>Measure</c> to nothing): what filled a main-thread stall. <c>using (MainThreadSpans.Measure("Name"))</c> around a main-thread piece of work adds its own time (nested spans
/// are taken off the outer one) and a call count to the current window; <see cref="MainThreadStallTrace"/> prints the window's top spans on every stall line. Calls from another thread are ignored.
/// The arithmetic is <see cref="MainThreadSpanRecorder"/> (Core, unit-tested).
/// </summary>
internal static class MainThreadSpans
{
	private static readonly Stopwatch Clock = Stopwatch.StartNew();

	internal static readonly MainThreadSpanRecorder Recorder = new();

	/// <summary>Starts a span; dispose the result to end it. Use in a <c>using</c>, and never across an await (the wait is not main-thread time).</summary>
	internal static SpanScope Measure(string name)
	{
		if (!MainThread.IsMainThread)
		{
			return default;
		}

		Recorder.Begin(name, Clock.ElapsedMilliseconds);
		return new SpanScope(true);
	}

	/// <summary>
	/// Slice 606 part 2: the platform's layout that follows a main-thread apply (UIKit lays out after our code returns, so no span sees it). Call at the end of the apply; the time from the call to the next turn of the main loop is written as
	/// <c>[Layout] after name=&lt;name&gt; ms=&lt;n&gt;</c>, so a 700 ms stall with no span of ours shows which apply it followed.
	/// </summary>
	internal const long AfterLayoutReportMilliseconds = 50; // a quicker turn is no stall and writes no line

	internal static void AfterLayout(string name)
	{
		if (!MainThread.IsMainThread || Microsoft.Maui.Dispatching.Dispatcher.GetForCurrentThread() is not { } dispatcher)
		{
			return;
		}

		long start = Clock.ElapsedMilliseconds;
		dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(1), () =>
		{
			long ms = Clock.ElapsedMilliseconds - start;
			if (ms >= AfterLayoutReportMilliseconds)
			{
				Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Layout] after name={name} ms={ms}");
			}
		});
	}

	internal readonly struct SpanScope(bool open) : IDisposable
	{
		public void Dispose()
		{
			if (open)
			{
				Recorder.End(Clock.ElapsedMilliseconds);
			}
		}
	}
}
#else
/// <summary>Release build: <c>Measure</c> is nothing (see the Debug half of this file).</summary>
internal static class MainThreadSpans
{
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static SpanScope Measure(string name) => default;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static void AfterLayout(string name)
	{
	}

	internal readonly struct SpanScope : IDisposable
	{
		public void Dispose()
		{
		}
	}
}
#endif
