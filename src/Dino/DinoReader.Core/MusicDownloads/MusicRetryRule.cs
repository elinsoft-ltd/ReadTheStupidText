namespace DinoReader.Core.MusicDownloads;

/// <summary>
/// Slice 656b (decision 4): when a failed music track is tried again. It never gives up: it is due when the app opens, when the network comes back, and otherwise once an hour after the last try
/// (the same wait as <see cref="PackRepairDue"/>). Pure: the caller passes the time.
/// </summary>
public static class MusicRetryRule
{
	/// <summary>The wait between two tries of the same track.</summary>
	public static TimeSpan Interval => PackRepairDue.Interval;

	/// <summary>When the next hourly try is due after a failed try at <paramref name="failedAtUtc"/>.</summary>
	public static DateTimeOffset NextTry(DateTimeOffset failedAtUtc) => failedAtUtc + Interval;

	/// <summary>
	/// Whether a track whose last try failed at <paramref name="lastFailedAtUtc"/> is tried now. Never tried (null): due. The app just opened or the network just came back: due.
	/// Otherwise due once an hour has passed since the last try.
	/// </summary>
	public static bool IsDue(DateTimeOffset? lastFailedAtUtc, DateTimeOffset now, bool appOpened = false, bool networkBack = false)
	{
		if (lastFailedAtUtc is not { } last || appOpened || networkBack)
		{
			return true;
		}

		return now >= NextTry(last);
	}
}
