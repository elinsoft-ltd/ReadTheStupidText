using System.Text.Json;
using System.Text.Json.Serialization;
using DinoReader.Core;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>
/// Slice 721: a purchase that was started and has no outcome yet. Kept on the device only, so an app that was killed behind the store's sheet can still say how it ended. <paramref name="Product"/> is the app's store product,
/// <paramref name="Offer"/> what the card asked for, <paramref name="BookId"/> and <paramref name="Language"/> the book of a book buy (null for a plan), <paramref name="Id"/> the id its outcome count carries (the Worker drops a second row
/// with it). <paramref name="PlanHeld"/> is true for a plan buy started by an account that already had a plan, and <paramref name="Claimed"/> once another purchase of the same product was settled bought or pending: either way, a read
/// that holds the product does not prove this one. <paramref name="OwnedUnread"/> (Slice 754 E6) is true when its sheet opened although the store had not said what the account owns. Never an account, a price or a purchase token.
/// </summary>
public sealed record OpenPurchase(string Product, string Offer, string? BookId, string? Language, DateTimeOffset StartedAt, string Id, bool PlanHeld = false, bool Claimed = false, bool OwnedUnread = false)
{
    /// <summary>The count that this purchase was started: it carries no id (the id belongs to the one outcome).</summary>
    public PurchaseCount Started() => new(PurchaseDetail.WhatOf(Product), PurchaseDetail.Started, Offer, BookId, Language, OwnedUnread: OwnedUnread);

    /// <summary>The count of how it ended. <paramref name="storeCode"/> is kept only on <see cref="PurchaseDetail.Failed"/>.</summary>
    public PurchaseCount Ended(string outcome, int seconds, string? offer = null, PurchaseMark mark = PurchaseMark.None, int? storeCode = null) =>
        new(PurchaseDetail.WhatOf(Product), outcome, offer ?? Offer, BookId, Language, mark, Id, outcome == PurchaseDetail.Failed ? storeCode : null, seconds, OwnedUnread);
}

/// <summary>How <see cref="OpenPurchases.Settle"/> ended.</summary>
public enum SettleResult
{
    /// <summary>Another answer settled this purchase first: nothing was counted.</summary>
    AlreadySettled,

    /// <summary>This answer is the purchase's one outcome and its count was queued.</summary>
    Queued,

    /// <summary>This answer is the purchase's one outcome, but counting is off, so nothing was queued.</summary>
    NotQueued,
}

/// <summary>
/// Slice 721: the one owner of "how did this started purchase end". Every started purchase is opened here and settled here exactly once, under one lock, whoever answers first: the platform's own answer to the Buy, or (when none came, or
/// the app was killed) a later read of the store. The list is saved on the device; a damaged list reads as empty.
/// A read settles bought or pending as soon as it holds the product, but says abandoned only <see cref="AbandonAfter"/> after the start or in a later run of the app: until then the store may still answer the Buy itself.
/// </summary>
public sealed class OpenPurchases(Func<string> load, Action<string> save, Func<DateTimeOffset> now, Action<string> trace)
{
    /// <summary>The most open purchases kept; the oldest goes first.</summary>
    public const int MaxKept = 20;

    /// <summary>The longest time an outcome says, in seconds: a day (the Worker's own limit).</summary>
    public const int MaxSeconds = 86_400;

    /// <summary>The marker words a phone check counts.</summary>
    public const string StartedMarker = "purchase started";

    public const string SettledMarker = "purchase settled";

    public const string ByAnswer = "answer";
    public const string ByRead = "read";

    /// <summary>How long after its start a purchase of this run of the app may first be read as abandoned.</summary>
    public static readonly TimeSpan AbandonAfter = TimeSpan.FromMinutes(10);

    private readonly object _lock = new();
    private readonly HashSet<string> _asking = []; // the ids whose platform call has not come back yet, in this run of the app only
    private readonly HashSet<string> _begunThisRun = [];
    private List<OpenPurchase>? _open;

    /// <summary>
    /// Notes a purchase before its started count is queued and its sheet opens. A store read does not settle it until <see cref="StopWaiting"/>. <paramref name="holdsPlan"/> says whether the account has a plan at this moment (kept for a
    /// plan buy only).
    /// </summary>
    public OpenPurchase Begin(string product, string offer, string? bookId, string? language, bool holdsPlan = false, bool ownedUnread = false)
    {
        var started = new OpenPurchase(product, offer, bookId, language, now(), Guid.NewGuid().ToString("N"), holdsPlan && SubscriptionProducts.Is(product), OwnedUnread: ownedUnread);
        lock (_lock)
        {
            List<OpenPurchase> open = Open();
            open.Add(started);
            if (open.Count > MaxKept)
            {
                open.RemoveRange(0, open.Count - MaxKept);
            }

            _asking.Add(started.Id);
            _begunThisRun.Add(started.Id);
            Save(open);
        }

        trace($"{StartedMarker} detail={started.Started().Detail}");
        return started;
    }

    /// <summary>The platform call for <paramref name="id"/> ended without an answer (cancelled, or the sheet went away): a read of the store may settle it, and so may a late answer.</summary>
    public void StopWaiting(string id)
    {
        lock (_lock)
        {
            _asking.Remove(id);
        }
    }

    /// <summary>
    /// The open purchases a store read that starts now may settle: not one whose platform call is still waiting, nor one whose store sheet is still open (<paramref name="stillOpen"/>, by product). Ask before the store is read: a purchase that
    /// only stopped waiting while the read ran is left to the next one, since that read may have looked too early.
    /// </summary>
    public IReadOnlyList<OpenPurchase> Askable(Func<string, bool> stillOpen)
    {
        lock (_lock)
        {
            return [.. Open().Where(p => !_asking.Contains(p.Id) && !stillOpen(p.Product))];
        }
    }

    /// <summary>
    /// Settles <paramref name="purchase"/> once. Only the first caller's <paramref name="count"/> (given the whole seconds since the start) reaches <paramref name="queue"/>; every later one gets <see cref="SettleResult.AlreadySettled"/>.
    /// The count is queued before the purchase is forgotten, so an app killed in between counts it again under the same id, which the Worker drops, and never loses it.
    /// </summary>
    public SettleResult Settle(OpenPurchase purchase, string by, Func<int, PurchaseCount> count, Func<PurchaseCount, bool> queue)
    {
        PurchaseCount ended;
        bool queued;
        lock (_lock)
        {
            List<OpenPurchase> open = Open();
            if (!open.Any(p => p.Id == purchase.Id))
            {
                trace($"purchase already settled, a second answer by={by} is not counted");
                return SettleResult.AlreadySettled;
            }

            ended = count(SecondsSince(purchase.StartedAt));
            queued = queue(ended);
            open.RemoveAll(p => p.Id == purchase.Id);
            _asking.Remove(purchase.Id);
            if (ended.Outcome is PurchaseDetail.Bought or PurchaseDetail.Pending)
            {
                Claim(open, purchase.Product); // one thing the store holds proves one purchase: a retry's sale is not counted again for the try before it
            }

            Save(open);
        }

        trace($"{SettledMarker} by={by} detail={ended.Detail} code={ended.StoreCode ?? StoreCodes.None} seconds={ended.Seconds} queued={queued}");
        return queued ? SettleResult.Queued : SettleResult.NotQueued;
    }

    /// <summary>The time a store read starts, to be passed to <see cref="Verdict"/> once it has answered.</summary>
    public DateTimeOffset ReadStarting() => now();

    /// <summary>
    /// What a finished store read says about a purchase nobody answered. Bought or pending when it holds the product (<see cref="Held(OpenPurchase, PurchaseSnapshot?)"/>). Abandoned only when the store answered in full, with internet, and the
    /// read started late enough (<see cref="AbandonAfter"/> after the purchase, or in a later run). Null otherwise, and then the next read is asked; also while the product it holds is left to a newer open purchase.
    /// </summary>
    public string? Verdict(OpenPurchase purchase, PurchaseSnapshot? read, bool hadInternet, DateTimeOffset readStarted)
    {
        lock (_lock) // one look: a newer purchase settled between the two questions must not make this one abandoned
        {
            if (Held(purchase, read) is { } held)
            {
                return held;
            }

            if (LeftToNewer(purchase, read))
            {
                return null;
            }
        }

        bool complete = read is { Reachable: true, Incomplete: false } && hadInternet && !(SubscriptionProducts.Is(purchase.Product) && read.Subscription is null);
        return complete && MayAbandon(purchase, readStarted) ? PurchaseDetail.Abandoned : null;
    }

    /// <summary>
    /// Gives each purchase of one finished read its <see cref="Verdict"/> and hands it to <paramref name="settle"/>. An older try left to a newer one (null verdict) is asked again once the others are settled, in this same read,
    /// so it ends with the newer one's read and its seconds, not at the next read. A purchase is settled once: <see cref="Settle"/> drops a second answer.
    /// </summary>
    public void SettleRead(IReadOnlyList<OpenPurchase> askable, PurchaseSnapshot read, bool hadInternet, DateTimeOffset readStarted, Action<OpenPurchase, string> settle)
    {
        var left = new List<OpenPurchase>();
        foreach (OpenPurchase open in askable)
        {
            if (Verdict(open, read, hadInternet, readStarted) is { } verdict)
            {
                settle(open, verdict);
            }
            else
            {
                left.Add(open);
            }
        }

        foreach (OpenPurchase open in left)
        {
            if (Verdict(open, read, hadInternet, readStarted) is { } verdict)
            {
                settle(open, verdict);
            }
        }
    }

    /// <summary>
    /// Bought or pending when the read holds the product and that proves this purchase: it was not claimed by another one, and no newer purchase of the same product is open to take it. A plan the account had before the start is not bought.
    /// </summary>
    public string? Held(OpenPurchase purchase, PurchaseSnapshot? read)
    {
        lock (_lock)
        {
            List<OpenPurchase> open = Open();
            int at = open.FindIndex(p => p.Id == purchase.Id);
            if (at < 0 || open[at].Claimed || HasNewer(open, at))
            {
                return null;
            }

            return Held(purchase.Product, open[at].PlanHeld, read);
        }
    }

    // The read proves this purchase, and only a newer open one of the same product keeps it from taking that: it is not abandoned, the next read is asked. Called under the lock.
    private bool LeftToNewer(OpenPurchase purchase, PurchaseSnapshot? read)
    {
        List<OpenPurchase> open = Open();
        int at = open.FindIndex(p => p.Id == purchase.Id);
        return at >= 0 && !open[at].Claimed && HasNewer(open, at) && Held(purchase.Product, open[at].PlanHeld, read) is not null;
    }

    private static bool HasNewer(List<OpenPurchase> open, int at) => open.Skip(at + 1).Any(p => !p.PlanHeld && SameProduct(p.Product, open[at].Product));

    /// <summary>The same for a Buy that is not noted as open (nothing is counted), for what the page is told.</summary>
    public static string? Held(string product, bool planHeld, PurchaseSnapshot? read)
    {
        if (read is null)
        {
            return null;
        }

        bool isPlan = SubscriptionProducts.Is(product);
        if (!(isPlan && planHeld) && Holds(read.Owned, product, isPlan))
        {
            return PurchaseDetail.Bought;
        }

        return Holds(read.Pending, product, isPlan) ? PurchaseDetail.Pending : null;
    }

    /// <summary>What the page is told about a Buy whose sheet went away with no answer: what the read found, else cancelled, so it never keeps waiting.</summary>
    public static BuyOutcome OutcomeForPage(string? verdict) => verdict switch
    {
        PurchaseDetail.Bought => BuyOutcome.Bought,
        PurchaseDetail.Pending => BuyOutcome.Pending,
        _ => BuyOutcome.Cancelled,
    };

    // Play names its one subscription for both plans, so any plan product answers for a plan.
    private static bool Holds(IReadOnlySet<string> products, string product, bool isPlan) => isPlan ? products.Any(SubscriptionProducts.Is) : products.Contains(product);

    private static bool SameProduct(string one, string other) => SubscriptionProducts.Is(one) ? SubscriptionProducts.Is(other) : one == other;

    private static void Claim(List<OpenPurchase> open, string product)
    {
        for (int i = 0; i < open.Count; i++)
        {
            if (SameProduct(open[i].Product, product))
            {
                open[i] = open[i] with { Claimed = true };
            }
        }
    }

    // A purchase from an earlier run has no platform call left to answer it.
    private bool MayAbandon(OpenPurchase purchase, DateTimeOffset readStarted)
    {
        lock (_lock)
        {
            return !_begunThisRun.Contains(purchase.Id) || readStarted - purchase.StartedAt >= AbandonAfter;
        }
    }

    private int SecondsSince(DateTimeOffset startedAt) => (int)Math.Clamp((now() - startedAt).TotalSeconds, 0, MaxSeconds);

    private List<OpenPurchase> Open() => _open ??= Read();

    private List<OpenPurchase> Read()
    {
        try
        {
            string saved = load();
            List<OpenPurchase> kept = saved.Length == 0 ? [] : JsonSerializer.Deserialize(saved, OpenPurchaseJson.Default.ListOpenPurchase) ?? [];
            return [.. kept.Where(p => p is { Product.Length: > 0, Id.Length: > 0 })];
        }
        catch (Exception ex)
        {
            // no-fallback: a damaged note only loses the outcome counts of purchases left open by an earlier run; what the account owns is always read from the store
            trace($"open purchases could not be read: {ex.GetType().Name}");
            return [];
        }
    }

    private void Save(List<OpenPurchase> open)
    {
        try
        {
            save(open.Count == 0 ? string.Empty : JsonSerializer.Serialize(open, OpenPurchaseJson.Default.ListOpenPurchase));
        }
        catch (Exception ex)
        {
            // no-fallback: the purchase itself goes on and is settled in this run; only a kill before its answer would leave it uncounted
            trace($"open purchases could not be saved: {ex.GetType().Name}");
        }
    }
}

[JsonSerializable(typeof(List<OpenPurchase>))]
internal sealed partial class OpenPurchaseJson : JsonSerializerContext;
