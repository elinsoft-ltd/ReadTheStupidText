#if DEBUG || DINO_TEST_BOOKS // Debug app builds and the DinoReader.Tests link (it defines DINO_TEST_BOOKS); never in a Release app
namespace DinoReader.Testing;

/// <summary>
/// Pure part of the Debug <c>fake-purchases</c> and <c>fake-subscription</c> hooks (Slice 647): the argument names they read, in one place. iOS passes a launch argument on only when its name
/// is in <c>TestHookDispatcher.LaunchKeys</c>, so every name here is added to <c>TestHookDispatcher.AppLaunchKeys</c> (a name left out reads as its default, e.g. <c>failprices=7</c> as 0).
/// </summary>
internal static class PurchasesHookPlan
{
	internal const string StateKey = "state";
	internal const string DaysKey = "days";
	internal const string PaidKey = "paid";
	internal const string OwnedKey = "owned";
	internal const string KeptKey = "kept";
	internal const string NoRecordsKey = "norecords";
	internal const string PriceKey = "price";
	internal const string FailPricesKey = "failprices";
	internal const string UnpricedKey = "unpriced";
	internal const string BuyKey = "buy";
	internal const string BuyCodeKey = "buycode"; // Slice 721: the store's number a failed pretend buy ends with
	internal const string BookKey = "book"; // Slice 721: the test-store book press-buy buys, by its stem or id
	internal const string OfflineKey = "offline";
	internal const string TrialKey = "trial";
	internal const string PlanKey = "plan";
	internal const string EventsKey = "events";

	/// <summary>Every launch-argument name the two hooks read (the <c>mode</c> key is already in the app's list).</summary>
	internal static readonly string[] LaunchKeys = [StateKey, DaysKey, PaidKey, OwnedKey, KeptKey, NoRecordsKey, PriceKey, FailPricesKey, UnpricedKey, BuyKey, BuyCodeKey, BookKey, OfflineKey, TrialKey, PlanKey, EventsKey];
}
#endif
