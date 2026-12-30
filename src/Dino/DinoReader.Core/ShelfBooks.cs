namespace DinoReader.Core;

/// <summary>A copy that is on this device's shelf, in shelf order: <see cref="StoreId"/> is the store's id of the book (null when it did not come from the store), <see cref="Locked"/> whether it was never bought or its plan ended.</summary>
public readonly record struct ShelfCopy(string StoryId, string? StoreId, bool Locked);

/// <summary>What a tap on a shelf cover does (Slice 775 C2). None of them ever opens the grown-ups' lock.</summary>
public enum ShelfTap
{
    /// <summary>The book is on the shelf and may be read.</summary>
    Read,

    /// <summary>The book opens in full for this account but is not on the device: it is fetched and then opened.</summary>
    Download,

    /// <summary>The book is not owned: its free preview opens.</summary>
    Preview,
}

/// <summary>
/// One cover of the child's shelf (Slice 775 C1). <see cref="StoryId"/> is null for a book that is not on the device; <see cref="Listed"/> is the store's entry, null when the list does not name the book.
/// <see cref="IsNew"/> is the "New" badge. There is no price here, so no price can reach the child's side.
/// </summary>
public sealed record ShelfCover(string? StoryId, StoreItem? Listed, ShelfTap Tap, bool IsNew)
{
    /// <summary>The small lock mark: on every book a tap only previews.</summary>
    public bool ShowsLock => Tap == ShelfTap.Preview;

    /// <summary>The menu and a place in the reorder view: only the family's own books.</summary>
    public bool HasMenu => Tap == ShelfTap.Read;

    /// <summary>
    /// Whether a tap can open a free preview: the store lists the book and offers one. A locked copy the store no longer lists (or lists with no preview) has none, and the tap says so calmly
    /// (<see cref="ShelfTapResult.PreviewUnavailable"/>); it never opens the lock and never fails silently.
    /// </summary>
    public bool CanPreview => Listed?.HasPreview == true;

    /// <summary>What a tap does now, in one answer for the page.</summary>
    public ShelfTapResult TapResult => Tap switch
    {
        ShelfTap.Read => ShelfTapResult.Read,
        ShelfTap.Download => ShelfTapResult.Download,
        _ => CanPreview ? ShelfTapResult.OpenPreview : ShelfTapResult.PreviewUnavailable,
    };
}

/// <summary>Slice 775 C2: the answer to a tap on a shelf cover.</summary>
public enum ShelfTapResult
{
    Read,
    Download,
    OpenPreview,

    /// <summary>The book is not owned and has no preview to open (the store left it out, or lists none): a calm line, nothing opens.</summary>
    PreviewUnavailable,
}

/// <summary>Slice 775 C1: the store ids of every book that was ever on this shelf (also removed ones), kept as one text so "New" shows only on a book never on the shelf. Pure; the app stores the text.</summary>
public static class ShelfEver
{
    private const char Separator = ',';

    public static HashSet<string> Parse(string? stored) =>
        new((stored ?? string.Empty).Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), StringComparer.OrdinalIgnoreCase);

    /// <summary>The stored text with <paramref name="ids"/> added; null when nothing was added (no write needed).</summary>
    public static string? WithAdded(string? stored, IEnumerable<string> ids)
    {
        HashSet<string> ever = Parse(stored);
        int before = ever.Count;
        ever.UnionWith(ids.Where(id => id.Length > 0 && !id.Contains(Separator)));
        return ever.Count == before ? null : string.Join(Separator, ever.Order(StringComparer.Ordinal));
    }
}

/// <summary>
/// Slice 775 C1: which books the child's shelf shows and in which order, pure. The family's own books come first in the shelf's order (a book just bought before them), then every other book of the store, newest first.
/// A locked copy looks and acts like a book that is not owned.
/// </summary>
public static class ShelfBooks
{
    /// <summary>Whether <paramref name="item"/> opens in full for this account: it is not sold, a running plan includes it, or it was bought.</summary>
    public static bool OpensInFull(bool paidBooksOn, StoreItem item, IReadOnlySet<string> owned, bool planRuns) =>
        !BookAccess.IsSold(paidBooksOn, item) || planRuns || BookAccess.BoughtProduct(item, owned) is not null;

    /// <param name="copies">The copies on the device, already in the family's order (<see cref="ShelfOrder.Apply{T}"/>).</param>
    /// <param name="listed">The store's books: the live list, or offline the last one saved.</param>
    /// <param name="opensInFull"><see cref="OpensInFull"/> for this account.</param>
    /// <param name="everOnShelf">Store ids (any case) of the books that were on this shelf before, also removed ones: they never wear "New".</param>
    /// <param name="justBought">Store ids of the books bought since the shelf was last ordered: a locked copy that was bought keeps its old place in the stored order, and comes first all the same.</param>
    public static IReadOnlyList<ShelfCover> Build(IReadOnlyList<ShelfCopy> copies, IReadOnlyList<StoreItem> listed, Func<StoreItem, bool> opensInFull, IReadOnlySet<string> everOnShelf, IReadOnlySet<string>? justBought = null)
    {
        HashSet<string> ever = new(everOnShelf, StringComparer.OrdinalIgnoreCase); // the caller's sets may compare by case: this list never depends on it
        HashSet<string> bought = new(justBought ?? new HashSet<string>(), StringComparer.OrdinalIgnoreCase);
        Dictionary<string, StoreItem> byId = ById(listed);
        List<ShelfCopy> own = ShelfOrder.WithFirst(OneOfEach([.. copies.Where(copy => !copy.Locked)]), copy => copy.StoreId is { } id && bought.Contains(id));
        HashSet<string> shown = new(own.Select(copy => copy.StoreId).OfType<string>(), StringComparer.OrdinalIgnoreCase);
        Dictionary<string, ShelfCopy> locked = LockedByStoreId(copies, shown);

        List<ShelfCover> books = [.. own.Select(copy => new ShelfCover(copy.StoryId, copy.StoreId is { } id ? byId.GetValueOrDefault(id) : null, ShelfTap.Read, IsNew: false))];
        books.AddRange(NewestFirst(byId.Values).Where(item => !shown.Contains(item.Id)).Select(item => OtherOf(item, locked, opensInFull, ever)));
        books.AddRange(locked.Where(copy => !byId.ContainsKey(copy.Key)).Select(copy => new ShelfCover(copy.Value.StoryId, null, ShelfTap.Preview, IsNew: false))); // the store left the book out: it stays on the shelf, last
        return books;
    }

    private static ShelfCover OtherOf(StoreItem item, Dictionary<string, ShelfCopy> locked, Func<StoreItem, bool> opensInFull, IReadOnlySet<string> everOnShelf)
    {
        if (locked.TryGetValue(item.Id, out ShelfCopy copy))
        {
            return new ShelfCover(copy.StoryId, item, ShelfTap.Preview, IsNew: false);
        }

        return new ShelfCover(null, item, opensInFull(item) ? ShelfTap.Download : ShelfTap.Preview, IsNew: !everOnShelf.Contains(item.Id));
    }

    // A book with no date in the list goes after the dated ones; books of one date keep the store's own order.
    private static IEnumerable<StoreItem> NewestFirst(IEnumerable<StoreItem> items) =>
        items.OrderByDescending(item => item.AddedAt ?? DateTimeOffset.MinValue);

    // A book with two copies of one store id shows once, at its first place (the family's order); copies with no store id are each their own book.
    private static List<ShelfCopy> OneOfEach(List<ShelfCopy> copies)
    {
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        return [.. copies.Where(copy => copy.StoreId is not { } id || seen.Add(id))];
    }

    // The first entry of a repeated id stays, so no book shows twice.
    private static Dictionary<string, StoreItem> ById(IReadOnlyList<StoreItem> listed)
    {
        Dictionary<string, StoreItem> byId = new(listed.Count, StringComparer.OrdinalIgnoreCase);
        foreach (StoreItem item in listed)
        {
            byId.TryAdd(item.Id, item);
        }

        return byId;
    }

    // A half-finished import can leave a locked copy beside a readable one: the readable one is the book.
    private static Dictionary<string, ShelfCopy> LockedByStoreId(IReadOnlyList<ShelfCopy> copies, HashSet<string> readable)
    {
        Dictionary<string, ShelfCopy> locked = new(StringComparer.OrdinalIgnoreCase);
        foreach (ShelfCopy copy in copies.Where(copy => copy.Locked))
        {
            string id = copy.StoreId ?? copy.StoryId;
            if (!readable.Contains(id))
            {
                locked.TryAdd(id, copy);
            }
        }

        return locked;
    }
}
