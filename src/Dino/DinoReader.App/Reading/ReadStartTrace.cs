using System.Diagnostics;
using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 259 item 1 (the trace is Debug only, in the test-hook log): how long one read takes from its start to its voiced segments and to its first sound, and whether it started
/// mid-book. A mid-book read of a translated book works out the whole book's pieces again to find its clips (<see cref="StoryVoicing"/>), so a device check reads these lines to see
/// whether the wait passes the 500 ms rule; the page's wait overlay (<c>WaitController</c>) shows only if it does, and logs when it does.
/// </summary>
internal sealed class ReadStartTrace
{
	public const string Tag = "[ReadStart]";
	private readonly ReadStartClock _clock;
	private readonly bool _midBook;

	private ReadStartTrace(int id, bool midBook)
	{
		_clock = new ReadStartClock(id);
		_midBook = midBook;
	}

#if DEBUG
	public static ReadStartTrace? Begin(int id, int position) => new(id, position > 0);
#else
	public static ReadStartTrace? Begin(int id, int position) => null; // Debug only: no Stopwatch or allocation per read in Release
#endif

	public void Voiced(int id, int segments, bool translationSkipped)
	{
		if (_clock.ElapsedFor(id) is { } elapsed)
		{
			Write($"voiced after {elapsed} ms: {segments} segments, {Where}{(translationSkipped ? ", translation skipped" : string.Empty)}");
		}
	}

	/// <summary>Logs the first sound of the traced read; false (nothing logged, trace untouched) for any other read's sound.</summary>
	public bool FirstSound(int id, string how)
	{
		if (_clock.ElapsedFor(id) is not { } elapsed)
		{
			return false;
		}

		Write($"first sound after {elapsed} ms ({how}), {Where}");
		return true;
	}

	private string Where => _midBook ? "mid-book" : "from the start";

	[Conditional("DEBUG")] // the call and its interpolated arguments are not compiled into Release
	public static void Write(string line)
	{
		Debug.WriteLine($"{Tag} {line}");
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"{Tag} {line}");
#endif
	}
}
