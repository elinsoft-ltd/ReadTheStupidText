using DinoReader.Core;

namespace DinoReader;

/// <summary>Marks a page that only a grown-up reaches (add, edit, cast): leaving the app closes them,
/// and <see cref="DinoApp"/> then drops <see cref="GrownUpMode"/> back to kids' mode.</summary>
public interface IGrownUpPage
{
}

/// <summary>Asks a grown-up to pass the gate (face or fingerprint, the passcode, or the hold and an addition in digits; Slice 826) before anything that changes the library.</summary>
public sealed class GrownUpGate(GrownUpMode mode)
{
	/// <summary>Shows the gate over the current page and returns true only if one of the ways opened it. While the visit is open (unlocked) there is no second check on any path: it returns true at once and shows nothing (Slice 774 A4).</summary>
	/// <param name="navigation">Where the gate is shown.</param>
	/// <param name="origin">Where it was opened from: the detail of the gate's three counts.</param>
	public async Task<bool> RequestAsync(INavigation navigation, GateOrigin origin = GateOrigin.Other)
	{
		if (mode.IsGrownUp)
		{
			return true;
		}

		var page = new GatePage(ScreenReader.IsOn(), origin);
		page.UseWays(LockWaysStore.Read()); // Slice 826: opens on the family's default way for every caller; nothing saved keeps the hold and the sum
		await page.Pushed.ShowAsync(() => navigation.PushModalAsync(page, animated: false)); // an instant face match closes the page during this push
		bool passed = await page.Result;
		if (passed)
		{
			RateReminderHost.GatePassed(navigation); // Slice 503: the rate card may show once the caller unlocks grown-up mode
		}

		return passed;
	}

	/// <summary>
	/// Slice 826 F3 (iPhone setup): the hold and the sum once, whatever ways are saved (none are yet). Unlike <see cref="RequestAsync"/> it is asked even when the visit is open, it brings no rate card (<c>RateReminderHost.GatePassed</c>) and
	/// never touches <see cref="GrownUpMode"/>: the caller only learns whether the sum was passed. The gate counts its own events as usual (origin <see cref="GateOrigin.Other"/>).
	/// </summary>
	public async Task<bool> RequestSumOnlyAsync(INavigation navigation)
	{
		var page = new GatePage(ScreenReader.IsOn(), GateOrigin.Other);
		page.UseWays(null); // no ways are saved during setup: the lock is the hold and the sum
		await page.Pushed.ShowAsync(() => navigation.PushModalAsync(page, animated: false));
		return await page.Result;
	}
}
