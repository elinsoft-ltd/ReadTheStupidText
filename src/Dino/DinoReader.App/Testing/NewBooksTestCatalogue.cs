#if DEBUG
using System.Globalization;
using DinoReader.Core;

namespace DinoReader.Testing;

/// <summary>
/// Slice 470 (Debug only): a fake release time for the real Store books, so a device check can decide which books count as new without a Worker change. <see cref="Save"/> keeps "the first <c>count</c> books of the listing
/// were released <c>days</c> days before <c>anchor</c>" in Preferences (a second a minute older than the one before, so the order is fixed); <see cref="Apply"/> stamps the listing with it, every other book a year old.
/// With nothing saved the listing is the Worker's own.
/// </summary>
internal static class NewBooksTestCatalogue
{
	internal const string CountKey = "newbooks.test.count";
	internal const string DaysKey = "newbooks.test.days";
	internal const string AnchorKey = "newbooks.test.anchor";
	private const int OldDays = 400;

	/// <summary>Saves the fake (anchor = now, so the times hold across restarts).</summary>
	internal static void Save(int count, double days)
	{
		Preferences.Default.Set(CountKey, count);
		Preferences.Default.Set(DaysKey, days.ToString(CultureInfo.InvariantCulture));
		Preferences.Default.Set(AnchorKey, DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));
	}

	internal static void Clear()
	{
		Preferences.Default.Remove(CountKey);
		Preferences.Default.Remove(DaysKey);
		Preferences.Default.Remove(AnchorKey);
	}

	/// <summary>The listing with the saved fake times; the listing itself when nothing is saved.</summary>
	internal static IReadOnlyList<StoreItem> Apply(IReadOnlyList<StoreItem> items)
	{
		if (!Preferences.Default.ContainsKey(CountKey)
			|| !double.TryParse(Preferences.Default.Get(DaysKey, string.Empty), NumberStyles.Float, CultureInfo.InvariantCulture, out double days)
			|| !DateTimeOffset.TryParse(Preferences.Default.Get(AnchorKey, string.Empty), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset anchor))
		{
			return items;
		}

		int count = Preferences.Default.Get(CountKey, 0);
		List<StoreItem> books = [.. items];
		for (int extra = 0; books.Count < count && items.Count > 0; extra++)
		{
			books.Add(items[^1] with { Id = $"{PaddingIdPrefix}{extra}" }); // more new books than the listing holds (the "+N" tile): copies of the last one, with their own ids
		}

		return books.Select((item, index) => item with { AddedAt = index < count ? anchor.AddDays(-days).AddMinutes(-index) : anchor.AddDays(-OldDays) }).ToList();
	}

	private const string PaddingIdPrefix = "nb-test-";
}
#endif
