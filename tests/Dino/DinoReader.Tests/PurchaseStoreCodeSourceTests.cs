using System.Text.RegularExpressions;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>
/// Slice 754 part C: that the app's files no test project can compile (Play Billing, StoreKit, MAUI) call the Core rules, and in the right order. The rules themselves are run in <see cref="PurchaseOwnershipTests"/> and
/// <see cref="PriceWithoutGroupProductTests"/>.
/// </summary>
public class PurchaseStoreCodeSourceTests
{
    private static string Source(params string[] path) =>
        Regex.Replace(File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. path])), @"\s+", " ");

    private static readonly string Android = Source("Platforms", "Android", "Purchases", "AndroidPurchases.cs");
    private static readonly string Ios = Source("Platforms", "iOS", "Purchases", "IosPurchases.cs");
    private static readonly string Purchases = Source("Purchases", "BookPurchases.cs");
    private static readonly string Store = Source("StorePage.xaml.cs");

    private static void InOrder(string source, params string[] parts)
    {
        int at = 0;
        foreach (string part in parts)
        {
            int next = source.IndexOf(part, at, StringComparison.Ordinal);
            Assert.True(next >= 0, $"missing, or out of order: {part}");
            at = next + part.Length;
        }
    }

    [Fact]
    public void Every_owned_query_on_Android_has_the_time_limit_of_the_other_Play_calls_and_the_plans_failure_is_asked_again()
    {
        Assert.Contains("StoreTimeLimit.AnswerAsync(client.QueryPurchasesAsync(query), SetupTimeout)", Android);
        Assert.Single(Regex.Matches(Android, @"\.QueryPurchasesAsync\("));
        Assert.Contains("PriceReadRetry.RetriesPlayRead(null, planFailure)", Android);
    }

    [Fact]
    public void Both_phones_ask_the_own_products_and_hand_the_prices_over_before_they_wait_for_ownership_which_is_read_once()
    {
        InOrder(Android, "await ask.CompleteAsync(", "= QueryOwnedAsync(client);", "await ask.TellUnlessQuickAsync(", "= await ownership;");
        InOrder(Ios, "await ReadPricesAsync(", "= ReadEntitlementsAsync(bridge, cancel);", "await ask.TellUnlessQuickAsync(", "= await entitlements;", "await ask.CompleteAsync(");
        Assert.Equal(2, Regex.Matches(Ios, @"ReadEntitlementsAsync\(").Count); // the one call and the method
    }

    [Fact]
    public void No_platform_sheet_opens_before_the_ownership_check()
    {
        InOrder(Purchases, "public async Task<BuyOutcome> BuyAsync(", "await CheckBeforeBuyAsync(productId, listed, cancel)", "BeginBuy(", "await PlatformBuyAsync(");
        Assert.Single(Regex.Matches(Purchases, @"platform\.BuyAsync\("));
        Assert.Contains("BookAccess.Plan(SwitchKnownOn, item, onShelf, purchases.OwnedShown,", Purchases);
    }

    [Fact]
    public void Ownership_is_noted_after_the_snapshot_it_speaks_of_is_in_place() =>
        InOrder(Purchases, "private bool Keep(", "_snapshot = MergeOwned(", "NoteOwnership(read, hasInternet);");

    [Fact]
    public void The_read_after_a_redeem_is_not_one_that_ends_at_the_prices()
    {
        int redeem = Store.IndexOf("Task<LookupResult> RefreshAfterRedeemAsync()", StringComparison.Ordinal);

        Assert.True(redeem > 0);
        InOrder(Store[redeem..], "ReadExclusiveAsync(() => _client.Sales.Purchases.RefreshAsync(items, CancellationToken.None))");
    }
}
