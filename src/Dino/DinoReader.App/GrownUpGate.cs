namespace DinoReader;

/// <summary>Marks a page that only a grown-up reaches (add, edit, cast): leaving the app closes them,
/// and <see cref="DinoApp"/> then drops <see cref="GrownUpMode"/> back to kids' mode.</summary>
public interface IGrownUpPage
{
}

/// <summary>Asks a grown-up to pass the gate (hold, then a sum) before anything that changes the library.</summary>
public sealed class GrownUpGate(GrownUpMode mode)
{
	/// <summary>Shows the gate over the current page and returns true only if the sum was answered right. While the visit is open (unlocked) there is no second check on any path: it returns true at once and shows nothing (Slice 774 A4).</summary>
	public async Task<bool> RequestAsync(INavigation navigation)
	{
		if (mode.IsGrownUp)
		{
			return true;
		}

		var page = new GatePage(ScreenReader.IsOn());
		await navigation.PushModalAsync(page, animated: false);
		bool passed = await page.Result;
		if (passed)
		{
			RateReminderHost.GatePassed(navigation); // Slice 503: the rate card may show once the caller unlocks grown-up mode
		}

		return passed;
	}
}
