using System.Globalization;
using DinoReader.Core;

namespace DinoReader;

/// <summary><see cref="INewBooksTimes"/> over the app's <c>Preferences</c> (Slice 470 item 3). Times are saved as round-trip UTC text; a value that does not parse reads as "never".</summary>
internal sealed class PreferencesNewBooksTimes : INewBooksTimes
{
	internal const string LastVisitKey = "newbooks.lastStoreVisit";
	internal const string NewestShownKey = "newbooks.newestShown";
	internal const string LastShownAtKey = "newbooks.lastShownAt";
	internal const string MigratedKey = "newbooks.migrated";

	public DateTimeOffset? LastVisit
	{
		get => Read(LastVisitKey);
		set => Write(LastVisitKey, value);
	}

	public DateTimeOffset? NewestShown
	{
		get => Read(NewestShownKey);
		set => Write(NewestShownKey, value);
	}

	public DateTimeOffset? LastShownAt
	{
		get => Read(LastShownAtKey);
		set => Write(LastShownAtKey, value);
	}

	public bool Migrated
	{
		get => Preferences.Default.Get(MigratedKey, false);
		set => Preferences.Default.Set(MigratedKey, value);
	}

	/// <summary>Forgets all four values (the Debug hook; a fresh install has none).</summary>
	public void Clear()
	{
		foreach (string key in new[] { LastVisitKey, NewestShownKey, LastShownAtKey, MigratedKey })
		{
			Preferences.Default.Remove(key);
		}
	}

	private static DateTimeOffset? Read(string key) =>
		DateTimeOffset.TryParse(Preferences.Default.Get(key, string.Empty), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset value) ? value : null;

	private static void Write(string key, DateTimeOffset? value)
	{
		if (value is { } time)
		{
			Preferences.Default.Set(key, time.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
		}
		else
		{
			Preferences.Default.Remove(key);
		}
	}
}
