using Sirous.Reading.Application.Usage;

namespace DinoReader.Core;

/// <summary>
/// Slice 754 E3: the shop's counts made before the app holds any settings. Until the first settings arrive counting is off, so each of these was lost: a purchase started then had an outcome and no start. They wait here, already stamped
/// with their place in the session, and go to the queue once the settings are there; the queue then applies the settings' own switch and sample rate, as for every count. In memory only, a bounded number, never waited for.
/// Never held: a redeemed code's count, which must not be told as queued before it is (the phone would then never count it again).
/// </summary>
/// <param name="settingsKnown">Whether the app holds real settings.</param>
public sealed class HeldCounts(Func<bool> settingsKnown)
{
    /// <summary>The most counts held; a later one is dropped, so the start of a purchase is never pushed out by what follows.</summary>
    public const int Max = 60;

    private static readonly HashSet<string> Names = [UsageEventName.Purchase, UsageEventName.StoreList, UsageEventName.StoreOffer, UsageEventName.PaymentsBlocked, UsageEventName.PurchaseFinishing];
    private static readonly string RedeemedCode = PurchaseDetail.Of(PurchaseDetail.Code, PurchaseDetail.Bought, null);
    private static readonly string StoreFallback = FallbackArea.Store + ":";

    private readonly object _lock = new();
    private readonly List<UsageEvent> _held = [];

    /// <summary>True for a count of the shop, a purchase or a store failure.</summary>
    public static bool Applies(string name, string detail) =>
        (Names.Contains(name) && detail != RedeemedCode) || (name == UsageEventName.Fallback && detail.StartsWith(StoreFallback, StringComparison.Ordinal));

    /// <summary>Holds the count <paramref name="make"/> builds; false when it is to be queued now (the settings are known, it is another kind of count, or too many wait).</summary>
    public bool TryHold(string name, string detail, Func<UsageEvent?> make)
    {
        if (!Applies(name, detail) || settingsKnown() || IsFull || make() is not { } count)
        {
            return false;
        }

        lock (_lock)
        {
            _held.Add(count);
            return true;
        }
    }

    /// <summary>Gives the held counts back, in order, and holds none of them any more.</summary>
    public IReadOnlyList<UsageEvent> Take()
    {
        lock (_lock)
        {
            UsageEvent[] held = [.. _held];
            _held.Clear();
            return held;
        }
    }

    /// <summary>Changes the held count with this <paramref name="id"/>; false when none is held.</summary>
    public bool TryReplace(string id, Func<UsageEvent, UsageEvent> change)
    {
        lock (_lock)
        {
            int at = _held.FindIndex(count => count.Id == id);
            if (at < 0)
            {
                return false;
            }

            _held[at] = change(_held[at]);
            return true;
        }
    }

    /// <summary>Forgets them all (the grown-up turned counting off).</summary>
    public void Clear()
    {
        lock (_lock)
        {
            _held.Clear();
        }
    }

    private bool IsFull
    {
        get
        {
            lock (_lock)
            {
                return _held.Count >= Max;
            }
        }
    }
}
