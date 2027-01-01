#if DINO_TEST_BOOKS
using Microsoft.Extensions.DependencyInjection;

namespace DinoReader.Testing;

/// <summary>
/// Slice 648 F1 (W12): the Windows test package's way to paid prices, Dino Plus plans and a member state, so the desktop check can reach every Windows store screen. It is driven by
/// <c>store-fake.request</c> (see <c>Platforms/Windows/FullShelfRequest.cs</c>) and does what the Debug <c>fake-purchases</c> plus <c>fake-subscription</c> hooks do (<see cref="FakePurchases"/>), in one request. Outcome:
/// <c>ok paid=&lt;n&gt; state=&lt;state&gt; downloads=&lt;mode&gt;</c> (then <c>books=rich</c> when asked) or <c>failed ...</c>, written to window-trace.log as <c>HOOK store-fake ...</c>. Compiled out of store builds.
/// </summary>
internal static class StoreFakeHook
{
    internal const string Name = "store-fake";

    internal static async Task<string> ApplyAsync(string text)
    {
        var plan = StoreFakeRequestPlan.Parse(text);
        if (ModeOf(plan) is not { } mode || plan.Offers() is not { } offers)
        {
            return $"failed unknown downloads={plan.Downloads} books={plan.Books} offer={plan.Offer}";
        }

        TestStore.Mode = mode;
        IServiceProvider services = IPlatformApplication.Current!.Services;
        var switchable = services.GetRequiredService<SwitchablePurchases>();
        var sales = services.GetRequiredService<BookSales>();
        sales.Purchases.MarkStale(); // the next listing asks the (new) store again
        IReadOnlyList<string> paid = plan.PaidAll ? TestStore.AllStems : plan.Paid;
        FakePurchases.SetPaid(paid);
        var fake = new FakePurchases(switchable.RealStoreName) { Price = plan.Price, Subscription = plan.Status(DateTimeOffset.UtcNow), ReachedWithoutNetwork = true };
        foreach ((string book, decimal more) in offers)
        {
            if (await TestStore.FindAsync(book) is not { } item)
            {
                return $"failed unknown offer={plan.Offer}";
            }

            fake.OfferProducts[FakePurchases.ProductOf(item.Id)] = more;
        }

        switchable.Override = fake;
        sales.ForcedEnabled = true;
        StoreListing listing = await services.GetRequiredService<StoreClient>().ListAsync(CancellationToken.None); // reads the pretend store
        await sales.Purchases.RefreshAsync(listing.Items, CancellationToken.None, interactive: true); // awaited, so the answer is in before the outcome line
        string books = plan.Books == StoreFakeRequestPlan.BooksRich ? $" books={plan.Books}" : string.Empty;
        return $"ok paid={paid.Count} state={plan.State} downloads={plan.Downloads}{books}";
    }

    /// <summary>Slice 739 part D: the test store mode behind the request's <c>downloads=</c> and <c>books=</c> words, or null for words it does not know or cannot give together.</summary>
    private static TestStoreMode? ModeOf(StoreFakeRequestPlan plan) => (plan.Downloads, plan.Books) switch
    {
        (StoreFakeRequestPlan.DownloadsOk, StoreFakeRequestPlan.BooksPlain) => TestStoreMode.Ok,
        (StoreFakeRequestPlan.DownloadsOk, StoreFakeRequestPlan.BooksRich) => TestStoreMode.Rich,
        (StoreFakeRequestPlan.DownloadsStall, StoreFakeRequestPlan.BooksPlain) => TestStoreMode.Stall,
        (StoreFakeRequestPlan.DownloadsRetryWait, StoreFakeRequestPlan.BooksPlain) => TestStoreMode.RetryWait,
        _ => null,
    };
}
#endif
