#if DEBUG
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Mobile.Shared.Testing;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader.Testing;

/// <summary>
/// Slice 601 (Debug only, Android broadcast and iOS URL alike): the two hooks of the freeze check.
/// <c>big-shelf [tiles=&lt;4-64, default 16&gt;]</c> puts copies of the four local test books on the shelf under their own ids, no network (<see cref="BigShelfPlan"/>): every even tile is a sold book, so half of the tiles are opened by the subscription and a lapse locks them all.
/// It needs the fake store on (<c>fake-purchases mode=on</c>) and an active subscription (<c>fake-subscription state=active</c>), because a sold book downloaded while the subscription runs is recorded as opened by it; it ends <c>failed ...</c> when a tile is not recorded so.
/// It returns at once; the last tile carries the title <see cref="BigShelfPlan.LastTitle"/> (the newest import shows first), which the flow waits for. Outcome: <c>HOOK big-shelf ok &lt;tiles&gt; sold=&lt;n&gt;</c> or <c>failed ...</c>.
/// <c>main-stall [label=&lt;text&gt;]</c> writes <c>[Main] worst stall ms=&lt;n&gt; since=&lt;label&gt;</c> (the worst main-thread stall since the last call, see <see cref="MainThreadStallTrace"/>) and starts counting again; <c>HOOK main-stall ok</c>.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string BigShelfName = "big-shelf";
	private const string BigShelfSpan = "Hook.big-shelf";
	private const string MainStallName = "main-stall";
	private const string TilesKey = "tiles";
	private const string LabelKey = "label";

	// Called once from MauiProgram.cs (inside #if DEBUG), after TestHooks.Install(): chains onto the app's commands, as ChainUserReportHooks does, and starts the stall meter.
	internal static void ChainBigShelfHooks()
	{
		Func<TestHookCommand, string?>? previous = TestHookDispatcher.AppCommands;
		TestHookDispatcher.AppCommands = command => BigShelfCommand(command) ?? previous?.Invoke(command);
		TestHookDispatcher.AppLaunchKeys = TestHookDispatcher.AppLaunchKeys.Concat([TilesKey, LabelKey]).Distinct().ToList();
		MainThreadStallTrace.Start();
		ChainPlaylistHooks(); // Slice 598: the playlist-seed and playlist-state hooks
		ChainReorderPerfHooks(); // Slice 624: the reorder-perf hook, chained here so MauiProgram.cs stays as it is
		ChainReorderTileHooks(); // Slice 625: the reorder-tiles and reorder-drag hooks
	}

	private static string? BigShelfCommand(TestHookCommand command)
	{
		if (command.Name == BigShelfName)
		{
			using var span = MainThreadSpans.Measure(BigShelfSpan); // Slice 601: the test tool's own main-thread time, told apart from the app's
			int tiles = BigShelfPlan.ParseTiles(command.Get(TilesKey, string.Empty));
			_ = BackgroundWork.Run(FallbackArea.Store, () => BigShelfAsync(tiles), FallbackReason.UpdateCheckFailed); // BigShelfAsync catches everything itself and logs it
			return StartedOutcome;
		}

		return command.Name == MainStallName ? $"{TestHookDispatcher.Ok} {MainThreadStallTrace.Report(command.Get(LabelKey, string.Empty))}" : null;
	}

	private static async Task BigShelfAsync(int tiles)
	{
		try
		{
			IServiceProvider services = IPlatformApplication.Current!.Services;
			BookSales sales = services.GetRequiredService<BookSales>();
			if (!sales.SubscriptionActive)
			{
				Log($"{BigShelfName} failed the subscription is not active (call fake-purchases and fake-subscription state=active first)");
				return;
			}

			await TestBooks.PendingAsync();
			IReadOnlyList<StoreItem> originals = await TestOriginalsAsync();
			IReadOnlyList<BigShelfTile> plan = BigShelfPlan.For([.. originals.Select(item => item.Id)], tiles);
			StoreClient store = services.GetRequiredService<StoreClient>();
			ChainCopyListing(sales);
			int landed = 0;
			int sold = 0;
			for (int i = 0; i < plan.Count; i++)
			{
				StoreItem copy = CopyItem(originals[plan[i].SourceIndex], plan[i], last: i == plan.Count - 1);
				lock (CopyListingGate)
				{
					CopyListing[copy.Id] = copy; // listed before the download ends, so the shelf's first redraw already sees it as sold
				}

				DownloadOutcome outcome = await store.DownloadAsync(copy, new Progress<double>(), CancellationToken.None);
				using var span = MainThreadSpans.Measure(BigShelfSpan); // after the await: main thread only when the download resumed there
				bool recorded = !plan[i].Sold || sales.Purchases.Subscription.UnlockOf(copy.Id) == BookUnlock.Subscription;
				Log($"{BigShelfName} tile {i} {outcome} sold={plan[i].Sold} recorded={recorded}");
				landed += outcome == DownloadOutcome.Done && recorded ? 1 : 0;
				sold += outcome == DownloadOutcome.Done && recorded && plan[i].Sold ? 1 : 0;
			}

			Log(landed == plan.Count ? $"{BigShelfName} ok {landed} sold={sold}" : $"{BigShelfName} failed {landed} of {plan.Count} tiles landed as planned");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug-only test hook; the fault is written to the hook log
			Log($"{BigShelfName} fault {TestHookLog.FaultSummary(ex)}");
		}
	}

	// Slice 648d: the copies have no store listing, and BookSales.ShelfAccessOf never locks an unlisted book (Slice 666), so a lapse would lock none of them. The copies are kept by id and BookSales.Listing looks there first, then asks the function that was there before.
	// Chained once, however often the hook runs; read off the main thread too, hence the lock. Only this Debug hook sets BookSales.Listing (the host never does), so no later store read replaces it.
	private static readonly object CopyListingGate = new();
	private static readonly Dictionary<string, StoreItem> CopyListing = [];
	private static BookSales? _copyListingChainedOn;

	private static void ChainCopyListing(BookSales sales)
	{
		lock (CopyListingGate)
		{
			if (ReferenceEquals(_copyListingChainedOn, sales))
			{
				return;
			}

			Func<string, StoreItem?> previous = sales.Listing;
			sales.Listing = id =>
			{
				lock (CopyListingGate)
				{
					if (CopyListing.TryGetValue(id, out StoreItem? copy))
					{
						return copy;
					}
				}

				return previous(id);
			};
			_copyListingChainedOn = sales;
		}
	}

	// The four test books' listing lines in import order (the plan's source indexes follow TestStore.AllStems).
	private static async Task<IReadOnlyList<StoreItem>> TestOriginalsAsync()
	{
		var items = new List<StoreItem>();
		foreach (string stem in TestStore.AllStems)
		{
			items.Add(await TestStore.FindAsync(stem) ?? throw new InvalidOperationException($"No test book {stem}"));
		}

		return items;
	}

	// One tile's listing line: the original's, under the copy's id and address; a sold tile gets the fake store's product and the subscription products, as FakePurchases.Marked gives a sold test book, an unsold tile is free.
	private static StoreItem CopyItem(StoreItem original, BigShelfTile tile, bool last)
	{
		string stem = TestStore.AllStems[tile.SourceIndex];
		StoreItem copy = original with { Id = tile.Id, DownloadUrl = TestStore.CopyUrlOf(stem, tile.Id, last), HdDownloadUrl = null, QuickDownloadUrl = null, Audio = null };
		return tile.Sold
			? copy with { Sale = BookSale.Paid, ProductId = FakePurchases.ProductOf(tile.Id), UnlockedBy = [FakePurchases.ProductOf(tile.Id), .. SubscriptionProducts.All] }
			: copy with { Sale = BookSale.Free, ProductId = null, UnlockedBy = null };
	}
}
#endif
