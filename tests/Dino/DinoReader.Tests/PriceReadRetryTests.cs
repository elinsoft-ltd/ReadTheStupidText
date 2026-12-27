using DinoReader.Core;
using Sirous.Reading.Application.Usage;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 647a: the price read's retry schedule, the start read, one product per price group and the Buy-time product ask.</summary>
public class PriceReadRetryTests
{
    // Slice 754 E1: the try number of a failed read's count row.
    [Fact]
    public void Each_failed_read_is_the_next_try_until_a_good_read_starts_the_count_again()
    {
        using var retry = new PriceReadRetry(() => Task.CompletedTask);

        Assert.Equal(1, retry.CountRead(failed: true));
        Assert.Equal(2, retry.CountRead(failed: true));
        Assert.Equal(3, retry.CountRead(failed: false)); // the good read was the third try
        Assert.Equal(1, retry.CountRead(failed: false));
        Assert.Equal(1, retry.CountRead(failed: true));
    }

    private const string Group = "uk.sirous.dinoreader.book.goldilocks";

    private static StoreItem Book(string id, BookSale sale = BookSale.Paid, string? group = Group) =>
        new(id, id, "en", 1, 1, 5, 3, null, "https://x/" + id, Sale: sale, ProductId: "uk.sirous.dinoreader.book." + id,
            UnlockedBy: ["uk.sirous.dinoreader.book." + id, SubscriptionProducts.Yearly], PriceGroup: group is null ? null : "standard", PriceProductId: group);

    [Fact]
    public async Task A_retryable_failure_is_asked_again_after_2_5_and_15_seconds()
    {
        List<double> waited = [];
        int reads = 0;
        PriceReadRetry retry = null!;
        retry = new PriceReadRetry(() => Task.FromResult(++reads), wait: (delay, _) =>
        {
            waited.Add(delay.TotalSeconds);
            return Task.CompletedTask;
        });

        retry.Note(retryable: true);
        await retry.Schedule;

        Assert.Equal([2, 5, 15], waited);
        Assert.Equal(3, reads);
    }

    // Slice 633 item 14: the run was split; each end of it keeps its own answer.
    [Fact]
    public async Task A_schedule_that_ran_to_its_end_tells_the_owner_once()
    {
        int ended = 0;
        using var retry = new PriceReadRetry(() => Task.CompletedTask, wait: (_, _) => Task.CompletedTask, ended: () => ended++);

        retry.Note(retryable: true);
        await retry.Schedule;

        Assert.Equal(1, ended);
        Assert.False(retry.IsRunning);
    }

    [Fact]
    public async Task A_read_that_throws_ends_the_schedule_without_telling_the_owner_no_price_came()
    {
        int ended = 0;
        List<string> trace = [];
        using var retry = new PriceReadRetry(() => throw new InvalidOperationException("boom"), trace.Add, (_, _) => Task.CompletedTask, () => ended++);

        retry.Note(retryable: true);
        await retry.Schedule;

        Assert.Equal(0, ended);
        Assert.False(retry.IsRunning);
        Assert.Contains(trace, line => line.Contains("ended by InvalidOperationException"));
    }

    [Fact]
    public async Task A_schedule_replaced_by_a_trigger_does_not_tell_the_owner()
    {
        int ended = 0;
        var gate = new TaskCompletionSource();
        using var retry = new PriceReadRetry(() => Task.CompletedTask, wait: (_, cancel) => gate.Task.WaitAsync(cancel), ended: () => ended++);

        retry.Note(retryable: true);
        Task first = retry.Schedule;
        retry.Trigger(force: true); // replaces the running schedule: the first one ends cancelled
        await first;
        gate.SetResult();
        await retry.Schedule;

        Assert.Equal(1, ended); // only the second schedule ran to its end
    }

    [Fact]
    public async Task A_read_that_succeeds_ends_the_schedule()
    {
        int reads = 0;
        PriceReadRetry retry = null!;
        retry = new PriceReadRetry(
            () =>
            {
                reads++;
                retry.Note(retryable: false);
                return Task.CompletedTask;
            },
            wait: (_, _) => Task.CompletedTask);

        retry.Note(retryable: true);
        await retry.Schedule;
        retry.Trigger();
        await retry.Schedule;

        Assert.Equal(1, reads);
    }

    [Fact]
    public async Task Disposing_cancels_the_wait_and_nothing_more_is_read()
    {
        int reads = 0;
        var retry = new PriceReadRetry(() => Task.FromResult(++reads), wait: (_, cancel) => Task.Delay(Timeout.Infinite, cancel));

        retry.Note(retryable: true);
        retry.Dispose();
        await retry.Schedule;
        retry.Trigger();

        Assert.Equal(0, reads);
    }

    [Fact]
    public async Task Network_back_or_app_to_front_reads_at_once_while_a_retry_is_still_wanted()
    {
        int reads = 0;
        List<double> waited = [];
        var retry = new PriceReadRetry(() => Task.FromResult(++reads), wait: (delay, _) =>
        {
            waited.Add(delay.TotalSeconds);
            return Task.CompletedTask;
        });
        retry.Note(retryable: true);
        await retry.Schedule;

        retry.Trigger();
        await retry.Schedule;

        Assert.Equal(7, reads); // 3 scheduled, then 1 at once and 3 more
        Assert.Equal([2, 5, 15, 2, 5, 15], waited);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(2, true)]
    [InlineData(6, true)]
    [InlineData(12, true)]
    [InlineData(3, false)] // BILLING_UNAVAILABLE
    [InlineData(4, false)]
    [InlineData(5, false)]
    public void Only_a_transient_Play_code_is_retried(int playCode, bool retried) =>
        Assert.Equal(retried, PriceReadRetry.RetriesPlay(StoreCodes.OfPlay(playCode)));

    [Fact]
    public void A_Play_timeout_with_no_code_is_retried() => Assert.True(PriceReadRetry.RetriesPlay(StoreCodes.None));

    [Fact]
    public void Windows_retries_any_error_but_not_associated_with_the_Store()
    {
        Assert.False(PriceReadRetry.RetriesWindows(0));
        Assert.False(PriceReadRetry.RetriesWindows(unchecked((int)0x803F6107)));
        Assert.True(PriceReadRetry.RetriesWindows(unchecked((int)0x80072EE7)));
    }

    [Fact]
    public void The_start_read_asks_for_the_saved_listing_and_nothing_when_none_is_saved_or_the_store_is_off()
    {
        List<int> asked = [];
        Task Read(IReadOnlyCollection<StoreItem> items)
        {
            asked.Add(items.Count);
            return Task.CompletedTask;
        }

        Assert.NotNull(PriceStart.Read([Book("a")], switchOn: true, Read));
        Assert.Null(PriceStart.Read([], switchOn: true, Read));
        Assert.Null(PriceStart.Read([Book("a")], switchOn: false, Read));
        Assert.Equal([1], asked);
    }

    [Fact]
    public async Task A_launch_with_the_switch_unknown_fetches_it_again_on_network_or_list_and_then_reads_prices_once()
    {
        bool known = false, online = false;
        int fetches = 0, reads = 0;
        var wait = new PriceStartWait(
            () => known,
            () =>
            {
                fetches++;
                known = online;
                return Task.CompletedTask;
            },
            () =>
            {
                reads += known ? 1 : 0; // PriceStart reads nothing while the switch is unknown or off
                return Task.CompletedTask;
            });

        await wait.StartAsync();
        await wait.AskAgainAsync(); // still offline
        Assert.Equal((1, 0), (fetches, reads));

        online = true;
        await wait.AskAgainAsync(); // the network came back, or the list arrived
        await wait.AskAgainAsync();
        await wait.SwitchArrivedAsync();
        Assert.Equal((2, 1), (fetches, reads));
    }

    [Fact]
    public async Task A_switch_known_at_start_is_never_fetched_again_and_adds_no_read()
    {
        int fetches = 0, starts = 0;
        var wait = new PriceStartWait(() => true, () => { fetches++; return Task.CompletedTask; }, () => { starts++; return Task.CompletedTask; });

        await wait.StartAsync();
        await wait.AskAgainAsync();
        await wait.SwitchArrivedAsync();

        Assert.Equal((0, 1), (fetches, starts));
    }

    [Fact]
    public async Task A_switch_brought_by_another_fetch_runs_the_owed_start_read()
    {
        bool known = false;
        int reads = 0;
        var wait = new PriceStartWait(() => known, () => Task.CompletedTask, () => { reads += known ? 1 : 0; return Task.CompletedTask; });

        await wait.StartAsync();
        known = true; // the config client's own retry
        await wait.SwitchArrivedAsync();

        Assert.Equal(1, reads);
    }

    [Fact]
    public void One_product_is_asked_per_price_group_whatever_the_number_of_books()
    {
        StoreItem[] books = [Book("a"), Book("b"), Book("c"), Book("free", BookSale.Free)];

        Assert.Equal([Group, SubscriptionProducts.Yearly], BookAccess.PriceProductsOf(books));
    }

    [Fact]
    public void A_listing_with_no_price_group_asks_every_product_as_before()
    {
        StoreItem book = Book("a", group: null);

        Assert.Equal(book.Products, BookAccess.PriceProductsOf([book]));
    }

    [Fact]
    public void Every_book_of_a_group_shows_the_groups_price()
    {
        var prices = new Dictionary<string, string> { [Group] = "1.99" };
        StoreItem[] books = [Book("a"), Book("b")];

        Assert.All(books, book => Assert.Equal("1.99", BookAccess.PriceOf(book, prices)));
        Assert.Empty(BookAccess.UnpricedBooks(books, prices));
    }

    [Fact]
    public async Task Buy_asks_for_a_books_product_once_and_asks_again_after_a_failed_ask()
    {
        var asked = new AskedProducts();
        int asks = 0;
        Task<ProductAsk> Answer(ProductAsk answer)
        {
            asks++;
            return Task.FromResult(answer);
        }

        Assert.Equal(ProductAsk.Unreachable, await asked.AskAsync("p", _ => Answer(ProductAsk.Unreachable)));
        Assert.Equal(ProductAsk.NotSold, await asked.AskAsync("p", _ => Answer(ProductAsk.NotSold)));
        Assert.Equal(ProductAsk.Found, await asked.AskAsync("p", _ => Answer(ProductAsk.Found)));
        Assert.Equal(ProductAsk.Found, await asked.AskAsync("p", _ => Answer(ProductAsk.Unreachable)));
        Assert.Equal(3, asks);
    }

    [Theory]
    [InlineData(true, ProductAsk.NotSold)] // the store answered without the product
    [InlineData(false, ProductAsk.Unreachable)] // the ask failed
    public async Task Buy_time_ask_tells_a_missing_product_from_a_failed_ask(bool answered, ProductAsk expected) =>
        Assert.Equal(expected, await BuyTimeAsk.AskAsync(() => false, () => Task.FromResult(answered)));

    [Fact]
    public async Task Buy_time_ask_asks_the_store_only_for_a_product_that_is_not_kept()
    {
        bool kept = false;
        int asks = 0;
        Task<bool> Ask()
        {
            asks++;
            kept = true;
            return Task.FromResult(true);
        }

        Assert.Equal(ProductAsk.Found, await BuyTimeAsk.AskAsync(() => kept, Ask));
        Assert.Equal(ProductAsk.Found, await BuyTimeAsk.AskAsync(() => kept, Ask));
        Assert.Equal(1, asks);
    }

    [Theory]
    [InlineData("book,plan", ProductAsk.Found)]
    [InlineData("plan", ProductAsk.NotSold)]
    [InlineData("", ProductAsk.Unreachable)] // StoreKit's empty answer also means it was not reached
    public void A_StoreKit_answer_says_the_book_is_missing_only_when_it_priced_something_else(string priced, ProductAsk expected)
    {
        Dictionary<string, string> prices = priced.Split(',', StringSplitOptions.RemoveEmptyEntries).ToDictionary(id => id, _ => "1");
        Assert.Equal(expected, BuyTimeAsk.FromPrices("book", prices));
    }

    [Theory]
    [InlineData(BuyOutcome.NotForSale, false, BuyOutcome.StoreUnreachable)] // a cached answer while offline
    [InlineData(BuyOutcome.NotForSale, true, BuyOutcome.NotForSale)]
    [InlineData(BuyOutcome.Pending, false, BuyOutcome.Pending)]
    public void Not_for_sale_counts_only_while_the_device_is_online(BuyOutcome answered, bool online, BuyOutcome expected) =>
        Assert.Equal(expected, BuyTimeAsk.Verdict(answered, () => online));

    [Theory]
    [InlineData(PurchaseProofs.AndroidStore, StoreCodes.PurchaseUnreachable, true, true)] // the connect gave no answer
    [InlineData(PurchaseProofs.AndroidStore, 2, true, true)] // SERVICE_UNAVAILABLE
    [InlineData(PurchaseProofs.AndroidStore, 12, true, true)] // NETWORK_ERROR
    [InlineData(PurchaseProofs.AndroidStore, 101, true, true)] // SERVICE_DISCONNECTED (-1)
    [InlineData(PurchaseProofs.AndroidStore, 103, true, true)] // SERVICE_TIMEOUT (-3)
    [InlineData(PurchaseProofs.AndroidStore, 3, false, false)] // BILLING_UNAVAILABLE offline; online it has its own answer (PurchasePaymentsBlockedTests)
    [InlineData(PurchaseProofs.AndroidStore, 5, true, false)] // DEVELOPER_ERROR
    [InlineData(PurchaseProofs.AndroidStore, StoreCodes.PurchaseNotForSale, false, true)] // a cached answer while offline
    [InlineData(PurchaseProofs.AndroidStore, StoreCodes.PurchaseNotForSale, true, false)]
    [InlineData(PurchaseProofs.AndroidStore, StoreCodes.PurchaseNoWindow, true, false)]
    [InlineData(PurchaseProofs.IosStore, 200_001, true, true)] // StoreKitError.networkError
    [InlineData(PurchaseProofs.IosStore, 101_009, true, true)] // NSURLErrorDomain -1009, offline
    [InlineData(PurchaseProofs.IosStore, 200_201, false, true)] // no product, offline
    [InlineData(PurchaseProofs.IosStore, 200_201, true, false)]
    [InlineData(PurchaseProofs.IosStore, 2, true, false)] // Play's number means nothing on iOS
    [InlineData(PurchaseProofs.WindowsStore, 12, true, false)] // nor on Windows
    [InlineData(PurchaseProofs.WindowsStore, null, true, false)]
    public void A_plan_that_reached_no_store_is_told_so_and_a_refusal_stays_a_failure(string store, int? code, bool online, bool notReached)
    {
        Assert.Equal(notReached ? BuyOutcome.StoreUnreachable : BuyOutcome.Failed, BuyTimeAsk.Verdict(BuyOutcome.Failed, () => online, isPlan: true, store, code));
        Assert.Equal(BuyOutcome.Failed, BuyTimeAsk.Verdict(BuyOutcome.Failed, () => online, isPlan: false, store, code)); // a book as before
        Assert.Equal(BuyOutcome.Cancelled, BuyTimeAsk.Verdict(BuyOutcome.Cancelled, () => online, isPlan: true, store, code));
    }

    [Theory]
    [InlineData(3, BuyOutcome.StoreUnreachable)] // NetworkError
    [InlineData(4, BuyOutcome.StoreUnreachable)] // ServerError
    [InlineData(5, BuyOutcome.Failed)]
    public void A_Microsoft_Store_network_or_server_error_on_a_plan_is_a_store_not_reached(int status, BuyOutcome plan)
    {
        Assert.Equal(plan, BuyTimeAsk.OfFailedWindowsPurchase(status, isPlan: true));
        Assert.Equal(BuyOutcome.Failed, BuyTimeAsk.OfFailedWindowsPurchase(status, isPlan: false));
    }

    [Theory]
    [InlineData(ProductAsk.Unreachable, true, true, BuyOutcome.StoreUnreachable)]
    [InlineData(ProductAsk.Unreachable, true, false, BuyOutcome.Failed)] // refused
    [InlineData(ProductAsk.NotSold, true, true, BuyOutcome.Failed)]
    [InlineData(ProductAsk.NotSold, false, false, BuyOutcome.NotForSale)]
    [InlineData(ProductAsk.Unreachable, false, false, BuyOutcome.StoreUnreachable)]
    public void No_product_to_open_the_sheet_for_ends_by_what_the_store_said(ProductAsk asked, bool isPlan, bool mayPass, BuyOutcome expected) =>
        Assert.Equal(expected, BuyTimeAsk.WithoutProduct(asked, isPlan, mayPass));

    [Theory]
    [InlineData(null, null, false)]
    [InlineData(null, 2, true)] // the prices answered, the ownership query said SERVICE_UNAVAILABLE
    [InlineData(null, 3, false)] // BILLING_UNAVAILABLE is never asked again
    [InlineData(6, null, true)]
    public void A_Play_read_is_asked_again_when_either_query_failed_for_a_passing_reason(int? priceFailure, int? ownershipFailure, bool retries) =>
        Assert.Equal(retries, PriceReadRetry.RetriesPlayRead(priceFailure, ownershipFailure));

    [Fact]
    public async Task Callers_during_an_attempt_share_it_and_a_later_caller_starts_a_new_one()
    {
        var attempt = new SharedAttempt<int>();
        var first = new TaskCompletionSource<int>();
        int starts = 0;
        Task<int> Start()
        {
            starts++;
            return starts == 1 ? first.Task : Task.FromResult(starts);
        }

        Task<int> read = attempt.JoinOrStart(Start);
        Task<int> buy = attempt.JoinOrStart(Start);
        Assert.Equal(1, starts);
        first.SetResult(7);
        Assert.Equal(7, await read);
        Assert.Equal(7, await buy);
        Assert.Equal(2, await attempt.JoinOrStart(Start));
    }

    // Slice 633 item 14: the outcome each exception caught in BookPurchases leads to.
    [Fact]
    public void A_buy_that_threw_is_a_plain_failure()
    {
        Assert.Equal(BuyOutcome.Failed, PurchaseCatches.BuyThrew);
    }

    [Theory]
    [InlineData(PurchaseProofs.AndroidStore)]
    [InlineData(PurchaseProofs.IosStore)]
    [InlineData(null)]
    public void A_buy_that_threw_on_a_store_other_than_Windows_carries_the_fixed_threw_code(string? store) =>
        Assert.Equal(StoreCodes.OfFailedPurchase(StoreCodes.PurchaseThrew), PurchaseCatches.BuyThrownCode(store, unchecked((int)0x80070005)));

    [Fact]
    public void A_buy_that_threw_on_Windows_carries_its_HRESULT_code()
    {
        int hresult = unchecked((int)0x80070005);
        Assert.Equal(StoreCodes.OfFailedPurchase(StoreCodes.OfHResult(hresult)), PurchaseCatches.BuyThrownCode(PurchaseProofs.WindowsStore, hresult));
    }

    [Theory]
    [InlineData(0x803F6107, false)]
    [InlineData(0x80070005, true)]
    [InlineData(0, true)]
    public void A_price_read_that_threw_is_asked_again_unless_the_app_is_not_associated_with_the_Store(uint hresult, bool retryable)
    {
        int code = unchecked((int)hresult);
        Assert.Equal(retryable, PurchaseCatches.ThrownReadRetryable(code));
        Assert.Equal(StoreCauses.Reason(StoreCauses.OfStoreHResult(code)), PurchaseCatches.ThrownReadReason(code));
        Assert.Equal(retryable, PurchaseCatches.ThrownReadReason(code) == FallbackReason.StoreFailed);
    }
}
