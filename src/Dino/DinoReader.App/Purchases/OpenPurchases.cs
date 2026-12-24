using System.Text.Json;
using System.Text.Json.Serialization;
using DinoReader.Core;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>
/// Slice 721: a purchase that was started and has no outcome yet. Kept on the device only, so an app that was killed behind the store's sheet can still say how it ended. <paramref name="Product"/> is the app's store product,
/// <paramref name="Offer"/> what the card asked for, <paramref name="BookId"/> and <paramref name="Language"/> the book of a book buy (null for a plan), <paramref name="Id"/> the id its outcome count carries (the Worker drops a second row
/// with it). Never an account, a price or a purchase token.
/// </summary>
public sealed record OpenPurchase(string Product, string Offer, string? BookId, string? Language, DateTimeOffset StartedAt, string Id)
{
    /// <summary>The count that this purchase was started: it carries no id (the id belongs to the one outcome).</summary>
    public PurchaseCount Started() => new(PurchaseDetail.WhatOf(Product), PurchaseDetail.Started, Offer, BookId, Language);

    /// <summary>The count of how it ended. <paramref name="storeCode"/> is kept only on <see cref="PurchaseDetail.Failed"/>.</summary>
    public PurchaseCount Ended(string outcome, int seconds, string? offer = null, PurchaseMark mark = PurchaseMark.None, int? storeCode = null) =>
        new(PurchaseDetail.WhatOf(Product), outcome, offer ?? Offer, BookId, Language, mark, Id, outcome == PurchaseDetail.Failed ? storeCode : null, seconds);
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

    private readonly object _lock = new();
    private readonly HashSet<string> _asking = []; // the ids whose platform call has not come back yet, in this run of the app only
    private List<OpenPurchase>? _open;

    /// <summary>Notes a purchase before its started count is queued and its sheet opens. A store read does not settle it until <see cref="StopWaiting"/>.</summary>
    public OpenPurchase Begin(string product, string offer, string? bookId, string? language)
    {
        var started = new OpenPurchase(product, offer, bookId, language, now(), Guid.NewGuid().ToString("N"));
        lock (_lock)
        {
            List<OpenPurchase> open = Open();
            open.Add(started);
            if (open.Count > MaxKept)
            {
                open.RemoveRange(0, open.Count - MaxKept);
            }

            _asking.Add(started.Id);
            Save(open);
        }

        trace($"{StartedMarker} detail={started.Started().Detail}");
        return started;
    }

    /// <summary>The platform call for <paramref name="id"/> ended without an answer (cancelled, or the sheet went away): the next read of the store may settle it.</summary>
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
            Save(open);
        }

        trace($"{SettledMarker} by={by} detail={ended.Detail} code={ended.StoreCode ?? StoreCodes.None} seconds={ended.Seconds} queued={queued}");
        return queued ? SettleResult.Queued : SettleResult.NotQueued;
    }

    /// <summary>
    /// What a finished store read says about a purchase nobody answered: bought, pending, or abandoned when the store answered in full and knows no such purchase. Null when the read cannot say (the store or the internet was not reached, a
    /// purchase could not be verified, or the read holds no answer about plans), and then the next read is asked.
    /// </summary>
    public static string? Verdict(string product, PurchaseSnapshot? read, bool hadInternet)
    {
        bool isPlan = SubscriptionProducts.Is(product);
        if (read is not { Reachable: true, Incomplete: false } || !hadInternet || (isPlan && read.Subscription is null))
        {
            return null;
        }

        if (Holds(read.Owned, product, isPlan))
        {
            return PurchaseDetail.Bought;
        }

        return Holds(read.Pending, product, isPlan) ? PurchaseDetail.Pending : PurchaseDetail.Abandoned;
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
