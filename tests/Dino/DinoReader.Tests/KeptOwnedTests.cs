using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 667 (Decision 177): the owned set the account was last seen to own stays open offline.</summary>
public class KeptOwnedTests
{
    private const string BookId = "0123456789abcdef0123456789abcdef";
    private const string Own = "uk.sirous.dinoreader.book.goldilocks";
    private const string Other = "uk.sirous.dinoreader.book.pigs";

    private static StoreItem Paid() =>
        new(BookId, "Goldilocks", "en", 1, 1, 5, 3, null, "/d", Sale: BookSale.Paid, ProductId: Own, UnlockedBy: [Own, .. SubscriptionProducts.All]);

    private static HashSet<string> Set(params string[] products) => [.. products];

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    public void ShouldReplace_NeedsACompleteReadWithInternet(bool complete, bool hasInternet, bool expected)
    {
        Assert.Equal(expected, KeptOwned.ShouldReplace(complete, hasInternet));
    }

    [Fact]
    public void RoundTrip_KeepsTheBooksProducts()
    {
        IReadOnlySet<string> back = KeptOwned.FromJson(KeptOwned.ToJson(Set(Own, Other)));

        Assert.True(back.SetEquals(Set(Own, Other)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    [InlineData("{\"a\":1}")]
    [InlineData("[1,2")]
    public void GarbageOrEmpty_IsTheEmptySet(string? json)
    {
        Assert.Empty(KeptOwned.FromJson(json));
    }

    [Fact]
    public void NullAndEmptyEntries_AreDropped()
    {
        Assert.True(KeptOwned.FromJson("[null,\"\",\"" + Own + "\"]").SetEquals(Set(Own)));
    }

    [Fact]
    public void SubscriptionProducts_AreFilteredOut_OnWriteAndOnRead()
    {
        string sub = SubscriptionProducts.All.First();

        Assert.True(KeptOwned.FromJson(KeptOwned.ToJson(Set(Own, sub))).SetEquals(Set(Own)));
        Assert.True(KeptOwned.FromJson("[\"" + sub + "\"]").Count == 0);
        Assert.True(KeptOwned.Union(Set(), Set(sub)).Count == 0);
    }

    [Fact]
    public void Union_IsTheLiveSetWithTheKeptOne()
    {
        Assert.True(KeptOwned.Union(Set(Own), Set(Other)).SetEquals(Set(Own, Other)));
    }

    [Fact]
    public void ARecordlessOwnedBook_IsOpenOnAColdStart_WithAnEmptyLiveSet()
    {
        IReadOnlySet<string> known = KeptOwned.Union(Set(), KeptOwned.FromJson(KeptOwned.ToJson(Set(Own))));
        bool boughtNow = BookAccess.BoughtProduct(Paid(), known) is not null;

        Assert.Equal(ShelfAccess.Readable, BookAccess.ShelfAccessOf(true, true, null, boughtNow, false, readCompleted: true));
    }

    [Fact]
    public void AnUnownedBook_StaysLocked_WithAKeptSetOfOthers()
    {
        IReadOnlySet<string> known = KeptOwned.Union(Set(), Set(Other));
        bool boughtNow = BookAccess.BoughtProduct(Paid(), known) is not null;

        Assert.Equal(ShelfAccess.LockedUnbought, BookAccess.ShelfAccessOf(true, true, null, boughtNow, false, readCompleted: true));
    }

    [Fact]
    public void ALaterSet_ReplacesTheEarlierOne_AndDropsTheProduct()
    {
        string kept = KeptOwned.ToJson(Set(Own));
        kept = KeptOwned.ToJson(Set(Other)); // the next complete read no longer lists Own (a refund, or another account)
        bool boughtNow = BookAccess.BoughtProduct(Paid(), KeptOwned.Union(Set(), KeptOwned.FromJson(kept))) is not null;

        Assert.Equal(ShelfAccess.LockedUnbought, BookAccess.ShelfAccessOf(true, true, null, boughtNow, false, readCompleted: true));
    }
}
