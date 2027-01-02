using DinoReader.Core;
using DinoReader.Resources.Strings;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;
using UsageEvent = DinoReader.Core.UsageEvent;
using UsageEventName = DinoReader.Core.UsageEventName;

namespace DinoReader;

// Slice 648 part B (mock boards 5, 6, 6a): the Dino Plus page, the member badge in the Store header and the member sheet. The rules are in DinoReader.Core (DinoPlusPage, MemberSheet); this file only draws them.
// The page reuses the existing purchase code unchanged: Continue runs SubscribeAsync, Restore and Redeem run the Store's own handlers.
public partial class StorePage
{
	private static readonly TimeSpan PlusLoadingDelay = TimeSpan.FromMilliseconds(500); // a wait under 500 ms shows nothing (the shared loading rule)
	private const double PlusPlanDimmed = 0.55;
	private static readonly Color PlusSelectedEdge = Color.FromArgb("#5B57E8");
	private static readonly Color PlusSelectedFill = Color.FromArgb("#ECE7FF");
	private static readonly Color PlusIdleEdge = Color.FromArgb("#d9d2c4");

	private SubscriptionCardPlan? _cardPlan; // the card's last plan: the page and the sheet read the same state the card shows
	private bool _plusOpen;
	private DinoPlusPlan? _plusChosen;
	private bool _plusPriceFailed;
	private bool _plusLoadingShown;
	private bool _plusLoadingTimer;
	private int _plusVisit; // bumped per open of the page: a read or timer from an earlier open is ignored
	private const int PlusBusyRetries = 10; // a Restore or redeem holds the price read: wait for it, then read again
	private static readonly TimeSpan PlusBusyWait = TimeSpan.FromSeconds(1.5);

	// no-tap-count (the Plus page's other presses): opening, Try again and closing are navigation; the plan and Continue presses count (Slice 724 part C), the store's own sheet outcome is held by the store
	private void OnPlusButtonClicked(object? sender, EventArgs e) // no-tap-count: see above
	{
		OpenPlusPage(StoreUsage.FromBookPage);
	}

	private void OnPlusBackClicked(object? sender, EventArgs e) // no-tap-count: see above
	{
		ClosePlusPage();
	}

	private void OnPlusYearlyClicked(object? sender, EventArgs e)
	{
		if (DinoPlusPage.ChangesPlan(PlusState().Selected, DinoPlusPlan.Yearly))
		{
			UiUsage.Tap(UiControls.PlusYearly); // Slice 724 part C: only a press that changes the plan shown as chosen counts (the preselected yearly plan too)
		}

		RecordPlusPlanPicked(DinoPlusPlan.Yearly);
		ChoosePlusPlan(DinoPlusPlan.Yearly);
	}

	private void OnPlusMonthlyClicked(object? sender, EventArgs e)
	{
		if (DinoPlusPage.ChangesPlan(PlusState().Selected, DinoPlusPlan.Monthly))
		{
			UiUsage.Tap(UiControls.PlusMonthly);
		}

		RecordPlusPlanPicked(DinoPlusPlan.Monthly);
		ChoosePlusPlan(DinoPlusPlan.Monthly);
	}

	// Slice 777 part A: dino_plus_plan, only for a plan picked by hand that changes the selection (never the first, automatic one); read before the choice is stored.
	private void RecordPlusPlanPicked(DinoPlusPlan pressed)
	{
		if (PlusPageLines.PlanPickedDetail(PlusState().Selected, pressed) is { } detail)
		{
			_usage.RecordGeneral(UsageEventName.DinoPlusPlanPicked, UsageEvent.NoLanguage, detail);
		}
	}

	// Slice 777 part A: dino_plus_left, once when the page closes without a purchase, with the plan that was selected.
	private void RecordPlusLeft(bool bought)
	{
		if (PlusPageLines.LeftDetail(PlusState().Selected, bought) is { } detail)
		{
			_usage.RecordGeneral(UsageEventName.DinoPlusLeft, UsageEvent.NoLanguage, detail);
		}
	}

	private async void OnPlusTryAgainClicked(object? sender, EventArgs e) // no-tap-count: see above
	{
		await BackgroundWork.Run(FallbackArea.Store, () =>
		{
			_plusPriceFailed = false;
			if (PlusState().Hold != DinoPlusHold.None)
			{
				_client.Sales.RetryPricesNow(); // Slice 754 part D: while the store asks again the answer is "loading", so the page shows that instead of the held message
			}

			RefreshPlusPage();
			return ReadPlusPricesAsync(_plusVisit);
		}, FallbackReason.StoreFailed);
	}

	private async void OnPlusContinueClicked(object? sender, EventArgs e)
	{
		await BackgroundWork.Run(FallbackArea.Store, () =>
		{
			if (PlusState().Selected is not null)
			{
				UiUsage.Tap(UiControls.PlusContinue); // Slice 724 part C: before the store's own sheet opens, and only when a plan is chosen
			}

			return _busy.RunAsync(PlusContinueAsync);
		}, FallbackReason.StoreFailed);
	}

	private void OnPlusRestoreTapped(object? sender, TappedEventArgs e) // no-tap-count: runs the Store's own Restore, which counts its tap
	{
		OnRestorePurchasesClicked(sender, e);
	}

	private void OnPlusRedeemTapped(object? sender, TappedEventArgs e) // no-tap-count: runs the Store's own redeem, which counts its tap
	{
		OnRedeemCodeClicked(sender, e);
	}

	private void OnMemberBadgeClicked(object? sender, EventArgs e) // no-tap-count: see above
	{
		_client.Sales.Purchases.PlanBook = null; // Slice 793: the badge names no book, and an earlier book must not stay on a later plan count
		RecordPlusOpened(StoreUsage.FromMemberBadge, null); // Slice 648 E5b
		OpenMemberSheet();
	}

	private void OnMemberCloseTapped(object? sender, TappedEventArgs e) // no-tap-count: see above
	{
		CloseMemberSheet();
	}

	/// <summary>Slice 829 B1: the request of <see cref="RequestPlans"/> when the Store tab may already be showing: a switch to the open tab raises no Appearing, so the request would sit unread. Opens now, or at the next Appearing.</summary>
	public static void RequestPlansNow() => _onScreenStore?.ShowPlansIfRequested(); // only reads a request <see cref="RequestPlans"/> made before the tab switch: an Appearing that already took it leaves nothing, so the page never opens twice

	/// <summary>Opens the Plus page (the book page's button, the end of a preview, and "See plans" through <see cref="RequestPlans"/>); <paramref name="from"/> is the count's place (one of <see cref="StoreUsage.PlusOpenedFrom"/>). A member has no plans to pick: the member sheet opens instead.</summary>
	private void OpenPlusPage(string from)
	{
		if (_cardPlan is null)
		{
			ApplySubscriptionCard();
		}

		if (!SoldHere)
		{
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[DinoPlus] page not opened: books are not sold");
#endif
			return; // "See plans" never gets here with the switch unknown: ShowPlansIfRequested keeps its request until it is read
		}

		string? book = BookAccess.PlanBookOf(from, _bookRow?.Item.Id); // Slice 793: the book whose page led here; set at every opening, so an earlier book never stays on a later plan count
		_client.Sales.Purchases.PlanBook = book;
		RecordPlusOpened(from, book); // Slice 648 E5b: a Plus page (or the member sheet in its place) opens from here
		if (_cardPlan is { ShowManage: true })
		{
			OpenMemberSheet();
			return;
		}

		_plusOpen = true;
		_plusChosen = null;
		_plusPriceFailed = false;
		_plusLoadingShown = false;
		_plusLoadingTimer = false; // a timer of the earlier open sees the new visit number and does nothing
		int visit = ++_plusVisit;
		ShowPage(PlusPage);
		SyncCoveredPages();
		SyncRightPane(); // Slice 648 F3: the Plus page covers both panes, the right pane's first book gives way
		RefreshPlusPage();
		ReadPlusReminderAllowed(); // Slice 777 part B
		_ = BackgroundWork.Run(FallbackArea.Store, () => ReadPlusPricesAsync(visit), FallbackReason.StoreFailed); // joins a read that is running; a price already there makes it quick
	}

	private void ClosePlusPage(bool bought = false)
	{
		if (!_plusOpen)
		{
			return;
		}

		RecordPlusLeft(bought); // once: the guard above makes a second close do nothing
		_plusOpen = false;
		PlusPage.IsVisible = false;
		SyncCoveredPages();
		SyncRightPane();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[DinoPlus] page closed");
#endif
	}

	private void ChoosePlusPlan(DinoPlusPlan plan)
	{
		_plusChosen = plan;
		RefreshPlusPage();
	}

	// Reads the store's prices for the page; a read that did not finish shows "Prices couldn't load" with Try again. A read that is already running is joined, never doubled.
	private async Task ReadPlusPricesAsync(int visit)
	{
		if (PlusPricesThere())
		{
			return;
		}

		LookupResult result = await RefreshPrices(_allRows.Select(r => r.Item));
		for (int retry = 0; result == LookupResult.Busy && retry < PlusBusyRetries && visit == _plusVisit && _plusOpen; retry++)
		{
			await Task.Delay(PlusBusyWait); // Restore or redeem holds the read: wait for it, then read again
			result = PlusPricesThere() ? LookupResult.Done : await RefreshPrices(_allRows.Select(r => r.Item));
		}

		if (visit != _plusVisit || !_plusOpen)
		{
			return; // the page was closed (or opened again) while this read ran
		}

		_plusPriceFailed = !PlusPricesThere(); // a read that finished without a plan's price leaves that plan unavailable, never loading for good
		Dispatcher.Dispatch(RefreshPlusPage);
	}

	private bool PlusPricesThere()
	{
		IReadOnlyDictionary<string, string> prices = _client.Sales.Purchases.Snapshot.Prices;
		return BookAccess.HasPrice(prices.GetValueOrDefault(SubscriptionProducts.Monthly)) && BookAccess.HasPrice(prices.GetValueOrDefault(SubscriptionProducts.Yearly));
	}

	private async Task PlusContinueAsync()
	{
		DinoPlusPagePlan page = PlusState();
		if (page.Selected is not { } selected)
		{
			return;
		}

#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[DinoPlus] continue plan={selected}");
#endif
		await SubscribeAsync(selected == DinoPlusPlan.Yearly ? SubscriptionProducts.Yearly : SubscriptionProducts.Monthly);
	}

	private DinoPlusPagePlan PlusState()
	{
		BookPurchases purchases = _client.Sales.Purchases;
		IReadOnlyDictionary<string, string> prices = purchases.Snapshot.Prices;
		StoreAnswer answer = purchases.Answer;
		return DinoPlusPage.Choose(_cardPlan!, prices.GetValueOrDefault(SubscriptionProducts.Monthly), prices.GetValueOrDefault(SubscriptionProducts.Yearly), DinoPlusPage.PriceReadFailed(_plusPriceFailed, answer), _plusChosen, DinoPlusPage.HoldOf(answer, purchases.Finishing));
	}

	// Draws the page from the rules; called whenever the card is drawn (a price arrived, a purchase finished) and on every choice.
	private void RefreshPlusPage()
	{
		if (!_plusOpen || _cardPlan is null)
		{
			return;
		}

		if (_cardPlan.ShowManage)
		{
			ClosePlusPage(bought: true); // the purchase (or a restore) made the grown-up a member: the page is done, and nothing is counted as left
			return;
		}

		DinoPlusPagePlan page = PlusState();
		IReadOnlyDictionary<string, string> prices = _client.Sales.Purchases.Snapshot.Prices;
		bool loading = page.Yearly == DinoPlusPrice.Loading || page.Monthly == DinoPlusPrice.Loading;
		PlusFailedBlock.IsVisible = page.AllFailed;
		PlusFailedText.Text = PurchaseText.Of(page.Hold);
		CountIfPaymentsBlocked(page.Hold); // Slice 754 E3
		PlusTryAgain.IsVisible = page.OffersTryAgain;
		PlusLoadingRow.IsVisible = loading && _plusLoadingShown;
		DrawPlusPlan(new PlusPlanCard(PlusYearly, PlusYearlyCard, PlusYearlyPress, PlusYearlyPrice, PlusYearlyPeriod, PlusYearlyRing, PlusYearlyDot, AppResources.DinoPlus_Yearly), page.Yearly, prices.GetValueOrDefault(SubscriptionProducts.Yearly), page.Selected == DinoPlusPlan.Yearly);
		DrawPlusPlan(new PlusPlanCard(PlusMonthly, PlusMonthlyCard, PlusMonthlyPress, PlusMonthlyPrice, PlusMonthlyPeriod, PlusMonthlyRing, PlusMonthlyDot, AppResources.DinoPlus_Monthly), page.Monthly, prices.GetValueOrDefault(SubscriptionProducts.Monthly), page.Selected == DinoPlusPlan.Monthly);
		PlacePlusCards();
		PlusContinuePress.IsEnabled = page.CanContinue;
		PlusContinueFace.Opacity = page.CanContinue ? 1 : PlusPlanDimmed;
		DrawPlusWords(page, prices);
		FillPlusCovers();
		// Review s648d 1: the plans-shown count runs from here, the one place that draws the Plus page: on opening (prices already there) and when a price arrives later; only a plan showing its price counts.
		RecordPlansShown(page.Monthly == DinoPlusPrice.Ready ? prices.GetValueOrDefault(SubscriptionProducts.Monthly) : null, page.Yearly == DinoPlusPrice.Ready ? prices.GetValueOrDefault(SubscriptionProducts.Yearly) : null);
		StartPlusLoadingTimer(loading);
		DinoFonts.ApplyBoldTree(PlusPage); // Slice 648 D item 3: the headline, plan names, prices and buttons take the SemiBold face
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[DinoPlus] page yearly={page.Yearly} monthly={page.Monthly} selected={page.Selected?.ToString() ?? "none"} loadingShown={PlusLoadingRow.IsVisible} failed={page.AllFailed} trial={page.PlansHaveTrial}");
		if (page.Hold != DinoPlusHold.None)
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[DinoPlus] page hold={page.Hold}"); // the committed flow reads this to prove which message the page says
		}

#endif
	}

	// Slice 777 part B: read from the phone (never asked for) when the page opens; false until read.
	private bool PlusReminderAllowed { get; set; }

	private void ReadPlusReminderAllowed()
	{
		_ = BackgroundWork.Run(FallbackArea.Store, async () =>
		{
			bool shown = await TrialReminderHost.RowShownAsync();
			if (shown != PlusReminderAllowed)
			{
				PlusReminderAllowed = shown;
				await MainThread.InvokeOnMainThreadAsync(RefreshPlusPage);
			}
		}, FallbackReason.StoreFailed);
	}

	// Slice 777 part B: if setting the reminder failed after buying, one calm line says so (notifications were allowed, so the promise was made).
	private void ShowReminderFailedLine() => MainThread.BeginInvokeOnMainThread(() => ShowRestoreMessage(AppResources.TrialReminder_SetFailed, RestoreMessageKind.Notice));

	// Slice 777 part A: every worked-out line comes from the store's own prices (PlusOffer); a line hides when the numbers are missing. With no clear yes from the store about a trial there is no word about one here, and with no answer at all no line says when the first payment is (page.TrialForLines).
	private void DrawPlusWords(DinoPlusPagePlan page, IReadOnlyDictionary<string, string> prices)
	{
		IReadOnlyDictionary<string, BookPrice> details = _client.Sales.Purchases.LiveDetails;
		BookPrice? yearly = details.GetValueOrDefault(SubscriptionProducts.Yearly);
		BookPrice? monthly = details.GetValueOrDefault(SubscriptionProducts.Monthly);
		IEnumerable<PlusShelfBook> shelf = _allRows.Select(r => new PlusShelfBook(BookAccess.DetailOf(r.Item, details), BookAccess.SoldAlone([r.Item]).Length == 1));
		PlusOfferLines offer = PlusOffer.Of(yearly, monthly, shelf);
		DrawPlusSavings(page, offer, yearly);
		string store = _client.Sales.Purchases.StoreName;
		DinoPlusPlan plan = page.Selected == DinoPlusPlan.Yearly ? DinoPlusPlan.Yearly : DinoPlusPlan.Monthly;
		string planPrice = prices.GetValueOrDefault(plan == DinoPlusPlan.Yearly ? SubscriptionProducts.Yearly : SubscriptionProducts.Monthly) ?? string.Empty;
		PlusLine[] lines = [.. PlusPageLines.Of(page.Selected, page.TrialForLines)];
		string TextOf(PlusLine line) => SubscriptionCardText.PlusLineText(line, store, plan, planPrice);
		bool timeline = lines.Contains(PlusLine.TodayEveryBookFree) || lines.Contains(PlusLine.TodayFirstPayment);
		PlusTimeline.IsVisible = timeline;
		PlusTodayTitle.Text = AppResources.DinoPlus_Today;
		PlusTodayText.Text = timeline ? TextOf(lines.Contains(PlusLine.TodayEveryBookFree) ? PlusLine.TodayEveryBookFree : PlusLine.TodayFirstPayment) : string.Empty;
		PlusReminderRow.IsVisible = PlusReminderAllowed && lines.Contains(PlusLine.InSevenDaysFirstPayment); // Slice 777 part B: the day-5 row between the two; only with notifications allowed and a platform that can promise
		PlusReminderTitle.Text = AppResources.TrialReminder_InFiveDays;
		PlusReminderText.Text = AppResources.TrialReminder_RowText;
		PlusLaterRow.IsVisible = lines.Contains(PlusLine.InSevenDaysFirstPayment);
		PlusLaterTitle.Text = AppResources.DinoPlus_InSevenDays;
		PlusLaterText.Text = PlusLaterRow.IsVisible ? TextOf(PlusLine.InSevenDaysFirstPayment) : string.Empty;
		PlusTerms.IsVisible = page.ShowTerms;
		PlusTerms.Text = string.Join(' ', lines.Where(l => l is not (PlusLine.TodayEveryBookFree or PlusLine.TodayFirstPayment or PlusLine.InSevenDaysFirstPayment)).Select(TextOf));
		PlusContinueLabel.Text = page.PlansHaveTrial ? AppResources.DinoPlus_StartTrial : AppResources.DinoPlus_StartPlus;
		SemanticProperties.SetDescription(PlusContinuePress, PlusContinueLabel.Text);
	}

	private void DrawPlusSavings(DinoPlusPagePlan page, PlusOfferLines offer, BookPrice? yearly)
	{
		PlusYearlyBadge.IsVisible = offer.SavePercent is not null;
		PlusYearlySave.Text = offer.SavePercent is { } percent ? AppResources.Format(AppResources.DinoPlus_Savings, PlusNumber(percent)) : string.Empty;
		PlusYearlyPerMonth.IsVisible = offer.SavePercent is not null && offer.YearlyPerMonth is not null; // "about X a month" tells a saving: it hides with it
		PlusYearlyPerMonth.Text = offer.YearlyPerMonth is { } each ? AppResources.Format(AppResources.DinoPlus_PerMonthAbout, each) : string.Empty;
		bool compare = offer.BooksCount is not null && offer.BooksTotal is not null && yearly is not null && page.Yearly == DinoPlusPrice.Ready;
		PlusCompare.IsVisible = compare;
		PlusOneByOneLabel.Text = offer.BooksCount is { } count ? AppResources.Format(AppResources.DinoPlus_OneByOne, PlusNumber(count)) : string.Empty;
		PlusOneByOneTotal.Text = offer.BooksTotal ?? string.Empty;
		PlusCompareYear.Text = yearly?.Shown ?? string.Empty;
	}

	// A count or a percent beside the page's own words; a price keeps the store's digits.
	private static string PlusNumber(int number) => PlusDigits.Shown(number, AppResources.BackCover_Digits, AppResources.DinoPlus_InSevenDays);

	private static void DrawPlusPlan(PlusPlanCard plan, DinoPlusPrice state, string? storePrice, bool selected)
	{
		plan.Host.IsVisible = state != DinoPlusPrice.Failed;
		bool ready = state == DinoPlusPrice.Ready;
		plan.Price.Text = ready ? storePrice : string.Empty; // the store's own price, never typed in
		AlignPlusPrice(plan.Price, plan.Period);
		plan.Press.IsEnabled = ready;
		plan.Card.Opacity = ready ? 1 : PlusPlanDimmed;
		plan.Card.BackgroundColor = selected ? PlusSelectedFill : Colors.White;
		plan.Card.Stroke = plan.Ring.Stroke = selected ? PlusSelectedEdge : PlusIdleEdge;
		plan.Dot.IsVisible = selected;
		string words = ready ? $"{plan.Name}. {storePrice} {plan.Period.Text}" : plan.Name;
		SemanticProperties.SetDescription(plan.Press, selected ? $"{words}. {AppResources.Reading_Mode_Selected}" : words); // the drawn radio dot, said aloud
	}

	// A label takes its direction from its own text and a price holds no letters, so beside a Farsi or Arabic period it would sit at the other edge of the card.
	private static void AlignPlusPrice(Label price, Label period) =>
		price.HorizontalTextAlignment = UiFlow.ForText(price.Text) == UiFlow.ForText(period.Text) ? TextAlignment.Start : TextAlignment.End;

	// A plan the store has no price for is hidden (DrawPlusPlan): the other one takes the whole row.
	private void PlacePlusCards()
	{
		bool both = PlusYearly.IsVisible && PlusMonthly.IsVisible;
		Grid.SetColumn(PlusMonthly, both ? 1 : 0);
		Grid.SetColumnSpan(PlusMonthly, both ? 1 : 2);
		Grid.SetColumnSpan(PlusYearly, both ? 1 : 2);
		PlusPlans.IsVisible = PlusYearly.IsVisible || PlusMonthly.IsVisible;
	}

	private sealed record PlusPlanCard(Grid Host, Border Card, Button Press, Label Price, Label Period, Border Ring, View Dot, string Name);

	// Past 500 ms of "loading" the page says so; under it nothing shows. The flag resets when no plan is loading, so a Try again waits its 500 ms again.
	private void StartPlusLoadingTimer(bool loading)
	{
		if (!loading)
		{
			_plusLoadingShown = false;
			return;
		}

		if (_plusLoadingShown || _plusLoadingTimer)
		{
			return;
		}

		_plusLoadingTimer = true;
		int visit = _plusVisit;
		_ = BackgroundWork.Run(FallbackArea.Store, async () =>
		{
			await Task.Delay(PlusLoadingDelay).ConfigureAwait(false);
			Dispatcher.Dispatch(() =>
			{
				if (visit != _plusVisit)
				{
					return; // an earlier open's timer: the new open has its own
				}

				_plusLoadingTimer = false;
				_plusLoadingShown = _plusOpen;
				RefreshPlusPage();
			});
		}, FallbackReason.StoreFailed);
	}

	private void FillPlusCovers()
	{
		Image[] slots = [PlusCover0, PlusCover1, PlusCover2, PlusCover3, PlusCover4, PlusCover5, PlusCover6, PlusCover7];
		IReadOnlyList<ImageSource?> covers = PlusCoverTiles.Placed([.. slots.Select(s => s.Source)], _allRows.Select(r => r.Cover).OfType<ImageSource>());
		for (int i = 0; i < slots.Length; i++)
		{
			slots[i].Source = covers[i];
			((VisualElement)slots[i].Parent).IsVisible = covers[i] is not null; // an empty tile shows the Border's plain colour, and its id (StorePlusCover0-7) is on screen only with a cover
		}

		LogPlusCovers(covers.Count(c => c is not null));
	}

	// The covers load a few at a time after the page is drawn (LoadCoverAsync): an open page takes each one as it comes, or its tiles would stay empty until something else redraws it.
	private void PlusCoverArrived()
	{
		if (_plusOpen)
		{
			FillPlusCovers();
		}
	}

	[System.Diagnostics.Conditional("DEBUG")]
	private void LogPlusCovers(int count)
	{
#if DEBUG
		if (count != _plusCoversLogged)
		{
			_plusCoversLogged = count;
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[DinoPlus] covers={count}"); // the flow dino-plus-languages reads it
		}
#endif
	}

#if DEBUG
	private int _plusCoversLogged = -1;
#endif

	// The card's own draw (ApplySubscriptionCard) calls this with the new plan: the badge, the sheet and the page follow it.
	private void ApplyDinoPlusSurfaces(SubscriptionCardPlan plan)
	{
		_cardPlan = plan;
		string? product = _client.Sales.Purchases.Subscription.Record?.ProductId;
		MemberSheetPlan sheet = DinoReader.Core.MemberSheet.Of(plan, product);
		MemberBadge.IsVisible = sheet.Visible;
		if (!sheet.Visible)
		{
			CloseMemberSheet();
		}
		else
		{
			DrawMemberSheet(plan, sheet, product);
		}

		RefreshPlusPage();
		RefreshBookPage(); // Slice 648c: the book page's buttons follow the member state and the prices too
	}

	private void DrawMemberSheet(SubscriptionCardPlan plan, MemberSheetPlan sheet, string? product)
	{
		IReadOnlyDictionary<string, string> prices = _client.Sales.Purchases.Snapshot.Prices;
		string store = _client.Sales.Purchases.StoreName;
		MemberPlanRow.IsVisible = sheet.Plan is not null;
		MemberPlanValue.Text = sheet.Plan is { } p ? SubscriptionCardText.PlanName(p) : string.Empty;
		MemberRenewsRow.IsVisible = sheet.RenewsOn is not null; // no date, no row
		MemberRenewsRow.Children.OfType<Label>().First().Text = sheet.EndsNotRenews ? AppResources.DinoPlus_MemberEndsOn : AppResources.DinoPlus_MemberRenewsOn; // Slice 829 A2: the row's first label is the caption, the second (MemberRenewsValue) the date
		MemberRenewsValue.Text =sheet.RenewsOn is { } date ? SubscriptionCardText.RenewsOn(date) : string.Empty;
		MemberProblemTitle.Text = SubscriptionCardText.MemberProblemTitle(plan);
		MemberProblemTitle.IsVisible = MemberProblemTitle.Text.Length > 0;
		MemberStatusLine.Text = SubscriptionCardText.MemberLine(plan, store, prices.GetValueOrDefault(SubscriptionProducts.Monthly), prices.GetValueOrDefault(SubscriptionProducts.Yearly), product);
		MemberStatusLine.IsVisible = MemberStatusLine.Text.Length > 0;
		MemberFixPayment.IsVisible = sheet.ShowFixPayment;
		MemberManageLabel.Text = SubscriptionCardText.ManageButton(store);
		SemanticProperties.SetDescription(MemberManagePress, MemberManageLabel.Text);
		DinoFonts.ApplyBoldTree(MemberSheetView);
	}

	private void OpenMemberSheet()
	{
		if (_cardPlan is not { ShowManage: true })
		{
			return;
		}

		ShapeMemberSheet();
		ShowPage(MemberSheetView);
		SyncCoveredPages();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[DinoPlus] member sheet opened kind={_cardPlan.Kind} plan={MemberPlanValue.Text} renews={MemberRenewsRow.IsVisible} fix={MemberFixPayment.IsVisible} manage={MemberManageLabel.Text} popup={_sizes.PopupSheets}");
#endif
	}

	/// <summary>System Back (Android): closes the Plus page or the member sheet and stays in the Store tab; false when neither is open.</summary>
	public bool HandleBack()
	{
		if (StoryLanguageMenu.DismissOpen(StoreRoot))
		{
			return true; // Slice 698 B1: Back closes the shop's language list first, with no pick
		}

		if (ThankYouShown)
		{
			OnThankYouChoice(AfterPurchaseChoice.Store); // Slice 775 D4 (review 1 #3): Back on "Thank you!" is "Keep looking in the store", counted, never a silent close
			return true;
		}

		if (MemberSheetView.IsVisible)
		{
			CloseMemberSheet();
			return true;
		}

		if (_plusOpen)
		{
			ClosePlusPage(); // opened from the book page, it closes back to the book page (Slice 648c)
			return true;
		}

		if (_bookOpen && !_peek)
		{
			GoBackFromBook(); // Slice 648 F3: in two panes Back returns to the book before this one
			return true;
		}

		if (_filterOpen)
		{
			CloseFilterSheet(); // Slice 648 part D: Back closes the filter sheet first, then All books, then the home
			return true;
		}

		if (_allBooksOpen)
		{
			CloseAllBooks();
			return true;
		}

		return false;
	}

	private void CloseMemberSheet()
	{
		if (!MemberSheetView.IsVisible)
		{
			return;
		}

		MemberSheetView.IsVisible = false;
		SyncCoveredPages();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[DinoPlus] member sheet closed");
#endif
	}
}
