#if DINO_STALL_SPANS
using System.Diagnostics;
using DinoReader.Core;
#else
using System.Runtime.CompilerServices;
#endif

namespace DinoReader.Testing;

#if DINO_STALL_SPANS
/// <summary>
/// Slice 601 (Debug builds, and since Slice 672 a Release build made with <c>-p:DinoStallSpans=true</c>; otherwise <c>Measure</c> compiles to nothing): what filled a main-thread stall. <c>using (MainThreadSpans.Measure("Name"))</c> around a main-thread piece of work adds its own time (nested spans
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
	/// Slice 606 parts 2 and 3: the platform's layout that follows a main-thread apply (UIKit lays out after our code returns, so no span sees it). Call at the end of the apply. Part 3 (iOS: <paramref name="view"/> is the page or view just changed): UIKit lays out and commits after our code returns, in a loop turn of its own, which is the unnamed <c>other</c> of a stall line. Here the layout is forced
	/// now, inside two spans (<c>UIKit.Layout.&lt;name&gt;</c>, <c>UIKit.Commit.&lt;name&gt;</c>), so the stall line names its share; one <c>[Layout] uikit name=&lt;name&gt; layout=&lt;ms&gt; commit=&lt;ms&gt;</c> line is written for every call.
	/// Then the original timer line: <c>[Layout] after name=&lt;name&gt; ms=&lt;n&gt;</c> is written for every call too (part 2 wrote none under 50 ms, so a silent run could not tell "fast" from "never ran").
	/// </summary>
	internal static void AfterLayout(string name, Microsoft.Maui.Controls.VisualElement? view = null)
	{
		if (!MainThread.IsMainThread)
		{
			return;
		}

#if IOS
		ForceUiKitLayout(name, view);
#endif
		if (Microsoft.Maui.Dispatching.Dispatcher.GetForCurrentThread() is not { } dispatcher)
		{
			LayoutPassTrace.Note($"[Layout] after name={name} no-dispatcher");
			return;
		}

		long start = Clock.ElapsedMilliseconds;
		dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(1), () =>
			LayoutPassTrace.Note($"[Layout] after name={name} ms={Clock.ElapsedMilliseconds - start}"));
	}

#if IOS
	private static void ForceUiKitLayout(string name, Microsoft.Maui.Controls.VisualElement? view)
	{
		if (view?.Handler?.PlatformView is not UIKit.UIView platform)
		{
			LayoutPassTrace.Note($"[Layout] uikit name={name} no-platform-view");
			return;
		}

		long start = Clock.ElapsedMilliseconds;
		using (Measure($"UIKit.Layout.{name}"))
		{
			platform.LayoutIfNeeded();
		}

		long afterLayout = Clock.ElapsedMilliseconds;
		using (Measure($"UIKit.Commit.{name}"))
		{
			CoreAnimation.CATransaction.Flush();
		}

		long end = Clock.ElapsedMilliseconds;
		LayoutPassTrace.Note($"[Layout] uikit name={name} layout={afterLayout - start} commit={end - afterLayout}");
	}
#endif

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
/// <summary>A build without <c>DINO_STALL_SPANS</c>: <c>Measure</c> is nothing (see the other half of this file).</summary>
internal static class MainThreadSpans
{
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static SpanScope Measure(string name) => default;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static void AfterLayout(string name, Microsoft.Maui.Controls.VisualElement? view = null)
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
