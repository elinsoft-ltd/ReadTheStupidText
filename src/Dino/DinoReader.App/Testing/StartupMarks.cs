#if DEBUG
using System.Diagnostics;
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader.Testing;

/// <summary>
/// Slice 631 item 1 (Debug builds only, never Release, never analytics): time marks along the cold start, so the stall meter's first window (<c>since=setup</c>) is split into named pieces. Each mark writes
/// <c>[Start] &lt;name&gt; at=&lt;ms since the process started&gt; delta=&lt;ms since the previous mark&gt;</c> (hook log and layout-trace.log, like the other stall lines). The marks are the same on both platforms except for the platform's own hooks:
/// Android activity create, iOS scene connect (both from <c>MauiProgram</c>), the app object's build (<c>CreateMauiApp</c>), then the window's first page: handler created, first layout. Marks made before the log can be written
/// (inside <c>CreateMauiApp</c>) are kept and written by <see cref="Flush"/>, which <c>CreateMauiApp</c> calls once it is done.
/// </summary>
internal static class StartupMarks
{
	private static readonly Stopwatch Clock = Stopwatch.StartNew();
	private static readonly long ProcessAgeAtStartMilliseconds = ProcessAge();
	private static readonly object Gate = new();
	private static readonly List<string> Pending = [];
	private static bool _flushed;
	private static long _previous;

	/// <summary>Notes that <paramref name="name"/> happened now; the line is written at once after <see cref="Flush"/>, kept until then.</summary>
	internal static void Mark(string name)
	{
		string line;
		lock (Gate)
		{
			long now = Clock.ElapsedMilliseconds;
			line = $"[Start] {name} at={ProcessAgeAtStartMilliseconds + now} delta={now - _previous}";
			_previous = now;
			if (!_flushed)
			{
				Pending.Add(line);
				return;
			}
		}

		LayoutPassTrace.Note(line);
	}

	/// <summary>Writes the marks kept so far and every later mark at once. Call once the app's services exist (the log needs them).</summary>
	internal static void Flush()
	{
		List<string> lines;
		lock (Gate)
		{
			_flushed = true;
			lines = [.. Pending];
			Pending.Clear();
		}

		lines.ForEach(LayoutPassTrace.Note);
	}

	/// <summary>Marks the window's first page: its handler created and its first non-empty layout (no Loaded subscription: LifecycleSubscriptionTests keeps those off iOS). Each is written once.</summary>
	internal static void WatchFirstPage(Window window, Page page)
	{
		window.Created += (_, _) => Mark("Window.Created");
		window.Activated += (_, _) => Mark("Window.Activated");
		bool handler = false;
		bool laidOut = false;
		page.HandlerChanged += (_, _) =>
		{
			if (page.Handler is not null && !handler)
			{
				handler = true;
				Mark("FirstPage.HandlerCreated");
			}
		};
		page.SizeChanged += (_, _) =>
		{
			if (!laidOut && page.Width > 0 && page.Height > 0)
			{
				laidOut = true;
				Mark("FirstPage.FirstLayout");
			}
		};
	}

	// The time the process had already run when this class first loaded (Android starts it before CreateMauiApp); 0 when unreadable.
	// iOS has no Process.StartTime (CA1416), so there <c>at=</c> counts from this class's load, which is the first mark's moment.
	private static long ProcessAge()
	{
		if (OperatingSystem.IsIOS())
		{
			return 0;
		}

		try
		{
			using Process process = Process.GetCurrentProcess();
			return Math.Max(0, (long)(DateTime.Now - process.StartTime).TotalMilliseconds);
		}
		catch (Exception)
		{
			// no-fallback: Debug-only diagnostic, the marks then count from the first one
			return 0;
		}
	}
}
#endif
