namespace DinoReader;

/// <summary>Slice 721: what a store said about one Buy. <paramref name="Unanswered"/> is this app's own: the sheet went away and nothing was said.</summary>
public readonly record struct BuyAnswer(BuyOutcome Outcome, bool AlreadyOwned = false, int? StoreCode = null, bool Unanswered = false);

/// <summary>One Buy's wait for its store's answer: <see cref="Answer"/> is what the Buy call waits for; after <see cref="BuyAnswers.GiveUp"/>, <see cref="Late"/> is the store's own answer, if it still comes.</summary>
public sealed class BuyAttempt(string product)
{
    internal TaskCompletionSource<BuyAnswer> First { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal TaskCompletionSource<BuyAnswer> Afterwards { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public string Product { get; } = product;

    public Task<BuyAnswer> Answer => First.Task;

    public Task<BuyAnswer> Late => Afterwards.Task;
}

/// <summary>
/// Slice 721: which Buy a store's answer belongs to. A Buy whose sheet went away unanswered is kept here for a late answer. Play names the product only in an Ok answer and shows one sheet at a time, so the Buy whose sheet is up
/// takes an answer that names no product; one that names products goes only to a Buy of one of them.
/// </summary>
public sealed class BuyAnswers
{
    private readonly object _lock = new();
    private readonly List<BuyAttempt> _unanswered = [];
    private BuyAttempt? _waiting;

    /// <summary>Call before the sheet opens. A Buy still waiting is given up first (as <see cref="GiveUp"/> would), so its call ends as unanswered and its late answer is kept.</summary>
    public BuyAttempt Next(string product)
    {
        var attempt = new BuyAttempt(product);
        BuyAttempt? older;
        lock (_lock)
        {
            older = _waiting;
            if (older is not null)
            {
                _unanswered.Add(older);
            }

            _waiting = attempt;
        }

        older?.First.TrySetResult(new BuyAnswer(BuyOutcome.Cancelled, Unanswered: true));
        return attempt;
    }

    /// <summary>The sheet never opened.</summary>
    public void Abandon(BuyAttempt attempt)
    {
        lock (_lock)
        {
            if (_waiting == attempt)
            {
                _waiting = null;
            }
        }
    }

    /// <summary>The sheet went away and the store has said nothing: the Buy call ends as unanswered and the attempt is kept for a late answer. Nothing changes when the answer just came.</summary>
    public void GiveUp(BuyAttempt attempt)
    {
        lock (_lock)
        {
            if (_waiting != attempt)
            {
                return;
            }

            _waiting = null;
            _unanswered.Add(attempt);
        }

        attempt.First.TrySetResult(new BuyAnswer(BuyOutcome.Cancelled, Unanswered: true));
    }

    /// <summary>Hands the answer to its Buy; false when no Buy can be said to wait for it. <paramref name="products"/> is empty when the store names none.</summary>
    public bool Take(IReadOnlyCollection<string> products, BuyAnswer answer)
    {
        TaskCompletionSource<BuyAnswer> wait;
        lock (_lock)
        {
            if (OwnerOf(products) is not { } owner)
            {
                return false;
            }

            wait = _unanswered.Remove(owner) ? owner.Afterwards : owner.First;
            if (_waiting == owner)
            {
                _waiting = null;
            }
        }

        return wait.TrySetResult(answer);
    }

    // With no sheet up and no product named, only a lone unanswered Buy can be meant; with two, neither is guessed (the store read settles them).
    private BuyAttempt? OwnerOf(IReadOnlyCollection<string> products)
    {
        if (products.Count == 0)
        {
            return _waiting ?? (_unanswered.Count == 1 ? _unanswered[0] : null);
        }

        if (_waiting is not null && products.Contains(_waiting.Product))
        {
            return _waiting;
        }

        return _unanswered.LastOrDefault(a => products.Contains(a.Product)); // an answer naming only other products is nobody's: the listener reads the store again
    }
}
