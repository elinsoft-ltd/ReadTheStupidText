#if DINO_STALL_SPANS
#if DEBUG
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Sirous.Reading.Mobile.Shared.Testing;
#endif

namespace DinoReader.Testing;

/// <summary>
/// Slice 400 item 3 (Debug builds only, never Release, never analytics): watches each page that appears for layout events (<c>SizeChanged</c> and <c>MeasureInvalidated</c>, the
/// latter also raised for a descendant that invalidates its measure) and writes one <c>[Layout] slow page=... passes=... ms=...</c> line when a burst is long or large (<c>LayoutPassTally</c>).
/// Aim: name the page behind the iOS scene-update 0x8BADF00D block (main thread in <c>ContentView layoutSubviews</c>). The counts are events, not native passes, so they point at a page, they do not measure a pass.
/// The line goes to the test-hook log (RTST-TEST tag) and to layout-trace.log in the app's data folder, which dinoreader-ios-sim.yml prints (the iOS unified log does not carry app output).
/// Slice 672: a Release measuring build (<c>DINO_STALL_SPANS</c>) has only <see cref="Note"/> and the file (opened by <see cref="Open"/>); the page watching stays Debug only.
/// </summary>
internal static class LayoutPassTrace
{
	internal const string FileName = "layout-trace.log";
	internal const string StartedLine = "[Layout] trace started";

	private static readonly object FileLock = new();
	private static readonly List<string> Held = []; // lines (StartupMarks, stall lines) written before the first page was attached; the file is created only by Attach (or Open), so in Debug "file exists" still proves a page was reached
	private static bool _attached;
	private static bool _fileStarted;

	/// <summary>Creates the file now, for a build that attaches no page (Release measuring build).</summary>
	internal static void Open()
	{
		if (!_attached)
		{
			StartFile();
		}
	}

#if DEBUG
	private static readonly ConditionalWeakTable<Page, LayoutPassTally> Attached = new();
	private static readonly ConditionalWeakTable<Page, LayoutSourceTally> Sources = new();
	private static readonly ConditionalWeakTable<VisualElement, LayoutSourceTally> Watched = new();
	private static readonly Stopwatch Clock = Stopwatch.StartNew();
	private const int SettledCheckMs = 400; // above the tally's 300 ms quiet gap, so a page that keeps laying out never counts as settled
	private static long _lastEventMs;

	/// <summary>Starts watching <paramref name="page"/> once; a second call for the same page does nothing.</summary>
	internal static void Attach(Page page)
	{
		if (Attached.TryGetValue(page, out _))
		{
			return;
		}

		if (!_fileStarted)
		{
			StartFile(); // a file that exists proves the trace ran; no [Layout] slow line after it means nothing was slow
		}

		var tally = new LayoutPassTally();
		Attached.Add(page, tally);
		string name = page.GetType().Name;
		page.SizeChanged += (_, _) => Count(tally, name, page);
		page.MeasureInvalidated += (_, _) => Count(tally, name, page);
	}

	// Slice 690 item 1: at each slow report every element under the page that is not watched yet is watched (its measure invalidations and size changes are counted by type, id and depth), and the next report
	// names the busiest ones in a "[Layout] source" line, so a page that never settles shows which element keeps invalidating.
	private static void WatchDescendants(Page page, LayoutSourceTally sources)
	{
		Walk(page, 0, sources);
	}

	private static void Walk(IVisualTreeElement parent, int depth, LayoutSourceTally sources)
	{
		foreach (IVisualTreeElement child in parent.GetVisualChildren())
		{
			if (child is VisualElement element && Watched.TryGetValue(element, out _) is false)
			{
				Watched.Add(element, sources);
				string key = LayoutSourceTally.KeyOf(element.GetType().Name, element.AutomationId, depth + 1);
				int childDepth = depth + 1;
				element.MeasureInvalidated += (_, _) => sources.Record(key, childDepth, measure: true);
				element.SizeChanged += (_, _) => sources.Record(key, childDepth, measure: false);
			}

			Walk(child, depth + 1, sources);
		}
	}

	/// <summary>Slice 648 D2: writes <paramref name="line"/> once no page had a layout event for a whole check, or nothing when <paramref name="open"/> turns false first. A flow expects the line, so a page that
	/// lays itself out without end (All books, 640 passes in 8 s) fails the flow.</summary>
	internal static void NoteWhenSettled(IDispatcher dispatcher, string line, Func<bool> open) =>
		dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(SettledCheckMs), () =>
		{
			if (!open())
			{
				return;
			}

			if (Clock.ElapsedMilliseconds - _lastEventMs >= SettledCheckMs)
			{
				Note(line);
				return;
			}

			NoteWhenSettled(dispatcher, line, open);
		});

	private static void Count(LayoutPassTally tally, string pageName, Page page)
	{
		_lastEventMs = Clock.ElapsedMilliseconds;
		if (tally.Record(Clock.ElapsedMilliseconds) is { } report)
		{
			string line = LayoutPassTally.Format(pageName, report);
			TestHookLog.Write(line);
			WriteFile(line);
			NoteSources(page, pageName, report.Count);
		}
	}

	// The first report of a burst starts the watch (nothing is known yet), each later one names what the elements raised since the one before.
	private static void NoteSources(Page page, string pageName, int passes)
	{
		LayoutSourceTally sources = Sources.GetValue(page, _ => new LayoutSourceTally());
		string top = sources.TakeTop();
		WatchDescendants(page, sources);
		if (top.Length > 0)
		{
			Note(LayoutSourceTally.Format(pageName, passes, top));
		}
	}
#endif

	/// <summary>Slice 601: one more diagnostic line (the subscription flip's shelf and rebuild markers) to the hook log (Debug) and to layout-trace.log, so the iOS run sees it next to the [Layout] slow lines.</summary>
	internal static void Note(string line)
	{
#if DEBUG
		TestHookLog.Write(line);
#endif
		WriteFile(line);
	}

	// The first Attach creates the file with the started line, then the lines held until then.
	private static void StartFile()
	{
		lock (FileLock)
		{
			_attached = true;
			WriteFile(StartedLine);
			Held.ForEach(WriteFile);
			Held.Clear();
		}
	}

	// The file is truncated by the first write of each app start, so a kept data folder never mixes launches.
	private static void WriteFile(string line)
	{
		try
		{
			lock (FileLock)
			{
				if (!_attached)
				{
					Held.Add(line);
					return;
				}

				string path = Path.Combine(FileSystem.AppDataDirectory, FileName);
				if (_fileStarted)
				{
					File.AppendAllText(path, line + "\n");
				}
				else
				{
					_fileStarted = true;
					File.WriteAllText(path, line + "\n");
				}
			}
		}
		catch (Exception)
		{
			// no-fallback: Debug-only diagnostics file; a failed write must not change the page
		}
	}
}
#endif
