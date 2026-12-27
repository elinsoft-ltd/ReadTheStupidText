using DinoReader.Core;

using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 596: what the slow-internet pop-up remembers on this device: that a tablet or PC was judged slow on Wi-Fi, that the pop-up was shown (once per install), and the grown-up's "Only download high quality".
/// The rules are <see cref="SlowInternetRule"/> and <see cref="DownloadPlan"/>.
/// </summary>
internal static class DownloadQuality
{
	private const string OnlyHighKey = "dino.downloads.only_high";
	private const string SlowSeenKey = "dino.downloads.slow_seen";
	private const string PopupShownKey = "dino.downloads.slow_popup_shown";
	private const string ArrivalDueKey = "dino.downloads.shelf_arrival_due";
	private const string ArrivedKey= "dino.downloads.shelf_arrived";

	/// <summary>The grown-up chose "Only download high quality": later first downloads on Wi-Fi are high at once, and nothing is judged.</summary>
	public static bool OnlyHigh
	{
		get => Preferences.Default.Get(OnlyHighKey, false);
		set => Preferences.Default.Set(OnlyHighKey, value);
	}

	/// <summary>A run was judged slow on a tablet or PC on Wi-Fi. Kept over a restart, so an app closed before the shelf was reached still explains itself.</summary>
	public static bool SlowSeen
	{
		get => Preferences.Default.Get(SlowSeenKey, false);
		set => Preferences.Default.Set(SlowSeenKey, value);
	}

	/// <summary>The pop-up was shown once on this install.</summary>
	public static bool PopupShown
	{
		get => Preferences.Default.Get(PopupShownKey, false);
		set => Preferences.Default.Set(PopupShownKey, value);
	}

	/// <summary>The wait before <c>shelf_arrived</c> is taken; one per run of the app.</summary>
	public static ShelfArrivalTimer ArrivalTimer { get; } = new(delay => Task.Delay(delay));

	/// <summary>The setup's tour was seen running on this install, so <c>shelf_arrived</c> is owed (an install set up before Slice 596 is never counted).</summary>
	public static bool ArrivalDue
	{
		get => Preferences.Default.Get(ArrivalDueKey, false);
		set => Preferences.Default.Set(ArrivalDueKey, value);
	}

	/// <summary>The one <c>shelf_arrived</c> count of this install was sent.</summary>
	public static bool ArrivalCounted
	{
		get => Preferences.Default.Get(ArrivedKey, false);
		set => Preferences.Default.Set(ArrivedKey, value);
	}
}
