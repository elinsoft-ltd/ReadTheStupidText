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

	/// <summary>Slice 777: what the pretend store says about the free trial: <c>used</c> = no (the account had it), <c>unknown</c> = it gives no answer, any other word = yes.</summary>
	internal static bool? TrialAnswerOf(string text) => text switch
	{
		"used" => false,
		"unknown" => null,
		_ => true,
	};

	internal const string PlanKey = "plan";
	internal const string EventsKey = "events";

	internal const string OwnershipKey = "ownership"; // Slice 754: how the pretend store answers what the account owns: silent, or a number of seconds
	internal const string GroupKey = "group"; // Slice 754: group=unpriced puts the sold books in a price group whose own product has no price

	internal const string FailCodeKey = "failcode"; // Slice 754 part D: the store's number the failed price reads (failprices=) carry; 3 = Play cannot take payments on this phone
	internal const string AfterBuyKey = "afterbuy"; // Slice 754 part D: how many reads after a Buy that ended bought say nothing about what the account owns

	/// <summary>Play's SERVICE_UNAVAILABLE: what a failed pretend price read carries when the hook names no number. The app asks it again by itself; any other number ends the quiet retries, as on a real phone.</summary>
	internal const int DefaultFailCode = 2;

	internal const string ThanksKey = "thanks"; // Slice 775 part D: thanks=1 lets "Thank you!" show after a pretend purchase; without it a Debug build skips the page, so the older flows that buy and go back keep working

	internal const string OfferKey = "offer"; // Slice 775d batch 3: offer=<stem|id>:<more>,... puts those sold books on offer: the normal price is <more> higher than the price they sell for

	internal const string StoreKey = "store"; // Slice 754 part D: store=google makes the pretend store Google Play on any platform
	internal const string MinutesKey = "minutes"; // Slice 771c: fake-subscription minutes=<n> ends the pretend period that many minutes from now, instead of days=

	internal const string RenewKey = "renew"; // Slice 777 part B: fake-subscription renew=on|off is what the pretend Worker says about the renewal; not given, it says nothing

	internal const string OnValue = "on";
	internal const string OffValue = "off";

	/// <summary>Slice 777 part B: what the pretend Worker says about the renewal (<c>renew=on|off</c>); null for no word or any other one, which is an answer that does not say.</summary>
	internal static bool? RenewOf(string text) => text switch
	{
		OnValue => true,
		OffValue => false,
		_ => null,
	};

	/// <summary>Slice 777 part B: what the phone's own store read says while the store holds <paramref name="truth"/>. Google Play says only "active", for a free trial too, with no end and for its one product; the other stores say it all.</summary>
	internal static DinoReader.Core.SubscriptionStatus? DeviceReadOf(DinoReader.Core.SubscriptionStatus? truth, bool google) =>
		google && truth is not null && DinoReader.Core.SubscriptionAccess.IsEntitled(truth.State)
			? new DinoReader.Core.SubscriptionStatus(DinoReader.Core.SubscriptionState.Active, null, DinoReader.Core.SubscriptionProducts.Subscription)
			: truth;

	/// <summary>Slice 777 part B: when the pretend plan ends: that long from now, except that switching the renewal off or on again leaves the trial that runs its own end, as a real cancel does.</summary>
	internal static DateTimeOffset EndOf(DinoReader.Core.SubscriptionRecord? held, string state, bool google, bool? renew, TimeSpan period, DateTimeOffset now) =>
		google && renew is not null && state == TrialState && held is { State: DinoReader.Core.SubscriptionState.Trial, EndsAt: { } ends } && ends > now ? ends : now + period;

	internal const string TrialState = "trial";

	/// <summary>Slice 771c: how far from now the pretend paid period ends: <c>minutes=</c> when it is a number (so a plan that ends today can be shown), else <c>days=</c> (30 when not a number). Both may be negative.</summary>
	internal static TimeSpan PeriodOf(string days, string minutes) =>
		int.TryParse(minutes, out int fromNow) ? TimeSpan.FromMinutes(fromNow) : TimeSpan.FromDays(int.TryParse(days, out int whole) ? whole : DefaultDays);

	private const int DefaultDays = 30;

	internal const string SilentValue = "silent";
	internal const string UnpricedValue = "unpriced";
	internal const string GoogleValue = "google";

	/// <summary>Every launch-argument name the two hooks read (the <c>mode</c> key is already in the app's list).</summary>
	internal static readonly string[] LaunchKeys = [StateKey, DaysKey, PaidKey, OwnedKey, KeptKey, NoRecordsKey, PriceKey, FailPricesKey, UnpricedKey, BuyKey, BuyCodeKey, BookKey, OfflineKey, TrialKey, PlanKey, EventsKey, OwnershipKey, GroupKey, FailCodeKey, AfterBuyKey, StoreKey, MinutesKey, ThanksKey, OfferKey, RenewKey];

	/// <summary>How long the real platforms wait for what the account owns: <c>AndroidPurchases.SetupTimeout</c> and <c>IosPurchases.QueryTimeout</c> (a test keeps them equal).</summary>
	internal static readonly TimeSpan AndroidOwnershipLimit = TimeSpan.FromSeconds(15);

	internal static readonly TimeSpan IosOwnershipLimit = TimeSpan.FromSeconds(20);

	/// <summary>
	/// Slice 754: <c>ownership=silent</c> never answers, <c>ownership=&lt;seconds&gt;</c> answers that late; not given, or 0, answers at once. An answer as late as <paramref name="limit"/> is silence, because the real platform has given up by
	/// then. Null for any other text, so a typing mistake fails the hook and is never a store that answers.
	/// </summary>
	internal static OwnershipAnswer? OwnershipOf(string text, TimeSpan limit)
	{
		if (text.Length == 0)
		{
			return OwnershipAnswer.AtOnce;
		}

		if (text == SilentValue)
		{
			return new OwnershipAnswer(limit, Answers: false);
		}

		if (!int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int seconds))
		{
			return null;
		}

		return seconds >= limit.TotalSeconds ? new OwnershipAnswer(limit, Answers: false) : new OwnershipAnswer(TimeSpan.FromSeconds(seconds), Answers: true);
	}

	/// <summary>Slice 754 part D: the store name the pretend store takes: <paramref name="realStore"/> (the platform's own) with no word, Google Play with <c>store=google</c>. Null for any other text, so a typing mistake fails the hook.</summary>
	internal static string? StoreNameOf(string text, string realStore) => text switch
	{
		"" => realStore,
		GoogleValue => DinoReader.Core.PurchaseProofs.AndroidStore,
		_ => null,
	};

	/// <summary>
	/// Slice 775d batch 3: <c>offer=&lt;stem|id&gt;:&lt;more&gt;,...</c> as (book, how much higher its normal price is); nothing given is no offer. Null for a piece with no name, no colon or a <c>more</c> that is not a plain number above 0, so a typing mistake
	/// fails the hook and is never a book without an offer.
	/// </summary>
	internal static IReadOnlyList<(string Book, decimal More)>? OffersOf(string text)
	{
		var offers = new List<(string, decimal)>();
		foreach (string piece in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
		{
			int colon = piece.LastIndexOf(':');
			decimal more = 0;
			if (colon <= 0 || !decimal.TryParse(piece[(colon + 1)..], System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out more) || more <= 0)
			{
				return null;
			}

			offers.Add((piece[..colon].Trim(), more));
		}

		return offers;
	}

	/// <summary>The pretend store's two plans (fixed; a flow's <c>price=</c> is the books' price).</summary>
	internal const string MonthlyPrice = "£1.99";

	internal const string YearlyPrice = "£14.99";

	private const string PlainCurrency = "GBP"; // a bare "19.99" is in the plans' own currency, so a flow can reach the page's comparison with a plain number

	private static readonly Dictionary<char, string> CurrencySigns = new() { ['$'] = "USD", ['£'] = "GBP", ['€'] = "EUR" };

	/// <summary>
	/// Slice 777 part A: the plain number and the currency code a real store gives beside its price text, read from the pretend store's own text, so the two always agree whatever price a flow asks for. Null for any text that is not a number
	/// with at most one of the known signs before it: that price then has a text and no number.
	/// </summary>
	internal static (decimal Amount, string Currency)? AmountOf(string shown)
	{
		string text = shown.Trim();
		if (text.Length == 0)
		{
			return null;
		}

		bool signed = CurrencySigns.TryGetValue(text[0], out string? currency);
		return decimal.TryParse(signed ? text[1..] : text, System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out decimal amount) ? (amount, currency ?? PlainCurrency) : null;
	}

	/// <summary>Slice 754: whether the sold books get a price group with no price (<c>group=unpriced</c>); null for any text but that or nothing.</summary>
	internal static bool? GroupUnpricedOf(string text) => text switch
	{
		"" => false,
		UnpricedValue => true,
		_ => null,
	};

	/// <summary>Slice 754 part D: how many reads after a purchase say nothing (<c>afterbuy=&lt;n&gt;</c>, or <c>silent</c> for all of them); not given is none. Null for any other text, so a typing mistake fails the hook.</summary>
	internal static int? SilentReadsOf(string text) => text switch
	{
		"" => 0,
		SilentValue => int.MaxValue,
		_ => int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int reads) ? reads : null,
	};
}

/// <summary>Slice 754: when the pretend store's ownership read ends, and whether it then says what the account owns or has said nothing, as a real query that ran into its time limit.</summary>
internal sealed record OwnershipAnswer(TimeSpan After, bool Answers)
{
	internal static OwnershipAnswer AtOnce { get; } = new(TimeSpan.Zero, Answers: true);

	internal bool IsAtOnce => Answers && After == TimeSpan.Zero;
}
#endif
