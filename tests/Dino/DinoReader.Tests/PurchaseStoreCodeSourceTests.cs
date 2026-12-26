using System.Text.RegularExpressions;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 754 part C: the wiring of the price read in the two files no test project can compile (they need Play Billing and MAUI); the rules themselves are in <see cref="PriceWithoutGroupProductTests"/>.</summary>
public class PurchaseStoreCodeSourceTests
{
    private static string Source(params string[] path) =>
        Regex.Replace(File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. path])), @"\s+", " ");

    private static readonly string Android = Source("Platforms", "Android", "Purchases", "AndroidPurchases.cs");
    private static readonly string Purchases = Source("Purchases", "BookPurchases.cs");

    [Fact]
    public void Every_owned_query_on_Android_has_the_time_limit_of_the_other_Play_calls()
    {
        Assert.Contains("StoreTimeLimit.AnswerAsync(client.QueryPurchasesAsync(query), SetupTimeout)", Android);
        Assert.Single(Regex.Matches(Android, @"\.QueryPurchasesAsync\("));
    }

    [Fact]
    public void Android_asks_the_own_products_and_hands_the_prices_over_before_it_waits_for_ownership()
    {
        int own = Android.IndexOf("await ask.CompleteAsync(", StringComparison.Ordinal);
        int told = Android.IndexOf("await ask.TellUnlessQuickAsync(", StringComparison.Ordinal);
        int waited = Android.IndexOf("= await ownership;", StringComparison.Ordinal);

        Assert.True(own > 0 && own < told && told < waited);
    }

    [Fact]
    public void A_read_with_no_answer_about_ownership_keeps_the_prices_and_never_replaces_what_is_owned()
    {
        int keep = Purchases.IndexOf("private bool Keep(", StringComparison.Ordinal);
        int unreachable = Purchases.IndexOf("if (!read.Reachable) { return (PricesAnswered(read) && KeepLivePrices(", keep, StringComparison.Ordinal);
        int replaced = Purchases.IndexOf("_snapshot = read with", keep, StringComparison.Ordinal);

        Assert.True(keep > 0 && unreachable > keep && replaced > unreachable);
        Assert.Contains("BookAccess.KeepPlans(before.Owned, read.Owned, plansAnswered)", Purchases[keep..replaced]);
    }

    [Fact]
    public void A_platform_that_sees_only_ids_is_asked_for_the_own_products_by_BookPurchases()
    {
        Assert.Contains("await ask.CompleteAsync(", Purchases);
        Assert.Contains("platform.RefreshAsync(own, interactive: false, cancel)", Purchases);
    }
}
