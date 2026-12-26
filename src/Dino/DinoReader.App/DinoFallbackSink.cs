using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>
/// Dino Reader's answer to the shared readers and translators (Slice 273 part B): a fallback they report goes to <see cref="UsageCounter"/> as a count about no book, once per
/// (area, reason, language) in the session with a count. Fallbacks that know their story call <see cref="UsageCounter.RecordFallback"/> directly. Never throws.
/// </summary>
public sealed class DinoFallbackSink(UsageCounter usage) : IBookFallbackSink, IFallbackCodeSink, IStoreFallbackSink
{
	/// <summary>Slice 754 E1: a store fallback with who was asked, for what, and how it answered.</summary>
	public void ReportStore(string area, string reason, StoreCallFacts facts, int? storeCode, string? part)
	{
		try
		{
			usage.RecordStoreFallback(reason, facts, storeCode, part);
		}
		catch (Exception)
		{
			// no-fallback: counting is best effort and never reports itself
		}
	}

	/// <summary>Slice 565: a store fallback with the store's own error number (the event's double4); only <c>store:billing_error</c> keeps it.</summary>
	public void ReportCode(string area, string reason, int storeCode)
	{
		try
		{
			usage.RecordGeneralFallback(area, reason, null, storeCode);
		}
		catch (Exception)
		{
			// no-fallback: counting is best effort and never reports itself
		}
	}

	/// <summary>Slice 425: a fallback about a store book; its catalogue id ends the detail.</summary>
	public void ReportBook(string area, string reason, string book)
	{
		try
		{
			usage.RecordBookFallback(area, reason, book);
		}
		catch (Exception)
		{
			// no-fallback: counting is best effort and never reports itself
		}
	}

	public void Report(string area, string reason, string? language = null)
	{
		try
		{
			usage.RecordGeneralFallback(area, reason, language);
		}
		catch (Exception)
		{
			// no-fallback: counting is best effort and never reports itself
			// Counting is best effort: it never changes what the fallback does.
		}
	}
}

/// <summary>
/// Slice 273 part D: reports a fallback from static platform code (the store updater, the window frame, the font fallback) that has no sink of its own: it asks the app's services for the
/// <see cref="UsageCounter"/> when it is called. Never throws and never changes what the fallback does.
/// </summary>
public static class DinoFallbacks
{
	public static void Report(string area, string reason, string? language = null)
	{
		try
		{
			IPlatformApplication.Current?.Services.GetService<UsageCounter>()?.RecordGeneralFallback(area, reason, language);
		}
		catch (Exception)
		{
			// no-fallback: counting is best effort and never reports itself
		}
	}
}
