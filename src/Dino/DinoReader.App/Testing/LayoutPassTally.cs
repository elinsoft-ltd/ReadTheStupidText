#if DEBUG || DINO_TEST_BOOKS // Debug app builds and the DinoReader.Tests link (it defines DINO_TEST_BOOKS); never in a Release app
namespace DinoReader.Testing;

/// <summary>One slow-layout report: how many layout events a burst had and how long it ran so far.</summary>
internal readonly record struct LayoutPassReport(int Count, long DurationMilliseconds);

/// <summary>
/// Pure part of the Debug per-page layout trace (Slice 400 item 3): counts a page's layout events (size changes and measure invalidations) in bursts.
/// A burst is events less than <see cref="QuietGapMilliseconds"/> apart. <see cref="Record"/> returns a report the moment a burst first reaches
/// <see cref="ReportAfterMilliseconds"/> of duration or <see cref="CountThreshold"/> events, and again each time its count doubles, so a main thread
/// stuck in a layout loop (the iOS 0x8BADF00D watchdog kill) still leaves a line before the kill. The caller passes the clock, so this stays testable.
/// The <c>ms=</c> field of the log line is the time from the burst's first event to the event that triggered the report, a wall-clock span that includes gaps of up to
/// <see cref="QuietGapMilliseconds"/> between events. It is NOT the time the main thread was blocked or frozen (Slice 621 item 17: it was once read as freeze time).
/// <c>passes=</c> is the number of layout events in the burst so far, not native layout passes.
/// </summary>
internal sealed class LayoutPassTally
{
	internal const long ReportAfterMilliseconds = 500;
	internal const int CountThreshold = 40;
	internal const long QuietGapMilliseconds = 300;

	private long _burstStart;
	private long _last;
	private int _count;
	private int _nextCountReport = CountThreshold;
	private bool _durationReported;

	/// <summary>How many bursts have started (Slice 704 A6): the trace discards what the elements counted before a new burst, and looks through the page's tree once per burst.</summary>
	internal int Burst { get; private set; }

	/// <summary>Counts one layout event at <paramref name="nowMilliseconds"/>; returns a report when the burst crossed a threshold with this event, else null.</summary>
	internal LayoutPassReport? Record(long nowMilliseconds)
	{
		if (_count == 0 || nowMilliseconds - _last > QuietGapMilliseconds)
		{
			_burstStart = nowMilliseconds;
			Burst++;
			_count = 0;
			_nextCountReport = CountThreshold;
			_durationReported = false;
		}

		_count++;
		_last = nowMilliseconds;
		long duration = nowMilliseconds - _burstStart;
		bool byCount = _count >= _nextCountReport;
		bool byDuration = !_durationReported && duration >= ReportAfterMilliseconds;
		if (byCount)
		{
			_nextCountReport *= 2;
		}

		if (byDuration)
		{
			_durationReported = true;
		}

		return byCount || byDuration ? new LayoutPassReport(_count, duration) : null;
	}

	/// <summary>The one log line (also the line a flow or the CI step greps): <c>[Layout] slow page=GalleryPage passes=120 ms=730</c>.</summary>
	internal static string Format(string pageName, LayoutPassReport report) =>
		$"[Layout] slow page={pageName} passes={report.Count} ms={report.DurationMilliseconds}";
}

/// <summary>What one settled check decided (Slice 704 A6).</summary>
internal enum SettledVerdict
{
	/// <summary>Not yet: check again.</summary>
	Wait,

	/// <summary>The page laid out after the call and then stayed quiet for a whole check (or nothing ever laid out for the grace): write the settled line.</summary>
	Settled,

	/// <summary>The page never went quiet for <see cref="SettledCheck.MaxChecks"/> checks: write a line that says so, never nothing.</summary>
	GaveUp,
}

/// <summary>
/// Pure part of "[Layout] tab settled" (Slice 690, Slice 704 A6): one watch for one page from the moment of the call. A quiet gap only counts after at least one layout event came after the call (the platform's layout
/// can start up to 771 ms later, so a gap before it is not settling); a page where no event ever comes is settled after <see cref="NoEventGraceMilliseconds"/>; one that never goes quiet ends after
/// <see cref="MaxChecks"/> checks in <see cref="SettledVerdict.GaveUp"/>, so a flow that waits for the line always gets a word. The caller passes the page's own event count and last event time.
/// </summary>
internal sealed class SettledCheck(long startedMilliseconds, int eventsAtStart)
{
	internal const long QuietMilliseconds = 400; // above the tally's 300 ms quiet gap, so a page that keeps laying out never counts as settled
	internal const long NoEventGraceMilliseconds = 2000;
	internal const int MaxChecks = 50; // 50 x 400 ms: 20 seconds

	private int _checks;

	/// <summary>The verdict of one check made at <paramref name="nowMilliseconds"/>, with the page's event count and the time of its last event.</summary>
	internal SettledVerdict Decide(long nowMilliseconds, int eventsNow, long lastEventMilliseconds)
	{
		_checks++;
		bool sawEvent = eventsNow > eventsAtStart;
		bool quiet = sawEvent
			? nowMilliseconds - lastEventMilliseconds >= QuietMilliseconds
			: nowMilliseconds - startedMilliseconds >= NoEventGraceMilliseconds;
		if (quiet)
		{
			return SettledVerdict.Settled;
		}

		return _checks >= MaxChecks ? SettledVerdict.GaveUp : SettledVerdict.Wait;
	}
}
#endif
