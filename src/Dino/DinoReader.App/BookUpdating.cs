using System.Collections.Concurrent;
using System.Diagnostics;
using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 596: the books on the shelf that are being fetched again right now (a new version, low to standard, standard to high), each with its percent in 5% steps, for the thin bar under their covers. The book opens and reads as always; the
/// bar goes when the fetch ends, and the new copy is swapped in by <see cref="StagedBookUpdates"/>.
/// </summary>
internal static class BookUpdating
{
	private static readonly ConcurrentDictionary<string, int> Percents = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Raised (on a background thread) with the book's id when its bar appears, moves a step or goes.</summary>
	public static event Action<string>? Changed;

	/// <summary>The percent of the book's bar, or null when it is not being fetched again.</summary>
	public static int? PercentOf(string? bookId) => bookId is not null && Percents.TryGetValue(bookId, out int percent) ? percent : null;

	/// <summary>Runs <paramref name="fetch"/> with the bar up; it gets the callback for its 0..1 progress. The bar goes whatever the end is.</summary>
	public static async Task<T> TrackAsync<T>(string bookId, Func<Action<double>, Task<T>> fetch)
	{
		Set(bookId, 0);
		try
		{
			return await fetch(fraction => Set(bookId, CoverProgress.Percent(fraction)));
		}
		finally
		{
			Percents.TryRemove(bookId, out _);
			Raise(bookId);
		}
	}

	private static void Set(string bookId, int percent)
	{
		if (Percents.TryGetValue(bookId, out int before) && before == percent)
		{
			return;
		}

		Percents[bookId] = percent;
		Raise(bookId);
	}

	private static void Raise(string bookId)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[ShelfUpdating] id={bookId} percent={PercentOf(bookId)?.ToString() ?? "gone"}");
#endif
		try
		{
			Changed?.Invoke(bookId);
		}
		catch (Exception ex)
		{
			// no-fallback: the subscriber (one bar under a cover) failed; the fetch goes on and the next step redraws it
			Debug.WriteLine($"Dino Reader updating bar: a Changed handler threw: {ex.Message}");
		}
	}
}
