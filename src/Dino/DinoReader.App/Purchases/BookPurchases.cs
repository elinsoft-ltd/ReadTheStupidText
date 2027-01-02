using System.Diagnostics;
using DinoReader.Core;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;
using Sirous.Reading.Mobile.Shared.Usage;

namespace DinoReader;

/// <summary>
/// The app's one view of what the platform store says about paid books (Slice 346). It wraps the platform <see cref="IBookPurchases"/>, keeps the last snapshot in memory only and tells
/// listeners when it changed. Nothing here is saved: on launch and whenever the store page opens the app asks the store again, so a book bought or redeemed outside the app shows as owned
/// without pressing Restore. A store that cannot be reached leaves the last snapshot in place.
/// </summary>
public sealed class BookPurchases(IBookPurchases platform, IFallbackSink fallbacks, SubscriptionStore? subscriptionStore = null, ISubscriptionEnd? subscriptionEnd = null, UsageCounter? counter = null, IPurchaseUsage? purchaseUsage = null, PriceCache? priceCache = null) : IDisposable
{
    // Slice 647 part B: the last good prices (read once from the saved file, written after every good read); shown only after a read that failed or came back without a product's price.
    private const string SavedPricesFile = "store-prices.json";
    private readonly PriceCache _priceCache = priceCache ?? new PriceCache(() => Path.Combine(FileSystem.AppDataDirectory, SavedPricesFile), trace: PurchaseTrace.Line);
    private PriceMemory? _saved;
    private IReadOnlyDictionary<string, string> _live = new Dictionary<string, string>(); // the prices the store itself gave this session (never saved ones)
    private volatile bool _answered; // the first read of this session ended: saved prices may show from now on, never before
    private int _readNumber; // which price read of the session this is (1 is the first), for prices_shown
    private readonly PriceReport _report = new(); // Slice 647 part D: prices_shown and prices_recovered, once per session
    private readonly PriceProblemLedger _ledger = new(); // review 647bcd 1, 2, 3: the one owner of the pending and the reported price problem (one lock); it also knows whether a paid book still has no live price
    private IReadOnlyDictionary<string, BookPrice> _liveDetails = new Dictionary<string, BookPrice>(); // Slice 775 part A: what the store said beside each live price (amount, currency, normal price); never saved
    private string? _liveCurrency; // the currency of the latest live read that gave prices: a saved price in another currency never shows beside it

    // Slice 455: the purchase outcome counts (the host gives the counter; a test gives its own recorder); none when neither is given.
    private readonly IPurchaseUsage? _usage = purchaseUsage ?? (counter is null ? null : new PurchaseUsage(counter));

    // Slice 721: the purchases that were started and have no outcome yet, kept on the device so an app killed behind the store's sheet still says how each one ended.
    private const string OpenPurchasesKey = "dino.purchase.open";
    private readonly OpenPurchases _openPurchases = new(() => Preferences.Default.Get(OpenPurchasesKey, string.Empty), saved => Preferences.Default.Set(OpenPurchasesKey, saved), () => DateTimeOffset.UtcNow, PurchaseTrace.Line);

    // Slice 384: the Worker that asks Apple or Google for the subscription's real end date (iOS and Android; Windows keeps its own end date). The host registers none, so the app uses the real client.
    private readonly ISubscriptionEnd _end = subscriptionEnd ?? new SubscriptionEndClient();
    private readonly SemaphoreSlim _endGate = new(1, 1);

    // Slice 439: the newest subscription's proof header (`store:product:token`) the last real store read gave; null until a read found a subscription. The Link screen sends it to the Worker.
    private string? _subscriptionProof;

    /// <summary>The subscription proof the last store read gave (iOS and Android), or null when it found no subscription or has not run.</summary>
    public string? SubscriptionProof => Volatile.Read(ref _subscriptionProof);

    // Slice 384: the device's kept subscription record and per-book unlock records; the one shared store when the host registers none (the app has one process-wide instance).
    private readonly SubscriptionStore subscription = subscriptionStore ?? SubscriptionStore.Shared;

    private readonly StoreReadGate<ReadResult> _gate = new(); // one store read at a time
    private const string FinishingKey = "dino.purchase.finishing"; // Slice 754 part D: product ids and times only
    private readonly OwnershipLedger _ownership = new(() => Preferences.Default.Get(FinishingKey, string.Empty), saved => Preferences.Default.Set(FinishingKey, saved)); // Slice 754: whether the store has said what the account owns this session, books and plans on their own; and what was just bought and is not listed yet
    private readonly System.Collections.Concurrent.ConcurrentQueue<string> _arrived = new(); // Slice 754 part D: purchases a read listed after their page went on without them
    private FinishingReads? _finishingReads;
    private readonly MissingGroupReport _missingGroup = new(); // Slice 754: a price group without its own product while its books have prices, told once per session
    private PurchaseSnapshot _snapshot = PurchaseSnapshot.Empty;

    // Slice 390: the listing of the last read, re-read when the platform store reports an update (an approved Ask to Buy, a renewal, a refund).
    private readonly object _listedLock = new(); // _lastListed is written by the page's thread and read on the platform's update thread
    private StoreItem[]? _lastListed;
    private int _listening;

    /// <summary>Raised after a read that changed the snapshot, on whatever thread ran it; a subscriber that touches UI marshals itself.</summary>
    public event EventHandler? Changed;

    /// <summary>Slice 754 part D: a book whose purchase was being finished is listed by the store now, and no page waits for it any more: whoever hears this fetches it. After <see cref="Changed"/>, on a background thread.</summary>
    public event EventHandler<StoreItem>? BoughtBookListed;

    /// <summary>Slice 754 part D: the products the store said were bought and has not listed yet (<see cref="OwnershipLedger"/>): no Buy for them.</summary>
    public IReadOnlySet<string> Finishing => _ownership.Finishing;

#if DEBUG
    /// <summary>Slice 601 (Debug only): raises <see cref="Changed"/> as the Worker's answer does after the device read, so the flow's second event arrives without a real Worker (the Debug fake store never asks it).</summary>
    public void RaiseChangedAsWorkerAnswerForTest() => RaiseChanged();

    /// <summary>Slice 754 part D (Debug only): a pretend purchase an earlier flow left unlisted ends here, as if the store had listed it, so it does not follow the next pretend store.</summary>
    public void ForgetFinishingForTest() => _ownership.Note(booksAnswered: false, plansAnswered: false, hasInternet: false, started: 0, new ListedPurchases(Finishing, new HashSet<string>()));

    /// <summary>Slice 829 part D (Debug only): forgets the free-trial answer an earlier store gave (a read with no answer keeps the last one), so the pretend store's trial=unknown means unknown.</summary>
    public void ForgetTrialAnswerForTest() => _snapshot = _snapshot with { TrialAvailable = null };
#endif

    // Slice 601: one span around the raise when it runs on the main thread, so the subscribers' total shows in a stall line (Debug only; a no-op in Release).
    private void RaiseChanged()
    {
        using var span = DinoReader.Testing.MainThreadSpans.Measure("BookPurchases.RaiseChanged");
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The last read as the books must see it: the subscription's products are owned only while the kept record still grants access (<see cref="SubscriptionAccess.OwnedWhile"/>).</summary>
    public PurchaseSnapshot Snapshot
    {
        get
        {
            PurchaseSnapshot held = _snapshot;
            bool grants = subscription.Grants;
            return grants ? held : held with { Owned = SubscriptionAccess.OwnedWhile(held.Owned, grants), Proofs = SubscriptionAccess.ProofsWhile(held.Proofs, grants) };
        }
    }

    private volatile bool _hasInternet;
    private volatile bool _lastPricesFailed;
    private volatile bool _paymentsBlocked; // Slice 754 part D: Google Play cannot take payments here (PaymentsBlock, the one rule)
    private bool _reportedIncomplete;
    private bool _reportedOwnershipFailed;

    /// <summary>How the latest read went (Slice 358); <see cref="BookAccess.Plan"/> turns it into the card's strip. One rule on every platform: a device with no internet has not reached the store (the sand strip); with internet any failed price query is a failure (the red strip).</summary>
    public StoreAnswer Answer => BookAccess.AnswerOf(_hasInternet, _lastPricesFailed, _snapshot.Restricted, retrying: _retry is { IsRunning: true }, blocked: _paymentsBlocked); // Slice 647: while the quiet retries run, a missing price is "loading", not a failure

    public string StoreName => platform.StoreName;

    /// <summary>Slice 384: what the device keeps about the subscription and about what opened each book.</summary>
    public SubscriptionStore Subscription => subscription;

    /// <summary>True while the subscription opens paid books: the store's last answer, followed with no internet until the offline rule (<see cref="SubscriptionAccess"/>) ends it.</summary>
    public bool SubscriptionActive => subscription.Grants;

    /// <summary>Slice 666: true once a complete store read ran in this process; only then is <see cref="Snapshot"/>'s owned set fit to stamp records from (an empty cold-start snapshot says nothing).</summary>
    public bool ReadCompletedThisSession => _readCompletedThisSession;

    /// <summary>Slice 667: the owned products of the live snapshot together with the kept set of the last complete read (never the subscription's), so a cold offline start still knows what the account owned.</summary>
    public IReadOnlySet<string> OwnedKnown => KeptOwned.Union(Snapshot.Owned, subscription.KeptOwned);

    /// <summary>
    /// Slice 754: what a shop card counts as owned. As <see cref="Snapshot"/> once the store has answered; until then also the books the phone last knew as owned and, while the kept subscription record still grants, the plans, so an owned or
    /// included book never shows Buy beside a price that came first (<see cref="OwnershipLedger.Shown"/>). For the cards and the Buy check only: nothing is stamped, saved or sent from it.
    /// </summary>
    public IReadOnlySet<string> OwnedShown => _ownership.Shown(Snapshot.Owned, subscription.KeptOwned, subscription.Grants);

    /// <summary>The Manage subscription link: the store's own page. Never throws; false when it could not be opened.</summary>
    public async Task<bool> ManageSubscriptionAsync()
    {
        try
        {
            bool opened = await platform.ManageSubscriptionAsync();
            if (!opened)
            {
                ReportFallback(FallbackArea.Store, FallbackReason.StoreFailed, StoreCallSite.Manage); // the platform's own sheet or page failed without throwing (iOS: a StoreKit error); the page says so
            }

            return opened;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Debug.WriteLine($"Dino Reader could not open the subscription page: {ex.Message}");
            ReportFallback(FallbackArea.Store, FallbackReason.StoreFailed, StoreCallSite.Manage);
            return false;
        }
    }

    private static readonly TimeSpan FreshFor = TimeSpan.FromSeconds(60);
    private long _readAt;

    /// <summary>Forgets that the store was read, so the next listing asks again (the Debug fake store swaps the store under the app).</summary>
    public void MarkStale() => Interlocked.Exchange(ref _readAt, 0);

    /// <summary>True when the store answered less than a minute ago, so a background listing need not ask again (a store page open always does).</summary>
    public bool IsFresh => _readAt != 0 && Stopwatch.GetElapsedTime(Interlocked.Read(ref _readAt)) < FreshFor;

    // Slice 647a: the products the last good read asked for.
    private volatile string[] _readProducts = [];
    private volatile bool _readCompletedThisSession; // Slice 666: a complete read of this account's ownership ran in this process, so the snapshot's Owned set can be trusted to stamp from

    /// <summary>Slice 647a: true when <see cref="IsFresh"/> and that read asked for every product these items need, so a server list with nothing new (read at start from the saved listing) is not asked again.</summary>
    public bool IsFreshFor(IEnumerable<StoreItem> items) => IsFresh && BookAccess.PriceProductsOf(items).All(_readProducts.Contains);

    private PriceReadRetry? _retry;

    // Slice 647a: the one retry schedule (2, 5, 15 s, then the network or the app coming back); created by the first read.
    private PriceReadRetry Retry => LazyInitializer.EnsureInitialized(ref _retry, () => new PriceReadRetry(ReadForRetryAsync, PurchaseTrace.Line, ended: OnPriceScheduleEnded));

    /// <summary>Slice 647a: the app came to the front or the network came back: reads prices at once when the last read failed in a way worth asking again, else does nothing.</summary>
    /// <remarks>Slice 754 part D: "takes no payments" is never asked again on the quiet schedule, so coming back asks once more: the person may just have fixed their Play account (or Screen Time).</remarks>
    public void RetryPrices()
    {
        TriggerRetry(force: Answer is StoreAnswer.PaymentsBlocked or StoreAnswer.Restricted);
        KickFinishing(now: true);
    }

    // Slice 754 part D: asks the store again while a purchase is being finished; does nothing when none is.
    private void KickFinishing(bool now)
    {
        FinishingReads reads = LazyInitializer.EnsureInitialized(ref _finishingReads, () => new FinishingReads(() => _ownership.Finishing.Count > 0, ReadForFinishingAsync));
        _ = BackgroundWork.Run(FallbackArea.Store, () => Task.Run(() => reads.Kick(now)), FallbackReason.StoreFailed); // off the main thread: the loop can live for minutes
    }

    private Task ReadForFinishingAsync()
    {
        if (!HasInternet())
        {
            return Task.CompletedTask; // the store cannot answer; the connection coming back asks at once
        }

        TraceMarked($"purchase being finished: asking again products={string.Join(',', _ownership.Finishing)}");
        return ReadForRetryAsync();
    }

    // Slice 754 part D: a branch marker a device flow waits for (its expect-log line): the rolling log, and the Debug test log the flows read, which never sees PurchaseTrace alone.
    private static void TraceMarked(string message)
    {
        PurchaseTrace.Line(message);
#if DEBUG
        Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Purchases] {message}");
#endif
    }

    /// <summary>Slice 648c (check2 finding 1): the one route of the front and network triggers: the retry's own lock is released before Changed is raised, and only when the answer turned (for example failed to loading).</summary>
    private void TriggerRetry(bool force)
    {
        if (_retry is { } retry)
        {
            PriceRetryTrigger.TriggerAndTell(retry, force, () => Answer, RaiseChanged);
        }
    }

    /// <summary>Slice 647 part C: the store page's Try again: reads the prices at once and runs the whole 2, 5, 15 s schedule again; the rows show "checking prices" meanwhile.</summary>
    public void RetryPricesNow()
    {
        PurchaseTrace.Line("price retry: Try again pressed");
        Retry.Trigger(force: true);
        RaiseChanged(); // Answer is now "loading": the rows say so at once
    }

    /// <summary>Slice 647 part C2: true while a paid book of the last read has no live price (the store page's failure message shows only then).</summary>
    public bool PricesMissing => _ledger.Missing;

    /// <summary>Slice 775 part A: what the store said beside each live price of this session (no saved ones); none while payments cannot be taken.</summary>
    public IReadOnlyDictionary<string, BookPrice> LiveDetails => NoPayments ? new Dictionary<string, BookPrice>() : _liveDetails;

    /// <summary>Slice 775 part A: true once the first price read of this session has ended (a good answer or not); before it a missing price is still loading, never Plus only.</summary>
    public bool PriceReadEnded => _answered;

    /// <summary>Review 647bcd 9: true when the store itself (this session's live read) gave the product a price; a saved price shown on a card is not one, and a plan can be bought only after a live read.</summary>
    public bool HasLivePrice(string productId) => !NoPayments && BookAccess.HasPrice(_live.GetValueOrDefault(productId));

    private Task ReadForRetryAsync()
    {
        StoreItem[]? listed;
        lock (_listedLock)
        {
            listed = _lastListed;
        }

        return ReadAsync(listed ?? [], restore: false, interactive: false, CancellationToken.None, subscriptionOnly: listed is null);
    }

    /// <summary>
    /// Asks the store again for the products of the listing. Never throws; a failure keeps the last snapshot and reports one store fallback.
    /// Slice 754: an <paramref name="interactive"/> read (a page is waiting) also ends when the prices are in, its own or those of the read it is queued behind, and the store is slow to say what the account owns; the read goes on and
    /// <see cref="Changed"/> tells the rest. Any other read ends only when all of it is in: a download waits for it to hold its proof, and the read after a redeemed code for what was redeemed.
    /// </summary>
    public Task<PurchaseSnapshot> RefreshAsync(IEnumerable<StoreItem> items, CancellationToken cancel, bool interactive = false) =>
        _gate.ReadAsync(() => ReadAsync(items, restore: false, interactive, cancel), pageWaits: interactive, soFar: () => _snapshot);

    /// <summary>Slice 399: asks the store again for the listing the Store tab last gave (none yet: only the subscription, and "listed" stays unset so the Store's first listing is still the first), for a screen with no listing of its own (Settings, after a code was redeemed). Never throws.</summary>
    public Task<PurchaseSnapshot> RefreshLastListedAsync(CancellationToken cancel)
    {
        StoreItem[]? listed;
        lock (_listedLock)
        {
            listed = _lastListed;
        }

        return ReadAsync(listed ?? [], restore: false, interactive: true, cancel, subscriptionOnly: listed is null);
    }

    /// <summary>True while the Debug <c>fake-purchases</c> hook's pretend store answers (never in a store build).</summary>
    public bool UsesPretendStore => platform is SwitchablePurchases { Override: not null };

    /// <summary>
    /// Slice 771 part C: the whole store answer about the plan for the Sonos Connect page. Not interactive, so the read ends only when the store has said what the account owns (an interactive one may end once the prices are in, which left the
    /// proof empty); a read that did not reach the store, did not answer about the plans or holds a running plan with no proof yet is <see cref="SonosPlanAnswer.NotKnown"/>, never "no Plus". Throws only when <paramref name="cancel"/> is.
    /// </summary>
    public async Task<SonosPlanRead> ReadPlanForSonosAsync(CancellationToken cancel)
    {
        StoreItem[]? listed;
        lock (_listedLock)
        {
            listed = _lastListed;
        }

        SubscriptionRecord? held = subscription.Record; // Slice 771c: what was confirmed before this read
        ReadResult read = await ReadCoreAsync(listed ?? [], restore: false, interactive: false, cancel, subscriptionOnly: listed is null);
        string? proof = SubscriptionProof;
#if DEBUG
        if (proof is null && UsesPretendStore && read.Fresh?.Subscription is { } pretend && SubscriptionAccess.IsEntitled(pretend.State))
        {
            proof = "debug:pretend:proof"; // the Debug pretend store has no real proof; it is never sent anywhere (the test hand-back skips the Worker)
        }
#endif
        bool reached = read.Fresh is { Reachable: true } && read.HadInternet;
        SonosPlanAnswer answer = SonosPlus.AnswerOf(reached, read.Fresh?.Subscription?.State, proof is not null);
        PurchaseTrace.Line($"sonos plan read: {answer}");
        if (answer != SonosPlanAnswer.Plus)
        {
            return SonosPlanRead.Unknown with { Answer = answer };
        }

        SubscriptionCardPlan plan = SubscriptionCard.Choose(sold: true, SonosPlus.WithConfirmedEnd(held, subscription.Record), subscription.Grants, null, null, null, 0, DateTimeOffset.UtcNow); // the store card's own end-date rules
        return new SonosPlanRead(answer, proof, plan.EndsAt);
    }

    /// <summary>The Restore purchases button: as <see cref="RefreshAsync"/>, with the platform's own restore where it has one.</summary>
    public async Task<PurchaseSnapshot> RestoreAsync(IEnumerable<StoreItem> items, CancellationToken cancel, bool countAsRestore = true)
    {
        ReadResult read = await ReadCoreAsync(items, restore: true, interactive: true, cancel);
        if (countAsRestore) // Slice 455: the backup restore runs this itself; the person never pressed Restore purchases there
        {
            RecordRestore(read);
        }

        return read.Snapshot with { Reachable = Restored(read) }; // Slice 754: this read's own answer, so half an answer that found nothing is never told as "nothing to restore"
    }

    private static bool Restored(ReadResult read) =>
        read.Fresh is { } fresh && BookAccess.RestoreAnswered(fresh.Reachable, fresh.Subscription is not null, fresh.Owned.Count > 0);

    // Slice 754: how long a press on Buy waits for what the account owns. Short: with no sign of an earlier purchase the store's sheet then opens by itself. Long: with a sign, room for a slow but healthy read
    // (longer than any one store call: 15 s on Android, 20 s on iOS) before the page says the store was not reached. A read still running then goes on, and Try again joins it (JoinOwnershipRead).
    private static readonly TimeSpan NoSignLimit = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan SignLimit = TimeSpan.FromSeconds(30);
    private readonly object _ownershipReadLock = new();
    private Task<ReadResult>? _ownershipRead; // the read a Buy started: a second press while it runs joins it
    private int _ownershipReadStarted; // OwnershipLedger.ReadStarting when it began: one from before a redeemed code is not joined

    /// <summary>Slice 754: true when a Buy of the product must first ask the store what the account owns, so the page can show its "checking purchases" wait.</summary>
    public bool MustReadBeforeBuy(string productId, IEnumerable<StoreItem> items) => SheetStepFor(productId, items, AskStage.Waiting) == SheetStep.Unknown;

    /// <summary>
    /// Slice 754: whether the store's sheet may open for the product (<see cref="SheetRule"/>). Null: it may, and the caller then passes <c>ownedChecked</c> to <see cref="BuyAsync"/>. Otherwise the press is over with no sheet, and counted:
    /// <see cref="BuyOutcome.Bought"/> (owned, or a running plan includes it), <see cref="BuyOutcome.Pending"/> (the read found it waiting for approval) or <see cref="BuyOutcome.StoreUnreachable"/> (the phone holds a sign of an earlier
    /// purchase and the store did not answer). Part D: when this check's read was told no payment can be taken it is <see cref="BuyOutcome.PaymentsBlocked"/> or <see cref="BuyOutcome.PaymentsNotAllowed"/>. Throws only when <paramref name="cancel"/> is.
    /// </summary>
    public async Task<BuyOutcome?> CheckBeforeBuyAsync(string productId, IEnumerable<StoreItem> items, CancellationToken cancel, bool withTrial = true)
    {
        StoreItem[] listed = [.. items];
        if (!MustReadBeforeBuy(productId, listed))
        {
            return EndedWithoutAsking(productId, listed, withTrial);
        }

        PurchaseTrace.Line($"buy check: product={productId} what the account owns is not read yet, asking first");
        long pressed = Stopwatch.GetTimestamp();
        try
        {
            Task<ReadResult>? read = null;
            SheetStep step = await _ownership.AskAsync(stage => SheetStepFor(productId, listed, stage), () => read = JoinOwnershipRead(listed), NoSignLimit, SignLimit, cancel);
            cancel.ThrowIfCancellationRequested();
            bool answered = !MustReadBeforeBuy(productId, listed);
            PurchaseTrace.Line($"buy check: product={productId} step={step} answered={answered}"); // the Debug-visible branch marker: Open is the only one that opens a sheet, answered=False when it opens although the store did not say what the account owns
            BuyOutcome? refusal = read is { IsCompletedSuccessfully: true } done ? BuyCheck.RefusalOf(platform.StoreName, done.Result.Fresh, done.Result.HadInternet) : null; // part D: this check's own answer, never an older one
            BuyOutcome? ended = BuyCheck.Ended(step, asked: true, refusal);
            CountEnded(productId, listed, withTrial, ended, pressed);
            return ended;
        }
        catch (OperationCanceledException)
        {
            // no-fallback: the person ended the press; it is counted as cancelled and the cancel goes on to the caller
            CountEnded(productId, listed, withTrial, BuyOutcome.Cancelled, pressed);
            throw;
        }
    }

    /// <summary>Slice 754: counts a press whose check said the sheet may open, but which the page ended before it did (the person left, or the grown-up lock came back).</summary>
    public void CountLeftBeforeSheet(string productId, IEnumerable<StoreItem> items, bool withTrial) =>
        CountEnded(productId, [.. items], withTrial, BuyOutcome.Cancelled, Stopwatch.GetTimestamp());

    /// <summary>Slice 754 part D: counts a shelf press that found no book or product (<see cref="BuyCheck.CountNoProduct"/>).</summary>
    public void CountNoProduct(string? storeId, string language, ShelfBuyEnd end)
    {
        if (_usage is { } usage)
        {
            BuyCheck.CountNoProduct(_openPurchases, storeId, language, end, usage.Record);
        }
    }

    private BuyOutcome? EndedWithoutAsking(string productId, StoreItem[] listed, bool withTrial)
    {
        BuyOutcome? ended = BuyCheck.Ended(SheetStepFor(productId, listed, AskStage.Over), asked: false);
        CountEnded(productId, listed, withTrial, ended, Stopwatch.GetTimestamp());
        return ended;
    }

    // Slice 754: a press the check ended is a started purchase with its one outcome, like any other (BuyCheck.Count); nothing for a press whose sheet opens, which BuyAsync counts.
    private void CountEnded(string productId, StoreItem[] listed, bool withTrial, BuyOutcome? ended, long pressed)
    {
        if (ended is not { } outcome || _usage is not { } usage || BeginBuy(productId, listed, PurchaseDetail.OfferOf(withTrial), planHeld: false) is not { } press)
        {
            return;
        }

        int seconds = (int)Stopwatch.GetElapsedTime(pressed).TotalSeconds;
        _openPurchases.Settle(press, OpenPurchases.ByAnswer, _ => BuyCheck.Count(press, outcome, seconds), usage.Record);
    }

    private SheetStep SheetStepFor(string productId, IEnumerable<StoreItem> items, AskStage stage) =>
        _ownership.StepFor(productId, items.FirstOrDefault(i => i.Products.Contains(productId)), OwnedShown, Snapshot.Pending, SheetRule.IsEndedPlan(subscription.Record, subscription.Grants), stage);

    // Never cancelled with the press: its answer lands on the cards whatever the person does meanwhile.
    private Task<ReadResult> JoinOwnershipRead(StoreItem[] listed)
    {
        lock (_ownershipReadLock)
        {
            int now = _ownership.ReadStarting();
            if (_ownershipRead is { IsCompleted: false } running && _ownershipReadStarted == now)
            {
                return running;
            }

            _ownershipReadStarted = now;
            return _ownershipRead = ReadCoreAsync(listed, restore: false, interactive: true, CancellationToken.None);
        }
    }

    /// <summary>
    /// Buys the product, then re-reads the store; returns how it ended. Never throws. Slice 754: asks first what the account owns when that is unread (<see cref="CheckBeforeBuyAsync"/>), unless the page just did
    /// (<paramref name="ownedChecked"/>): then only what is known now is looked at, so one press never waits twice.
    /// </summary>
    public async Task<BuyOutcome> BuyAsync(string productId, IEnumerable<StoreItem> items, CancellationToken cancel, bool withTrial = true, bool ownedChecked = false)
    {
        StoreItem[] listed = [.. items];
        if ((ownedChecked ? EndedWithoutAsking(productId, listed, withTrial) : await CheckBeforeBuyAsync(productId, listed, cancel, withTrial)) is { } settled)
        {
            return settled;
        }

        string askedOffer = PurchaseDetail.OfferOf(withTrial);
        bool planHeld = SubscriptionProducts.Is(productId) && HoldsPlan; // Slice 721: before the store call, so a plan the account already had is never taken for this buy's doing
        OpenPurchase? open = BeginBuy(productId, listed, askedOffer, planHeld, ownedUnread: MustReadBeforeBuy(productId, listed)); // Slice 754 E6: still unread here means the sheet opens without the store having said what the account owns; Slice 455: before the store call, so a sheet the person walks away from still shows as started
        BuyOutcome outcome;
        BuyOutcome ended;
        try
        {
            ended = await PlatformBuyAsync(productId, withTrial, cancel);
            outcome = BuyTimeAsk.Verdict(ended, HasInternet, SubscriptionProducts.Is(productId), platform.StoreName, platform.LastBuyNote.StoreCode, platform.LastBuyNote.SheetOpened);
        }
        catch (OperationCanceledException)
        {
            // no-fallback: the caller stopped waiting, so nothing fell back; Slice 721: the purchase stays open and the next store read says how it ended
            StopWaiting(open);
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Dino Reader purchase failed: {ex}");
            ReportFallback(FallbackArea.Store, FallbackReason.StoreFailed, StoreCallSite.Buy); // the grown-up sees a plain "didn't work" message; nothing changes
            PurchaseTrace.Line($"buy threw: {ex.GetType().Name} 0x{ex.HResult:X8}");
            Settle(open, OpenPurchases.ByAnswer, PurchaseDetail.Failed, askedOffer, storeCode: PurchaseCatches.BuyThrownCode(platform.StoreName, ex.HResult));
            return PurchaseCatches.BuyThrew;
        }

        Debug.WriteLine($"Dino Reader purchase of {productId} ended: {outcome}");
        if (outcome == BuyOutcome.NotForSale)
        {
            PurchaseTrace.Line($"price problem {FallbackReason.PricesMissing}: at buy unpriced={productId}"); // Slice 647a: the group price showed, the book's own product is not in the store
            ReportFallback(FallbackArea.Store, FallbackReason.PricesMissing, StoreCallSite.Buy);
        }
        else if ((outcome == BuyOutcome.StoreUnreachable || ended == BuyOutcome.StoreUnreachable) && !SubscriptionProducts.Is(productId) && HasInternet())
        {
            ReportBuyAskFailed(productId, listed); // Slice 647 part D: the ask for the book's own product failed while online: its own reason, with the book's id (offline reports nothing, as before)
        }

        if (outcome == BuyOutcome.PaymentsBlocked)
        {
            NotePaymentsBlocked(platform.LastBuyNote.StoreCode);
        }

        BuyNote note = platform.LastBuyNote;
        if (note.Unanswered)
        {
            FollowLateAnswer(open, productId, listed, askedOffer, note);
            return await ReadUnansweredBuyAsync(open, productId, listed, planHeld, cancel);
        }

        if (!BuyCheck.NeedsRead(outcome, note.AlreadyOwned))
        {
            _ = BackgroundWork.Run(FallbackArea.Store, () => CountAndReadAfterBuyAsync(open, productId, listed, outcome, askedOffer, note, CancellationToken.None), FallbackReason.StoreFailed); // Slice 754: cancelled or refused: the page is free, the count and the read run behind it
            return outcome;
        }

        NoteBought(productId, outcome, note);
        bool listedNow = true;
        try
        {
            await CountAndReadAfterBuyAsync(open, productId, listed, outcome, askedOffer, note, cancel);
        }
        finally
        {
            listedNow = outcome != BuyOutcome.Bought || !LeaveFinishing(productId); // also when the person stopped waiting: from here on the purchase finishes without this page
        }

        return note.AlreadyOwned ? AfterAlreadyOwned(productId, listed) : listedNow ? outcome : BuyOutcome.Finishing;
    }

    // Slice 754 part D: the store said "bought". From here until a read lists it (or rules it out) nothing offers it again. Nothing to finish when the account holds it already (a late answer after the read that found it).
    private void NoteBought(string productId, BuyOutcome outcome, BuyNote note)
    {
        bool held = SubscriptionProducts.Is(productId) ? HoldsPlan : Snapshot.Owned.Contains(productId);
        if (outcome != BuyOutcome.Bought || note.AlreadyOwned || held)
        {
            return;
        }

        _ownership.NoteBought(productId);
        FinishingCount.Bought(productId);
        KickFinishing(now: false);
    }

    // True when the read after the purchase did not list it: the cards say it is being finished and the store is asked again (FinishingReads).
    private bool LeaveFinishing(string productId)
    {
        bool finishing = _ownership.LeaveFinishing(productId);
        PurchaseTrace.Line($"bought: product={productId} listed={!finishing}"); // the Debug-visible branch marker
        if (finishing)
        {
            FinishingCount.Shown(productId);
            RaiseChanged();
        }

        return finishing;
    }

    // Slice 754 part D: Play refused the connection of a Buy: the same answer as on a price read, so the pages say it too. The read behind the press clears it when Play can sell after all.
    private void NotePaymentsBlocked(int? code)
    {
        PurchaseTrace.Line($"payments blocked at buy code={code}"); // the Debug-visible branch marker
        bool changed = NoteRead(hasInternet: true, pricesFailed: true, code);
        if (RebuildShownPrices() || changed)
        {
            RaiseChanged();
        }
    }

    // Slice 754: the store said "already owned" and the account was read once more (above): the page opens the item only when that read lists it.
    private BuyOutcome AfterAlreadyOwned(string productId, StoreItem[] listed)
    {
        SheetStep read = SheetStepFor(productId, listed, AskStage.Over);
        PurchaseTrace.Line($"buy: already owned says the store, the read after it says {read} product={productId}"); // the Debug-visible branch marker
        return BuyCheck.AfterAlreadyOwned(read);
    }

    private bool HoldsPlan => SubscriptionActive || Snapshot.Owned.Any(SubscriptionProducts.Is);

    // Slice 721: notes the purchase as open (before its started count and the store's sheet); null when nothing is counted (no counter, or a book the listing does not know).
    private OpenPurchase? BeginBuy(string productId, StoreItem[] listed, string askedOffer, bool planHeld, bool ownedUnread = false)
    {
        if (_usage is null || CountOf(productId, listed, PurchaseDetail.Started, askedOffer) is not { } count)
        {
            return null;
        }

        OpenPurchase open = _openPurchases.Begin(productId, askedOffer, count.BookId, count.Language, planHeld, ownedUnread);
        _usage.Record(open.Started());
        return open;
    }

    private void StopWaiting(OpenPurchase? open)
    {
        if (open is not null)
        {
            _openPurchases.StopWaiting(open.Id);
        }
    }

    // Slice 721: the store's sheet went away and the store never said how it ended (the app was sent away with the sheet open, and came back): the store is asked at once and the page is told, so it never keeps waiting. This read may
    // settle bought or pending, never abandoned: the purchase still counts as asked while it runs. After it, a late answer or a later read settles it.
    private async Task<BuyOutcome> ReadUnansweredBuyAsync(OpenPurchase? open, string productId, StoreItem[] listed, bool planHeld, CancellationToken cancel)
    {
        ReadResult read;
        try
        {
            read = await ReadCoreAsync(listed, restore: false, interactive: false, cancel, endsRunning: true);
        }
        finally
        {
            StopWaiting(open);
        }

        if (open is not null && read.Fresh is { } fresh && _usage is { CanCount: true } && _openPurchases.Held(open, fresh) is { } proven)
        {
            SettleByRead(open, proven, fresh);
        }

        string? verdict = OpenPurchases.Held(productId, planHeld, read.Fresh);
        PurchaseTrace.Line($"buy without an answer: product={productId} the store says {verdict ?? "nothing yet"}");
        return OpenPurchases.OutcomeForPage(verdict);
    }

    // Slice 721: the store may still answer a Buy whose sheet went away, after the page was told: it is counted like any answer, with its own outcome and code, and the store is read again. A purchase a read settled first counts no more.
    private void FollowLateAnswer(OpenPurchase? open, string productId, StoreItem[] listed, string askedOffer, BuyNote note)
    {
        if (note.Late is not { } late)
        {
            return;
        }

        BackgroundWork.Run(FallbackArea.Store, async () =>
        {
            BuyAnswer answer = await late;
            PurchaseTrace.Line($"late buy answer: product={productId} outcome={answer.Outcome}");
            BuyNote heard = note with { AlreadyOwned = answer.AlreadyOwned, StoreCode = answer.StoreCode, Unanswered = false, Late = null };
            NoteBought(productId, answer.Outcome, heard);
            if (answer.Outcome == BuyOutcome.Bought)
            {
                LeaveFinishing(productId); // Slice 754 part D: before the read: its page was told long ago, so the read that lists it says so to whoever fetches the book
            }

            await CountAndReadAfterBuyAsync(open, productId, listed, answer.Outcome, askedOffer, heard, CancellationToken.None);
        }, FallbackReason.StoreFailed);
    }

    // Slice 721: the one way a started purchase gets its outcome count (the caller's answer, or a store read); a second answer counts nothing. The count is null when nothing was settled here.
    private (SettleResult Result, PurchaseCount? Count) Settle(OpenPurchase? open, string by, string outcome, string offer, PurchaseMark mark = PurchaseMark.None, int? storeCode = null)
    {
        if (open is null || _usage is not { } usage)
        {
            return (SettleResult.NotQueued, null);
        }

        PurchaseCount? ended = null;
        SettleResult result = _openPurchases.Settle(open, by, seconds => ended = open.Ended(outcome, seconds, offer, mark, storeCode), usage.Record);
        return (result, ended);
    }

    // Slice 721: a finished store read settles the purchases nobody answered (the app was killed or sent away behind the sheet). `askable` and `readStarted` were taken before the store was read. A read that cannot say leaves them for the next
    // one, and so does a device that cannot count yet (no config copy), so the outcome is not lost.
    private void SettleOpenPurchases(IReadOnlyList<OpenPurchase> askable, DateTimeOffset readStarted, PurchaseSnapshot read, bool hasInternet)
    {
        if (_usage is not { CanCount: true })
        {
            return;
        }

        _openPurchases.SettleRead(askable, read, hasInternet, readStarted, (open, verdict) => SettleByRead(open, verdict, read));
    }

    private void SettleByRead(OpenPurchase open, string verdict, PurchaseSnapshot read)
    {
        bool bought = verdict == PurchaseDetail.Bought;
        bool test = bought && read.TestOwned?.Contains(open.Product) == true;
        bool askWorker = bought && !test && CanAskWorkerIfTest;
        string offer = bought ? PurchaseDetail.OfferAfterBuy(read.Subscription?.State, open.Offer) : open.Offer;
        PurchaseMark mark = test ? PurchaseMark.Test : askWorker ? PurchaseMark.Unverified : PurchaseMark.None;
        (SettleResult result, PurchaseCount? count) = Settle(open, OpenPurchases.ByRead, verdict, offer, mark);
        if (askWorker && result != SettleResult.AlreadySettled)
        {
            BackgroundWork.Run(FallbackArea.Store, () => Task.Run(() => CountBoughtAfterTestCheckAsync(open.Product, count, result == SettleResult.Queued, read)), FallbackReason.StoreFailed); // Task.Run: off the read's thread and gate
        }
    }

    // Slice 721: why a Buy failed, as the number of the count: the platform's own code, else what this app knows about it.
    private static int FailureCode(BuyOutcome outcome, BuyNote note) => StoreCodes.OfFailedPurchase(note.StoreCode ?? outcome switch
    {
        BuyOutcome.StoreUnreachable => StoreCodes.PurchaseUnreachable,
        BuyOutcome.NotForSale => StoreCodes.PurchaseNotForSale,
        _ => null,
    });

    private void ReportBuyAskFailed(string productId, StoreItem[] listed)
    {
        StoreItem? book = listed.FirstOrDefault(i => i.ProductId == productId) ?? listed.FirstOrDefault(i => i.Products.Contains(productId));
        PurchaseTrace.Line($"buy ask failed: product={productId} book={book?.Id ?? "none"}"); // the Debug-visible branch marker of the Buy-time ask that could not reach the store
        fallbacks.ReportBook(FallbackArea.Store, FallbackReason.BuyAskFailed, book?.Id);
    }

    private async Task<BuyOutcome> PlatformBuyAsync(string productId, bool withTrial, CancellationToken cancel)
    {
        using IDisposable guard = VisitGuard.Begin("purchase"); // Slice 774 part A: the store's own buying sheet is inside the visit guard, on every platform (every buy goes through here), with no time limit; it ends on every path
        return await platform.BuyAsync(productId, withTrial, cancel);
    }

    // Slice 455: counts the buy's outcome, then re-reads the store. Only a real new subscription on a store that names no offer (Windows) waits for the read before counting (it says whether the plan is a trial);
    // an "already owned" answer is the old subscription, so it is counted with the offer the card asked for and no extra read.
    private async Task CountAndReadAfterBuyAsync(OpenPurchase? open, string productId, StoreItem[] listed, BuyOutcome outcome, string askedOffer, BuyNote note, CancellationToken cancel)
    {
        string detail = BuyOutcomeDetail(outcome, note);
        if (detail == PurchaseDetail.Bought && note.Offer is null && SubscriptionProducts.Is(productId))
        {
            await ReadThenCountBoughtAsync(open, listed, askedOffer, note.Test ? PurchaseMark.Test : PurchaseMark.None, cancel);
            return;
        }

        string offer = note.Offer ?? askedOffer;
        if (detail == PurchaseDetail.Bought && !note.Test && CanAskWorkerIfTest)
        {
            await ReadThenCountAfterTestCheckAsync(open, productId, listed, offer, cancel);
            return;
        }

        int? code = detail == PurchaseDetail.Failed ? FailureCode(outcome, note) : null;
        Settle(open, OpenPurchases.ByAnswer, detail, offer, note.Test ? PurchaseMark.Test : PurchaseMark.None, code); // iOS: Apple's own sandbox marker came with the buy
        await ReadAsync(listed, restore: false, interactive: false, cancel, endsRunning: BuyCheck.NeedsRead(outcome, note.AlreadyOwned));
    }

    // Slice 502: Play's client has no test marker, so a real Android store asks the Worker (which asks Play: testPurchase / purchaseType 0) about the buy's purchase token.
    private bool CanAskWorkerIfTest => platform.StoreName == PurchaseProofs.AndroidStore && platform is not SwitchablePurchases { Override: not null };

    // Slice 523 (on Slice 502's one count): the Bought count is queued FIRST, as unverified, with a stable id; the check's answer then replaces that queued row in place (same id) in one queue save. The unlock never waits: the check runs
    // in the background. A run killed before this write counts nothing; killed after it, the queued unverified row flushes on the next run (beta dataset, never a sale); killed during the replace, the old row stays. A read cut short
    // (cancelled or threw) leaves the unverified row as the count (it has no proof to ask with).
    private async Task ReadThenCountAfterTestCheckAsync(OpenPurchase? open, string productId, StoreItem[] listed, string offer, CancellationToken cancel)
    {
        (SettleResult result, PurchaseCount? count) = Settle(open, OpenPurchases.ByAnswer, PurchaseDetail.Bought, offer, PurchaseMark.Unverified); // the open purchase's own id is the stable one
        PurchaseSnapshot after = await ReadAsync(listed, restore: false, interactive: false, cancel, endsRunning: true);
        if (result != SettleResult.AlreadySettled)
        {
            _ = Task.Run(() => CountBoughtAfterTestCheckAsync(productId, count, result == SettleResult.Queued, after));
        }
    }

    // Slice 502 decision 15: "a check that fails or times out records the count as unverified (also to dino_usage_beta), so an unknown never inflates sales". A failed ask is tried once more before that (review finding 3).
    private static readonly TimeSpan TestCheckRetryDelay = TimeSpan.FromSeconds(2);

    private async Task<bool?> AskWorkerIfTestAsync(string proofHeader)
    {
        TestCheckAsk ask = await _end.AskTestAsync(proofHeader, CancellationToken.None);
        if (ask.Test is not null || !ask.Retry)
        {
            return ask.Test; // an answer, or a refusal (404, 402, 403, 429) a second try cannot change
        }

        await Task.Delay(TestCheckRetryDelay);
        return (await _end.AskTestAsync(proofHeader, CancellationToken.None)).Test;
    }

    // Marks the queued buy once the Worker answered: a test buy is flagged test, a real buy loses its unverified flag, an answer that never came leaves it unverified. Runs after the sheet closed and the read; never throws.
    private async Task CountBoughtAfterTestCheckAsync(string productId, PurchaseCount? count, bool queued, PurchaseSnapshot after)
    {
        PurchaseMark mark = PurchaseMark.Unverified;
        try
        {
            string? proof = PurchaseProofs.HeaderValue(platform.StoreName, productId, after.Proofs);
            bool? test = proof is null ? null : await AskWorkerIfTestAsync(proof);
            mark = TestCheckAsk.MarkOf(test);
            PurchaseTrace.Line($"buy test check: {mark}"); // Slice 502: which branch ran, so a device check can tell a flagged buy from an unanswered one
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // no-fallback: the buy is still counted, as unverified (beta dataset), never as a sale; nothing the person sees changes
            PurchaseTrace.Line($"buy test check failed: {ex.GetType().Name}");
        }
        finally
        {
            ReplaceMarkOrReport(count, queued, mark); // the one count, replaced in place
        }
    }

    // The replace runs fire-and-forget, so a throw from the counter would go unobserved: report it instead (review finding 2). A replace that finds no queued row (already flushed as unverified) queues the answered count again
    // under the same id (review finding 1; the Worker dedupes by id and dataset), and is traced and reported, never silent.
    private void ReplaceMarkOrReport(PurchaseCount? count, bool queued, PurchaseMark mark)
    {
        try
        {
            _usage?.NoteMark(mark); // Slice 623: the answer marks the install even when the buy was never queued (counting off, sampled out)
            if (mark == PurchaseMark.Unverified || _usage is null || count?.Id is not { } id)
            {
                return;
            }

            // A buy that was never queued (counting off, sampled out) has no row to replace and is not queued now (review finding 1, 3).
            UsageReplace result = queued ? _usage.ReplaceMark(id, mark) : UsageReplace.NotQueued;
            if (TestCheckAsk.NeedsRequeue(mark, queued, result == UsageReplace.Replaced))
            {
                PurchaseTrace.Line($"buy count not replaced ({result}), queued again: {mark}");
                fallbacks.Report(FallbackArea.Store, FallbackReason.StoreFailed);
                if (!_usage.Record(count with { Mark = mark }))
                {
                    PurchaseTrace.Line($"buy count could not be queued again: {mark}"); // review finding 2: the answered sale reaches neither dataset
                    fallbacks.Report(FallbackArea.Store, FallbackReason.StoreFailed);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            PurchaseTrace.Line($"buy count failed: {ex.GetType().Name}");
            fallbacks.Report(FallbackArea.Store, FallbackReason.StoreFailed);
        }
    }

    // A read cut short by Cancel still counts the buy, with the offer the card asked for; the cancellation then goes on to the caller as it always did. `mark` is Apple's own sandbox marker (iOS) or none.
    private async Task ReadThenCountBoughtAsync(OpenPurchase? open, StoreItem[] listed, string askedOffer, PurchaseMark mark, CancellationToken cancel)
    {
        string offer = askedOffer;
        try
        {
            PurchaseSnapshot after = await ReadAsync(listed, restore: false, interactive: false, cancel, endsRunning: true);
            offer = PurchaseDetail.OfferAfterBuy(after.Subscription?.State, askedOffer);
        }
        finally
        {
            Settle(open, OpenPurchases.ByAnswer, PurchaseDetail.Bought, offer, mark);
        }
    }

    /// <summary>Opens the store's redeem screen; false when there is none.</summary>
    public async Task<bool> RedeemCodeAsync()
    {
        try
        {
            _ownership.RedeemOpening(); // Slice 754: an update the store reports from here on is the code being redeemed (iOS can say so while its sheet is still open)
            bool opened = await platform.RedeemCodeAsync();
            if (opened)
            {
                _ownership.NoteRedeemScreen(); // Slice 754: after the screen (iOS answers once its sheet is closed), so a read that ran beside it never counts as the answer about what was redeemed
                PurchaseTrace.Line("redeem screen opened: what the account owns is unread until the store answers again");
            }

            _usage?.Record(new PurchaseCount(PurchaseDetail.Code, opened ? PurchaseDetail.Started : PurchaseDetail.Failed)); // Slice 455: the store's redeem screen returns no result; iOS counts code.bought when a later read finds the redemption
            return opened;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Debug.WriteLine($"Dino Reader could not open the redeem screen: {ex.Message}");
            ReportFallback(FallbackArea.Store, FallbackReason.StoreFailed, StoreCallSite.Redeem);
            _usage?.Record(new PurchaseCount(PurchaseDetail.Code, PurchaseDetail.Failed));
            return false;
        }
    }

    /// <summary>Slice 455: counts that the buy offer for <paramref name="productId"/> (a plan card on the Store, or a paid book's buy prompt) was shown; the caller says it once per opening, never per redraw.</summary>
    public void RecordShown(string productId, IEnumerable<StoreItem> items, bool withTrial = false)
    {
        if (CountOf(productId, [.. items], PurchaseDetail.Shown, PurchaseDetail.OfferOf(withTrial)) is { } count)
        {
            _usage?.Record(count);
        }
    }

    // Slice 455: the closed outcome a Buy's answer counts as; a store that said "already owned" wins over the plain Bought it is mapped to.
    private static string BuyOutcomeDetail(BuyOutcome outcome, BuyNote note) => note.AlreadyOwned ? PurchaseDetail.AlreadyOwned : outcome switch
    {
        BuyOutcome.Bought => PurchaseDetail.Bought,
        BuyOutcome.Pending => PurchaseDetail.Pending,
        BuyOutcome.Cancelled => PurchaseDetail.Cancelled,
        _ => PurchaseDetail.Failed,
    };

    /// <summary>Slice 793: the store id of the book whose page the Dino Plus page was opened from (<see cref="BookAccess.PlanBookOf"/>), or null. The Store sets it at every opening of that page, the one place a plan is bought; a plan's counts carry it from the start of the buy to its end.</summary>
    public string? PlanBook { get; set; }

    // A book count names the store book (its package id) the product unlocks, and nothing else; a book the listing does not know is not counted (the Worker would drop a book count with no id).
    // Slice 793: a plan count names the book it was started from, if any.
    private PurchaseCount? CountOf(string productId, StoreItem[] listed, string outcome, string offer)
    {
        string what = PurchaseDetail.WhatOf(productId);
        if (what != PurchaseDetail.Book)
        {
            return new PurchaseCount(what, outcome, offer, PlanBook);
        }

        StoreItem? book = listed.FirstOrDefault(i => i.ProductId == productId) ?? listed.FirstOrDefault(i => i.Products.Contains(productId));
        return book is null ? null : new PurchaseCount(what, outcome, BookId: book.Id, Language: book.Language);
    }

    // Slice 455: classified from this press's own fresh read alone, never compared with the kept snapshot (the Store tab and launch have already refreshed it): restored when the read holds an owned paid book or an entitled subscription.
    private void RecordRestore(ReadResult read)
    {
        PurchaseSnapshot? fresh = read.Fresh;
        bool succeeded = Restored(read);
        bool anyBook = fresh is not null && fresh.Owned.Any(product => !SubscriptionProducts.Is(product));
        bool entitled = fresh?.Subscription is { } status && SubscriptionAccess.IsEntitled(status.State);
        _usage?.Record(new PurchaseCount(PurchaseDetail.Restore, PurchaseDetail.RestoreOutcome(succeeded, read.HadInternet, anyBook, entitled)));
    }

    // Slice 455: Apple's redeem sheet answers nothing, so an offer-code subscription is counted (code.bought) when a read finds it, once per subscription on this device. The first good read of this build only
    // notes the redemptions already there (a code redeemed long ago, or on another device or install, is not a purchase of today); a redemption is claimed only after its count was queued, so a count lost to
    // "counting off" or "no config yet" is tried again by the next read.
    private void RecordCodeRedemptions(PurchaseSnapshot read)
    {
        if (_usage is not { } usage || !read.Reachable || read.Incomplete) // an incomplete read (a transaction that did not verify was left out) would seed too few and later count the missing one as new
        {
            return;
        }

        if (!usage.HasCodeBaseline)
        {
            usage.SeedCodeBaseline(platform.CodeRedemptions);
            return;
        }

        foreach (string id in platform.CodeRedemptions.Where(id => !usage.IsCodeRedemptionClaimed(id)))
        {
            if (usage.Record(new PurchaseCount(PurchaseDetail.Code, PurchaseDetail.Bought)))
            {
                usage.ClaimCodeRedemption(id);
            }
        }
    }

    /// <summary>The Worker header for a book's files, or null when the book is not sold or no proof is held.</summary>
    public string? ProofHeader(bool paidBooksOn, StoreItem item) =>
        BookAccess.ProofHeader(paidBooksOn, item, Snapshot.Proofs, platform.StoreName);

    private void ListenForStoreUpdates()
    {
        if (Interlocked.Exchange(ref _listening, 1) == 0)
        {
            PurchaseUpdates.StoreChanged += OnStoreChanged;
            PurchaseUpdates.AcknowledgeFailed += OnAcknowledgeFailed;
            Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
            KickFinishing(now: false); // Slice 754 part D: a purchase kept from an earlier run is asked for again
            if (PurchaseUpdates.TakeMissed())
            {
                MarkStale(); // an update came before anyone listened: the read that follows must not be skipped as fresh
                OnStoreChanged(); // and the store is read again now, so a missed purchase shows without waiting for another listing
            }
        }
    }

    /// <summary>Stops listening to the static store updates, so a discarded instance is not kept alive and does not read the store twice.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _listening, 0) == 1)
        {
            PurchaseUpdates.StoreChanged -= OnStoreChanged;
            PurchaseUpdates.AcknowledgeFailed -= OnAcknowledgeFailed;
            Connectivity.Current.ConnectivityChanged -= OnConnectivityChanged;
        }

        _retry?.Dispose();
    }

    // Slice 721: a purchase Google was not told about is refunded after three days, so a refused acknowledge is counted with its code; the next store read asks again (every read acknowledges what is not yet).
    private void OnAcknowledgeFailed(int storeCode) => AcknowledgeFallback.Report(fallbacks, storeCode);

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
    {
        if (e.NetworkAccess == NetworkAccess.Internet)
        {
            TriggerRetry(force: _ledger.Missing); // Slice 647 part C2: the connection is back and a price is still missing: the full 2, 5, 15 s schedule runs again, whatever ended the last one
            KickFinishing(now: true);
        }
    }

    private void OnStoreChanged()
    {
        if (_ownership.NoteStoreUpdate())
        {
            PurchaseTrace.Line("store update after the redeem screen: read as a redeemed code"); // Slice 754: the Debug-visible branch marker
        }

        StoreItem[]? listed;
        lock (_listedLock)
        {
            listed = _lastListed;
        }

        if (listed is not null)
        {
            _ = ReadAfterStoreUpdateAsync(listed);
        }
    }

    private async Task ReadAfterStoreUpdateAsync(StoreItem[] listed)
    {
        try
        {
            await ReadAsync(listed, restore: false, interactive: false, CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // no-fallback: a failed background re-read keeps the last snapshot; the next refresh reports the store's problem
            PurchaseTrace.Line($"re-read after a store update failed: {ex.GetType().Name}");
        }
    }

    private async Task<PurchaseSnapshot> ReadAsync(IEnumerable<StoreItem> items, bool restore, bool interactive, CancellationToken cancel, bool subscriptionOnly = false, bool endsRunning = false) =>
        (await ReadCoreAsync(items, restore, interactive, cancel, subscriptionOnly, endsRunning)).Snapshot;

    // Slice 754: one ask of the platform store. When it answered without a price for the group's product and the platform did not ask the books' own products itself (Android and iOS do, before they read what is owned, so for them this asks
    // nothing more; the Debug fake store does not), they are asked here; only the prices of that second answer are used. Windows is not asked again: its one answer holds every add-on of the app already.
    private async Task<PurchaseSnapshot> AskStoreAsync(PriceAsk ask, bool restore, bool interactive, CancellationToken cancel)
    {
        PurchaseSnapshot first = restore ? await platform.RestoreAsync(ask, cancel) : await platform.RefreshAsync(ask, interactive, cancel);
        if (platform.StoreName == PurchaseProofs.WindowsStore || first.Restricted || !PricesAnswered(first))
        {
            return first;
        }

        bool retryOwn = false;
        PriceAnswer answer = await ask.CompleteAsync(new PriceAnswer(first.Prices, Currency: first.Currency), async own =>
        {
            PurchaseTrace.Line($"no price for the group's product: asking {own.Count} books' own products");
            PurchaseSnapshot second = await platform.RefreshAsync(own, interactive: false, cancel);
            retryOwn = second.Retryable;
            return new PriceAnswer(second.Prices, second.PricesFailed, second.StoreCode, second.Currency);
        });
        return first with { Prices = answer.Prices, PricesFailed = answer.Failed, StoreCode = answer.Failed ? answer.Code : first.StoreCode, Currency = answer.Currency, Retryable = first.Retryable || retryOwn };
    }

    private static bool PricesAnswered(PurchaseSnapshot read) => BookAccess.PricesAnswered(read.Reachable, read.PricesFailed, read.Prices);

    // Slice 754: the prices are in and the store is still busy with what the account owns: they show now, and the owned set stays as it was. Runs inside the read's gate; the end of the read does all the counting.
    // Every page that waits for prices goes on, whichever read this is.
    private void ShowPricesEarly(StoreReadGate<ReadResult>.Turn turn, PriceAnswer answer)
    {
        if (!_gate.IsRunning(turn))
        {
            return; // a purchase ended this read
        }

        PurchaseTrace.Line($"prices shown before the owned purchases answered: products={answer.Prices.Count}"); // the Debug-visible branch marker
        bool changed = NoteRead(HasInternet(), answer.Failed, answer.Code);
        _answered = true;
        changed |= KeepLivePrices(answer.Prices, answer.Currency, answer.TrialAvailable, answer.Details);
        _gate.TellPrices(turn);
        if (changed)
        {
            RaiseChanged();
        }
    }

    // The store's own prices of this session overlaid with an answer's; nothing about ownership changes. True when a card may show something else.
    private bool KeepLivePrices(IReadOnlyDictionary<string, string> prices, string? currency, bool? trialAvailable, IReadOnlyDictionary<string, BookPrice>? details = null)
    {
        IReadOnlyDictionary<string, BookPrice> detailsBefore = _liveDetails;
        _liveDetails = BookAccess.KeepDetails(_liveDetails, prices, details); // Slice 775 part A
        bool detailsChanged = !BookAccess.SameDetails(detailsBefore, _liveDetails); // offer, full price or currency alone still redraws the cards
        _live = BookAccess.KeepPrices(BookAccess.PreferOwnPrices(_live, prices, LastListed()), prices); // Slice 647: a failed or partial read never blanks a card; Slice 754: an earlier price of the group's product steps aside once this read priced its books one by one
        _liveCurrency = prices.Values.Any(BookAccess.HasPrice) && !string.IsNullOrWhiteSpace(currency) ? currency : _liveCurrency; // review 647bcd 4: a saved price in another currency is not shown beside these
        bool trialChanged = trialAvailable is not null && trialAvailable != _snapshot.TrialAvailable;
        _snapshot = _snapshot with { TrialAvailable = trialAvailable ?? _snapshot.TrialAvailable }; // a read that says nothing about the trial keeps the last answer, like the prices
        bool shownChanged = RebuildShownPrices(); // always run: it keeps the shown prices current
        return shownChanged || trialChanged || detailsChanged;
    }

    // Slice 455: what one read did, for the restore count: the kept snapshot, what the store answered this time (null when the read threw) and whether the device had internet for it.
    private sealed record ReadResult(PurchaseSnapshot Snapshot, PurchaseSnapshot? Fresh, bool HadInternet);

    // Slice 754: `endsRunning` is the read a purchase needs: it ends one still running instead of queueing behind it, so the wait after a purchase is this one read.
    private async Task<ReadResult> ReadCoreAsync(IEnumerable<StoreItem> items, bool restore, bool interactive, CancellationToken cancel, bool subscriptionOnly = false, bool endsRunning = false)
    {
        StoreItem[] listed = [.. items];
        if (!subscriptionOnly) // an empty listing is never remembered: the Store's first listing stays the first
        {
            lock (_listedLock)
            {
                _lastListed = listed;
            }
        }

        ListenForStoreUpdates();
        string[] products = BookAccess.PriceProductsOf(listed); // Slice 647a: one product per price group, plus the subscription's
        if (!interactive && !restore)
        {
            await PrepareQuietlyAsync(cancel); // Slice 460: the launch read's wait for the window sits outside the gate, so a Restore press is not queued behind it
        }

        return await _gate.RunAsync(turn => ReadInTurnAsync(turn, listed, products, restore, interactive, subscriptionOnly, cancel), endsRunning, cancel);
    }

    // Slice 754: false when a purchase ended this read before the store answered it: nothing of the answer is kept, counted or asked again (the read after the purchase does all of it).
    private bool KeepsAnswer(StoreReadGate<ReadResult>.Turn turn)
    {
        bool keeps = _gate.TryKeep(turn);
        if (!keeps)
        {
            PurchaseTrace.Line("a purchase ended this store read: its late answer is thrown away"); // the Debug-visible branch marker
        }

        return keeps;
    }

    private async Task<ReadResult> ReadInTurnAsync(StoreReadGate<ReadResult>.Turn turn, StoreItem[] listed, string[] products, bool restore, bool interactive, bool subscriptionOnly, CancellationToken cancel)
    {
        long asked = Stopwatch.GetTimestamp(); // Slice 754 E1: how long the store took, for the row of a failed read
        try
        {
            IReadOnlyList<OpenPurchase> askable = _openPurchases.Askable(platform.BuyStillOpen); // Slice 721: before the store is read, so a buy that only stops waiting during this read is left to the next one
            DateTimeOffset readStarted = _openPurchases.ReadStarting();
            var ask = new PriceAsk(listed, subscriptionOnly ? null : answer => ShowPricesEarly(turn, answer)); // Slice 754: the same products, plus what to do when the group's one has no price or the owned purchases are slow
            int ownershipStarted = _ownership.ReadStarting(); // Slice 754: before the store is asked, so an answer from before a redeemed code is known as old
            PurchaseSnapshot read = NormaliseSubscription(await AskStoreAsync(ask, restore, interactive, cancel));
            _storeAskMs = MillisecondsSince(asked);
            if (!KeepsAnswer(turn))
            {
                return new ReadResult(_snapshot, null, false); // nobody gets this: whoever waited has the other read's answer
            }

            bool hasInternet = HasInternet(); // read once per read: the only thing that says "store not reached"
            int tryNo = Retry.CountRead(ReadFailed(read));
            PriceProblem? problem = ReportReadProblems(listed, read, hasInternet, tryNo);
            _answered = true; // the first answer is in (a good one or not): a saved price may show from here, never before
            IReadOnlySet<string> ownedShownBefore = OwnedShown;
            IReadOnlySet<string> finishingBefore = Finishing;
            bool subscriptionChanged = KeepSubscription(read, hasInternet);
            bool snapshotChanged = !subscriptionOnly && Keep(read, hasInternet, ownershipStarted); // nothing listed: the read says nothing about books, so Owned and Prices stand
            if (!subscriptionOnly && read.Reachable)
            {
                _readProducts = products;
            }

            StoreAnswer answerBefore = Answer;
            bool shownChanged = false;
            bool noPrice = false;
            if (subscriptionOnly)
            {
                SendPriceProblem(_ledger.NoteSubscriptionOnly(problem)); // review 647bcd 3: a read of the subscription alone reports its store failure, once per change, as before the retry schedule
            }
            else
            {
                noPrice = NotePriceRead(listed, read, hasInternet, problem, out shownChanged); // Slice 647 part B, D: saved prices, the counts and what is still missing
            }

            RecordCodeRedemptions(read); // Slice 455
            SettleOpenPurchases(askable, readStarted, read, hasInternet); // Slice 721
            bool firstRead = NoteCompletedRead(read, subscriptionOnly, hasInternet); // Slice 666: before Changed, so the shelf the event rebuilds knows a read completed
            RecordBought(listed); // before Changed: the shelf the event rebuilds must see the book as bought, not as opened by the subscription
            Retry.Note(read.Retryable, failed: noPrice); // Slice 647a: after the records above (review 647bcd 6): its end hook raises Changed, and the shelf it rebuilds must see them. A failed read that is not worth asking again ends the schedule at once
            snapshotChanged |= shownChanged || answerBefore != Answer || !ownedShownBefore.SetEquals(OwnedShown) || !finishingBefore.SetEquals(Finishing); // the retry schedule starting or ending is a change of what a missing price means; Slice 754: so is a kept purchase the store now says is gone
            if (subscriptionChanged || snapshotChanged || firstRead)
            {
                RaiseChanged(); // the shelf locks or opens its subscription books
            }

            TellArrived(listed);
            StartEndCheck(read, hasInternet);
            return new ReadResult(_snapshot, read, hasInternet);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (!KeepsAnswer(turn))
            {
                return new ReadResult(_snapshot, null, false); // no-fallback: a purchase ended this read, and the read after it says how the store is
            }

            StoreAnswer answerBefore = Answer; // the one end for every read (slice design, 2026-12-19): the answer as it was before anything is recorded, then the outcome, then Retry.Note, then Changed once if the answer or the shown prices changed
            _readCompletedThisSession = false; // Slice 666: a failed read leaves nothing to stamp FromBefore from
            PurchaseTrace.Line($"could not read the store's purchases: {ex.GetType().Name} at {FirstFrame(ex)}"); // the Release log too: a throw here once hid a crash in the price query (Slice 358)
            ReportFallback(FallbackArea.Store, PurchaseCatches.ThrownReadReason(ex.HResult), StoreCallSite.Prices, MillisecondsSince(asked), Retry.CountRead(failed: true)); // Slice 460: a Store that says "not associated" (0x803F6107) has its own reason; anything else is "other" (store_failed)
            _answered = true;
            bool shownChanged = ShowSavedAfterFailure(listed); // Slice 647 part B: the read failed, so a saved price may show
            NoteThrownRead(listed, ex); // review 647bcd-check 1: a read that threw is a failure with a missing price, like any other outcome
            NoteRead(HasInternet(), pricesFailed: true, code: null); // the answer's inputs are recorded before Retry.Note, as on the good path (Keep)
            Retry.Note(PurchaseCatches.ThrownReadRetryable(ex.HResult), failed: true); // Slice 647a
            if (shownChanged || answerBefore != Answer) // not after Retry.Note started the schedule: "loading" is a change of the answer too (check2 finding 1)
            {
                RaiseChanged();
            }

            return new ReadResult(_snapshot, null, HasInternet());
        }
    }

    // Slice 754 part D: the purchases this read listed whose page went on without them; off the read's gate, because the download asks for a read itself. A plan has nothing to fetch: its cards are drawn again by Changed.
    private void TellArrived(StoreItem[] listed)
    {
        while (_arrived.TryDequeue(out string? product))
        {
            StoreItem? book = SubscriptionProducts.Is(product) ? null : BookOf(product, listed);
            TraceMarked($"purchase finished: product={product} book={book?.Id ?? "none"}");
            if (book is not null)
            {
                _ = BackgroundWork.Run(FallbackArea.Store, () => Task.Run(() => BoughtBookListed?.Invoke(this, book)), FallbackReason.StoreFailed);
            }
        }
    }

    private static StoreItem? BookOf(string product, StoreItem[] listed) => listed.FirstOrDefault(i => i.ProductId == product) ?? listed.FirstOrDefault(i => i.Products.Contains(product));

    // Review 2 #6: a platform wait that throws (not a Cancel) is reported like any failed read and the read goes on: the read's own platform call then answers for itself.
    private async Task PrepareQuietlyAsync(CancellationToken cancel)
    {
        try
        {
            await platform.PrepareAsync(cancel);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            PurchaseTrace.Line($"could not prepare the store's purchase read: {ex.GetType().Name} at {FirstFrame(ex)}");
            ReportFallback(FallbackArea.Store, PurchaseCatches.ThrownReadReason(ex.HResult), StoreCallSite.Owned);
        }
    }

    // Slice 384: the store's answer about the subscription is the one thing that says whether its products are owned: an answer that is not paid access takes them out of Owned and Proofs (so an old proof is never sent and the
    // state is never "owned"), whatever a platform left in; a read that gave no answer about it (Subscription null) changes nothing.
    private static PurchaseSnapshot NormaliseSubscription(PurchaseSnapshot read)
    {
        if (read.Subscription is not { } status || SubscriptionAccess.IsEntitled(status.State))
        {
            return read;
        }

        return read with
        {
            Owned = new HashSet<string>(read.Owned.Where(p => !SubscriptionProducts.Is(p))),
            Proofs = read.Proofs.Where(p => !SubscriptionProducts.Is(p.Key)).ToDictionary(p => p.Key, p => p.Value),
        };
    }

    // Replaces the kept record with the store's answer when this read answered about the subscription and the device has internet (Play Billing answers from its on-device cache offline), whether or not the bought books answered too
    // (Slice 754: Play answers the two separately); true when what the books depend on changed. Any other read keeps the record, its CheckedAt and its end date as they were, so the offline rule (Decision 6) can end the access.
    private bool KeepSubscription(PurchaseSnapshot read, bool hasInternet)
    {
        if (!hasInternet || read.Subscription is null)
        {
#if DEBUG
            Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Purchases] subscription kept (store not asked) state={subscription.Record?.State} grants={subscription.Grants}"); // the offline rule's branch: the kept record decides
#endif
            return false;
        }

        bool grantedBefore = subscription.Grants;
        (SubscriptionRecord? before, SubscriptionRecord? after) = subscription.Merge(new SubscriptionAnswer.DeviceRead(read.Subscription));
        bool changed = grantedBefore != subscription.Grants || before?.State != after?.State;
        PurchaseTrace.Line($"subscription {after?.State} ends={(after?.EndsAt is { } end ? end.ToString("yyyy-MM-dd") : "none")} grants={subscription.Grants} changed={changed}");
#if DEBUG
        Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Purchases] subscription state={after?.State} grants={subscription.Grants}");
#endif
        return changed;
    }

    // Slice 384 (review finding 2): after a read of the device's own store on iOS and Android, the Worker is asked for the subscription's real end date and state (Apple's all-statuses or Play's subscriptionsv2 answer) and
    // its answer replaces the device's estimate. It runs in the background and never holds the read, the shelf or any page. Not asked: Windows (its own end date), the Debug fake store, a read that did not reach the store,
    // no internet, or a store that says there is no subscription (no proof to send).
    private void StartEndCheck(PurchaseSnapshot read, bool hasInternet)
    {
        string? header = EndCheckHeader(read, hasInternet);
        if (header is null && SonosProofRenewal.ProofIsDead(reachable: read.Subscription is not null, hasInternet, read.Subscription))
        {
            Volatile.Write(ref _subscriptionProof, null); // Slice 439 (review 1, finding 8): a read that reached the store and found no entitled subscription (it lapsed) drops the proof, so the Link screen never sends a dead one
            SonosLinkedProof.NoteCurrent(null); // Slice 466 item 11: a renew still queued for the dropped proof is skipped
        }

        if (header is not null)
        {
            Volatile.Write(ref _subscriptionProof, header);
            SonosLinkedProof.NoteCurrent(header); // Slice 466 item 11: StartEndCheck runs inside _gate, so reads reach here in order; a renew queued for an older proof sees this newer one and is skipped
            _ = Task.Run(() => SonosLinkedProof.RenewObservedAsync(header)); // Slice 439: a linked Sonos home keeps the subscription proof the store gives now; nothing happens unless one is linked and it changed; a failure is traced, not lost
            long readNumber = subscription.Record?.ReadNumber ?? 0; // the device read this check belongs to: a later read makes its answer late
            _ = Task.Run(() => ApplyEndAsync(_end, header, readNumber));
        }
    }

    private string? EndCheckHeader(PurchaseSnapshot read, bool hasInternet)
    {
        bool realStore = platform.StoreName != PurchaseProofs.WindowsStore && platform is not SwitchablePurchases { Override: not null };
        if (!realStore || !hasInternet || read.Subscription is not { } status || !SubscriptionAccess.IsEntitled(status.State))
        {
            return null;
        }

        string? product = SubscriptionAccess.NewestProofProduct(read.Proofs.Keys, read.PurchasedAt); // the newest purchase's proof, never the older plan's
        return product is null ? null : $"{platform.StoreName}:{PurchaseProofs.ProductPart(platform.StoreName, product)}:{read.Proofs[product]}";
    }

    private async Task ApplyEndAsync(ISubscriptionEnd source, string header, long readNumber)
    {
        await _endGate.WaitAsync();
        long asked = Stopwatch.GetTimestamp();
        try
        {
            WorkerSubscription? answer = await source.AskAsync(header, CancellationToken.None);
            if (answer is null)
            {
                PurchaseTrace.Line("subscription end: no Worker answer, the kept record stands");
                if (HasInternet())
                {
                    fallbacks.ReportStore(FallbackArea.Store, FallbackReason.StoreUnreachable, new StoreCallFacts(StoreCallSource.OurServer, StoreCallSite.PlanEnd, ElapsedMs: MillisecondsSince(asked), Network: UsageCounter.NetworkKind())); // the Worker could not be asked though the device is online: the kept record decides
                }

                return;
            }

            if (KeepWorkerAnswer(answer, readNumber))
            {
                RaiseChanged(); // the shelf locks or opens its subscription books
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            PurchaseTrace.Line($"subscription end failed: {ex.GetType().Name}");
            fallbacks.ReportStore(FallbackArea.Store, FallbackReason.StoreFailed, new StoreCallFacts(StoreCallSource.OurServer, StoreCallSite.PlanEnd, ElapsedMs: MillisecondsSince(asked), Network: UsageCounter.NetworkKind()));
        }
        finally
        {
            _endGate.Release();
        }
    }

    // Writes the Worker's answer into the record (an unknown state, or an answer to an older device read, changes nothing); true when what the books depend on changed.
    private bool KeepWorkerAnswer(WorkerSubscription answer, long readNumber)
    {
        bool grantedBefore = subscription.Grants;
        (SubscriptionRecord? before, SubscriptionRecord? after) = subscription.Merge(new SubscriptionAnswer.Worker(readNumber, answer.State, answer.ExpiresAt, answer.Trial, answer.AutoRenew));
        PurchaseTrace.Line($"subscription from the Worker {after?.State} ends={(after?.EndsAt is { } end ? end.ToString("yyyy-MM-dd") : "none")} grants={subscription.Grants} renewoff={after?.AutoRenewOff}");
        return SubscriptionChangeRule.Differs(grantedBefore, subscription.Grants, before, after); // Slice 601: one Changed per real change (Core's rule, unit-tested)
    }

    // Slice 666 (Decision 177, item 4): a read of the books that reached the store and left nothing out (no unverified transaction) is the first the device can trust to say "not owned"; until one has completed, a sold shelf book with no record stays readable.
    private bool NoteCompletedRead(PurchaseSnapshot read, bool subscriptionOnly, bool hasInternet)
    {
        if (subscriptionOnly)
        {
            return false;
        }

        _readCompletedThisSession = BookAccess.IsCompleteRead(read.Reachable, read.Incomplete, hasInternet, plansAnswered: read.Subscription is not null); // Slice 666/667/754: describes the LATEST books read only; an unreachable, incomplete or offline one, or one silent about the plans, turns it off, so it cannot lock or stamp FromBefore
        if (KeptOwned.ShouldReplace(read.Reachable && !read.Incomplete, hasInternet)) // the kept set holds the bought books only, so it needs no answer about the plans
        {
            subscription.SaveKeptOwned(read.Owned); // Slice 667: a complete read with internet replaces the kept set (before the early return below), so a refund or another account follows the next one; offline the set stays as it was
            PurchaseTrace.Line($"kept owned saved books={subscription.KeptOwned.Count}"); // Slice 667: the Debug-visible branch marker
        }

        if (!_readCompletedThisSession || subscription.ReadCompleted)
        {
            return false;
        }

        subscription.MarkReadCompleted();
        PurchaseTrace.Line("first completed store read: sold shelf books with no record now lock unless bought"); // Slice 666: the Debug-visible branch marker
        return true;
    }

    // A listed book the account now owns by purchase (its own product, not the subscription) is bought for good: its record never goes back to "the subscription opened it".
    private void RecordBought(IReadOnlyCollection<StoreItem> items)
    {
        IReadOnlySet<string> owned = _snapshot.Owned; // the raw read: only books bought with their own product are upgraded, the subscription's products never count here
        subscription.UpgradeBought(items.Where(i => i.Sale == BookSale.Paid && BookAccess.BoughtProduct(i, owned) is not null).Select(i => i.Id));
    }

    // One line: the first stack frame (code location, no user data), else the exception message flattened.
    private static string FirstFrame(Exception ex)
    {
        string? frame = ex.StackTrace?.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim();
        string text = string.IsNullOrEmpty(frame) ? ex.Message : frame;
        string flat = text.ReplaceLineEndings(" ");
        return flat.Length > 200 ? flat[..200] : flat;
    }

    // A device with no internet is the calm "connect" case: no event for it (the store was not reached), whatever the platform answered.
    // Slice 647 part D: the price problem of this read is returned, not sent: it goes out only when the retry schedule ended with no price (OnPriceScheduleEnded). Null: no price problem (or no internet).
    private PriceProblem? ReportReadProblems(IReadOnlyCollection<StoreItem> items, PurchaseSnapshot read, bool hasInternet, int tryNo)
    {
        ReportOwnershipFailedOnce(read, hasInternet, tryNo);
        if (!read.Reachable && !PricesAnswered(read))
        {
            if (!hasInternet)
            {
                return null;
            }

            // The platform store could not be asked though the device is online (no Play, a refused setup): the last snapshot stays. Slice 460: a platform that knows why (Windows: no window yet, not associated) says so;
            // every other failed read, on Windows, Android and iOS alike, is "other" (store_failed), set here so the three platforms report the same way.
            string reason = StoreCodes.UnreachableReason(read.PricesFailed, StoreCauses.Reason(read.Failure ?? StoreCause.Other)); // Slice 565: Play refused setup with its own code (no account: 3): a billing_error carrying it, not store_failed
            int? code = reason == FallbackReason.BillingError ? read.StoreCode : null;
            return AtThisRead(new PriceProblem(reason, code, null, StoreCodes.ProblemKey(reason, 0, code)), tryNo);
        }

        if (read.Reachable)
        {
            ReportIncompleteOnce(read);
        }

        PriceProblem? problem = hasInternet ? PriceProblemOf(items, read) : null;
        if (problem is null && hasInternet && PricesAnswered(read))
        {
            ReportMissingGroupOnce(items, read);
        }

        if (read.Owned.Any(product => !read.Proofs.ContainsKey(product)))
        {
            ReportFallback(FallbackArea.Store, FallbackReason.StoreFailed, StoreCallSite.Owned); // an owned book has no proof to send (Windows: no Store ID key), so its files are not asked for until the next read
        }

        return problem is null ? null : AtThisRead(problem, tryNo);
    }

    // Slice 754 E1: a price problem goes out when the retry schedule ends, so it takes the facts of the read that found it with it.
    private PriceProblem AtThisRead(PriceProblem problem, int tryNo) => problem with { Call = StoreFacts(StoreCallSite.Prices, _storeAskMs, tryNo) };

    // Slice 754 E1: a read that did not get all it asked for: the next one is another try of the same job.
    private static bool ReadFailed(PurchaseSnapshot read) => read.Retryable || read.PricesFailed || !read.Reachable || read.Subscription is null;

    // Slice 754: the books' own products filled the cards, so nobody would hear that the group's product is gone from the store: the existing prices_missing row names the group, once per session.
    private void ReportMissingGroupOnce(IReadOnlyCollection<StoreItem> items, PurchaseSnapshot read)
    {
        if (_missingGroup.Take(items, read.Prices) is { } groups)
        {
            PurchaseTrace.Line($"price problem {FallbackReason.PricesMissing}: no price for the group's own product groups={groups}, its books' own prices show");
            fallbacks.ReportBook(FallbackArea.Store, FallbackReason.PricesMissing, groups);
        }
    }

    // Slice 754: the store did not say all of what the account owns (Play's bought-books or plans query timed out or failed): what was known is kept, the read is asked again, and it is one store fallback per change, not one per read.
    private void ReportOwnershipFailedOnce(PurchaseSnapshot read, bool hasInternet, int tryNo)
    {
        bool plansAnswered = read.Subscription is not null;
        bool failed = hasInternet && BookAccess.OwnershipFailed(read.Reachable, plansAnswered, PricesAnswered(read));
        if (failed && !_reportedOwnershipFailed)
        {
            PurchaseTrace.Line($"the store did not say all the account owns (books={read.Reachable} plans={plansAnswered}): the last known purchases are kept");
            ReportFallback(FallbackArea.Store, FallbackReason.StoreFailed, StoreCallSite.Owned, _storeAskMs, tryNo);
        }

        _reportedOwnershipFailed = failed || (_reportedOwnershipFailed && !(read.Reachable && plansAnswered)); // only a read that heard about both ends it
    }

    // Slice 390: a read in which the store could not verify one entitlement (it is left out, the verified ones are the whole read) is one store fallback per change, not one per read.
    private void ReportIncompleteOnce(PurchaseSnapshot read)
    {
        bool before = _reportedIncomplete;
        _reportedIncomplete = read.Incomplete;
        if (read.Incomplete && !before)
        {
            PurchaseTrace.Line("store read incomplete: an entitlement could not be verified and was left out");
            ReportFallback(FallbackArea.Store, FallbackReason.StoreFailed, StoreCallSite.Owned);
        }
    }

    // A failed price query is billing_error; sold books left with no priced product are prices_missing (counted per book, not per product, since a bundle alone may lack a price while every card shows Buy).
    // A device that forbids purchases (Restricted) is an answer, not a fault: no event. The event is sent once per change of the problem, not on every read; the Debug marker on every read.
    // Slice 647 part D: judged on the LIVE prices only (never a saved one): the store is what failed. Not sent here: see OnPriceScheduleEnded.
    private PriceProblem? PriceProblemOf(IReadOnlyCollection<StoreItem> items, PurchaseSnapshot read)
    {
        StoreItem[] soldAlone = BookAccess.SoldAlone(items); // Slice 793: a book only Dino Plus has never misses a price
        int sold = soldAlone.Length;
        IReadOnlyDictionary<string, string> prices = BookAccess.KeepPrices(_live, read.Prices); // the live prices of this session overlaid with this read
        StoreItem[] unpricedItems = read.PricesFailed || read.Restricted ? [] : [.. soldAlone.Where(i => BookAccess.PriceOf(i, prices) is null)];
        int unpriced = unpricedItems.Length;
        string? reason = read.PricesFailed ? FallbackReason.BillingError : (unpriced > 0 ? FallbackReason.PricesMissing : null);
#if DEBUG
        if (reason is not null)
        {
            Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(read.PricesFailed ? $"[Purchases] billing error prices code={read.StoreCode?.ToString() ?? "none"}" : $"[Purchases] prices missing count={unpriced} of={sold}");
        }
#endif
        if (reason is null)
        {
            return null;
        }

        string groups = reason == FallbackReason.PricesMissing ? PriceReport.GroupsOf(unpricedItems) : string.Empty;
        string ids = reason == FallbackReason.PricesMissing ? string.Join(",", unpricedItems.Select(i => i.Id)) : string.Empty; // Slice 590: which books, so a run can tell one unapproved product from a whole empty answer
        PurchaseTrace.Line($"price problem {reason}: unpriced_books={unpriced} sold_books={sold} groups={groups} unpriced={ids}");
        int? code = reason == FallbackReason.BillingError ? read.StoreCode : null; // Slice 565: a billing_error carries the store's own error number (the row's store code)
        string key = StoreCodes.ProblemKey(reason, unpriced, read.StoreCode) + groups; // Slice 565 review: a billing_error with another store code is a new problem, reported again
        return new PriceProblem(reason, code, groups.Length > 0 ? groups : null, key);
    }

    // Slice 647 part D: the retry schedule is over (the last try failed, or the failure is not worth asking again) and the prices are still missing: the one honest count goes out now, once per change of the problem,
    // and the page learns that "loading" has become "failed". A problem that was solved meanwhile (a later read priced everything) was cleared by NotePriceRead and sends nothing.
    private void OnPriceScheduleEnded()
    {
        PriceProblem? problem = _ledger.TakeAtEnd(HasInternet()); // judged now (review 647bcd 2): a paid book still without a live price, internet now, not sent already; the ledger's own lock, never _gate, so it is safe from inside a read
        PurchaseTrace.Line($"price schedule ended: problem={problem?.Reason ?? "none"}");
        SendPriceProblem(problem);
        RaiseChanged(); // Answer is no longer "loading": the store page shows its message
    }

    private void SendPriceProblem(PriceProblem? problem)
    {
        if (problem is null)
        {
            return;
        }

        // prices_missing: the price groups without a price end the detail; billing_error carries the store code; any other reason is a plain fallback
        fallbacks.ReportStore(FallbackArea.Store, problem.Reason, problem.Call ?? StoreFacts(StoreCallSite.Prices, null, null), problem.Code, problem.Groups);
    }

    // Slice 754 E1: a call to the platform's own store that failed, reported where it failed.
    private void ReportFallback(string area, string reason, string site, int? elapsedMs = null, int? tryNo = null) =>
        fallbacks.ReportStore(area, reason, StoreFacts(site, elapsedMs, tryNo));

    // What the count row needs to say whose fault it was, read at the failure: the time is the whole store read, the try is the retry's own count (none for a call nobody retries).
    private StoreCallFacts StoreFacts(string site, int? elapsedMs, int? tryNo) =>
        new(StoreCallSource.OfPlatform(platform.StoreName), site, Try: tryNo, ElapsedMs: elapsedMs, Network: UsageCounter.NetworkKind());

    private volatile int _storeAskMs; // the last finished store read; a report made after it is about it

    private static int MillisecondsSince(long asked) => StoreCallFacts.Milliseconds(Stopwatch.GetElapsedTime(asked));

    // Slice 754 E3: purchase_finishing. It only watches the ledger; what is being finished is decided there.
    private const string FinishingShownKey = "dino.purchase.finishing.shown";
    private FinishingCounts? _finishingCount;
    private FinishingCounts FinishingCount => LazyInitializer.EnsureInitialized(ref _finishingCount, () => new FinishingCounts(
        () => Preferences.Default.Get(FinishingShownKey, string.Empty),
        saved => Preferences.Default.Set(FinishingShownKey, saved),
        detail => _usage?.RecordPrice(DinoReader.Core.UsageEventName.PurchaseFinishing, detail)));

    private PriceMemory Saved => LazyInitializer.EnsureInitialized(ref _saved, _priceCache.Read)!;

    // Slice 647 part B: what a card shows: the store's own prices of this session, and for a product the store gave none for, a saved price younger than 24 hours; saved ones only once the first answer is in.
    // Slice 754: a saved price of the group's product steps aside once the store priced the group's books one by one.
    // Part D: where no payment can be taken no price shows, not even a saved one: it would bring back a Buy that can only fail.
    private IReadOnlyDictionary<string, string> ShownPrices()
    {
        if (NoPayments)
        {
            return NoPrices;
        }

        if (!_answered)
        {
            return _live;
        }

        return BookAccess.PreferOwnPrices(Saved.Show(_live, DateTimeOffset.UtcNow, _liveCurrency), _live, LastListed());
    }

    private static readonly IReadOnlyDictionary<string, string> NoPrices = new Dictionary<string, string>();

    private bool NoPayments => _paymentsBlocked || _snapshot.Restricted;

    private StoreItem[] LastListed()
    {
        lock (_listedLock)
        {
            return _lastListed ?? [];
        }
    }

    // True when the shown prices changed (a saved price now fills a product the read gave none for).
    private bool RebuildShownPrices()
    {
        IReadOnlyDictionary<string, string> shown = ShownPrices();
        if (_snapshot.Prices.OrderBy(p => p.Key).SequenceEqual(shown.OrderBy(p => p.Key)))
        {
            return false;
        }

        _snapshot = _snapshot with { Prices = shown };
        return true;
    }

    // The exception path of a read: no answer came, so a saved price may show; the counts see it as one more try.
    private bool ShowSavedAfterFailure(StoreItem[] listed)
    {
        bool changed = RebuildShownPrices();
        StoreItem[] paid = BookAccess.SoldAlone(listed);
        if (paid.Length > 0)
        {
            CountShown(paid, Interlocked.Increment(ref _readNumber));
        }

        return changed;
    }

    // Slice 647 part B and D, after every read of the books: saves a good live read, shows saved prices where the read gave none, keeps what is still missing, and sends prices_shown and prices_recovered once per session.
    // Returns true when a paid book still has no live price after this read (the schedule may then be over).
    private bool NotePriceRead(StoreItem[] listed, PurchaseSnapshot read, bool hasInternet, PriceProblem? problem, out bool shownChanged)
    {
        StoreItem[] paid = BookAccess.SoldAlone(listed);
        SaveLivePrices(read, hasInternet); // first (review 647bcd 4): a currency change drops the old saved prices, then the shown ones are rebuilt from what is left
        shownChanged = RebuildShownPrices();
        if (paid.Length == 0)
        {
            SendPriceProblem(_ledger.NoteNoPaidBooks(problem, hasInternet)); // review 647bcd 3: nothing to wait for, so a store failure goes out at once, once per change, as before the retry schedule
            return false;
        }

        int attempt = Interlocked.Increment(ref _readNumber);
        bool allLive = paid.All(i => BookAccess.PriceOf(i, _live) is not null);
        _ledger.NoteRead(problem, allLive, hasInternet);
        NoteFailureOrRecovery(problem, allLive, hasInternet);
        CountShown(paid, attempt);
        return !allLive;
    }

    // A read that threw gave no answer: through the same ledger entry as every other read, so Missing is true while the retries run (the network coming back forces the full schedule) and the first failure is noted for prices_recovered.
    private void NoteThrownRead(StoreItem[] listed, Exception ex)
    {
        StoreItem[] paid = BookAccess.SoldAlone(listed);
        if (paid.Length == 0)
        {
            return;
        }

        bool hasInternet = HasInternet();
        bool allLive = paid.All(i => BookAccess.PriceOf(i, _live) is not null);
        _ledger.NoteRead(null, allLive, hasInternet, threw: true);
        if (!allLive)
        {
            _report.NoteFailure(hasInternet ? StoreCauses.Reason(StoreCauses.OfStoreHResult(ex.HResult)) : FallbackReason.StoreNoNetwork, null);
        }
    }

    // prices_recovered needs a failure of the first kind a user could notice: only a read that left a paid book without a live price notes one (review 647bcd 1: a failed re-read with every price live is no failure).
    private void NoteFailureOrRecovery(PriceProblem? problem, bool allLive, bool hasInternet)
    {
        if (!allLive)
        {
            if (problem is not null)
            {
                _report.NoteFailure(problem.Reason, problem.Code);
            }
            else if (!hasInternet)
            {
                _report.NoteFailure(FallbackReason.StoreNoNetwork, null); // no connection at the start: a price that comes later is a recovery
            }

            return;
        }

        if (problem is null && hasInternet && _report.TakeRecovered() is { } recovered)
        {
            PurchaseTrace.Line($"prices recovered after a failure: {recovered}"); // the Debug-visible branch marker of the retry that worked
            _usage?.RecordPrice(DinoReader.Core.UsageEventName.PricesRecovered, recovered);
        }
    }

    // prices_shown: the first time a paid book has a price to show in the session, live or saved.
    private void CountShown(StoreItem[] paid, int attempt)
    {
        IReadOnlyDictionary<string, string> shown = _snapshot.Prices;
        if (!paid.Any(i => BookAccess.PriceOf(i, shown) is not null))
        {
            return;
        }

        bool live = paid.Any(i => BookAccess.PriceOf(i, _live) is not null);
        if (_report.TakeShown(live, attempt) is { } detail)
        {
            PurchaseTrace.Line($"prices shown: {detail}"); // Slice 647 part D: which kind and which try showed the first price
            _usage?.RecordPrice(DinoReader.Core.UsageEventName.PricesShown, detail);
        }
    }

    // Slice 647 part B: a good live read (the store answered with no error and gave its currency) replaces the saved prices; a read without a currency, or in another currency than the saved ones, is handled by PriceMemory.
    private void SaveLivePrices(PurchaseSnapshot read, bool hasInternet)
    {
        if (!hasInternet || !PricesAnswered(read) || read.Restricted)
        {
            return;
        }

        PriceMemory current = Saved;
        PriceMemory next = current.Save(read.Prices, read.Currency, DateTimeOffset.UtcNow);
        if (ReferenceEquals(next, current))
        {
            return;
        }

        _saved = next;
        PurchaseTrace.Line($"prices saved: products={next.Entries.Count}");
        _priceCache.Write(next); // a file of a few hundred bytes, written once per changed read; it never throws (the cache traces its own failure)
    }

    // The device's internet is the one thing that decides "store not reached" (MAUI Connectivity: only NetworkAccess.Internet counts), the same on every platform.
    private bool HasInternet()
    {
#if DINO_TEST_BOOKS
        if (platform is SwitchablePurchases { Override: Testing.FakePurchases { Offline: true } })
        {
            return false; // the Debug fake's offline flag stands for a phone with no internet, so the "not reached" rule is the one under test
        }

        if (platform is SwitchablePurchases { Override: Testing.FakePurchases { ReachedWithoutNetwork: true } })
        {
            return true; // the Windows test machine has no network: the pretend store answers anyway
        }
#endif
        return Connectivity.Current.NetworkAccess == NetworkAccess.Internet;
    }

    // Records how the latest read went; true when the answer changed (so the cards must be planned again).
    // Slice 754 part D: `code` is the failed price query's own code; with it Google Play may say that no payment can be taken here.
    private bool NoteRead(bool hasInternet, bool pricesFailed, int? code)
    {
        StoreAnswer before = Answer;
        bool blocked = PaymentsBlock.After(_paymentsBlocked, StoreName, hasInternet, answered: !pricesFailed, code);
        if (blocked != _paymentsBlocked)
        {
            TraceMarked($"payments blocked={blocked} code={code}"); // its count (payments_blocked) is made where the text is on screen: UsageCounter.RecordPaymentsBlocked
        }

        _paymentsBlocked = blocked;
        _hasInternet = hasInternet;
        _lastPricesFailed = pricesFailed;
        return before != Answer;
    }

    // A read the platform could not make keeps what was known; any other read replaces what is owned and pending even with no internet (a purchase made elsewhere still shows), and its prices
    // overlay the last known ones (a price query that failed or timed out while the purchases query worked must not blank every card). Slice 754: the bought books and the plans answer on their own, so each half that answered is taken.
    // True when the snapshot changed (the caller raises Changed once, after the unlock records are brought up to date).
    private bool Keep(PurchaseSnapshot read, bool hasInternet, int ownershipStarted)
    {
        bool flipped = NoteRead(hasInternet, !PricesAnswered(read), read.StoreCode);
        PurchaseSnapshot before = _snapshot;
        if (read.Reachable || PricesAnswered(read))
        {
            KeepLivePrices(read.Prices, read.Currency, read.TrialAvailable, read.Details); // the prices count also when nothing was said about what is owned
        }

        bool plansAnswered = read.Subscription is not null;
        if (read.Reachable || plansAnswered)
        {
            _snapshot = MergeOwned(before, read, plansAnswered) with { Prices = _snapshot.Prices, TrialAvailable = _snapshot.TrialAvailable };
#if DEBUG
            Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Purchases] snapshot owned={_snapshot.Owned.Count} pending={_snapshot.Pending.Count} prices={read.Prices.Count(p => !SubscriptionProducts.Is(p.Key))}"); // the books' prices only: the paid-books flow counts them (Slice 346), the plans are the subscription flow's (Slice 384)
#endif
        }

        if (read.Reachable && plansAnswered)
        {
            Interlocked.Exchange(ref _readAt, Stopwatch.GetTimestamp()); // half an answer is not fresh: the next listing asks again
        }

        NoteOwnership(read, hasInternet, ownershipStarted); // after the snapshot: a Buy that waits for it decides from what is in it
        PurchaseSnapshot after = _snapshot;
        return flipped || before.TrialAvailable != after.TrialAvailable || before.PricesFailed != after.PricesFailed || before.Restricted != after.Restricted || !before.Owned.SetEquals(after.Owned) || !before.Pending.SetEquals(after.Pending) || !before.Prices.OrderBy(p => p.Key).SequenceEqual(after.Prices.OrderBy(p => p.Key));
    }

    // The read's answer over what was known, the silent half kept (BookAccess.MergeAnswered). When only the plans answered, everything else about the last read stands.
    private static PurchaseSnapshot MergeOwned(PurchaseSnapshot before, PurchaseSnapshot read, bool plansAnswered) => (read.Reachable ? read : before with { Subscription = read.Subscription }) with
    {
        Owned = BookAccess.MergeAnswered(before.Owned, read.Owned, read.Reachable, plansAnswered),
        Pending = BookAccess.MergeAnswered(before.Pending, read.Pending, read.Reachable, plansAnswered),
        Proofs = BookAccess.MergeAnswered(before.Proofs, read.Proofs, read.Reachable, plansAnswered),
        PurchasedAt = read.PurchasedAt is { } times && before.PurchasedAt is { } timesBefore ? BookAccess.MergeAnswered(timesBefore, times, read.Reachable, plansAnswered) : read.PurchasedAt ?? before.PurchasedAt,
    };

    // Slice 754: iOS says "unknown" for an account with no subscription transaction; while the kept record still grants that is no answer about the plans (SubscriptionAccess.Merge keeps the record too), so its books stay included.
    private void NoteOwnership(PurchaseSnapshot read, bool hasInternet, int ownershipStarted)
    {
        bool plansKnown = read.Subscription is { } status && (status.State != SubscriptionState.Unknown || !subscription.Grants);
        var listed = new ListedPurchases(read.Owned, read.Pending, Complete: !read.Incomplete);
        IReadOnlySet<string> finishingBefore = Finishing;
        foreach (string product in _ownership.Note(read.Reachable, plansKnown, hasInternet, ownershipStarted, listed))
        {
            _arrived.Enqueue(product);
        }

        FinishingCount.Read(finishingBefore, Finishing, listed);
    }
}

/// <summary>What the app sells right now: the remote switch and the store's proofs, the one place StoreClient, the updater and the pages ask (Slice 346).</summary>
public sealed class BookSales(AppConfigClient config, BookPurchases purchases, IServiceProvider? services = null)
{
    /// <summary>Slice 773: the host's services, for the kept-free count (<see cref="BookSalesKept"/>).</summary>
    public IServiceProvider? Services => services;

    // Slice 666: the listing that says whether a shelf book is sold (the live one, else the last good one kept offline). Looked up when asked: StoreClient itself asks BookSales, so it cannot be a constructor argument.
    private Func<string, StoreItem?>? _listing;

    /// <summary>Slice 666: sets how a shelf book's listing entry is found (a test, or the host); by default <see cref="StoreClient.ListedItem"/>.</summary>
    public Func<string, StoreItem?> Listing
    {
        get => _listing ??= id => services?.GetService(typeof(StoreClient)) is StoreClient store ? store.ListedItem(id) : null;
        set => _listing = value;
    }

#if DINO_TEST_BOOKS
    /// <summary>Only the Debug <c>fake-purchases</c> hook sets this (and the Windows VM test package); a Store build never has it.</summary>
    public bool? ForcedEnabled { get; set; }

    /// <summary>True only while the remote config says <c>paidBooks.enabled</c> is true; off means every book is free and no price, Buy or Restore shows.</summary>
    public bool Enabled => ForcedEnabled ?? config.Current.PaidBooksEnabled;
#else
    /// <summary>True only while the remote config says <c>paidBooks.enabled</c> is true; off means every book is free and no price, Buy or Restore shows.</summary>
    public bool Enabled => config.Current.PaidBooksEnabled;
#endif

    public BookPurchases Purchases => purchases;

    /// <summary>The ONE gate for every behaviour added by the paid-books work (settle wait, refusal codes, purchase reads, unlisted-book reports, the backup format): true only when the switch is known AND on, so off or unknown can only take the path of before the switch existed.</summary>
    public bool SwitchKnownOn => ConfigKnown && Enabled;

    /// <summary>Raised on the main thread when a fetch brought a different remote config (so the switch may have changed).</summary>
    public event EventHandler? ConfigChanged
    {
        add => config.Changed += value;
        remove => config.Changed -= value;
    }

#if DINO_TEST_BOOKS
    /// <summary>True once the switch is known: a real config is held (fetched, or a kept copy), or the Debug hook forced it.</summary>
    public bool ConfigKnown => ForcedEnabled is not null || config.HasCopy;
#else
    /// <summary>True once the switch is known: a real config is held (fetched, or a kept copy).</summary>
    public bool ConfigKnown => config.HasCopy;
#endif

    /// <summary>The value the first-run picker and a restore decide with: the switch once it is known, else "sold", so only books whose listing says free are offered or fetched (Slice 346).</summary>
    public bool EnabledForOffer => BookAccess.AssumeSold(ConfigKnown, Enabled);

    private static readonly TimeSpan TabRefreshGap = TimeSpan.FromMinutes(10);
    private int _launchRefreshStarted;
    private long _lastTabRefreshTicks;

    /// <summary>Starts one quiet background read of the remote config per app launch, and only while no copy is held yet; returns at once and never throws. The launch fetch already runs in the app start, so this only covers a launch whose start-up fetch found no network. No user-facing path waits for it: they use the last known value (default off), and the app's Changed event tells the pages when a fetch brings a different one.</summary>
    public void RefreshConfigInBackground()
    {
        if (!ConfigKnown && Interlocked.Exchange(ref _launchRefreshStarted, 1) == 0)
        {
            StartQuietRefresh();
        }
    }

    /// <summary>Slice 647a: the network is back or the list arrived while the switch is unknown: fetches it now, past the back-off of an offline failure. A known switch is left alone.</summary>
    public Task RefreshUnknownConfigAsync() => ConfigKnown ? Task.CompletedTask : config.RefreshNowAsync();

    /// <summary>The grown-ups Store tab opened: one quiet background read, at most once per 10 minutes.</summary>
    public void RefreshConfigOnStoreTab()
    {
        long now = Environment.TickCount64;
        long last = Interlocked.Read(ref _lastTabRefreshTicks);
        bool due = last == 0 || now - last >= (long)TabRefreshGap.TotalMilliseconds;
        if (due && Interlocked.CompareExchange(ref _lastTabRefreshTicks, Math.Max(now, 1), last) == last)
        {
            StartQuietRefresh();
        }
    }

    // Offline or failing: the last known value stays and no fallback event is reported for this read (the launch fetch reports as before).
    private void StartQuietRefresh()
    {
        // no-fallback: an offline or failed background read keeps the last known switch silently; the launch fetch reports its own failure
        _ = config.RefreshAsync(CancellationToken.None, reportFallback: false);
    }

    /// <summary>The purchase proof header for a book's files, or null when none is needed or held.</summary>
    public string? ProofHeader(StoreItem item) => purchases.ProofHeader(SwitchKnownOn, item);

    /// <summary>The card plan for a listed book from the current snapshot.</summary>
    public StoreCardPlan PlanFor(StoreItem item, bool onShelf)
    {
        PurchaseSnapshot snapshot = purchases.Snapshot;
        string? price = BookAccess.PriceOf(item, snapshot.Prices);
        if (this.IsKept(item.Id, onShelf))
        {
            return BookAccess.Plan(false, item, onShelf, purchases.OwnedShown, snapshot.Pending, price); // Slice 773: a kept free book is never offered for sale
        }

        return BookAccess.Plan(SwitchKnownOn, item, onShelf, purchases.OwnedShown, snapshot.Pending, price, purchases.Answer, lapsed: IsLocked(item.Id), finishing: IsFinishing(item), detail: BookAccess.DetailOf(item, purchases.LiveDetails), priceRead: purchases.PriceReadEnded);
    }

    /// <summary>Slice 754 part D: the book, or a plan that includes it, was just bought and the store has not listed it yet.</summary>
    public bool IsFinishing(StoreItem item) => BookAccess.IsFinishing(item, purchases.Finishing);

    /// <summary>Slice 647 part C: what the Store page says about the prices as a whole (nothing, "checking prices", or the failure message with Try again), from the plans of the listed books.</summary>
    public PriceNotice NoticeOf(IEnumerable<StoreItem> items, HashSet<string> onShelf) =>
        BookAccess.NoticeOf([.. items.Select(item => PlanFor(item, onShelf.Contains(item.Id)))], purchases.Answer);

    /// <summary>Slice 647 part C: the store page's Try again for prices: reads now and runs the whole 2, 5, 15 s schedule again.</summary>
    public void RetryPricesNow() => purchases.RetryPricesNow();

    /// <summary>Slice 384: true while the subscription opens paid books.</summary>
    public bool SubscriptionActive => purchases.SubscriptionActive;

    /// <summary>Slice 397 (mock SB3, SB4): a sold book the running subscription (in its trial, paying or in grace) opens; its row shows the "Included" tag.</summary>
    public bool IsIncluded(StoreItem item) => BookAccess.IsSold(SwitchKnownOn, item) && purchases.SubscriptionActive;

    /// <summary>Slice 384: whether the book on the shelf may be opened; only a book the subscription alone opened can be locked, and only once the subscription has ended (greyed for parents, hidden from the child).</summary>
    public ShelfAccess ShelfAccessOf(string bookId)
    {
        StoreItem? item = SwitchKnownOn ? Listing(bookId) : null; // Slice 666: no listing (an imported or own book) or a free one is never locked
        bool sold = item is not null && BookAccess.IsSold(true, item);
        bool boughtNow = sold && BookAccess.BoughtProduct(item!, purchases.OwnedKnown) is not null; // Slice 667: the live set with the kept one
        return BookAccess.ShelfAccessOf(SwitchKnownOn, sold, purchases.Subscription.UnlockOf(bookId), boughtNow, purchases.SubscriptionActive, purchases.Subscription.ReadCompleted, kept: this.IsKept(bookId, onShelf: true)); // Slice 773
    }

    /// <summary>Slice 666: the book is locked for either reason (subscription ended, or sold and not bought): greyed for parents, hidden from the child, never opened.</summary>
    public bool IsLocked(string bookId) => ShelfAccessOf(bookId) != ShelfAccess.Readable;

    /// <summary>The book is locked because the subscription that opened it ended (its words say so); a never-subscribed locked book is <see cref="ShelfAccess.LockedUnbought"/>.</summary>
    public bool IsLapsed(string bookId) => ShelfAccessOf(bookId) == ShelfAccess.LockedByLapse;

    /// <summary>How many downloaded books the lapsed subscription has locked, from the device's own unlock records (not the store listing, which can miss a book that left it).</summary>
    public int LapsedCount() => purchases.Subscription.SubscriptionOpenedBooks().Count(IsLapsed);

    /// <summary>Whether a story on the shelf is locked (Slice 666: for either reason): the unlock records are kept under the store item's id, which a store book carries as its <see cref="Story.SourceId"/> (its own <see cref="Story.Id"/> is new at every import); a story with no source is never locked.</summary>
    public bool IsLocked(Story story) => story.SourceId is { } sourceId && IsLocked(sourceId);

    /// <summary>Slice 666: the story is locked and never had a subscription open it, so a button or banner must not say "subscribe again".</summary>
    public bool IsUnbought(Story story) => story.SourceId is { } sourceId && ShelfAccessOf(sourceId) == ShelfAccess.LockedUnbought;

    /// <summary>
    /// Slice 666 (Decision 177, item 4): after a store read (and whenever the shelf is built) stamps the sold books that are on the shelf: a book the account owns by its own product becomes <c>Bought</c>, and once a read has completed
    /// a sold book with no record becomes <c>FromBefore</c>. Only books actually on the shelf; returns how many records changed.
    /// </summary>
    public int StampShelf(IEnumerable<Story> shelf)
    {
        if (!SwitchKnownOn)
        {
            return 0;
        }

        IReadOnlySet<string> owned = purchases.OwnedKnown; // Slice 667: the live set with the kept one
        var sold = new List<string>();
        var bought = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string id in shelf.Select(story => story.SourceId).OfType<string>())
        {
            if (Listing(id) is { } item && BookAccess.IsSold(true, item))
            {
                sold.Add(id);
                if (BookAccess.BoughtProduct(item, owned) is not null)
                {
                    bought.Add(id);
                }
            }
        }

        int changed = purchases.Subscription.StampShelf(sold, bought, purchases.ReadCompletedThisSession);
        this.CountKeptOnShelf(sold); // Slice 773
        PurchaseTrace.Line($"shelf stamped sold={sold.Count} bought={bought.Count} changed={changed}"); // Slice 666: the Debug-visible branch marker
        return changed;
    }

    /// <summary>Forgets what opened a removed book, so a later download of it is recorded afresh.</summary>
    public void ForgetBook(Story story)
    {
        if (story.SourceId is { } sourceId)
        {
            this.ForgetOrKeep(sourceId); // Slice 773: a kept free book keeps its record
        }
    }

    /// <summary>Slice 384: written once when a book finishes downloading: what opened it (free, bought, the subscription, or already on the device).</summary>
    public void RecordDownload(StoreItem item) =>
        purchases.Subscription.RecordUnlock(item.Id, BookAccess.UnlockAtDownload(SwitchKnownOn, item, purchases.Snapshot.Owned));

    public bool MayUpdate(StoreItem item, bool onShelf = true) => BookAccess.MayUpdate(SwitchKnownOn, item, purchases.Snapshot.Owned, kept: this.IsKept(item.Id, onShelf)); // Slice 773: a Free record, or a copy on the shelf with no record
}
