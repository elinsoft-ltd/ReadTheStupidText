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

	/// <summary>Counts one layout event at <paramref name="nowMilliseconds"/>; returns a report when the burst crossed a threshold with this event, else null.</summary>
	internal LayoutPassReport? Record(long nowMilliseconds)
	{
		if (_count == 0 || nowMilliseconds - _last > QuietGapMilliseconds)
		{
			_burstStart = nowMilliseconds;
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
#endif
