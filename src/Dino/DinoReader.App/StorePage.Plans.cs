namespace DinoReader;

// Slice 621: "See plans in the Store" (and Subscribe again) shows the plans. Slice 648 part B: it opens the Dino Plus page (before, it scrolled the list to the card).
public partial class StorePage
{
	private static bool _plansRequested; // consumed by the next Appearing. Main thread only.

	/// <summary>Asks the Store tab to show the plans. Call it before the tab switch, so the Store's Appearing finds the request however fast it runs.</summary>
	public static void RequestPlans() => _plansRequested = true;

	private const int SonosTripTickMilliseconds = 500;
	private const int SonosTripOpenGraceTicks = 6; // the Plus page must show within 3 s of the tab, else the trip ends at once
	private const int SonosTripMaxTicks = 1200; // 10 minutes: a trip nobody comes back from is dropped (the lock closes the corner long before)
	private IDispatcherTimer? _sonosTripTimer;

	// Slice 771 C2: the Sonos Connect page sent the grown-up here for Dino Plus. The Plus page (or the member sheet a purchase leaves) closing gives the Connect page back with the same code. A repeating timer, stopped here, never restarted from its own Tick.
	// The Store page's Plus code is not changed for it: this only watches the two flags it already keeps.
	private void WatchSonosTrip()
	{
		if (!SonosPlusTrip.Pending)
		{
			return;
		}

		_sonosTripTimer?.Stop();
		IDispatcherTimer timer = Dispatcher.CreateTimer();
		timer.Interval = TimeSpan.FromMilliseconds(SonosTripTickMilliseconds);
		timer.IsRepeating = true;
		int ticks = 0;
		bool seenOpen = false;
		timer.Tick += (_, _) =>
		{
			ticks++;
			bool open = _plusOpen || MemberSheetView.IsVisible;
			seenOpen |= open;
			if (open && ticks < SonosTripMaxTicks)
			{
				return;
			}

			if (!seenOpen && ticks < SonosTripOpenGraceTicks)
			{
				return; // the page is still being opened
			}

			timer.Stop();
			_sonosTripTimer = null;
			if (ticks >= SonosTripMaxTicks)
			{
				SonosPlusTrip.Cancel();
				return;
			}

			SonosPlusTrip.Return();
		};
		_sonosTripTimer = timer;
		timer.Start();
	}

	private void ShowPlansIfRequested()
	{
		if (!_plansRequested)
		{
			return;
		}

		if (!SoldHere)
		{
			return; // books are not sold: keep the request, ApplyPurchaseChrome asks again when that changes (never lose a "See plans"); while the switch is unknown the page opens (Slice 754 B3)
		}

		_plansRequested = false;
		Dispatcher.Dispatch(() =>
		{
			OpenPlusPage(DinoReader.Core.StoreUsage.FromPlansLink); // Slice 648 part B: the plans are on the Dino Plus page now, no scrolling to the card
			WatchSonosTrip();
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Subscription] store opened plus page ok={_plusOpen || MemberSheetView.IsVisible}");
#endif
		}); // after the tab is back in the layout
	}
}
