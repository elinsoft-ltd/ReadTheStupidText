#if WINDOWS && !DEBUG
using System.Diagnostics;

namespace DinoReader;

/// <summary>
/// Slice 764 item 4 (Windows Release only): counts <c>start_time</c> once per launch, the whole seconds from the process start to the first page's first non-empty layout.
/// The moment is the one <c>Testing/StartupMarks.cs</c> marks in Debug as <c>FirstPage.FirstLayout</c>; this is the Release copy, and it is the only caller of <see cref="UsageCounter.RecordStartTime"/>.
/// The once-only and Windows-only rules are the pure <see cref="DinoReader.Core.StartTimeUsage"/>.
/// </summary>
internal static class StartTimeWatch
{
	private static readonly DinoReader.Core.StartTimeUsage Rule = new(windows: true);

	/// <summary>Counts the start the first time <paramref name="page"/> has a size; later sizes and later windows count nothing.</summary>
	internal static void Watch(Page page, UsageCounter usage)
	{
		page.SizeChanged += (_, _) =>
		{
			if (page.Width > 0 && page.Height > 0 && SinceProcessStart() is { } age && Rule.TakeOnce(age) is { } seconds)
			{
				usage.RecordStartTime(seconds, StartPicture.Detail); // the same before and after StartPicture's own layout handler closes it
			}
		};
	}

	private static TimeSpan? SinceProcessStart()
	{
		try
		{
			using Process process = Process.GetCurrentProcess();
			return DateTime.UtcNow - process.StartTime.ToUniversalTime(); // UTC both sides: a clock change to local time moves neither
		}
		catch (Exception)
		{
			// no-fallback: a start time that cannot be read is not counted at all (a made-up 0 would be a wrong number, so nothing is sent)
			return null;
		}
	}
}
#endif
