using DinoReader.Core;

namespace DinoReader;

/// <summary>Slice 773 part A (Decision 181): the app's side of the kept free books (<see cref="KeptFreeBooks"/>): the phone's own <c>Free</c> record, or an unrecorded shelf copy, counts as owned. Extension methods, so <see cref="BookSales"/> itself stays as it was.</summary>
public static class BookSalesKept
{
    private static readonly HashSet<string> _shelfCounted = new(StringComparer.OrdinalIgnoreCase);

    private static SubscriptionStore Records(BookSales sales) => sales.Purchases.Subscription;

    /// <summary>True when the book is one of the kept free books for this phone; <paramref name="onShelf"/> says whether a copy is on the shelf (a copy with no record only counts then).</summary>
    public static bool IsKept(this BookSales sales, string bookId, bool onShelf) => KeptFreeBooks.IsKept(bookId, Records(sales).UnlockOf(bookId), onShelf);

    /// <summary>The request-time answer: a book with no record counts as kept too (the Worker lets only these 4 ids through, and the shelf stamp writes the record).</summary>
    public static bool IsKeptForRequest(this BookSales sales, string bookId) => sales.IsKept(bookId, onShelf: true);

    /// <summary>True when the book is kept AND the store sells it now: only then does a download or update say a family relies on its old free copy (while the book is still free it is an ordinary one).</summary>
    public static bool IsKeptAndSold(this BookSales sales, StoreItem item) => sales.SwitchKnownOn && BookAccess.IsSold(true, item) && sales.IsKeptForRequest(item.Id);

    /// <summary>Counts a kept book's <c>kept_free</c> event; never throws.</summary>
    public static void CountKept(this BookSales sales, string bookId, string? language, KeptFreeDetail detail) =>
        (sales.Services?.GetService(typeof(UsageCounter)) as UsageCounter)?.RecordShelfBook(UsageEventName.KeptFree, bookId, language ?? LanguageChoice.Current(), KeptFreeBooks.Wire(detail));

    /// <summary>Counts <see cref="KeptFreeDetail.Shelf"/> once per run for each kept book among the shelf's store ids.</summary>
    public static void CountKeptOnShelf(this BookSales sales, IEnumerable<string> shelfIds)
    {
        foreach (string id in shelfIds.Where(id => sales.IsKept(id, onShelf: true)))
        {
            bool first;
            lock (_shelfCounted)
            {
                first = _shelfCounted.Add(id);
            }

            if (first)
            {
                sales.CountKept(id, null, KeptFreeDetail.Shelf);
            }
        }
    }

    /// <summary>Removing a book: a kept book keeps (or gets) its <c>Free</c> record, any other book's record goes.</summary>
    public static void ForgetOrKeep(this BookSales sales, string sourceId)
    {
        BookUnlock? left = KeptFreeBooks.RecordAfterRemoval(sourceId, Records(sales).UnlockOf(sourceId));
        if (left is { } keep)
        {
            Records(sales).RecordUnlock(sourceId, keep);
            return;
        }

        Records(sales).ForgetUnlock(sourceId);
    }

    /// <summary>A backup restore: adds a <c>Free</c> record for each kept id that has none; never removes or changes a record.</summary>
    public static void RestoreKept(this BookSales sales, IEnumerable<string> ids)
    {
        foreach (string id in ids.Where(KeptFreeBooks.IsListed).Where(id => Records(sales).UnlockOf(id) is null))
        {
            Records(sales).RecordUnlock(id, BookUnlock.Free);
        }
    }

    /// <summary>The kept ids this phone holds, for a backup.</summary>
    public static string KeptBackupValue(this BookSales sales) =>
        KeptFreeBooks.BackupValue(KeptFreeBooks.Ids.Select(id => (id, record: Records(sales).UnlockOf(id))).Where(p => p.record is not null).ToDictionary(p => p.id, p => p.record!.Value));
}
