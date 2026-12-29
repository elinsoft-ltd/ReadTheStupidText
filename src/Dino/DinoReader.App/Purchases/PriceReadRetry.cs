using DinoReader.Core;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>
/// Slice 647a: the one retry schedule for a failed price read, on every platform: 2, 5 and 15 s, then again when <see cref="Trigger"/> says the network is back or the app came to the front.
/// The platform says whether its failure is worth asking again (<c>PurchaseSnapshot.Retryable</c>); every read, retried or not, is told to <see cref="Note"/>. Pure, so it is tested on any OS.
/// Slice 647 part D: <paramref name="ended"/> is called when the schedule is over with no price: the last try of 2, 5 and 15 s failed, or a failed read was one the platform says is not worth asking again (BILLING_UNAVAILABLE), so the owner can send the one honest count and show the failure message.
/// </summary>
public sealed class PriceReadRetry(Func<Task> read, Action<string>? trace = null, Func<TimeSpan, CancellationToken, Task>? wait = null, Action? ended = null) : IDisposable
{
    public static readonly IReadOnlyList<TimeSpan> Delays = [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)];

    // Play's BillingResponseCode values that are worth asking again (Google: transient errors). BILLING_UNAVAILABLE (3) is not one.
    private const int PlayServiceDisconnected = -1;
    private const int PlayServiceUnavailable = 2;
    private const int PlayError = 6;
    private const int PlayNetworkError = 12;

    private readonly Func<TimeSpan, CancellationToken, Task> _wait = wait ?? Task.Delay;
    private readonly object _lock = new();
    private CancellationTokenSource? _running;
    private bool _wanted;
    private int _failedReads; // the reads that failed since the last good one
    private Task _schedule = Task.CompletedTask;

    /// <summary>The schedule that is running (or the last one), so a test can wait for it to end.</summary>
    public Task Schedule
    {
        get
        {
            lock (_lock)
            {
                return _schedule;
            }
        }
    }

    /// <summary>True for a Play answer (as <see cref="StoreCodes.OfPlay"/> numbers it; <see cref="StoreCodes.None"/> is a setup or details timeout) that may succeed on another try.</summary>
    public static bool RetriesPlay(int wireCode) =>
        wireCode == StoreCodes.None || wireCode == StoreCodes.OfPlay(PlayServiceDisconnected) || wireCode is PlayServiceUnavailable or PlayError or PlayNetworkError;

    /// <summary>A Play read is asked again when the price query or the ownership query failed for a reason that may pass; a null code means that query succeeded.</summary>
    public static bool RetriesPlayRead(int? priceFailure, int? ownershipFailure) =>
        (priceFailure is { } price && RetriesPlay(price)) || (ownershipFailure is { } ownership && RetriesPlay(ownership));

    /// <summary>True for a Windows Store HRESULT that may succeed on another try: any error except "not associated with the Store".</summary>
    public static bool RetriesWindows(int hresult) => hresult != 0 && StoreCauses.OfStoreHResult(hresult) != StoreCause.NotAssociated;

    /// <summary>True while a schedule is waiting or asking: the prices are still being asked for on the quiet schedule.</summary>
    public bool IsRunning
    {
        get
        {
            lock (_lock)
            {
                return _running is not null;
            }
        }
    }

    /// <summary>
    /// Slice 754 E1: counts a finished read and says which try of the failing job it was, 1 for the first. A good read ends the job, so the next one is 1 again. Told before anything is reported about the read.
    /// </summary>
    public int CountRead(bool failed)
    {
        lock (_lock)
        {
            int tried = _failedReads + 1;
            _failedReads = failed ? tried : 0;
            return tried;
        }
    }

    /// <summary>
    /// How the latest read went: a failure worth retrying starts the schedule (when none runs), anything else ends it. <paramref name="failed"/> says the read ended with no price: then a read that is not worth asking again
    /// (<paramref name="retryable"/> false) is also the end of the schedule, and <c>ended</c> is told at once (Slice 647 part D).
    /// </summary>
    public void Note(bool retryable, bool failed = false)
    {
        bool over;
        lock (_lock)
        {
            _wanted = retryable;
            over = failed && !retryable;
            if (!retryable)
            {
                Stop();
            }
            else if (_running is null)
            {
                Start(readNow: false);
            }
        }

        if (over)
        {
            trace?.Invoke("price retry: not worth asking again, schedule over");
            TellEnded();
        }
    }

    /// <summary>The network came back or the app came to the front: when the last read still wants a retry (or <paramref name="force"/>: prices are still missing), reads at once and starts the schedule again.</summary>
    public bool Trigger(bool force = false)
    {
        lock (_lock)
        {
            if (!_wanted && !force)
            {
                return false;
            }

            _wanted = true;
            trace?.Invoke("price retry: triggered, asking now");
            Stop();
            Start(readNow: true);
            return true;
        }
    }

    private void TellEnded()
    {
        try
        {
            ended?.Invoke();
        }
        catch (Exception ex)
        {
            // no-fallback: the owner reports its own problems; a throw from its end hook only ends this call
            trace?.Invoke($"price retry: end hook threw {ex.GetType().Name}");
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _wanted = false;
            Stop();
        }
    }

    private void Stop()
    {
        _running?.Cancel();
        _running = null;
    }

    private void Start(bool readNow)
    {
        var run = new CancellationTokenSource();
        _running = run;
        CancellationToken cancel = run.Token;
        _schedule = Task.Run(() => RunAsync(run, readNow, cancel), CancellationToken.None);
    }

    private async Task RunAsync(CancellationTokenSource run, bool readNow, CancellationToken cancel)
    {
        bool usedUp = false;
        try
        {
            await AskOnScheduleAsync(readNow, cancel);
            usedUp = true;
            trace?.Invoke("price retry: schedule used up, waiting for the network or the app to come back");
        }
        catch (OperationCanceledException)
        {
            // no-fallback: the schedule was ended (a read succeeded, or a new schedule replaced it)
        }
        catch (Exception ex)
        {
            // no-fallback: the read reports its own store problems; a throw here only ends this schedule
            trace?.Invoke($"price retry: ended by {ex.GetType().Name}");
        }
        finally
        {
            EndRun(run, usedUp);
        }
    }

    private async Task AskOnScheduleAsync(bool readNow, CancellationToken cancel)
    {
        if (readNow)
        {
            await read();
        }

        foreach (TimeSpan delay in Delays)
        {
            await _wait(delay, cancel);
            cancel.ThrowIfCancellationRequested();
            trace?.Invoke($"price retry: asking again after {delay.TotalSeconds:0} s");
            await read();
            cancel.ThrowIfCancellationRequested();
        }
    }

    // Only the current schedule that ran to its end tells the owner that no price came.
    private void EndRun(CancellationTokenSource run, bool usedUp)
    {
        bool over = false;
        lock (_lock)
        {
            if (ReferenceEquals(_running, run))
            {
                _running = null;
                over = usedUp;
            }
        }

        if (over)
        {
            TellEnded();
        }
    }
}

/// <summary>Slice 648c (check2 finding 1): a trigger from the app coming to the front or the network coming back starts the schedule, so what a missing price means turns into "loading" without any read having ended; the page must hear it.</summary>
public static class PriceRetryTrigger
{
    /// <summary>Triggers the retry and calls <paramref name="changed"/> once, after the retry's lock is released, only when it started a schedule and the answer really is a different one than before the call.</summary>
    public static bool TriggerAndTell(PriceReadRetry retry, bool force, Func<StoreAnswer> answer, Action changed)
    {
        StoreAnswer before = answer();
        if (!retry.Trigger(force) || answer() == before)
        {
            return false;
        }

        changed();
        return true;
    }
}

/// <summary>
/// Slice 633 item 14 (Slice 647 parts B to D): which outcome each exception caught in <c>BookPurchases</c> leads to, decided apart from the catch blocks so a test can reach it.
/// A Buy that threw is a plain failure with a code that says it threw (Windows: the HRESULT's own code); a price read that threw is worth asking again unless the Store says the app is not associated with it.
/// </summary>
public static class PurchaseCatches
{
    /// <summary>The outcome the page is told when the platform's Buy threw (a cancel is not this: it is rethrown).</summary>
    public const BuyOutcome BuyThrew = BuyOutcome.Failed;

    /// <summary>The store code of a Buy that threw: Windows keeps the exception's HRESULT, every other store a fixed "threw" code.</summary>
    public static int BuyThrownCode(string? store, int hresult) =>
        StoreCodes.OfFailedPurchase(store == PurchaseProofs.WindowsStore ? StoreCodes.OfHResult(hresult) : StoreCodes.PurchaseThrew);

    /// <summary>True when the retry schedule runs again after a price read that threw.</summary>
    public static bool ThrownReadRetryable(int hresult) => StoreCauses.OfStoreHResult(hresult) is not StoreCause.NotAssociated;

    /// <summary>The fallback reason a read that threw reports.</summary>
    public static string ThrownReadReason(int hresult) => StoreCauses.Reason(StoreCauses.OfStoreHResult(hresult));
}

/// <summary>Slice 647a: how the ask for one product at Buy time ended. NotSold: the store answered and does not have it, so the book cannot be bought now. Unreachable: the ask failed, so Buy offers Try again.</summary>
public enum ProductAsk
{
    Found,
    NotSold,
    Unreachable,
}

/// <summary>Slice 647a: the Buy-time product ask on every platform (the price read asks one product per price group).</summary>
public static class BuyTimeAsk
{
    /// <summary>Asks the store only when the product is not kept already. <paramref name="askStore"/> returns whether the store answered, and keeps what it answered with.</summary>
    public static async Task<ProductAsk> AskAsync(Func<bool> kept, Func<Task<bool>> askStore)
    {
        if (kept())
        {
            return ProductAsk.Found;
        }

        bool answered = await askStore();
        if (kept())
        {
            return ProductAsk.Found;
        }

        return answered ? ProductAsk.NotSold : ProductAsk.Unreachable;
    }

    /// <summary>For StoreKit, whose empty answer also means "not reached": the book is asked together with the plans, so only an answer that priced something else says the store does not have the book.</summary>
    public static ProductAsk FromPrices(string productId, IReadOnlyDictionary<string, string> prices)
    {
        if (prices.ContainsKey(productId))
        {
            return ProductAsk.Found;
        }

        return prices.Count > 0 ? ProductAsk.NotSold : ProductAsk.Unreachable;
    }

    /// <summary>
    /// What the page is told about a Buy. A store may answer from its cache with no internet, so "not for sale" counts only while the device is online; offline it is "not reached". Slice 754: a plan that failed with a code that says the
    /// store was not reached is "not reached" too, never a store's refusal (Play's 3). <paramref name="storeCode"/> is the Buy's own code (<see cref="BuyNote.StoreCode"/>).
    /// Part D: Play's code 3 after Google's sheet was open (<paramref name="sheetOpened"/>) is a payment it did not accept; before any sheet it is a phone that cannot pay at all. StoreKit has no code for a declined payment, so only its "may not pay"
    /// is told apart. A Buy the person cancelled is never any of these.
    /// </summary>
    public static BuyOutcome Verdict(BuyOutcome outcome, Func<bool> hasInternet, bool isPlan = false, string? store = null, int? storeCode = null, bool sheetOpened = false) => outcome switch
    {
        BuyOutcome.Failed or BuyOutcome.StoreUnreachable when PaymentsBlock.IsRefusal(store, storeCode) && hasInternet() => sheetOpened ? BuyOutcome.PaymentNotAccepted : BuyOutcome.PaymentsBlocked,
        BuyOutcome.Failed when store == PurchaseProofs.IosStore && storeCode == StoreKitPurchaseNotAllowed => BuyOutcome.PaymentsNotAllowed,
        BuyOutcome.NotForSale when !hasInternet() => BuyOutcome.StoreUnreachable,
        BuyOutcome.Failed when isPlan && (NotReached(store, storeCode) || (storeCode is StoreKitSystemError or StoreKitNoProduct or StoreCodes.PurchaseNotForSale && !hasInternet())) => BuyOutcome.StoreUnreachable,
        _ => outcome,
    };

    /// <summary>Slice 754: how a Microsoft Store purchase that did not go through ended, from its <c>StorePurchaseStatus</c> as a number. Said here because the count's code is the HRESULT when there is one, which no longer names the status.</summary>
    public static BuyOutcome OfFailedWindowsPurchase(int status, bool isPlan) =>
        isPlan && status is WindowsNetworkError or WindowsServerError ? BuyOutcome.StoreUnreachable : BuyOutcome.Failed;

    /// <summary>
    /// Slice 754: how a Buy ends when the store gave no product to open its sheet for. A plan is "not reached" only when the ask failed for a reason that may pass (<paramref name="mayPass"/>: <see cref="PriceReadRetry.RetriesPlay"/>,
    /// <see cref="PriceReadRetry.RetriesWindows"/>); a store that refused, or does not have the plan, stays a plain failure. A book is as it was.
    /// </summary>
    public static BuyOutcome WithoutProduct(ProductAsk asked, bool isPlan, bool mayPass) => (asked, isPlan) switch
    {
        (ProductAsk.NotSold, false) => BuyOutcome.NotForSale,
        (_, false) => BuyOutcome.StoreUnreachable,
        (ProductAsk.Unreachable, true) when mayPass => BuyOutcome.StoreUnreachable,
        _ => BuyOutcome.Failed,
    };

    private const int PlayServiceTimeout = -3;
    private const int PlayServiceDisconnected = -1;
    private const int PlayServiceUnavailable = 2;
    private const int PlayNetworkError = 12;
    private const int StoreKitNetworkError = 200_001; // DinoStoreKit.swift, buyFailureCode
    private const int StoreKitSystemError = 200_002; // may wrap a network error; read as "not reached" only offline
    internal const int StoreKitPurchaseNotAllowed = 200_103; // Product.PurchaseError.purchaseNotAllowed: the device may not pay
    private const int StoreKitNoProduct = 200_201; // the wrapper's own: StoreKit gave no product, which offline means "not reached"
    private const int WindowsNetworkError = 3; // StorePurchaseStatus.NetworkError
    private const int WindowsServerError = 4; // StorePurchaseStatus.ServerError

    private static bool NotReached(string? store, int? code) => code == StoreCodes.PurchaseUnreachable || store switch
    {
        PurchaseProofs.AndroidStore => code is PlayServiceUnavailable or PlayNetworkError || code == StoreCodes.OfPlay(PlayServiceTimeout) || code == StoreCodes.OfPlay(PlayServiceDisconnected),
        PurchaseProofs.WindowsStore => false, // OfFailedWindowsPurchase and WithoutProduct have said it
        _ => code is StoreKitNetworkError || code is > StoreCodes.NegativeIosBase + 1000 and < StoreCodes.NegativeIosBase + 1100, // NSURLErrorDomain: -1001 timed out, -1009 offline and their neighbours
    };
}

/// <summary>Slice 754: what the check before the store's sheet (<see cref="SheetRule"/>) means for the press on Buy, and how a press it ended without a sheet is counted.</summary>
public static class BuyCheck
{
    /// <summary>
    /// Null: the sheet opens. Else the press is over. <paramref name="asked"/> is false when nothing had to be read: a purchase already known to be waiting is then the store's to answer.
    /// <paramref name="refusal"/> is <see cref="RefusalOf"/> of the read this check made: a store that said why it could not answer is not "unreachable".
    /// </summary>
    public static BuyOutcome? Ended(SheetStep step, bool asked, BuyOutcome? refusal = null) => step switch
    {
        SheetStep.Owned => BuyOutcome.Bought,
        SheetStep.Finishing => BuyOutcome.Finishing, // part D: whether or not anything was read, the store may have charged
        SheetStep.Unreachable or SheetStep.Unknown => refusal ?? BuyOutcome.StoreUnreachable,
        SheetStep.Waiting when asked => BuyOutcome.Pending,
        _ => null,
    };

    /// <summary>
    /// Slice 754 part D: what the store answered to this very check: the device may not pay, or Google Play takes no payments here (code 3). Null for no answer at all and for every other one, so an older blocked answer never counts.
    /// </summary>
    public static BuyOutcome? RefusalOf(string store, PurchaseSnapshot? read, bool hadInternet)
    {
        if (read?.Restricted == true)
        {
            return BuyOutcome.PaymentsNotAllowed;
        }

        return read is { PricesFailed: true } && hadInternet && PaymentsBlock.IsRefusal(store, read.StoreCode) ? BuyOutcome.PaymentsBlocked : null;
    }

    /// <summary>
    /// The one outcome count of a press that ended with no sheet. Owned is the existing "already owned", and so is a purchase being finished: it has its own bought count, and this press failed at nothing. The others are failed, or cancelled
    /// by the person, with a code of the check (a waiting purchase is not counted as pending again: that count belongs to the purchase itself).
    /// </summary>
    public static PurchaseCount Count(OpenPurchase press, BuyOutcome ended, int seconds) => ended switch
    {
        BuyOutcome.Bought or BuyOutcome.Finishing => press.Ended(PurchaseDetail.AlreadyOwned, seconds),
        BuyOutcome.Cancelled => press.Ended(PurchaseDetail.Cancelled, seconds) with { StoreCode = StoreCodes.PurchaseCheckCancelled },
        BuyOutcome.Pending => press.Ended(PurchaseDetail.Failed, seconds, storeCode: StoreCodes.PurchaseCheckWaiting),
        BuyOutcome.PaymentsBlocked => press.Ended(PurchaseDetail.Failed, seconds, storeCode: PaymentsBlock.PlayBillingUnavailable), // the store's own code, as a Buy it refused
        BuyOutcome.PaymentsNotAllowed => press.Ended(PurchaseDetail.Failed, seconds, storeCode: BuyTimeAsk.StoreKitPurchaseNotAllowed),
        _ => press.Ended(PurchaseDetail.Failed, seconds, storeCode: StoreCodes.PurchaseCheckUnanswered),
    };

    /// <summary>
    /// Slice 754 part D: a press on a shelf's locked book that found no book or no product is a started purchase that failed, like any other ended press: the store was not reached, or it does not sell the book. The store knows the
    /// book by <paramref name="storeId"/>; a book with none counts nothing.
    /// </summary>
    public static void CountNoProduct(OpenPurchases purchases, string? storeId, string language, ShelfBuyEnd end, Func<PurchaseCount, bool> queue)
    {
        if (string.IsNullOrEmpty(storeId))
        {
            return;
        }

        OpenPurchase press = purchases.Begin(storeId, PurchaseDetail.OfferPaid, storeId, language); // no product is known: the store id stands in, and only "book" is read from it
        queue(press.Started());
        int code = end == ShelfBuyEnd.NotForSale ? StoreCodes.PurchaseNotForSale : StoreCodes.PurchaseUnreachable;
        purchases.Settle(press, OpenPurchases.ByAnswer, seconds => press.Ended(PurchaseDetail.Failed, seconds, storeCode: code), queue);
    }

    /// <summary>
    /// True when the page needs the read after the store's sheet: something was bought, waits for approval or was owned already. The page then waits for that read, and the read ends one still running (<see cref="StoreReadGate{T}"/>).
    /// False when the person cancelled or the store refused: nothing changed, so the page is free at once.
    /// </summary>
    public static bool NeedsRead(BuyOutcome outcome, bool alreadyOwned) => alreadyOwned || outcome is BuyOutcome.Bought or BuyOutcome.Pending;

    /// <summary>What the page is told after the store said "already owned" and the account was read again: owned opens the book; anything else is a purchase that did not go through, said as such, never silence (Play's cache was stale; the next press works).</summary>
    public static BuyOutcome AfterAlreadyOwned(SheetStep read) => read switch
    {
        SheetStep.Owned => BuyOutcome.Bought,
        SheetStep.Waiting => BuyOutcome.Pending,
        SheetStep.Finishing => BuyOutcome.Finishing,
        _ => BuyOutcome.Failed,
    };
}

/// <summary>
/// Slice 754 part D: asks the store again for as long as a purchase is being finished (<see cref="OwnershipLedger.Finishing"/>): soon at first, then once a minute. One loop at a time; <see cref="Kick"/> starts it, or makes one that waits ask
/// at once (the app came to the front, the internet is back). It ends by itself when nothing is being finished any more.
/// </summary>
public sealed class FinishingReads(Func<bool> isFinishing, Func<Task> read, Func<TimeSpan, CancellationToken, Task>? delay = null)
{
    private static readonly int[] FirstPausesSeconds = [3, 6, 10, 15, 20, 30];
    private const int LaterPauseSeconds = 60;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay = delay ?? Task.Delay;
    private readonly object _lock = new();
    private CancellationTokenSource? _pause;
    private bool _running;

    /// <summary>The pause before the read number <paramref name="read"/> (from 0).</summary>
    public static TimeSpan PauseBefore(int read) => TimeSpan.FromSeconds(read < FirstPausesSeconds.Length ? FirstPausesSeconds[read] : LaterPauseSeconds);

    /// <summary>Starts the loop. While it runs already, <paramref name="now"/> ends its pause so it asks at once.</summary>
    public Task Kick(bool now = false)
    {
        lock (_lock)
        {
            if (_running)
            {
                if (now)
                {
                    _pause?.Cancel();
                }

                return Task.CompletedTask;
            }

            if (!isFinishing())
            {
                return Task.CompletedTask;
            }

            _running = true;
        }

        return LoopAsync(now);
    }

    private async Task LoopAsync(bool now)
    {
        try
        {
            for (int reads = 0; GoesOn(); reads++)
            {
                if (!now)
                {
                    await PauseAsync(PauseBefore(reads));
                }

                now = false;
                if (isFinishing())
                {
                    await read();
                }
            }
        }
        catch
        {
            // no-fallback: rethrown to the caller, which reports it; the next Kick may start again
            lock (_lock)
            {
                _running = false;
            }

            throw;
        }
    }

    // Ending and starting are one decision: a purchase noted while the loop ends must not find it "still running".
    private bool GoesOn()
    {
        lock (_lock)
        {
            return _running = isFinishing();
        }
    }

    private async Task PauseAsync(TimeSpan length)
    {
        using var pause = new CancellationTokenSource();
        lock (_lock)
        {
            _pause = pause;
        }

        try
        {
            await _delay(length, pause.Token);
        }
        catch (OperationCanceledException)
        {
            // no-fallback: Kick(now) ended the pause: ask at once
        }
        finally
        {
            lock (_lock)
            {
                _pause = null;
            }
        }
    }
}

/// <summary>Slice 647a: the products the store has answered for this session, so Buy asks for a book's own product only once.</summary>
public sealed class AskedProducts
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _known = new();

    /// <summary>Found from this session, else whatever asking now says; only Found is kept, so the next Buy asks again.</summary>
    public async Task<ProductAsk> AskAsync(string productId, Func<string, Task<ProductAsk>> ask)
    {
        if (_known.ContainsKey(productId))
        {
            return ProductAsk.Found;
        }

        ProductAsk answer = await ask(productId);
        if (answer == ProductAsk.Found)
        {
            _known[productId] = true;
        }

        return answer;
    }
}

/// <summary>Slice 647a: one attempt at a time (the Play connect): everyone who asks while it runs gets its answer, so no caller ends what another is connecting. An ended attempt is not reused.</summary>
public sealed class SharedAttempt<T>
{
    private readonly object _lock = new();
    private Task<T>? _running;

    public Task<T> JoinOrStart(Func<Task<T>> start)
    {
        lock (_lock)
        {
            if (_running is { IsCompleted: false } running)
            {
                return running;
            }

            return _running = start();
        }
    }
}

/// <summary>
/// Slice 647a: the start-up price read when the paid-books switch was still unknown at start (a launch with no network): each network return or list arrival
/// fetches the switch again, and once it is known the start-up read runs, once. A switch known at start, on or off, is never fetched again from here.
/// </summary>
public sealed class PriceStartWait(Func<bool> switchKnown, Func<Task> fetchSwitch, Func<Task> startRead)
{
    private int _waiting;

    /// <summary>The app started: <c>startRead</c> runs now, and is owed again while the switch is unknown.</summary>
    public Task StartAsync()
    {
        if (!switchKnown())
        {
            Interlocked.Exchange(ref _waiting, 1);
        }

        return startRead();
    }

    /// <summary>The network came back, or the book list arrived.</summary>
    public async Task AskAgainAsync()
    {
        if (Volatile.Read(ref _waiting) == 0)
        {
            return;
        }

        if (!switchKnown())
        {
            await fetchSwitch();
        }

        await SwitchArrivedAsync();
    }

    /// <summary>A fetch from anywhere (a retry, a resume) may have brought the switch.</summary>
    public Task SwitchArrivedAsync() => switchKnown() && Interlocked.Exchange(ref _waiting, 0) == 1 ? startRead() : Task.CompletedTask;
}

/// <summary>Slice 647a: the price read at app start, from the saved listing alone, never waiting for the server's list.</summary>
public static class PriceStart
{
    /// <summary>The read of the saved listing's prices, or null when the store is switched off or nothing is saved (the first launch: the read starts when the list arrives).</summary>
    public static Task? Read(IReadOnlyCollection<StoreItem> saved, bool switchOn, Func<IReadOnlyCollection<StoreItem>, Task> read) =>
        switchOn && saved.Count > 0 ? read(saved) : null;
}
