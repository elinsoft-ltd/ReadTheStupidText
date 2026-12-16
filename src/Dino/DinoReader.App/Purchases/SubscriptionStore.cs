using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// What the device keeps about the subscription and about what opened each book (Slice 384): the store's last answer (<see cref="SubscriptionRecord"/>, so the books follow it with no internet) and one
/// <see cref="BookUnlock"/> per downloaded book. Both are small JSON texts in the app's preferences; the rules are all in Core (<see cref="SubscriptionAccess"/>, <see cref="BookUnlockRecords"/>).
/// Nothing here identifies the family: the subscription itself lives in the parent's store account.
/// </summary>
public sealed class SubscriptionStore
{
    private const string RecordKey = "dino.subscription.record";
    private const string UnlocksKey = "dino.book.unlocks";
    private const string ReadCompletedKey = "dino.books.readcompleted"; // Slice 666: a store read has completed once on this device
    private const string KeptOwnedKey = "dino.books.owned"; // Slice 667: the books' own products the account was last seen to own (a JSON array), replaced by every complete read
    private const string TrialSeenKey="dino.subscription.trialseen"; // Slice 500: yyyy-MM-dd of the first Trial record, on the device only
    private const string TrialSeenFormat = "yyyy-MM-dd";

    /// <summary>The one store of the app: <see cref="BookPurchases"/> uses it unless the host passes another.</summary>
    public static SubscriptionStore Shared { get; } = new();

    private readonly object _gate = new();
    private SubscriptionRecord? _record;
    private Dictionary<string, BookUnlock>? _unlocks;
    private DateOnly? _trialSeen; // Slice 512: the day the current trial was first seen, held after one preference read
    private bool _trialSeenLoaded;
    private bool? _readCompleted;
    private IReadOnlySet<string>? _keptOwned; // Slice 667

    /// <summary>The store's last answer about the subscription; null when never read. Read once from preferences, then held.</summary>
    public SubscriptionRecord? Record
    {
        get
        {
            lock (_gate)
            {
                return _record ??= SubscriptionAccess.FromJson(Preferences.Default.Get(RecordKey, string.Empty));
            }
        }
    }

    /// <summary>True while the subscription opens paid books (<see cref="SubscriptionAccess.Grants"/>, at this moment).</summary>
    public bool Grants => SubscriptionAccess.Grants(Record, DateTimeOffset.UtcNow);

    /// <summary>Merges one answer into the record (<see cref="SubscriptionAccess.Merge"/>) and saves it, read and write under one lock so a late answer cannot overwrite a newer read; returns the record before and after.</summary>
    public (SubscriptionRecord? Before, SubscriptionRecord? After) Merge(SubscriptionAnswer answer)
    {
        lock (_gate)
        {
            SubscriptionRecord? before = Record;
            SubscriptionRecord? after = SubscriptionAccess.Merge(before, answer, DateTimeOffset.UtcNow);
            if (!ReferenceEquals(before, after))
            {
                Save(after);
            }

            SyncTrialSeen(after);

            return (before, after);
        }
    }

    /// <summary>
    /// Slice 500: the plan state the usage counts carry (<see cref="UsageContext.PlanStateOf"/>), read from the held record only, never from the store. A trial whose record has no end date (Android)
    /// counts its day from the day this phone first saw the trial. "none" when the preferences cannot be read.
    /// </summary>
    public string PlanState
    {
        get
        {
            lock (_gate)
            {
                try
                {
                    SubscriptionRecord? record = Record;
                    SyncTrialSeen(record); // Slice 512: a trial the app already held at update time (no Merge since) is noted at its first count; this only touches preferences when the kept day changes
                    return UsageContext.PlanStateOf(record, DateTimeOffset.UtcNow, _trialSeen);
                }
                catch (Exception)
                {
                    // no-fallback: a count's plan state is "none" when the preference cannot be read; the count is never stopped for it
                    return UsageSource.None;
                }
            }
        }
    }

    // Slice 512 (Slice 500 review): the trial day is read from preferences once and held (every stamped count asks for the plan state), and follows the record: kept for a Trial, cleared for Active, InGrace or Expired
    // (the next trial then starts its own day 1), written only when the day changes. Called under _gate, from Merge and from PlanState.
    private void SyncTrialSeen(SubscriptionRecord? record)
    {
        try
        {
            if (!_trialSeenLoaded)
            {
                string seen = Preferences.Default.Get(TrialSeenKey, string.Empty);
                _trialSeen = DateOnly.TryParseExact(seen, TrialSeenFormat, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateOnly day) ? day : null;
                _trialSeenLoaded = true;
            }

            DateOnly? next = TrialSeenDay.After(record, _trialSeen, DateOnly.FromDateTime(DateTime.UtcNow));
            if (next == _trialSeen)
            {
                return;
            }

            if (next is { } noted)
            {
                Preferences.Default.Set(TrialSeenKey, noted.ToString(TrialSeenFormat, System.Globalization.CultureInfo.InvariantCulture));
            }
            else
            {
                Preferences.Default.Remove(TrialSeenKey);
            }

            _trialSeen = next;
        }
        catch (Exception)
        {
            // no-fallback: the trial day is only for usage counting; a preference that cannot be read or saved leaves the plan state as it was (or "none"), and a merge that already saved the record never fails for it
        }
    }

    private void Save(SubscriptionRecord? record)
    {
        lock (_gate)
        {
            _record = record;
            if (record is null)
            {
                Preferences.Default.Remove(RecordKey);
                return;
            }

            Preferences.Default.Set(RecordKey, SubscriptionAccess.ToJson(record));
        }
    }

    /// <summary>What opened the book when it was downloaded; null for a book with no record (it is never locked).</summary>
    public BookUnlock? UnlockOf(string bookId)
    {
        lock (_gate)
        {
            return Unlocks().TryGetValue(bookId, out BookUnlock unlock) ? unlock : null;
        }
    }

    /// <summary>The ids of the downloaded books the subscription opened (Slice 397: the Ended card counts the locked ones from the shelf's own records, not from the store listing).</summary>
    public IReadOnlyList<string> SubscriptionOpenedBooks()
    {
        lock (_gate)
        {
            return [.. Unlocks().Where(pair => pair.Value == BookUnlock.Subscription).Select(pair => pair.Key)];
        }
    }

    /// <summary>Writes the record for a downloaded book (<see cref="BookUnlockRecords.Merge"/>: the first record stands, a subscription one becomes bought).</summary>
    public void RecordUnlock(string bookId, BookUnlock now)
    {
        lock (_gate)
        {
            Dictionary<string, BookUnlock> all = Unlocks();
            BookUnlock merged = BookUnlockRecords.Merge(all.TryGetValue(bookId, out BookUnlock held) ? held : null, now);
            if (!all.TryGetValue(bookId, out BookUnlock before) || before != merged)
            {
                all[bookId] = merged;
                Persist(all);
            }
        }
    }

    /// <summary>The books the account now owns by purchase: any subscription record of theirs becomes bought, for good.</summary>
    public void UpgradeBought(IEnumerable<string> boughtBookIds)
    {
        lock (_gate)
        {
            Dictionary<string, BookUnlock> all = Unlocks();
            bool changed = false;
            foreach (string id in boughtBookIds)
            {
                if (all.TryGetValue(id, out BookUnlock held) && BookAccess.UpgradeUnlock(held, boughtNow: true) is { } upgraded && upgraded != held)
                {
                    all[id] = upgraded;
                    changed = true;
                }
            }

            if (changed)
            {
                Persist(all);
            }
        }
    }

    /// <summary>Slice 666: true once a store read has completed on this device (the store answered, nothing left out); until then a sold shelf book with no record stays readable, so a family that updates and starts offline is not locked.</summary>
    public bool ReadCompleted
    {
        get
        {
            lock (_gate)
            {
                return _readCompleted ??= Preferences.Default.Get(ReadCompletedKey, false);
            }
        }
    }

    /// <summary>Slice 666: notes that a store read completed (kept for good on the device).</summary>
    public void MarkReadCompleted()
    {
        lock (_gate)
        {
            if (ReadCompleted)
            {
                return;
            }

            _readCompleted = true;
            Preferences.Default.Set(ReadCompletedKey, true);
        }
    }

    /// <summary>Slice 667: the books' own products the account was last seen to own (<see cref="DinoReader.Core.KeptOwned"/>); empty until a complete read has saved one. Read once from preferences, then held.</summary>
    public IReadOnlySet<string> KeptOwned
    {
        get
        {
            lock (_gate)
            {
                return _keptOwned ??= DinoReader.Core.KeptOwned.FromJson(Preferences.Default.Get(KeptOwnedKey, string.Empty));
            }
        }
    }

    /// <summary>Slice 667: replaces the kept set with the owned set of a complete books read (the subscription's products are left out), so a refund or another account is followed by the next complete read.</summary>
    public void SaveKeptOwned(IEnumerable<string> owned)
    {
        lock (_gate)
        {
            string json = DinoReader.Core.KeptOwned.ToJson(owned);
            _keptOwned = DinoReader.Core.KeptOwned.FromJson(json);
            Preferences.Default.Set(KeptOwnedKey, json);
        }
    }

    /// <summary>Slice 666 (<see cref="BookUnlockRecords.Stamp"/>): stamps the sold books on the shelf after a completed read; returns how many records changed.</summary>
    public int StampShelf(IEnumerable<string> soldShelfIds, IReadOnlySet<string> boughtIds, bool snapshotFromCompletedRead)
    {
        lock (_gate)
        {
            Dictionary<string, BookUnlock> all = Unlocks();
            Dictionary<string, BookUnlock> changes = BookUnlockRecords.StampFromRead(all, soldShelfIds, boughtIds, snapshotFromCompletedRead);
            foreach ((string id, BookUnlock unlock) in changes)
            {
                all[id] = unlock;
            }

            if (changes.Count > 0)
            {
                Persist(all);
            }

            return changes.Count;
        }
    }

#if DEBUG
    /// <summary>Debug only (the <c>fake-purchases</c> hook, Slice 666): sets a book's record straight, so a device check can make an unowned paid book "kept from before" (or take its record away).</summary>
    public void SetUnlockForTest(string bookId, BookUnlock? unlock)
    {
        lock (_gate)
        {
            Dictionary<string, BookUnlock> all = Unlocks();
            if (unlock is { } set)
            {
                all[bookId] = set;
            }
            else
            {
                all.Remove(bookId);
            }

            Persist(all);
        }
    }

    /// <summary>Debug only (<c>fake-purchases kept=</c>): drops every kept record, so records an earlier device run left cannot change what a check counts.</summary>
    public void ClearUnlocksForTest()
    {
        lock (_gate)
        {
            _unlocks = new Dictionary<string, BookUnlock>(StringComparer.OrdinalIgnoreCase); // the cache too, or a running process keeps the old records
            Persist(_unlocks);
        }
    }
#endif

    /// <summary>Forgets a deleted book's record.</summary>
    public void ForgetUnlock(string bookId)
    {
        lock (_gate)
        {
            if (Unlocks().Remove(bookId))
            {
                Persist(Unlocks());
            }
        }
    }

    private Dictionary<string, BookUnlock> Unlocks() => _unlocks ??= BookUnlockRecords.FromJson(Preferences.Default.Get(UnlocksKey, string.Empty));

    private void Persist(Dictionary<string, BookUnlock> all) => Preferences.Default.Set(UnlocksKey, BookUnlockRecords.ToJson(all));
}
