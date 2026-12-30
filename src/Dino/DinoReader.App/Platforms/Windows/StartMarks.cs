using System.Diagnostics;

namespace DinoReader;

/// <summary>
/// Slice 764 item 6: where the time of a Windows start goes, one line per step in <c>window-trace.log</c>: <c>Dino start step: &lt;name&gt; at=&lt;ms since the process started&gt;</c>.
/// Only in Debug and in the package built for the VM checks: in a store build the compiler drops every call. <see cref="WindowTrace"/> needs MAUI, so the steps before the window
/// are kept in memory and written by <see cref="Flush"/>; a second start, which ends before a window, writes none.
/// </summary>
internal static class StartMarks
{
	/// <summary>The start of every line; the VM check <c>dino-start-time.ps1</c> reads the lines by it.</summary>
	private const string Prefix = "Dino start step:";

	private static readonly Stopwatch Clock = Stopwatch.StartNew();
	private static readonly long AgeAtFirstMark = ProcessAge();
	private static readonly object Gate = new();
	private static readonly List<string> Pending = [];
	private static bool _flushed;

	/// <summary>Notes that this step happened now. Any thread.</summary>
	[Conditional("DEBUG"), Conditional("DINO_TEST_BOOKS")]
	internal static void Mark(string step)
	{
		string line = $"{Prefix} {step} at={AgeAtFirstMark + Clock.ElapsedMilliseconds}";
		lock (Gate)
		{
			if (!_flushed)
			{
				Pending.Add(line);
				return;
			}
		}

		WindowTrace.Write(line);
	}

	/// <summary>Writes the steps kept so far; a later step is written at once.</summary>
	[Conditional("DEBUG"), Conditional("DINO_TEST_BOOKS")]
	internal static void Flush()
	{
		List<string> lines;
		lock (Gate)
		{
			_flushed = true;
			lines = [.. Pending];
			Pending.Clear();
		}

		lines.ForEach(WindowTrace.Write);
	}

	private static long ProcessAge()
	{
		try
		{
			using Process process = Process.GetCurrentProcess();
			return Math.Max(0, (long)(DateTime.Now - process.StartTime).TotalMilliseconds);
		}
		catch (Exception)
		{
			// no-fallback: test builds only, the steps then count from the first one
			return 0;
		}
	}
}
