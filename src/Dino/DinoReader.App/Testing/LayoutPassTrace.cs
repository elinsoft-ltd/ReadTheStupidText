#if DEBUG
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader.Testing;

/// <summary>
/// Slice 400 item 3 (Debug builds only, never Release, never analytics): watches each page that appears for layout events (<c>SizeChanged</c> and <c>MeasureInvalidated</c>, the
/// latter also raised for a descendant that invalidates its measure) and writes one <c>[Layout] slow page=... passes=... ms=...</c> line when a burst is long or large (<see cref="LayoutPassTally"/>).
/// Aim: name the page behind the iOS scene-update 0x8BADF00D block (main thread in <c>ContentView layoutSubviews</c>). The counts are events, not native passes, so they point at a page, they do not measure a pass.
/// The line goes to the test-hook log (RTST-TEST tag) and to layout-trace.log in the app's data folder, which dinoreader-ios-sim.yml prints (the iOS unified log does not carry app output).
/// </summary>
internal static class LayoutPassTrace
{
	internal const string FileName = "layout-trace.log";
	internal const string StartedLine = "[Layout] trace started";

	private static readonly ConditionalWeakTable<Page, LayoutPassTally> Attached = new();
	private static readonly Stopwatch Clock = Stopwatch.StartNew();
	private static readonly object FileLock = new();
	private static readonly List<string> Held = []; // lines (StartupMarks, stall lines) written before the first page was attached; the file is created only by Attach, so "file exists" still proves a page was reached
	private static bool _attached;
	private static bool _fileStarted;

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
		page.SizeChanged += (_, _) => Count(tally, name);
		page.MeasureInvalidated += (_, _) => Count(tally, name);
	}

	/// <summary>Slice 601: one more diagnostic line (the subscription flip's shelf and rebuild markers) to the hook log and to layout-trace.log, so the iOS run sees it next to the [Layout] slow lines.</summary>
	internal static void Note(string line)
	{
		TestHookLog.Write(line);
		WriteFile(line);
	}

	private static void Count(LayoutPassTally tally, string pageName)
	{
		if (tally.Record(Clock.ElapsedMilliseconds) is { } report)
		{
			string line = LayoutPassTally.Format(pageName, report);
			TestHookLog.Write(line);
			WriteFile(line);
		}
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
