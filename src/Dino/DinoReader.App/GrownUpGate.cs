using DinoReader.Core;

namespace DinoReader;

/// <summary>Marks a page that only a grown-up reaches (add, edit, cast): leaving the app closes them,
/// and <see cref="DinoApp"/> then drops <see cref="GrownUpMode"/> back to kids' mode.</summary>
public interface IGrownUpPage
{
}

/// <summary>Asks a grown-up to pass the gate (hold, then a multiplication in words) before anything that changes the library.</summary>
public sealed class GrownUpGate(GrownUpMode mode)
{
	/// <summary>Shows the gate over the current page and returns true only if the question was answered right. While the visit is open (unlocked) there is no second check on any path: it returns true at once and shows nothing (Slice 774 A4).</summary>
	/// <param name="navigation">Where the gate is shown.</param>
	/// <param name="origin">Where it was opened from: the detail of the gate's three counts.</param>
	public async Task<bool> RequestAsync(INavigation navigation, GateOrigin origin = GateOrigin.Other)
	{
		if (mode.IsGrownUp)
		{
			return true;
		}

		var page = new GatePage(ScreenReader.IsOn(), origin);
		await navigation.PushModalAsync(page, animated: false);
		bool passed = await page.Result;
		if (passed)
		{
			RateReminderHost.GatePassed(navigation); // Slice 503: the rate card may show once the caller unlocks grown-up mode
		}

		return passed;
	}
}
