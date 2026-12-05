using System.Globalization;

namespace DinoReader;

/// <summary>Where the rate reminder keeps its four values (Slice 503). The app uses <c>Preferences</c>; the tests use a dictionary.</summary>
public interface IRateReminderStore
{
	string? Get(string key);

	void Set(string key, string value);
}

/// <summary>What happened to the rate card (Slice 503). <see cref="Dismissed"/> means the card was removed without a choice (grown-up mode locked, another page replaced it): nothing is recorded.</summary>
public enum RateChoice
{
	Rate,
	NotNow,
	Never,
	Dismissed,
}

/// <summary>
/// When the rate reminder may show (Slice 503, decisions 2 and 3). No MAUI types, so it is unit tested. It waits until at least <see cref="WaitDays"/> days have passed since install (or since the last Not now)
/// and at least <see cref="OpensNeeded"/> opens were counted since then. Rate and Don't ask again stop it for good; Not now restarts both waits.
/// </summary>
public sealed class RateReminderSchedule(IRateReminderStore store)
{
	public const int WaitDays = 14;
	public const int OpensNeeded = 10;

	public const string FirstDayKey = "dino.rate.first-day";
	public const string LastShownKey = "dino.rate.last-shown";
	public const string OpensKey = "dino.rate.opens";
	public const string StoppedKey = "dino.rate.stopped";

	private const string StoppedValue = "1";

	/// <summary>True when the reminder is not stopped for good and both waits are over.</summary>
	public bool ShouldShow(DateTimeOffset now)
	{
		DateTimeOffset? anchor = ReadTime(LastShownKey) ?? ReadTime(FirstDayKey);
		if (IsStopped || anchor is not { } since)
		{
			return false;
		}

		return (now - since).TotalDays >= WaitDays && Opens >= OpensNeeded;
	}

	/// <summary>Counts one open (an app start, or a return after grown-up mode re-locked). A missing first day is set now, never backdated.</summary>
	public void CountOpen(DateTimeOffset now)
	{
		if (IsStopped)
		{
			return;
		}

		if (ReadTime(FirstDayKey) is null)
		{
			store.Set(FirstDayKey, now.ToString("O", CultureInfo.InvariantCulture));
		}

		store.Set(OpensKey, (Opens + 1).ToString(CultureInfo.InvariantCulture));
	}

	/// <summary>Rate Dino was tapped: never again.</summary>
	public void OnRate() => store.Set(StoppedKey, StoppedValue);

	/// <summary>Don't ask again was tapped: never again.</summary>
	public void OnNeverAsk() => store.Set(StoppedKey, StoppedValue);

	/// <summary>Not now (or a tap outside the card): both waits start again from now.</summary>
	public void OnNotNow(DateTimeOffset now)
	{
		store.Set(LastShownKey, now.ToString("O", CultureInfo.InvariantCulture));
		store.Set(OpensKey, "0");
	}

	/// <summary>Records what the parent chose; a <see cref="RateChoice.Dismissed"/> card changes nothing, so it is asked again at the next unlock.</summary>
	public void Apply(RateChoice choice, DateTimeOffset now)
	{
		switch (choice)
		{
			case RateChoice.Rate:
				OnRate();
				break;
			case RateChoice.Never:
				OnNeverAsk();
				break;
			case RateChoice.NotNow:
				OnNotNow(now);
				break;
		}
	}

	/// <summary>Debug-only helper for the test hook: forgets everything.</summary>
	public void Reset()
	{
		store.Set(FirstDayKey, string.Empty);
		store.Set(LastShownKey, string.Empty);
		store.Set(OpensKey, "0");
		store.Set(StoppedKey, string.Empty);
	}

	/// <summary>The four values as one line, for the Debug log.</summary>
	public string Describe() =>
		$"first={store.Get(FirstDayKey)} last={store.Get(LastShownKey)} opens={Opens} stopped={IsStopped}";

	private bool IsStopped => store.Get(StoppedKey) == StoppedValue;

	private int Opens => int.TryParse(store.Get(OpensKey), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : 0;

	private DateTimeOffset? ReadTime(string key) =>
		DateTimeOffset.TryParse(store.Get(key), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset value) ? value : null;
}
