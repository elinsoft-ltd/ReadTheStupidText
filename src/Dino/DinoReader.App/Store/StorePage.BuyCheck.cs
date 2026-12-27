using DinoReader.Core;
using DinoReader.Resources.Strings;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;
using Sirous.Reading.Mobile.Shared.Waiting;
using WaitStage = Sirous.Reading.Application.Reading.WaitStage;

namespace DinoReader;

// Slice 754: a price can be on screen before the store has said what the account owns. Buy and Subscribe then ask that first, under the "Checking your purchases" wait with Cancel; the rules are Core's (SheetRule).
public partial class StorePage
{
	// Null: the store's sheet may open now, with no second press (or nothing had to be read: BookPurchases answers for a product it already knows as owned). Otherwise the press is over with no sheet, for the caller to handle as that Buy's outcome.
	// The page's token is this visit's: leaving the Store ends the press, a sheet never opens over another page. The trial is what the card promises, for the count of a plan.
	private Task<BuyOutcome?> CheckOwnedFirstAsync(string product) =>
		OwnedFirstCheck.RunAsync(_wait, _client.Sales.Purchases, product, [.. _allRows.Select(r => r.Item)], () => _mode.IsGrownUp, _lifetime.Token, ReplanRowsAsync, _planShowsTrial);

	// A Subscribe that could not reach the store, in the check or at the sheet, or that could not be paid (Slice 754 part D): says so and offers Try again. Owned or included needs nothing more (the page was drawn again).
	private async Task OfferSubscribeAgainAsync(string plan, BuyOutcome outcome)
	{
		if (!_mode.IsGrownUp)
		{
			return;
		}

		bool again = outcome == BuyOutcome.StoreUnreachable ? await AskTryAgainAsync() : await SayPaymentAnswerAsync(outcome);
		if (again && _mode.IsGrownUp)
		{
			await SubscribeAsync(plan);
		}
	}

	// Slice 754 part D: a Buy or Subscribe that ended because of the payment says why. True: the person asked to try again. Any other outcome says nothing here (a purchase being finished is said on the page itself).
	private async Task<bool> SayPaymentAnswerAsync(BuyOutcome outcome)
	{
		if (PurchaseText.Of(outcome) is not { } text)
		{
			return false;
		}

		CountIfPaymentsBlocked(outcome); // Slice 754 E3
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StoreBuy] payment dialog outcome={outcome}"); // the committed flow reads this to prove which message opened
#endif
		if (PurchaseText.OffersTryAgain(outcome))
		{
			return await AskTryAgainAsync(text) && _mode.IsGrownUp;
		}

		await AlertAsync(text);
		return false;
	}

	// Slice 754 part D: the message of the page's one failure block (the home, All books and the book page show the same one).
	private void ShowNoticeText(PriceNotice notice)
	{
		string text = PurchaseText.Of(notice);
		if (PricesFailedText.Text != text)
		{
			PricesFailedText.Text = AllBooksPricesFailedText.Text = BookPricesFailedText.Text = text;
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[StorePrices] notice message={notice}"); // the committed flow reads this to prove which message the block says
#endif
		}
	}

	// Slice 754 part D: a bought book the store listed late (BookPurchases.BoughtBookListed, off the UI thread). While the shop shows, its own row downloads it, with its ring and its count; otherwise false, and StoreClient fetches it in the background.
	private bool TakeArrivedBook(StoreItem item)
	{
		if (!_onScreen)
		{
			return false;
		}

		MainThread.BeginInvokeOnMainThread(() => _ = BackgroundWork.Run(FallbackArea.Store, () => GetArrivedAsync(item), FallbackReason.StoreFailed));
		return true;
	}

	private async Task GetArrivedAsync(StoreItem item)
	{
		await ReplanRowsAsync();
		if (_allRows.FirstOrDefault(r => string.Equals(r.Item.Id, item.Id, StringComparison.OrdinalIgnoreCase)) is not { } row)
		{
			await _client.GetArrivedBookAsync(item); // the list no longer holds it
		}
		else if (row.State is StoreRowState.Get or StoreRowState.Failed)
		{
			await GetAsync(row);
		}
	}
}

/// <summary>Slice 754 part D: the words for what the store's answers mean to a parent, in one place for the shop, the book page, the Dino Plus page and the shelf's locked books.</summary>
internal static class PurchaseText
{
	public static string Of(PriceNotice notice) => notice switch
	{
		PriceNotice.PaymentsBlocked => AppResources.DinoPlus_PaymentsBlocked,
		PriceNotice.PaymentsNotAllowed => AppResources.DinoPlus_PaymentsNotAllowed,
		_ => AppResources.DinoPlus_PricesFailed,
	};

	public static string Of(DinoPlusHold hold) => hold switch
	{
		DinoPlusHold.PaymentsBlocked => AppResources.DinoPlus_PaymentsBlocked,
		DinoPlusHold.PaymentsNotAllowed => AppResources.DinoPlus_PaymentsNotAllowed,
		DinoPlusHold.Finishing => AppResources.DinoPlus_PurchaseFinishing,
		_ => AppResources.DinoPlus_PricesFailed,
	};

	/// <summary>The message of a Buy that ended because of the payment; null for every other outcome.</summary>
	public static string? Of(BuyOutcome outcome) => outcome switch
	{
		BuyOutcome.PaymentsBlocked => AppResources.DinoPlus_PaymentsBlocked,
		BuyOutcome.PaymentNotAccepted => AppResources.DinoPlus_PaymentNotAccepted,
		BuyOutcome.PaymentsNotAllowed => AppResources.DinoPlus_PaymentsNotAllowed,
		_ => null,
	};

	/// <summary>Trying again can help only where the person can put it right in the store; purchases turned off are the device's setting.</summary>
	public static bool OffersTryAgain(BuyOutcome outcome) => outcome is BuyOutcome.PaymentsBlocked or BuyOutcome.PaymentNotAccepted;
}

/// <summary>Slice 754: the check before the store's sheet as every page with a Buy runs it (the shop, and the shelf's locked books): under the "Checking your purchases" wait, with Cancel.</summary>
internal static class OwnedFirstCheck
{
	/// <summary>
	/// Null: the sheet may open now, and the page buys with <c>ownedChecked</c>. Otherwise the press is over, and counted. <paramref name="page"/> ends the press when the page is left, <paramref name="redraw"/> runs once the read is over, and
	/// <paramref name="unlocked"/> is asked after it: a sheet never opens over a locked shelf.
	/// </summary>
	public static async Task<BuyOutcome?> RunAsync(WaitController wait, BookPurchases purchases, string product, StoreItem[] items, Func<bool> unlocked, CancellationToken page, Func<Task>? redraw = null, bool trial = true)
	{
		if (!purchases.MustReadBeforeBuy(product, items))
		{
			return null;
		}

		BuyOutcome? settled;
		try
		{
			settled = await wait.RunAsync(WaitStage.GettingFile, AppResources.Wait_CheckingPurchases, canCancel: true, async cancel =>
			{
				using var either = CancellationTokenSource.CreateLinkedTokenSource(cancel, page);
				return await purchases.CheckBeforeBuyAsync(product, items, either.Token, trial);
			});
		}
		catch (OperationCanceledException)
		{
			// no-fallback: Cancel or leaving the page ends the press (counted by BookPurchases); the read goes on and its answer lands on the cards
			return BuyOutcome.Cancelled;
		}

		await (redraw?.Invoke() ?? Task.CompletedTask);
		if (!page.IsCancellationRequested && unlocked())
		{
			return settled;
		}

		if (settled is null)
		{
			purchases.CountLeftBeforeSheet(product, items, trial); // the sheet could have opened, and the person was gone
		}

		return BuyOutcome.Cancelled;
	}
}
