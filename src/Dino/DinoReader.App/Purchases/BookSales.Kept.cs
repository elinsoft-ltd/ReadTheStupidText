using DinoReader.Core;

namespace DinoReader;

/// <summary>Slice 773 part A (Decision 181): the app's side of the kept free books (<see cref="KeptFreeBooks"/>): the phone's own <c>Free</c> record, or an unrecorded shelf copy, counts as owned.</summary>
public sealed partial class BookSales
{
    private static readonly HashSet<string> _shelfCounted = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>True when the book is one of the kept free books for this phone; <paramref name="onShelf"/> says whether a copy is on the shelf (a copy with no record only counts then).</summary>
    public bool IsKept(string bookId, bool onShelf) => KeptFreeBooks.IsKept(bookId, purchases.Subscription.UnlockOf(bookId), onShelf);

    /// <summary>The request-time answer: a book with no record counts as kept too (the Worker lets only these 4 ids through, and the shelf stamp writes the record).</summary>
    public bool IsKeptForRequest(string bookId) => IsKept(bookId, onShelf: true);

    /// <summary>Counts a kept book's <c>kept_free</c> event; never throws.</summary>
    public void CountKept(string bookId, string? language, KeptFreeDetail detail) =>
        (services?.GetService(typeof(UsageCounter)) as UsageCounter)?.RecordShelfBook(UsageEventName.KeptFree, bookId, language ?? LanguageChoice.Current(), KeptFreeBooks.Wire(detail));

    /// <summary>Counts <see cref="KeptFreeDetail.Shelf"/> once per run for each kept book among the shelf's store ids.</summary>
    public void CountKeptOnShelf(IEnumerable<string> shelfIds)
    {
        foreach (string id in shelfIds.Where(id => IsKept(id, onShelf: true)))
        {
            bool first;
            lock (_shelfCounted)
            {
                first = _shelfCounted.Add(id);
            }

            if (first)
            {
                CountKept(id, null, KeptFreeDetail.Shelf);
            }
        }
    }

    /// <summary>Removing a book: a kept book keeps (or gets) its <c>Free</c> record, any other book's record goes.</summary>
    private void ForgetOrKeep(string sourceId)
    {
        BookUnlock? left = KeptFreeBooks.RecordAfterRemoval(sourceId, purchases.Subscription.UnlockOf(sourceId));
        if (left is { } keep)
        {
            purchases.Subscription.RecordUnlock(sourceId, keep);
            return;
        }

        purchases.Subscription.ForgetUnlock(sourceId);
    }

    /// <summary>A backup restore: adds a <c>Free</c> record for each kept id that has none; never removes or changes a record.</summary>
    public void RestoreKept(IEnumerable<string> ids)
    {
        foreach (string id in ids.Where(KeptFreeBooks.IsListed).Where(id => purchases.Subscription.UnlockOf(id) is null))
        {
            purchases.Subscription.RecordUnlock(id, BookUnlock.Free);
        }
    }

    /// <summary>The kept ids this phone holds, for a backup.</summary>
    public string KeptBackupValue() => KeptFreeBooks.BackupValue(KeptRecords());

    private Dictionary<string, BookUnlock> KeptRecords() =>
        KeptFreeBooks.Ids.Select(id => (id, record: purchases.Subscription.UnlockOf(id))).Where(p => p.record is not null).ToDictionary(p => p.id, p => p.record!.Value);
}
