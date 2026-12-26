using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 754 B1, B2: a load of the shop's list with a hand-turned clock and network: when the saved list shows, when the server is asked again, and when the page gives up.</summary>
public sealed class StoreListRunTests
{
    private const string Failed = "failed";
    private const string Live = "live";
    private const string Saved = "saved";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10); // real time a test waits before it is called hung

    /// <summary>The run with every outside part in the test's hands: asks answered one by one, waits ended by name, the network switched on by hand.</summary>
    private sealed class Shop
    {
        private readonly object _gate = new();
        private readonly List<(TimeSpan Span, TaskCompletionSource Ended)> _waits = [];
        private readonly List<TaskCompletionSource<string>> _asks = [];
        private TaskCompletionSource _online = NewSource();
        private TaskCompletionSource _moved = NewSource();

        public Shop(string? saved)
        {
            Run = new StoreListRun<string>(AskAsync, answer => answer != Failed, () => Task.FromResult(saved), WaitAsync, OnlineAsync, (n, network) => Again.Add((n, network)), (answer, n) => FailedLoads.Add((answer, n)));
        }

        public List<(string Answer, int Try)> FailedLoads { get; } = []; // Slice 754 E: what is counted

        public StoreListRun<string> Run { get; }

        public List<(int Ask, bool Network)> Again { get; } = [];

        public int Asks
        {
            get
            {
                lock (_gate)
                {
                    return _asks.Count;
                }
            }
        }

        private static TaskCompletionSource NewSource() => new(TaskCreationOptions.RunContinuationsAsynchronously);

        private Task<string> AskAsync(CancellationToken cancel)
        {
            var answer = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            cancel.Register(() => answer.TrySetCanceled(cancel));
            Change(() => _asks.Add(answer));
            return answer.Task;
        }

        private Task WaitAsync(TimeSpan span, CancellationToken cancel)
        {
            TaskCompletionSource ended = NewSource();
            cancel.Register(() => ended.TrySetCanceled(cancel));
            Change(() => _waits.Add((span, ended)));
            return ended.Task;
        }

        private Task OnlineAsync(CancellationToken cancel)
        {
            TaskCompletionSource online;
            lock (_gate)
            {
                online = _online;
            }

            return online.Task.WaitAsync(cancel);
        }

        private void Change(Action change)
        {
            TaskCompletionSource moved;
            lock (_gate)
            {
                change();
                moved = _moved;
                _moved = NewSource();
            }

            moved.TrySetResult();
        }

        private async Task<T> SeenAsync<T>(Func<T?> find)
            where T : class
        {
            while (true)
            {
                Task moved;
                lock (_gate)
                {
                    if (find() is { } found)
                    {
                        return found;
                    }

                    moved = _moved.Task;
                }

                await moved.WaitAsync(Patience, TestContext.Current.CancellationToken);
            }
        }

        public async Task AnswerAsync(int ask, string answer) => (await SeenAsync(() => _asks.Count >= ask ? _asks[ask - 1] : null)).TrySetResult(answer);

        /// <summary>Ends the running wait of this length; fails when the run never waits that long.</summary>
        public async Task PassAsync(double seconds) =>
            (await SeenAsync(() => _waits.Where(w => w.Span == TimeSpan.FromSeconds(seconds) && !w.Ended.Task.IsCompleted).Select(w => w.Ended).FirstOrDefault())).TrySetResult();

        /// <summary>The network returns while the run waits this long for its next ask.</summary>
        public async Task NetworkReturnsDuringAsync(double seconds)
        {
            await SeenAsync(() => _waits.Where(w => w.Span == TimeSpan.FromSeconds(seconds) && !w.Ended.Task.IsCompleted).Select(w => w.Ended).FirstOrDefault());
            TaskCompletionSource back;
            lock (_gate)
            {
                back = _online;
                _online = NewSource();
            }

            back.TrySetResult();
        }
    }

    private static Task<T> SoonAsync<T>(Task<T> task) => task.WaitAsync(Patience, TestContext.Current.CancellationToken);

    [Fact]
    public async Task A_live_answer_shows_the_live_list()
    {
        var shop = new Shop(Saved);
        Task<StoreListAnswer<string>> first = shop.Run.FirstAsync(CancellationToken.None, CancellationToken.None);
        await shop.AnswerAsync(1, Live);

        Assert.Equal(new StoreListAnswer<string>(StoreListFirst.Live, Live), await SoonAsync(first));
    }

    [Fact]
    public async Task A_failed_list_shows_the_saved_one_and_a_later_live_list_follows()
    {
        var shop = new Shop(Saved);
        Task<StoreListAnswer<string>> run = shop.Run.FirstAsync(CancellationToken.None, CancellationToken.None);
        await shop.AnswerAsync(1, Failed);

        StoreListAnswer<string> first = await SoonAsync(run);
        Assert.Equal((StoreListFirst.Saved, Saved), (first.First, first.List));

        await shop.PassAsync(2);
        await shop.AnswerAsync(2, Live);
        Assert.Equal(Live, await SoonAsync(first.Later!));
    }

    [Fact]
    public async Task No_answer_after_three_seconds_shows_the_saved_list_and_the_same_ask_may_still_answer()
    {
        var shop = new Shop(Saved);
        Task<StoreListAnswer<string>> run = shop.Run.FirstAsync(CancellationToken.None, CancellationToken.None);
        await shop.PassAsync(3);

        StoreListAnswer<string> first = await SoonAsync(run);
        Assert.Equal((StoreListFirst.Saved, Saved), (first.First, first.List));

        await shop.AnswerAsync(1, Live);
        Assert.Equal(Live, await SoonAsync(first.Later!));
        Assert.Equal(1, shop.Asks);
    }

    [Fact]
    public async Task A_first_launch_asks_again_after_2_5_and_15_seconds_and_recovers()
    {
        var shop = new Shop(saved: null);
        Task<StoreListAnswer<string>> run = shop.Run.FirstAsync(CancellationToken.None, CancellationToken.None);
        await shop.AnswerAsync(1, Failed);
        await shop.PassAsync(2);
        await shop.AnswerAsync(2, Failed);
        await shop.PassAsync(5);
        await shop.AnswerAsync(3, Failed);
        await shop.PassAsync(15);
        await shop.AnswerAsync(4, Live);

        Assert.Equal(new StoreListAnswer<string>(StoreListFirst.Live, Live), await SoonAsync(run));
        Assert.Equal([(2, false), (3, false), (4, false)], shop.Again);
    }

    [Fact]
    public async Task The_error_page_comes_only_after_every_try_failed()
    {
        var shop = new Shop(saved: null);
        Task<StoreListAnswer<string>> run = shop.Run.FirstAsync(CancellationToken.None, CancellationToken.None);
        await shop.AnswerAsync(1, Failed);
        await shop.PassAsync(2);
        await shop.AnswerAsync(2, Failed);
        await shop.PassAsync(5);
        await shop.AnswerAsync(3, Failed);
        await shop.PassAsync(15);
        Assert.False(run.IsCompleted);
        await shop.AnswerAsync(4, Failed);

        Assert.Equal(new StoreListAnswer<string>(StoreListFirst.Failed, Failed), await SoonAsync(run));
        Assert.Equal(4, shop.Asks);
    }

    // Slice 754 E: one load is one count, with the last failed try's number; a load with no failure is none.
    [Theory]
    [InlineData(0, false)]
    [InlineData(2, true)]
    [InlineData(4, true)]
    public async Task A_load_that_failed_is_counted_once_with_the_last_failed_try(int failures, bool counted)
    {
        var shop = new Shop(saved: null);
        Task<StoreListAnswer<string>> run = shop.Run.FirstAsync(CancellationToken.None, CancellationToken.None);
        double[] pauses = [2, 5, 15];
        for (int i = 1; i <= failures; i++)
        {
            await shop.AnswerAsync(i, Failed);
            if (i <= pauses.Length)
            {
                await shop.PassAsync(pauses[i - 1]);
            }
        }

        if (failures < 4)
        {
            Assert.Empty(shop.FailedLoads); // still asking
            await shop.AnswerAsync(failures + 1, Live);
        }

        await SoonAsync(run);
        Assert.Equal(counted ? [(Failed, failures)] : [], shop.FailedLoads);
    }

    [Fact]
    public async Task A_load_cancelled_after_a_failed_try_is_counted_and_one_cancelled_before_any_answer_is_not()
    {
        foreach (int failures in (int[])[0, 1])
        {
            var shop = new Shop(saved: null);
            using var stop = new CancellationTokenSource();
            Task<StoreListAnswer<string>> run = shop.Run.FirstAsync(stop.Token, CancellationToken.None);
            for (int i = 1; i <= failures; i++)
            {
                await shop.AnswerAsync(i, Failed);
                await shop.PassAsync(2);
            }

            await stop.CancelAsync();
            await Record.ExceptionAsync(() => SoonAsync(run));
            Assert.Equal(failures == 0 ? [] : [(Failed, 1)], shop.FailedLoads);
        }
    }

    [Fact]
    public async Task The_networks_return_asks_again_at_once()
    {
        var shop = new Shop(saved: null);
        Task<StoreListAnswer<string>> run = shop.Run.FirstAsync(CancellationToken.None, CancellationToken.None);
        await shop.AnswerAsync(1, Failed);
        await shop.NetworkReturnsDuringAsync(2);
        await shop.AnswerAsync(2, Live);

        Assert.Equal(StoreListFirst.Live, (await SoonAsync(run)).First);
        Assert.Equal([(2, true)], shop.Again);
    }

    [Fact]
    public async Task Cancel_ends_the_wait_with_no_list()
    {
        var shop = new Shop(saved: null);
        using var stop = new CancellationTokenSource();
        Task<StoreListAnswer<string>> run = shop.Run.FirstAsync(stop.Token, CancellationToken.None);
        await shop.AnswerAsync(1, Failed);
        await stop.CancelAsync();

        Assert.Equal(StoreListFirst.Stopped, (await SoonAsync(run)).First);
        Assert.Equal(1, shop.Asks);
    }

    [Fact]
    public async Task Cancel_with_a_saved_list_shows_it()
    {
        var shop = new Shop(Saved);
        using var stop = new CancellationTokenSource();
        Task<StoreListAnswer<string>> run = shop.Run.FirstAsync(stop.Token, CancellationToken.None);
        await stop.CancelAsync();

        StoreListAnswer<string> first = await SoonAsync(run);
        Assert.Equal(StoreListFirst.Saved, first.First);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => SoonAsync(first.Later!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(Saved)]
    public async Task Leaving_the_page_ends_the_load(string? saved)
    {
        var shop = new Shop(saved);
        using var left = new CancellationTokenSource();
        Task<StoreListAnswer<string>> run = shop.Run.FirstAsync(CancellationToken.None, left.Token);
        await left.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => SoonAsync(run));
    }

    [Fact]
    public async Task The_page_wait_after_the_saved_list_ends_with_the_visit()
    {
        var shop = new Shop(Saved);
        using var left = new CancellationTokenSource();
        Task<StoreListAnswer<string>> run = shop.Run.FirstAsync(CancellationToken.None, left.Token);
        await shop.AnswerAsync(1, Failed);
        StoreListAnswer<string> first = await SoonAsync(run);
        await left.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => SoonAsync(first.Later!));
    }
}

/// <summary>Slice 754 B1, B3: the saved list keeps its order, an unknown switch shows Buy on the shop's pages, and the page uses both rules (source guards: this project does not build MAUI pages).</summary>
public sealed class StoreListRunPageTests
{
    private static StoreItem Paid() => new("pigs", "Pigs", "en", 1, 1, 5, 3, null, "https://x/pigs", Sale: BookSale.Paid, ProductId: "book.pigs");

    private static StoreAction ActionOf(bool sold) =>
        BookAccess.Plan(sold, Paid(), onShelf: false, new HashSet<string>(), new HashSet<string>(), "$0.99", StoreAnswer.Answered).Action;

    [Fact]
    public void While_the_settings_are_unknown_a_paid_book_shows_Buy_and_stays_Buy_when_they_arrive()
    {
        Assert.Equal(StoreAction.Buy, ActionOf(BookAccess.AssumeSold(configKnown: false, paidBooksOn: false)));
        Assert.Equal(StoreAction.Buy, ActionOf(BookAccess.AssumeSold(configKnown: true, paidBooksOn: true)));
        Assert.Equal(StoreAction.Get, ActionOf(BookAccess.AssumeSold(configKnown: true, paidBooksOn: false))); // the settings say nothing is sold: Get, as before
    }

    [Fact]
    public void The_saved_list_comes_back_in_the_order_a_live_one_shows()
    {
        const string json = """
            {"stories":[
            {"id":"c0000000000000000000000000000003","title":"C","language":"en","schemaVersion":1,"version":1,"downloadUrl":"https://x/c"},
            {"id":"a0000000000000000000000000000001","title":"A","language":"en","schemaVersion":1,"version":1,"downloadUrl":"https://x/a"},
            {"id":"b0000000000000000000000000000002","title":"B","language":"en","schemaVersion":1,"version":1,"downloadUrl":"https://x/b"}]}
            """;

        Assert.Equal(StoreCatalog.Readable(StoreCatalog.Parse(json)).Select(i => i.Id), KnownListing.ParseSaved(json)!.Values.Select(i => i.Id));
    }

    internal static string App(params string[] file) => File.ReadAllText(Path.Combine([RepoRoot(), "src", "Dino", "DinoReader.App", .. file]));

    private static string RepoRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "ReadTheStupidText.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new DirectoryNotFoundException("The repo root was not found.");
    }

    [Fact]
    public void The_shop_pages_plan_every_book_by_the_one_assumed_switch()
    {
        string page = App("StorePage.xaml.cs");
        Assert.Contains("private bool SoldHere => _client.Sales.EnabledForOffer;", page);
        foreach (string text in new[] { page, App("Store", "StorePage.BookPage.cs") })
        {
            Assert.DoesNotContain("row.Apply(_client.Sales.PlanFor(", text);
            Assert.DoesNotContain("_client.Sales.IsIncluded(", text);
            Assert.DoesNotContain("_client.Sales.NoticeOf(", text);
        }

        Assert.Contains("if (!SoldHere)", App("Store", "StorePage.DinoPlus.cs"));
        Assert.Contains("if (!SoldHere)", App("StorePage.Plans.cs"));
        Assert.Contains("_client.Sales.ConfigChanged += OnConfigChanged;", page); // the shop redraws when the settings arrive
    }

    [Fact]
    public void Buy_and_Subscribe_go_on_while_the_settings_are_unknown_and_sell_nothing_when_they_say_so()
    {
        string page = App("StorePage.xaml.cs");
        foreach (string method in new[] { "private async Task BuyAsync(StoreRow row)", "private async Task SubscribeAsync(string plan)" })
        {
            string body = page[page.IndexOf(method, StringComparison.Ordinal)..];
            int guard = body.IndexOf("if (!await SellsHereAsync())", StringComparison.Ordinal);
            Assert.InRange(guard, 0, body.IndexOf("Purchases.BuyAsync(", StringComparison.Ordinal));
        }

        Assert.Contains("if (withTrial != trialPromised || !SoldHere)", page); // the settings may arrive while a live plan price is waited for
        Assert.Contains("if (SoldHere)\n\t\t{\n\t\t\treturn true;".ReplaceLineEndings(), page.ReplaceLineEndings());
    }

    [Fact]
    public void No_press_on_the_shop_waits_for_the_settings()
    {
        string page = App("StorePage.xaml.cs");
        Assert.DoesNotContain("await _client.Sales.RefreshUnknownConfigAsync", page);
        Assert.DoesNotContain("Task read = _client.Sales.RefreshUnknownConfigAsync", page);
        string settle = page[page.IndexOf("private async Task SettlePurchasesBehindWaitAsync()", StringComparison.Ordinal)..];
        Assert.InRange(settle.IndexOf("if (!_client.Sales.SwitchKnownOn)", StringComparison.Ordinal), 0, settle.IndexOf("_wait.RunAsync", StringComparison.Ordinal)); // Get on an owned book does not wait while unknown
    }

    [Fact]
    public void The_shop_loads_through_the_run_with_a_named_wait_and_Cancel()
    {
        string page = App("StorePage.xaml.cs");
        Assert.Contains("AppResources.StoreHome_GettingBooks, canCancel: true, stop => _listRun.FirstAsync(stop, cancel)", page);
        Assert.Contains("client.AskListAsync, listing => listing.Status == StoreLoadStatus.Ok, client.SavedListAsync", page);
    }
}

/// <summary>Slice 754 B (review findings 1 and 2): the proof of a paid download while the live list cannot be had and while the settings are unknown.</summary>
public sealed class StoreFileProofTests
{
    private const string Book = "a0000000000000000000000000000001";
    private const string OwnProduct = "uk.sirous.dinoreader.book.pigs";
    private const string Store = PurchaseProofs.AndroidStore;

    // The listing saved on the phone, read back as the app reads it, with no live listing read this launch.
    private static StoreItem? Saved(string id, string access)
    {
        string json = $$"""
            {"stories":[{"id":"{{Book}}","title":"Pigs","language":"en","schemaVersion":1,"version":1,"downloadUrl":"https://x/pigs",
            "access":"{{access}}","productId":"{{OwnProduct}}","unlockedBy":["{{OwnProduct}}","{{SubscriptionProducts.Monthly}}"]}]}
            """;
        return KnownListing.Pick(liveListingRead: false, live: null, KnownListing.ParseSaved(json)!.GetValueOrDefault(id));
    }

    private static Uri File(string file, string book = Book) => new($"https://dinoreader.sirous.uk/api/stories/{book}/{file}?v=1");

    private static string? Header(Uri uri, bool configKnown, bool paidBooksOn, string product = OwnProduct, string access = "paid") =>
        StoreFileProof.HeaderFor(uri, id => Saved(id, access), configKnown, paidBooksOn, new Dictionary<string, string> { [product] = "tok" }, Store);

    [Theory]
    [InlineData("download")]
    [InlineData("audio/en")]
    [InlineData("listen/en")]
    public void A_paid_file_of_a_saved_row_carries_the_proof_while_the_live_list_fails(string file) =>
        Assert.Equal($"android:{OwnProduct}:tok", Header(File(file), configKnown: true, paidBooksOn: true));

    [Fact]
    public void Unknown_settings_send_the_proof_of_a_bought_book_and_of_the_plan()
    {
        Assert.Equal($"android:{OwnProduct}:tok", Header(File("download"), configKnown: false, paidBooksOn: false));
        Assert.NotNull(Header(File("download"), configKnown: false, paidBooksOn: false, product: SubscriptionProducts.Monthly));
    }

    [Fact]
    public void Settings_known_off_send_no_proof() => Assert.Null(Header(File("download"), configKnown: true, paidBooksOn: false));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_free_book_is_asked_for_without_a_proof(bool configKnown) =>
        Assert.Null(Header(File("download"), configKnown, paidBooksOn: true, access: "free"));

    [Fact]
    public void Only_a_books_files_look_the_book_up()
    {
        int asked = 0;
        foreach (Uri uri in new[] { File("cover"), File("preview"), new Uri("https://dinoreader.sirous.uk/api/stories") })
        {
            Assert.Null(StoreFileProof.HeaderFor(uri, _ => { asked++; return null; }, true, true, new Dictionary<string, string>(), Store));
        }

        Assert.Equal(0, asked);
        Assert.Null(Header(File("download", "b0000000000000000000000000000002"), configKnown: true, paidBooksOn: true)); // no listing names the book
    }

    [Fact]
    public void The_store_client_asks_the_known_listing_and_counts_unknown_settings_as_sold()
    {
        string client = StoreListRunPageTests.App("StoreClient.cs");
        Assert.Contains("StoreFileProof.HeaderFor(uri, ListedItem, sales.ConfigKnown, sales.Enabled, sales.Purchases.Snapshot.Proofs, sales.Purchases.StoreName);", client);
        Assert.Contains("private bool RefusalCodes => sales.EnabledForOffer;", client); // a 403 just after a buy is retried also while the settings are unknown
        Assert.DoesNotContain("refusalCodes: SwitchKnownOn", client);
        Assert.Contains("BookAccess.UnlockAtDownload(sales.EnabledForOffer, item, sales.Purchases.Snapshot.Owned)", client); // the plan's book is never recorded as free
        Assert.DoesNotContain("sales.RecordDownload(", client);
    }
}
