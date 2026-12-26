using DinoReader.Core;
using DinoReader.Resources.Strings;
using WaitStage = Sirous.Reading.Application.Reading.WaitStage;

namespace DinoReader;

// Slice 754: a price can be on screen before the store has said what the account owns. Buy and Subscribe then ask that first, under the "Checking your purchases" wait with Cancel; the rules are Core's (OwnershipLedger).
public partial class StorePage
{
	// Null: the store's sheet may open now, with no second press (or nothing had to be read: BookPurchases answers for a product it already knows as owned). Otherwise the press is over with no sheet, for the caller to handle as that Buy's outcome.
	private async Task<BuyOutcome?> CheckOwnedFirstAsync(string product)
	{
		BookPurchases purchases = _client.Sales.Purchases;
		StoreItem[] items = [.. _allRows.Select(r => r.Item)];
		if (!purchases.MustReadBeforeBuy(product, items))
		{
			return null;
		}

		CancellationToken page = _lifetime.Token; // this visit's: leaving the Store ends the press, a sheet never opens over another page
		BuyOutcome? settled;
		try
		{
			settled = await _wait.RunAsync(WaitStage.GettingFile, AppResources.Wait_CheckingPurchases, canCancel: true, async cancel =>
			{
				using var either = CancellationTokenSource.CreateLinkedTokenSource(cancel, page);
				return await purchases.CheckBeforeBuyAsync(product, items, either.Token);
			});
		}
		catch (OperationCanceledException)
		{
			// no-fallback: Cancel or leaving the page ends the press; the read goes on and its answer lands on the cards
			return BuyOutcome.Cancelled;
		}

		await ReplanRowsAsync();
		return page.IsCancellationRequested || !_mode.IsGrownUp ? BuyOutcome.Cancelled : settled;
	}

	// A Subscribe that ended with no sheet: owned or included needs nothing more (the page was drawn again); no answer says so and offers Try again.
	private async Task EndSubscribeCheckAsync(string plan, BuyOutcome settled)
	{
		if (settled == BuyOutcome.StoreUnreachable && await AskTryAgainAsync() && _mode.IsGrownUp)
		{
			await SubscribeAsync(plan);
		}
	}
}
