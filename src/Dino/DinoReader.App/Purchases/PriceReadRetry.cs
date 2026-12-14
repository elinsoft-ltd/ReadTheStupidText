using DinoReader.Core;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>
/// Slice 647a: the one retry schedule for a failed price read, on every platform: 2, 5 and 15 s, then again when <see cref="Trigger"/> says the network is back or the app came to the front.
/// The platform says whether its failure is worth asking again (<c>PurchaseSnapshot.Retryable</c>); every read, retried or not, is told to <see cref="Note"/>. Pure, so it is tested on any OS.
/// </summary>
public sealed class PriceReadRetry(Func<Task> read, Action<string>? trace = null, Func<TimeSpan, CancellationToken, Task>? wait = null) : IDisposable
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

    /// <summary>How the latest read went: a failure worth retrying starts the schedule (when none runs), anything else ends it.</summary>
    public void Note(bool retryable)
    {
        lock (_lock)
        {
            _wanted = retryable;
            if (!retryable)
            {
                Stop();
            }
            else if (_running is null)
            {
                Start(readNow: false);
            }
        }
    }

    /// <summary>The network came back or the app came to the front: when the last read still wants a retry, reads at once and starts the schedule again.</summary>
    public void Trigger()
    {
        lock (_lock)
        {
            if (!_wanted)
            {
                return;
            }

            trace?.Invoke("price retry: triggered, asking now");
            Stop();
            Start(readNow: true);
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
        try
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
            lock (_lock)
            {
                if (ReferenceEquals(_running, run))
                {
                    _running = null;
                }
            }
        }
    }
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

    /// <summary>A store may answer from its cache with no internet, so "not for sale" counts only while the device is online; offline it is "not reached".</summary>
    public static BuyOutcome Verdict(BuyOutcome outcome, Func<bool> hasInternet) =>
        outcome == BuyOutcome.NotForSale && !hasInternet() ? BuyOutcome.StoreUnreachable : outcome;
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
