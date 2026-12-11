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

	internal readonly struct SpanScope : IDisposable
	{
		public void Dispose()
		{
		}
	}
}
#endif
