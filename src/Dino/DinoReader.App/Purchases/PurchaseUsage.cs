using DinoReader.Core;
using Sirous.Reading.Mobile.Shared.Usage;

namespace DinoReader;

/// <summary>Records <see cref="PurchaseCount"/>s, and remembers (on this device only) which offer-code redemptions it has counted.</summary>
public interface IPurchaseUsage
{
    /// <summary>Queues the count; true when it was queued (false when counting is off or the config has no copy yet).</summary>
    bool Record(PurchaseCount count);

    /// <summary>Slice 721: false while no real config is held yet, when every count is dropped: an open purchase from an earlier run is then left for the next store read.</summary>
    bool CanCount => true;

    /// <summary>Slice 623 (review finding 1): a Test answer marks the install as a tester install whether or not the buy was counted; None and Unverified do nothing.</summary>
    void NoteMark(PurchaseMark mark);

    /// <summary>Slice 523: replaces the still-queued count with the same <see cref="PurchaseCount.Id"/> by <paramref name="count"/>'s mark, in place; false when none is queued.</summary>
    UsageReplace ReplaceMark(string id, PurchaseMark mark);

    /// <summary>Slice 647 part D: queues <c>prices_shown</c> or <c>prices_recovered</c> (<see cref="UsageEventName"/>) with its closed detail (<see cref="PriceReport"/>); a recorder with no queue (a test's) ignores it.</summary>
    void RecordPrice(string name, string detail)
    {
    }

    /// <summary>True once the redemptions already on this device (from before this build counted them) were noted; kept in local preferences, never sent.</summary>
    bool HasCodeBaseline { get; }

    /// <summary>Notes <paramref name="redemptionIds"/> as already there, without counting them, and sets the baseline.</summary>
    void SeedCodeBaseline(IEnumerable<string> redemptionIds);

    /// <summary>True when <paramref name="redemptionId"/> was counted or seeded; kept in local preferences, never sent.</summary>
    bool IsCodeRedemptionClaimed(string redemptionId);

    /// <summary>Notes <paramref name="redemptionId"/> as counted; call only after <see cref="Record"/> said it was queued.</summary>
    void ClaimCodeRedemption(string redemptionId);
}

/// <summary>The real recorder: every count goes through <see cref="UsageCounter"/> (production builds only, the grown-up's switch, the remote switch, as for every count).</summary>
public sealed class PurchaseUsage(UsageCounter usage) : IPurchaseUsage
{
    private const string LoggedCodesKey = "dino.purchase.codeRedemptionsLogged";
    private const string CodeBaselineKey = "dino.purchase.codeBaselineSet";
    private const char IdSeparator = ',';
    private readonly object _claimLock = new();

    public bool Record(PurchaseCount count)
    {
        NoteMark(count.Mark);
        bool? test = count.Mark == PurchaseMark.Test ? true : null;
        bool? unverified = count.Mark == PurchaseMark.Unverified ? true : null;
        if (count.BookId is { } bookId)
        {
            return usage.RecordShelfBook(UsageEventName.Purchase, bookId, count.Language ?? UsageEvent.NoLanguage, count.Detail, test: test, unverified: unverified, id: count.Id, deviceCount: count.StoreCode, seconds: count.Seconds, ownedUnread: count.OwnedUnread ? true : null); // same meaning as the general count: true only when queued
        }

        return usage.RecordGeneral(UsageEventName.Purchase, UsageEvent.NoLanguage, count.Detail, test: test, unverified: unverified, id: count.Id, deviceCount: count.StoreCode, seconds: count.Seconds, ownedUnread: count.OwnedUnread ? true : null);
    }

    public bool CanCount => usage.ConfigKnown;

    public void NoteMark(PurchaseMark mark) => UsageCounter.TesterFlag.Note(mark); // Slice 623

    public void RecordPrice(string name, string detail) => usage.RecordPriceEvent(name, detail); // Slice 647 part D

    public UsageReplace ReplaceMark(string id, PurchaseMark mark)
    {
        NoteMark(mark);
        return usage.ReplacePurchaseMark(id, mark == PurchaseMark.Test ? true : null, mark == PurchaseMark.Unverified ? true : null);
    }

    public bool HasCodeBaseline => Preferences.Default.Get(CodeBaselineKey, false);

    public void SeedCodeBaseline(IEnumerable<string> redemptionIds)
    {
        lock (_claimLock)
        {
            foreach (string id in redemptionIds)
            {
                AddClaim(id);
            }

            Preferences.Default.Set(CodeBaselineKey, true);
        }
    }

    public bool IsCodeRedemptionClaimed(string redemptionId)
    {
        lock (_claimLock)
        {
            return PurchaseDetail.NotYetLogged(Claimed(), [redemptionId]).Count == 0;
        }
    }

    public void ClaimCodeRedemption(string redemptionId)
    {
        lock (_claimLock)
        {
            AddClaim(redemptionId);
        }
    }

    private static string[] Claimed() => Preferences.Default.Get(LoggedCodesKey, string.Empty).Split(IdSeparator, StringSplitOptions.RemoveEmptyEntries);

    private static void AddClaim(string redemptionId)
    {
        string[] logged = Claimed();
        if (PurchaseDetail.NotYetLogged(logged, [redemptionId]).Count > 0)
        {
            Preferences.Default.Set(LoggedCodesKey, string.Join(IdSeparator, logged.Append(redemptionId)));
        }
    }
}
