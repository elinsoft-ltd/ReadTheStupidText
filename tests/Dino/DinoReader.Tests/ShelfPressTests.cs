using DinoReader.Core;
using Sirous.Reading.Application.Usage;

namespace DinoReader.Tests;

/// <summary>Slice 754 part D: a press on a locked shelf book's Buy never opens the store's sheet over a locked shelf, and a press that gets no sheet is counted once.</summary>
public class ShelfPressTests
{
    private const string StoreId = "0f8fad5b-d9cb-469f-a165-70867728950e";
    private const string Product = "uk.sirous.dinoreader.book.goldilocks";

    private readonly List<PurchaseCount> _queued = [];
    private readonly OpenPurchases _open;
    private int _shown;
    private int _sheets;
    private bool _unlocked = true;
    private Action _duringCheck = () => { };
    private BuyOutcome? _checkSays;
    private string _saved = string.Empty;

    public ShelfPressTests() => _open = new(() => _saved, text => _saved = text, () => DateTimeOffset.UnixEpoch, _ => { });

    private bool Queue(PurchaseCount count)
    {
        _queued.Add(count);
        return true;
    }

    private static Story ShelfStory(string? storeId) => new(
        "shelf-id", "T", "en", DateTimeOffset.UnixEpoch, [new StoryPage("Hi")], [], CoverStyle.Picture, 0, "", SourceId: storeId);

    private static StoreItem Sold(string id, string product) =>
        new(id, "T", "en", 1, 1, 1, 1, null, "url", Sale: BookSale.Paid, UnlockedBy: [product]);

    private static ShelfBuy Listed() => ShelfBuy.Of(ShelfStory(StoreId), [Sold(StoreId, Product)], [], _ => null);

    private static ShelfBuy ListFailed() => ShelfBuy.Of(ShelfStory(StoreId), [], [], _ => null);

    private static ShelfBuy NotListed() => ShelfBuy.Of(ShelfStory(StoreId), [Sold("other", "book.other")], [], _ => null);

    // The page's wiring, with the real counting: what BookPurchases does for each of the two ended presses.
    private Task<BuyOutcome> PressAsync(ShelfBuy buy, string? storeId = StoreId) => new ShelfPress(
        Unlocked: () => _unlocked,
        NoProduct: end => BuyCheck.CountNoProduct(_open, storeId, "en", end, Queue),
        Shown: (_, _) => _shown++,
        Check: (_, _) =>
        {
            _duringCheck();
            return Task.FromResult(_checkSays);
        },
        Buy: (_, _) =>
        {
            _sheets++;
            return Task.FromResult(BuyOutcome.Bought);
        },
        LeftBeforeSheet: (product, _) =>
        {
            OpenPurchase press = _open.Begin(product, PurchaseDetail.OfferPaid, StoreId, "en");
            _open.Settle(press, OpenPurchases.ByAnswer, _ => BuyCheck.Count(press, BuyOutcome.Cancelled, 0), Queue);
        }).RunAsync(buy);

    private void AssertOneCancelled()
    {
        PurchaseCount count = Assert.Single(_queued);
        Assert.Equal(("book.cancelled", StoreCodes.PurchaseCheckCancelled), (count.Detail, count.StoreCode));
    }

    [Fact]
    public async Task An_open_shelf_gets_the_sheet()
    {
        Assert.Equal(BuyOutcome.Bought, await PressAsync(Listed()));
        Assert.Equal((1, 1), (_shown, _sheets));
        Assert.Empty(_queued); // BuyAsync counts a press whose sheet opened
    }

    [Fact]
    public async Task A_shelf_that_locked_during_the_list_wait_gets_no_sheet_and_one_cancelled_count()
    {
        _unlocked = false;

        Assert.Equal(BuyOutcome.Cancelled, await PressAsync(Listed()));
        Assert.Equal((0, 0), (_shown, _sheets));
        AssertOneCancelled();
    }

    [Fact]
    public async Task A_shelf_that_locked_right_before_the_sheet_gets_no_sheet_and_one_cancelled_count()
    {
        _duringCheck = () => _unlocked = false;

        Assert.Equal(BuyOutcome.Cancelled, await PressAsync(Listed()));
        Assert.Equal(0, _sheets);
        AssertOneCancelled();
    }

    [Fact]
    public async Task A_press_the_check_ended_is_not_counted_a_second_time()
    {
        _checkSays = BuyOutcome.Cancelled; // the check counts its own end
        _duringCheck = () => _unlocked = false;

        Assert.Equal(BuyOutcome.Cancelled, await PressAsync(Listed()));
        Assert.Equal(0, _sheets);
        Assert.Empty(_queued);
    }

    [Theory]
    [InlineData(true, BuyOutcome.StoreUnreachable, StoreCodes.PurchaseUnreachable)]
    [InlineData(false, BuyOutcome.NotForSale, StoreCodes.PurchaseNotForSale)]
    public async Task A_press_with_no_product_is_one_started_and_one_failed_count_with_why_and_the_store_id(bool listFailed, BuyOutcome outcome, int code)
    {
        Assert.Equal(outcome, await PressAsync(listFailed ? ListFailed() : NotListed()));

        Assert.Equal((0, 0), (_shown, _sheets));
        Assert.Equal(["book.started", "book.failed"], _queued.Select(count => count.Detail));
        Assert.Equal((code, StoreId, "en"), (_queued[1].StoreCode, _queued[1].BookId, _queued[1].Language));
        Assert.Equal(string.Empty, _saved); // settled at once: nothing left for a later read to call abandoned
    }

    [Fact]
    public async Task A_press_on_a_book_only_Dino_Plus_has_says_so_and_counts_no_failed_purchase() // Slice 793
    {
        ShelfBuy plusOnly = ShelfBuy.Of(ShelfStory(StoreId), [Sold(StoreId, SubscriptionProducts.Yearly)], [], _ => null);

        Assert.Equal(BuyOutcome.NotForSale, await PressAsync(plusOnly));
        Assert.Equal((0, 0), (_shown, _sheets));
        Assert.Empty(_queued);
        Assert.Equal(string.Empty, _saved);
    }

    [Fact]
    public async Task Try_again_counts_one_outcome_for_each_press()
    {
        await PressAsync(ListFailed());
        await PressAsync(ListFailed());

        PurchaseCount[] ended = [.. _queued.Where(count => count.Detail == "book.failed")];
        Assert.Equal(2, ended.Length);
        Assert.NotEqual(ended[0].Id, ended[1].Id);
    }

    [Fact]
    public async Task A_press_with_no_product_keeps_its_own_outcome_after_the_shelf_locked()
    {
        _unlocked = false;

        Assert.Equal(BuyOutcome.StoreUnreachable, await PressAsync(ListFailed()));
        Assert.Equal(["book.started", "book.failed"], _queued.Select(count => count.Detail));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task A_book_with_no_store_id_counts_nothing(string? storeId)
    {
        await PressAsync(ShelfBuy.Of(ShelfStory(storeId), [], [], _ => null), storeId);

        Assert.Empty(_queued);
    }
}
