using DinoReader.Core;
using DinoReader.Resources.Strings;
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

	// A Subscribe that could not reach the store, in the check or at the sheet: says so and offers Try again. Owned or included needs nothing more (the page was drawn again).
	private async Task OfferSubscribeAgainAsync(string plan, BuyOutcome outcome)
	{
		if (outcome == BuyOutcome.StoreUnreachable && _mode.IsGrownUp && await AskTryAgainAsync() && _mode.IsGrownUp)
		{
			await SubscribeAsync(plan);
		}
	}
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
