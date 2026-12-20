namespace DinoReader;

// Slice 621: "See plans in the Store" (and Subscribe again) shows the plans. Slice 648 part B: it opens the Dino Plus page (before, it scrolled the list to the card).
public partial class StorePage
{
	private static bool _plansRequested; // consumed by the next Appearing. Main thread only.

	/// <summary>Asks the Store tab to show the plans. Call it before the tab switch, so the Store's Appearing finds the request however fast it runs.</summary>
	public static void RequestPlans() => _plansRequested = true;

	private void ShowPlansIfRequested()
	{
		if (!_plansRequested)
		{
			return;
		}

		if (!_client.Sales.SwitchKnownOn)
		{
			return; // the switch is not read yet: keep the request, ApplyPurchaseChrome asks again once it is (never lose a "See plans")
		}

		_plansRequested = false;
		Dispatcher.Dispatch(() =>
		{
			OpenPlusPage(DinoReader.Core.StoreUsage.FromPlansLink); // Slice 648 part B: the plans are on the Dino Plus page now, no scrolling to the card
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Subscription] store opened plus page ok={_plusOpen || MemberSheetView.IsVisible}");
#endif
		}); // after the tab is back in the layout
	}
}
