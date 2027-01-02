#if DEBUG
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader.Testing;

/// <summary>
/// Slice 346 (Debug only, Android broadcast and iOS URL alike through the shared dispatcher): <c>fake-purchases mode=on|off [paid=&lt;stem|id&gt;,...] [owned=&lt;stem|id&gt;,...] [kept=&lt;stem|id&gt;,...] [price=&lt;text&gt;]
/// [buy=ok|cancel|pending|fail|leave] [buycode=&lt;n&gt;] [offline=1] [unpriced=&lt;stem|id&gt;,...]</c> (Slice 647: <c>unpriced</c> = sold books the pretend store answers without any price, the others keep <c>price</c>) turns paid books on with a pretend store, so a flow can buy, restore and see the first-run picker with only free books without money or a real store account.
/// <c>paid</c> marks those test-store books as sold (the test store must be on: <c>test-store mode=ok</c>), <c>owned</c> says which the account already owns, <c>buy</c> is what the next Buy does. <c>mode=off</c>
/// puts the real store and the remote switch back. Outcome: <c>HOOK fake-purchases ok on|off</c> or <c>failed ...</c> (started: the outcome line comes when the test books are read). The purchase code logs
/// <c>[Purchases] ...</c> markers (<c>snapshot</c>, <c>buy</c>, <c>redeem</c>).
/// Slice 754: <c>[ownership=silent|&lt;seconds&gt;] [group=unpriced]</c>: the pretend store says what the account owns that late, or never (the read then ends as a real query that ran into its limit: 15 s on Android, 20 s on iOS), until a
/// Buy ends bought; and the sold books are in a price group whose own product has no price while each book's own product has. <c>ownership</c> first makes the app forget what an earlier read of this session said about the account, so a
/// Buy has to ask. Each such read writes <c>[Purchases] fake ownership read starts ...</c> and <c>ends ...</c>, and a sheet <c>[Purchases] fake sheet open ownership=answered|unanswered ...</c>.
/// Slice 754 part D: <c>[store=google]</c>: the pretend store is Google Play; without the word it has the platform store's name (the App Store on an iPhone), so an iOS flow that needs Google's answers says it on every <c>mode=on</c> line.
/// <c>[failcode=&lt;n&gt;]</c>: the number the failed price reads carry (<c>failprices=1 failcode=3</c> = Play cannot take payments on this phone, from a Google Play store only);
/// <c>buy=unreachable buycode=3</c>: Play refuses the connection at the Buy, no sheet; <c>buy=fail buycode=3</c>: the sheet was open and the payment was not accepted; <c>[afterbuy=&lt;n&gt;|silent]</c>: the store says "bought" and the
/// next n reads say nothing about what the account owns (<c>[Purchases] fake read after the purchase says nothing left=...</c>).
/// Slice 775d batch 3: <c>[offer=&lt;stem|id&gt;:&lt;more&gt;,...]</c> puts those sold books on offer: their normal price is <c>more</c> higher than <c>price</c> (the book page shows it crossed out, with the Offer tag); a bad value fails the hook with a line saying what it takes.
/// <c>[thanks=1]</c> lets "Thank you!" show after a pretend purchase in a Debug build.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string FakePurchasesName = "fake-purchases";
	private const string FakeSubscriptionName = "fake-subscription";
	private const string StateKey = PurchasesHookPlan.StateKey;
	private const string DaysKey = PurchasesHookPlan.DaysKey;
	private const string PaidKey = PurchasesHookPlan.PaidKey;
	private const string OwnedKey = PurchasesHookPlan.OwnedKey;
	private const string KeptKey = PurchasesHookPlan.KeptKey; // Slice 666: fake-purchases kept=<stem|id>,... records those shelf books as "kept from before"
	private const string NoRecordsKey = PurchasesHookPlan.NoRecordsKey; // Slice 667: fake-purchases norecords=1 forgets every shelf unlock record (a book restored from a backup has none) and leaves the kept owned set alone
	private const string PriceKey = PurchasesHookPlan.PriceKey;
	private const string FailPricesKey = PurchasesHookPlan.FailPricesKey; // Slice 647: fake-purchases failprices=<n> makes the next n price reads fail with a store error the schedule asks again (4 = the first read and all 3 retries)
	private const string UnpricedKey = PurchasesHookPlan.UnpricedKey; // Slice 647: fake-purchases unpriced=<stem|id>,... makes the pretend store answer without a price for those sold books (the others keep price=)
	private const string BuyKey = PurchasesHookPlan.BuyKey;
	private const string BuyCodeKey = PurchasesHookPlan.BuyCodeKey; // Slice 721: fake-purchases buy=fail buycode=<n>: the store's number the failed buy ends with
	private const string BuyBookKey = PurchasesHookPlan.BookKey;
	private const string LeaveValue = "leave"; // Slice 721: fake-purchases buy=leave: the sheet opens and never answers; the buy ends once the app was sent away and is back
	private const string UnreachableValue = "unreachable"; // Slice 754 part D: fake-purchases buy=unreachable buycode=<n>: the store refuses the connection, no sheet opens
	private const string PressBuyName = "press-buy";
	private const string OfflineKey = PurchasesHookPlan.OfflineKey;
	private const string TrialKey = PurchasesHookPlan.TrialKey; // Slice 397: trial=used makes the pretend store say the account has used the free trial (the plain-price card); Slice 777: trial=unknown = the store gives no answer; fake-subscription takes it too
	private const string PlanKey = PurchasesHookPlan.PlanKey; // Slice 397 item 7: fake-subscription plan=yearly|monthly (default monthly) picks which plan the pretend subscription is on, so the state line names the yearly or the monthly one
	private const string YearlyValue = "yearly";
	private const string EventsKey = PurchasesHookPlan.EventsKey; // Slice 601: fake-subscription events=real raises the events of a real StoreKit update (see the hook's summary)
	private const string RealValue = "real";
	private const int WorkerAnswerDelayMilliseconds = 400;
	private const string OnMode = "on";
	private const string DefaultPrice = "$0.99";

	private static async Task FakePurchasesAsync(TestHookCommand command)
	{
		try
		{
			IServiceProvider services = IPlatformApplication.Current!.Services;
			var switchable = services.GetRequiredService<SwitchablePurchases>();
			var sales = services.GetRequiredService<BookSales>();
			string ownershipText = command.Get(PurchasesHookPlan.OwnershipKey, string.Empty);
			string groupText = command.Get(PurchasesHookPlan.GroupKey, string.Empty);
			if (PurchasesHookPlan.OwnershipOf(ownershipText, FakePurchases.OwnershipLimit) is not { } ownership || PurchasesHookPlan.GroupUnpricedOf(groupText) is not { } groupUnpriced)
			{
				Log($"{FakePurchasesName} failed ownership='{ownershipText}' group='{groupText}': ownership takes silent or a number of seconds, group takes unpriced");
				return;
			}

			string afterBuyText = command.Get(PurchasesHookPlan.AfterBuyKey, string.Empty);
			if (PurchasesHookPlan.SilentReadsOf(afterBuyText) is not { } silentReads)
			{
				Log($"{FakePurchasesName} failed afterbuy='{afterBuyText}': it takes silent or a number of reads");
				return;
			}

			string offerText = command.Get(PurchasesHookPlan.OfferKey, string.Empty);
			if (PurchasesHookPlan.OffersOf(offerText) is not { } offers)
			{
				Log($"{FakePurchasesName} failed offer='{offerText}': it takes <book>:<how much higher the normal price is>,... with a number above 0, for example three-little-pigs:1");
				return;
			}

			string storeText = command.Get(PurchasesHookPlan.StoreKey, string.Empty);
			if (PurchasesHookPlan.StoreNameOf(storeText, switchable.RealStoreName) is not { } storeName)
			{
				Log($"{FakePurchasesName} failed store='{storeText}': it takes google");
				return;
			}

			StorePage.ThankYouInTests = command.Flag(PurchasesHookPlan.ThanksKey); // Slice 775 part D: "Thank you!" shows in a Debug build only when the flow asks for it
			sales.Purchases.MarkStale(); // the next listing asks the (new) store again
			sales.Purchases.ForgetFinishingForTest(); // Slice 754 part D: a pretend purchase an earlier flow left unlisted is not this store's
			sales.Purchases.ForgetTrialAnswerForTest(); // Slice 829 part D: the earlier store's trial answer is not this store's either
			(switchable.Override as FakePurchases)?.Stop();
			if (command.Get(ModeKey, string.Empty) != OnMode)
			{
				switchable.Override = null;
				sales.ForcedEnabled = null;
				FakePurchases.SetPaid([]);
				Log($"{FakePurchasesName} ok off");
				return;
			}

			// All state is set before the first await, so the next hook (skip-first-run) always sees the sold books.
			var fake = new FakePurchases(storeName) { Price = command.Get(PriceKey, DefaultPrice), Offline = command.Flag(OfflineKey), NextBuy = BuyOutcomeOf(command.Get(BuyKey, "ok")), LeavesSheet = command.Get(BuyKey, string.Empty) == LeaveValue, FailCode = int.TryParse(command.Get(BuyCodeKey, string.Empty), out int buyCode) ? buyCode : FakePurchases.DefaultFailCode, TrialAvailable = PurchasesHookPlan.TrialAnswerOf(command.Get(TrialKey, string.Empty)), FailPriceReads = int.TryParse(command.Get(FailPricesKey, "0"), out int failReads) ? Math.Max(0, failReads) : 0, Ownership = ownership,
				FailPriceCode = int.TryParse(command.Get(PurchasesHookPlan.FailCodeKey, string.Empty), out int failCode) ? failCode : PurchasesHookPlan.DefaultFailCode, RefusesConnection = command.Get(BuyKey, string.Empty) == UnreachableValue, SilentReadsAfterBuy = silentReads };
			bool forgets = !ownership.IsAtOnce && !fake.Offline;
			if (forgets)
			{
				fake.StartForgetting();
			}

			string[] paid = command.Get(PaidKey, string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
			FakePurchases.SetPaid(paid, groupUnpriced);
			switchable.Override = fake;
			sales.ForcedEnabled = true;
			foreach (string id in await IdsAsync(command.Get(OwnedKey, string.Empty)))
			{
				fake.OwnedProducts.Add(FakePurchases.ProductOf(id));
			}

			foreach (string id in await IdsAsync(command.Get(UnpricedKey, string.Empty)))
			{
				fake.UnpricedProducts.Add(FakePurchases.ProductOf(id));
			}

			foreach ((string book, decimal more) in offers) // Slice 775d batch 3: offer=<book>:<more> puts a sold book on offer
			{
				foreach (string id in await IdsAsync(book))
				{
					fake.OfferProducts[FakePurchases.ProductOf(id)] = more;
				}
			}

			if (command.Get(KeptKey, string.Empty).Length > 0 || command.Flag(NoRecordsKey))
			{
				sales.Purchases.Subscription.ClearUnlocksForTest(); // kept= means "exactly these books are kept from before": no record from an earlier run stays
			}

			foreach (string id in await IdsAsync(command.Get(KeptKey, string.Empty))) // Slice 666: the book is "kept from before": on the shelf with a FromBefore record, so unless it is owned or the subscription runs it is locked
			{
				sales.Purchases.Subscription.SetUnlockForTest(id, BookUnlock.FromBefore);
			}

			if (forgets)
			{
				await ForgetOwnershipAsync(sales.Purchases, fake);
			}

			string slow = ownership.IsAtOnce && !groupUnpriced ? string.Empty : $" ownership={(ownershipText.Length == 0 ? "atonce" : ownershipText)} group={(groupUnpriced ? groupText : "none")}"; // only with the new words: every other flow's line stays as it was
			string named = storeText.Length == 0 ? string.Empty : $" store={storeText}"; // at the end: flows match the start of the line
			string onOffer = fake.OfferProducts.Count == 0 ? string.Empty : $" offers={fake.OfferProducts.Count}"; // only with the new word
			Log($"{FakePurchasesName} ok on paid={paid.Length} owned={fake.OwnedProducts.Count} failprices={fake.FailPriceReads} unpriced={fake.UnpricedProducts.Count}{slow}{onOffer}{named}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug-only test hook; the fault is written to the hook log
			Log($"{FakePurchasesName} fault {TestHookLog.FaultSummary(ex)}");
		}
	}

	// Slice 754: one read takes the pretend store's forgetting answer (a listing that came first may have taken it already); it goes through the app's own read, so it waits for one still running on the store before.
	private static async Task ForgetOwnershipAsync(BookPurchases purchases, FakePurchases fake)
	{
		if (!fake.HasForgotten)
		{
			await purchases.RefreshLastListedAsync(CancellationToken.None);
		}

		fake.EndForgetting();
		purchases.MarkStale(); // the forgetting answer is no fresh one: the next listing asks again
	}

	/// <summary>
	/// Slice 384 (Debug only): <c>fake-subscription state=none|trial|active|grace|expired [days=&lt;n&gt;] [minutes=&lt;n&gt;] [plan=yearly|monthly] [trial=used|unknown]</c> changes the pretend store's subscription (the fake store must be on: <c>fake-purchases mode=on</c>) and reads the store at once,
	/// so a flow can lapse and renew it with no money. <c>days</c> is how far from now the paid period ends (default 30, may be negative); <c>minutes</c> (Slice 771c), when given, is used instead of <c>days</c>, so a plan that ends today can be shown.
	/// The end given here is the one the app then holds, shorter than an earlier pretend plan's too, and confirmed as the Worker confirms a real one. Outcome: <c>HOOK fake-subscription ok &lt;state&gt;</c> or <c>failed ...</c>;
	/// the purchase code logs <c>[Purchases] subscription state=... grants=...</c> after the read.
	/// Slice 601: <c>events=real</c> also raises what a real StoreKit update does, in the owner's order: the <c>[Purchases] storekit2 update product=...</c> line, the read (its own
	/// <c>Changed</c> when the state differs) and then a second <c>Changed</c> as the Worker's answer raises it (the app-foreground line is the platform's own and is not faked); logs <c>[Subscription] flip step=...</c> before and after each.
	/// Slice 777 part B: <c>store=google</c> answers in two steps, as on an Android phone: the phone's read says "active" with no end (a free trial too), then the Worker's answer names the kind and the end, and <c>Changed</c> is raised only when the
	/// app's own rule says so. <c>renew=on|off</c> is what the Worker says about the renewal: with <c>state=trial store=google</c> and a trial running it is the cancel (or the resume) of that trial, which keeps its end.
	/// </summary>
	private const string FakeSubscriptionSpan = "Hook.fake-subscription";

	private static async Task FakeSubscriptionAsync(TestHookCommand command)
	{
		try
		{
			IServiceProvider services = IPlatformApplication.Current!.Services;
			if (services.GetRequiredService<SwitchablePurchases>().Override is not FakePurchases fake)
			{
				Log($"{FakeSubscriptionName} failed the fake store is off");
				return;
			}

			string state = command.Get(StateKey, "none");
			TimeSpan period = PurchasesHookPlan.PeriodOf(command.Get(DaysKey, string.Empty), command.Get(PurchasesHookPlan.MinutesKey, string.Empty));
			string plan = command.Get(PlanKey, string.Empty) == YearlyValue ? SubscriptionProducts.Yearly : SubscriptionProducts.Monthly;
			bool google = command.Get(PurchasesHookPlan.StoreKey, string.Empty) == PurchasesHookPlan.GoogleValue;
			bool? renew = PurchasesHookPlan.RenewOf(command.Get(PurchasesHookPlan.RenewKey, string.Empty));
			SubscriptionStore kept = services.GetRequiredService<BookSales>().Purchases.Subscription;
			SubscriptionStatus? truth = FakeSubscriptionOf(state, PurchasesHookPlan.EndOf(kept.Record, state, google, renew, period, DateTimeOffset.UtcNow), plan);
			using (MainThreadSpans.Measure(FakeSubscriptionSpan)) // Slice 601: the test tool's own main-thread time, told apart from the app's
			{
				fake.Subscription = PurchasesHookPlan.DeviceReadOf(truth, google);
				if (command.Get(TrialKey, string.Empty) is { Length: > 0 } trial)
				{
					fake.TrialAvailable = PurchasesHookPlan.TrialAnswerOf(trial);
				}
			}

			var sales = services.GetRequiredService<BookSales>();
			bool real = command.Get(EventsKey, string.Empty) == RealValue;
			if (real)
			{
				LayoutPassTrace.Note($"[Subscription] flip step=update state={state}");
				PurchaseTrace.Line($"storekit2 update product={plan} (test hook)"); // the line the owner's log has first
			}

			if (!fake.Offline && fake.FailPriceReads == 0 && !NetworkProbe.IsOffline()) // only when the read below reaches the pretend store, else the books would lock
			{
				ForgetLaterPretendEnd(kept, truth);
			}

			long readBefore = kept.Record?.ReadNumber ?? 0;
			using (MainThreadSpans.Measure(FakeSubscriptionSpan))
			{
				sales.Purchases.MarkStale();
			}

			StoreListing listing = await services.GetRequiredService<StoreClient>().ListAsync(CancellationToken.None); // reads the fake store (the purchase read)
			await sales.Purchases.RefreshAsync(listing.Items, CancellationToken.None, interactive: true); // ListAsync waits only a budget for the read; this one is awaited
			if (google)
			{
				await AnswerAsGooglesWorkerAsync(sales.Purchases, readBefore, truth, renew);
				Log($"{FakeSubscriptionName} ok {state}");
				return;
			}

			ConfirmPretendEnd(kept, readBefore, truth, renew);
			if (real)
			{
				await Task.Delay(WorkerAnswerDelayMilliseconds); // the Worker answers after the device read
				ConfirmPretendEnd(kept, readBefore, truth, renew); // Slice 777 part B: another device read in that wait made the record unconfirmed again; the answer is for the read that is current now
				using (MainThreadSpans.Measure(FakeSubscriptionSpan)) // the raise itself is the app's BookPurchases.RaiseChanged span, taken off this one
				{
					sales.Purchases.RaiseChangedAsWorkerAnswerForTest();
				}

				LayoutPassTrace.Note($"[Subscription] flip step=worker-answer state={state}");
			}

			Log($"{FakeSubscriptionName} ok {state}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug-only test hook; the fault is written to the hook log
			Log($"{FakeSubscriptionName} fault {TestHookLog.FaultSummary(ex)}");
		}
	}

	// Slice 771c: a device read keeps the latest end the app knows (SubscriptionAccess.Merge), so a shorter pretend plan would keep the earlier plan's later end. An Expired record's end is not carried, so the read then takes the new one.
	private static void ForgetLaterPretendEnd(SubscriptionStore kept, SubscriptionStatus? next)
	{
		if (next is { EndsAt: { } ends } && SubscriptionAccess.IsEntitled(next.State) && kept.Record is { EndsAt: { } held } record && SubscriptionAccess.IsEntitled(record.State) && held > ends)
		{
			kept.Merge(new SubscriptionAnswer.Worker(record.ReadNumber, SubscriptionAccess.WorkerStates.Expired, null));
		}
	}

	// Slice 771c: on a phone the Worker confirms the end after the store read (the pretend store has no Worker); a plan ending within a day shows its date only once confirmed.
	private static void ConfirmPretendEnd(SubscriptionStore kept, long readBefore, SubscriptionStatus? pretend, bool? renew, bool? trial = null)
	{
		if (pretend is { EndsAt: { } ends } && SubscriptionAccess.IsEntitled(pretend.State) && ends > DateTimeOffset.UtcNow && kept.Record is { } record && record.ReadNumber > readBefore)
		{
			string state = pretend.State == SubscriptionState.InGrace ? SubscriptionAccess.WorkerStates.Grace : SubscriptionAccess.WorkerStates.Active; // "active" keeps a trial that ends at the same moment
			kept.Merge(new SubscriptionAnswer.Worker(record.ReadNumber, state, ends, trial, renew));
		}
	}

	// Slice 777 part B: the second half of an Android purchase. Until this answer the app holds "active" with no end, so the trial, its end and a cancel are known only from here; Changed follows the app's own rule, as BookPurchases does.
	private static async Task AnswerAsGooglesWorkerAsync(BookPurchases purchases, long readBefore, SubscriptionStatus? truth, bool? renew)
	{
		await Task.Delay(WorkerAnswerDelayMilliseconds); // the Worker answers after the device read
		SubscriptionStore kept = purchases.Subscription;
		(bool granted, SubscriptionRecord? before) = (kept.Grants, kept.Record);
		ConfirmPretendEnd(kept, readBefore, truth, renew, trial: truth?.State == SubscriptionState.Trial);
		SubscriptionRecord? after = kept.Record;
		PurchaseTrace.Line($"pretend Play: the phone's read {before?.State}, the Worker {after?.State} renewoff={after?.AutoRenewOff}");
		if (SubscriptionChangeRule.Differs(granted, kept.Grants, before, after))
		{
			purchases.RaiseChangedAsWorkerAnswerForTest();
		}
	}

	private static SubscriptionStatus? FakeSubscriptionOf(string state, DateTimeOffset ends, string plan)
	{
		return state switch
		{
			"trial" => new SubscriptionStatus(SubscriptionState.Trial, ends, plan),
			"active" => new SubscriptionStatus(SubscriptionState.Active, ends, plan),
			"grace" => new SubscriptionStatus(SubscriptionState.InGrace, ends, plan),
			"expired" => new SubscriptionStatus(SubscriptionState.Expired, ends, plan),
			_ => null,
		};
	}

	/// <summary>
	/// Slice 721 (Debug only): <c>press-buy book=&lt;stem|id&gt;</c> does what the Buy button of that test-store book does, on the pretend store only (<c>fake-purchases mode=on</c>), so a flow can check how a purchase ends without finding the
	/// button. Outcome: <c>HOOK press-buy ended outcome=&lt;BuyOutcome&gt;</c> once the buy is over, or <c>failed ...</c>; the purchase code logs <c>[Purchases] purchase started</c> and <c>purchase settled</c>.
	/// </summary>
	private static async Task PressBuyAsync(TestHookCommand command)
	{
		try
		{
			IServiceProvider services = IPlatformApplication.Current!.Services;
			if (services.GetRequiredService<SwitchablePurchases>().Override is not FakePurchases)
			{
				Log($"{PressBuyName} failed the fake store is off");
				return;
			}

			StoreListing listing = await services.GetRequiredService<StoreClient>().ListAsync(CancellationToken.None);
			string? id = (await IdsAsync(command.Get(BuyBookKey, string.Empty))).FirstOrDefault();
			if (listing.Items.FirstOrDefault(item => item.Id == id)?.ProductId is not { } product)
			{
				Log($"{PressBuyName} failed no such paid book in the test store");
				return;
			}

			BuyOutcome outcome = await services.GetRequiredService<BookSales>().Purchases.BuyAsync(product, listing.Items, CancellationToken.None);
			Log($"{PressBuyName} ended outcome={outcome}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug-only test hook; the fault is written to the hook log
			Log($"{PressBuyName} fault {TestHookLog.FaultSummary(ex)}");
		}
	}

	private static BuyOutcome BuyOutcomeOf(string text) => text switch
	{
		"cancel" => BuyOutcome.Cancelled,
		"pending" => BuyOutcome.Pending,
		"fail" => BuyOutcome.Failed,
		_ => BuyOutcome.Bought,
	};

	// Test-store stems or ids (comma separated) as the ids the store lists.
	private static async Task<IReadOnlyList<string>> IdsAsync(string names)
	{
		var ids = new List<string>();
		foreach (string name in names.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
		{
			if (await TestStore.FindAsync(name) is { } item)
			{
				ids.Add(item.Id);
			}
		}

		return ids;
	}
}
#endif
