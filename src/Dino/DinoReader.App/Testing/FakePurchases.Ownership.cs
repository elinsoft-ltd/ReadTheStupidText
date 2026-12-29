#if DINO_TEST_BOOKS
using DinoReader.Core;

namespace DinoReader.Testing;

/// <summary>
/// Slice 754 part C: a pretend store that says late, or never, what the account owns (<c>fake-purchases ownership=silent|&lt;seconds&gt;</c>), and a price group whose own product has no price (<c>group=unpriced</c>). The reads go the way
/// the real platforms' do (<c>AndroidPurchases.RefreshAsync</c>, <c>IosPurchases.RefreshAsync</c>): the prices first, with the books' own products when the group's has none, told early through <see cref="PriceAsk"/>, then the ownership.
/// What the person sees is decided by the app's own code.
/// </summary>
internal sealed partial class FakePurchases
{
    /// <summary>The price group's own product, which the pretend store never prices.</summary>
    private const string GroupProduct = ProductPrefix + "group";

#if IOS
    internal static readonly TimeSpan OwnershipLimit = PurchasesHookPlan.IosOwnershipLimit;
#else
    internal static readonly TimeSpan OwnershipLimit = PurchasesHookPlan.AndroidOwnershipLimit;
#endif

    private static readonly TimeSpan OwnershipGrace = TimeSpan.FromSeconds(1); // as both real platforms

    // As a real query that ran into its limit: no owned products, no proofs, not reachable, no word about the plans, and worth asking again.
    private static readonly PurchaseSnapshot SilentAnswer = PurchaseSnapshot.Empty with { Retryable = true };

    // What a phone with no internet gives: its own cache, which holds nothing, and a failed price query. Read as offline, it leaves what the account owns unread (OwnershipLedger.Note) and changes no kept record.
    private static readonly PurchaseSnapshot CacheAnswer = PurchaseSnapshot.Empty with { Reachable = true, PricesFailed = true, Subscription = SubscriptionStatus.None };

    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile OwnershipAnswer _ownership = OwnershipAnswer.AtOnce;
    private volatile bool _ownershipSaid;
    private volatile bool _forgets;
    private volatile bool _forgot;
    private int _slowReads;
    private volatile int _silentAfterBuy;

    /// <summary>Slice 754 part D: how many reads after a Buy that ended bought fail to say what the account owns (<c>afterbuy=</c>); the prices still come.</summary>
    public int SilentReadsAfterBuy { get; init; }

    private void StartSilenceAfterBuy()
    {
        if (NextBuy == BuyOutcome.Bought)
        {
            _silentAfterBuy = SilentReadsAfterBuy;
        }
    }

    /// <summary>How this store answers what the account owns. A Buy that ends bought puts it back to at once: a store that just sold something knows it.</summary>
    public OwnershipAnswer Ownership
    {
        get => _ownership;
        init => _ownership = value;
    }

    /// <summary>True once a read took the forgetting answer (<see cref="StartForgetting"/>).</summary>
    public bool HasForgotten => _forgot;

    /// <summary>
    /// An earlier read of this session (the real store's at start, or an earlier pretend one) may have said what the account owns, and then no Buy waits for it. The next read is therefore answered as on a phone with no internet, after
    /// which the app counts the ownership as unread, as after a cold start. <see cref="EndForgetting"/> or the read after it ends that.
    /// </summary>
    public void StartForgetting()
    {
        _forgets = true;
        Offline = true;
    }

    public void EndForgetting()
    {
        if (_forgets)
        {
            _forgets = false;
            Offline = false;
        }
    }

    /// <summary>The hook replaced this store or switched it off: a read still waiting ends now, unanswered, so it never holds up the next store's reads.</summary>
    public void Stop() => _stopped.TrySetResult();

    private async Task<PurchaseSnapshot> ReadAsync(IReadOnlyCollection<string> productIds)
    {
        if (_forgets && !_forgot)
        {
            _forgot = true;
            return CacheAnswer;
        }

        EndForgetting(); // the read before this one took the forgetting answer; the app runs its reads one at a time
        PurchaseSnapshot read = Snapshot(productIds);
        OwnershipAnswer ownership = _ownership;
        if (Offline || read.PricesFailed)
        {
            return read;
        }

        if (_silentAfterBuy > 0)
        {
            _silentAfterBuy--;
            WriteMarker($"{Marker} fake read after the purchase says nothing left={_silentAfterBuy}");
            return SilentAnswer with { Prices = read.Prices, TrialAvailable = read.TrialAvailable };
        }

        if (ownership.IsAtOnce)
        {
            _ownershipSaid = true;
            return read;
        }

        return await ReadSlowlyAsync(productIds, read, ownership);
    }

    private async Task<PurchaseSnapshot> ReadSlowlyAsync(IReadOnlyCollection<string> productIds, PurchaseSnapshot read, OwnershipAnswer ownership)
    {
        var ask = productIds as PriceAsk;
        var prices = new PriceAnswer(read.Prices, TrialAvailable: read.TrialAvailable);
        prices = ask is null ? prices : await ask.CompleteAsync(prices, own => Task.FromResult(new PriceAnswer(BookPrices(own))));
        Task ended = WaitForOwnershipAsync(ownership);
        if (ask is not null)
        {
            await ask.TellUnlessQuickAsync(prices, ended, OwnershipGrace);
        }

        await ended;
        bool answers = ownership.Answers && !_stopped.Task.IsCompleted;
        _ownershipSaid |= answers;
        PurchaseSnapshot said = answers ? Snapshot(productIds) : SilentAnswer; // read again: a Buy may have ended meanwhile
        return said with { Prices = prices.Prices, TrialAvailable = prices.TrialAvailable };
    }

    private async Task WaitForOwnershipAsync(OwnershipAnswer ownership)
    {
        int number = Interlocked.Increment(ref _slowReads);
        WriteMarker($"{Marker} fake ownership read starts read={number} answers={ownership.Answers} after={ownership.After.TotalSeconds}");
        await Task.WhenAny(Task.Delay(ownership.After), _stopped.Task);
        WriteMarker($"{Marker} fake ownership read ends read={number} answers={ownership.Answers} stopped={_stopped.Task.IsCompleted}");
    }

    // Only with ownership= on, so the lines of every other flow stay as they were: the sheet is open, and whether the store had said by then what the account owns.
    private void NoteSheet(string productId)
    {
        if (_slowReads > 0)
        {
            WriteMarker($"{Marker} {SheetOpenMarker} ownership={(_ownershipSaid ? "answered" : "unanswered")} product={productId}");
        }
    }
}
#endif
